#![cfg_attr(not(debug_assertions), windows_subsystem = "windows")]

mod config;
mod fsm;
mod sprite;
mod win32;

use crate::fsm::{AnimState, AppMode, CharacterFsm, Direction};
use crate::sprite::{build_tray_icon_bgra, discover_characters, load_character, LoadedCharacter};
use crate::win32::cursor::{
    detect_scene_hint, get_cursor_pos, install_panic_restore_hook, is_left_button_down,
    restore_system_cursors, SceneHint, SystemCursorGuard,
};
use crate::win32::tray::{show_tray_context_menu, TrayAction, TrayIcon, WM_TRAY_CALLBACK};
use crate::win32::window::{enable_per_monitor_dpi_v2, OverlayWindow};
use std::cell::RefCell;
use std::env;
use std::path::PathBuf;
use std::time::{Duration, Instant};
use windows::core::w;
use windows::Win32::Foundation::{HINSTANCE, HWND, LPARAM, LRESULT, WPARAM};
use windows::Win32::System::LibraryLoader::GetModuleHandleW;
use windows::Win32::UI::Input::KeyboardAndMouse::{
    RegisterHotKey, UnregisterHotKey, MOD_ALT, MOD_CONTROL, MOD_NOREPEAT,
};
use windows::Win32::UI::WindowsAndMessaging::{
    CreateWindowExW, DefWindowProcW, DestroyWindow, DispatchMessageW, MsgWaitForMultipleObjects,
    PeekMessageW, PostQuitMessage, RegisterClassExW, TranslateMessage, MSG, PM_REMOVE, QS_ALLINPUT,
    WINDOW_EX_STYLE, WINDOW_STYLE, WM_CLOSE, WM_CONTEXTMENU, WM_DESTROY, WM_ENDSESSION, WM_HOTKEY,
    WM_QUERYENDSESSION, WM_QUIT, WM_RBUTTONUP, WNDCLASSEXW,
};

const HOTKEY_RESTORE_ID: i32 = 1;
const TARGET_FRAME_BUDGET: Duration = Duration::from_micros(8_333); // 120 Hz smooth loop

#[link(name = "winmm")]
extern "system" {
    fn timeBeginPeriod(uperiod: u32) -> u32;
    fn timeEndPeriod(uperiod: u32) -> u32;
}

/// RAII guard raising Windows multimedia timer resolution to 1ms so 120Hz animation has zero jitter.
struct HighResTimerGuard;

impl HighResTimerGuard {
    fn new() -> Self {
        unsafe {
            timeBeginPeriod(1);
        }
        Self
    }
}

impl Drop for HighResTimerGuard {
    fn drop(&mut self) {
        unsafe {
            timeEndPeriod(1);
        }
    }
}

struct AppState {
    characters_root: PathBuf,
    character_ids: Vec<String>,
    active_char_id: String,
    size_override: Option<u32>,
    character: LoadedCharacter,
    fsm: CharacterFsm,
    overlay: OverlayWindow,
    cursor_guard: SystemCursorGuard,
    #[allow(dead_code)]
    tray: Option<TrayIcon>,
    last_tick: Instant,
    prev_left_down: bool,
    tick_counter: u64,
    cached_scene: SceneHint,
    // Render cache to avoid re-uploading identical DIB pixels during pure position updates
    last_buf_ptr: usize,
    last_w: u32,
    last_h: u32,
    last_win_x: i32,
    last_win_y: i32,
}

thread_local! {
    static APP_STATE: RefCell<Option<AppState>> = const { RefCell::new(None) };
}

impl AppState {
    fn invalidate_render_cache(&mut self) {
        self.last_buf_ptr = 0;
        self.last_w = 0;
        self.last_h = 0;
    }

    fn switch_character(&mut self, id: &str) {
        match load_character(&self.characters_root, id, self.size_override) {
            Ok(loaded) => {
                self.active_char_id = id.to_string();
                let mode = self.fsm.mode;
                self.fsm = build_fsm(&loaded, mode);
                if let Some((cx, cy)) = get_cursor_pos() {
                    self.fsm.sync_position(cx as f32, cy as f32);
                }
                self.character = loaded;
                self.invalidate_render_cache();
            }
            Err(e) => {
                eprintln!("[SilkCursor] failed to load character `{}`: {}", id, e);
            }
        }
    }

    fn set_size(&mut self, size: u32) {
        self.size_override = Some(size);
        let id = self.active_char_id.clone();
        self.switch_character(&id);
    }

    fn set_mode(&mut self, mode: AppMode) {
        match mode {
            AppMode::Follow => {
                self.cursor_guard.restore();
                self.fsm.set_mode(AppMode::Follow);
            }
            AppMode::Replace => {
                if let Err(e) = self.cursor_guard.enable_replace() {
                    eprintln!("[SilkCursor] enable replace mode failed: {}", e);
                    self.cursor_guard.restore();
                    self.fsm.set_mode(AppMode::Follow);
                    return;
                }
                self.fsm.set_mode(AppMode::Replace);
            }
        }
        if let Some((cx, cy)) = get_cursor_pos() {
            self.fsm.sync_position(cx as f32, cy as f32);
        }
        self.invalidate_render_cache();
    }

    fn emergency_restore(&mut self) {
        self.cursor_guard.restore();
        self.fsm.set_mode(AppMode::Follow);
        self.invalidate_render_cache();
    }

    fn reload_characters(&mut self) {
        self.character_ids = discover_characters(&self.characters_root);
        let target = if self.character_ids.contains(&self.active_char_id) {
            self.active_char_id.clone()
        } else if self.character_ids.iter().any(|s| s == "hornet") {
            "hornet".to_string()
        } else if let Some(first) = self.character_ids.first() {
            first.clone()
        } else {
            return;
        };
        self.switch_character(&target);
    }

    fn tick(&mut self) {
        let now = Instant::now();
        let dt = now
            .duration_since(self.last_tick)
            .as_secs_f32()
            .clamp(0.001, 0.05);
        self.last_tick = now;
        self.tick_counter = self.tick_counter.wrapping_add(1);

        let Some((cx, cy)) = get_cursor_pos() else {
            return;
        };

        let left_down = is_left_button_down();
        let left_click_edge = left_down && !self.prev_left_down;
        self.prev_left_down = left_down;

        // Poll desktop scene (Read/Edit/Normal) at ~6Hz to keep CPU overhead near zero
        if self.tick_counter % 20 == 1 {
            self.cached_scene = detect_scene_hint();
        }

        let character = &self.character;
        let snap = self.fsm.update(
            dt,
            cx as f32,
            cy as f32,
            left_click_edge,
            self.cached_scene,
            |state: AnimState, dir: Direction| {
                if let Some(clip) = character.resolve_clip(state, dir) {
                    (clip.frames.len(), clip.fps, clip.is_loop)
                } else {
                    (1, 10.0, true)
                }
            },
        );

        let Some(clip) = self.character.resolve_clip(snap.state, snap.direction) else {
            return;
        };
        let frame_idx = snap.frame_index.min(clip.frames.len().saturating_sub(1));
        let buf = if snap.flip_x {
            &clip.flipped_frames[frame_idx]
        } else {
            &clip.frames[frame_idx]
        };

        // Click position stays at top-left (hardware precision dot/cursor);
        // character stands cleanly to the right and smoothly accelerates/decelerates to catch up.
        let (win_x, win_y) = match self.fsm.mode {
            AppMode::Replace => (
                snap.pos_x.round() as i32 + 14,
                snap.pos_y.round() as i32 + 4,
            ),
            AppMode::Follow => {
                let half_w = (clip.width as i32) / 2;
                let half_h = (clip.height as i32) / 2;
                (
                    snap.pos_x.round() as i32 - half_w,
                    snap.pos_y.round() as i32 - half_h,
                )
            }
        };

        let buf_ptr = buf.as_ptr() as usize;
        let pixels_changed =
            buf_ptr != self.last_buf_ptr || clip.width != self.last_w || clip.height != self.last_h;
        let pos_changed = win_x != self.last_win_x || win_y != self.last_win_y;

        if pixels_changed {
            if let Err(e) = self.overlay.render(win_x, win_y, clip.width, clip.height, buf) {
                eprintln!("[SilkCursor] render error: {}", e);
            } else {
                self.last_buf_ptr = buf_ptr;
                self.last_w = clip.width;
                self.last_h = clip.height;
                self.last_win_x = win_x;
                self.last_win_y = win_y;
            }
        } else if pos_changed {
            // Fast path: move window in DWM without re-copying or re-uploading the DIB texture
            self.overlay.move_to(win_x, win_y);
            self.last_win_x = win_x;
            self.last_win_y = win_y;
        }

        // Re-assert topmost z-order roughly once per second
        if self.tick_counter % 120 == 0 {
            self.overlay.keep_topmost();
        }
    }
}

fn build_fsm(character: &LoadedCharacter, mode: AppMode) -> CharacterFsm {
    CharacterFsm::new(
        mode,
        character.config.direction_mode,
        character.config.default_facing,
        character.config.sleep_timeout_sec,
        character.config.follow_offset,
        character.config.follow_speed,
        character.has_clip("run"),
        character.has_clip("read"),
        character.has_clip("edit"),
        character.has_clip("sleep"),
        character.has_clip("click"),
    )
}

fn resolve_characters_root() -> PathBuf {
    if let Ok(exe) = env::current_exe() {
        if let Some(dir) = exe.parent() {
            let candidate = dir.join("characters");
            if candidate.is_dir() {
                return candidate;
            }
        }
    }
    PathBuf::from("characters")
}

fn create_controller_window() -> Result<HWND, String> {
    unsafe {
        let hinst: HINSTANCE = GetModuleHandleW(windows::core::PCWSTR::null())
            .map_err(|e| format!("GetModuleHandleW failed: {}", e))?
            .into();
        let class_name = w!("SilkCursorControllerClass");
        let wc = WNDCLASSEXW {
            cbSize: std::mem::size_of::<WNDCLASSEXW>() as u32,
            lpfnWndProc: Some(controller_wnd_proc),
            hInstance: hinst,
            lpszClassName: class_name,
            ..Default::default()
        };
        RegisterClassExW(&wc);

        CreateWindowExW(
            WINDOW_EX_STYLE(0),
            class_name,
            w!("SilkCursorController"),
            WINDOW_STYLE(0),
            0,
            0,
            0,
            0,
            HWND::default(),
            windows::Win32::UI::WindowsAndMessaging::HMENU::default(),
            hinst,
            None,
        )
        .map_err(|e| format!("CreateWindowExW(controller) failed: {}", e))
    }
}

unsafe extern "system" fn controller_wnd_proc(
    hwnd: HWND,
    msg: u32,
    wparam: WPARAM,
    lparam: LPARAM,
) -> LRESULT {
    match msg {
        WM_HOTKEY if wparam.0 as i32 == HOTKEY_RESTORE_ID => {
            APP_STATE.with(|cell| {
                if let Ok(mut guard) = cell.try_borrow_mut() {
                    if let Some(app) = guard.as_mut() {
                        app.emergency_restore();
                    }
                }
            });
            LRESULT(0)
        }
        WM_TRAY_CALLBACK => {
            let event = (lparam.0 & 0xFFFF) as u32;
            if event == WM_RBUTTONUP || event == WM_CONTEXTMENU {
                let menu_ctx = APP_STATE.with(|cell| {
                    let guard = cell.try_borrow().ok()?;
                    let app = guard.as_ref()?;
                    Some((
                        app.character_ids.clone(),
                        app.active_char_id.clone(),
                        app.fsm.mode,
                        app.character.active_render_size,
                    ))
                });
                if let Some((chars, active_char, mode, active_size)) = menu_ctx {
                    if let Some(act) = show_tray_context_menu(
                        hwnd,
                        &chars,
                        &active_char,
                        mode,
                        active_size,
                    ) {
                        handle_tray_action(hwnd, act);
                    }
                }
            }
            LRESULT(0)
        }
        WM_QUERYENDSESSION | WM_ENDSESSION | WM_CLOSE => {
            restore_system_cursors();
            let _ = DestroyWindow(hwnd);
            LRESULT(0)
        }
        WM_DESTROY => {
            restore_system_cursors();
            PostQuitMessage(0);
            LRESULT(0)
        }
        _ => DefWindowProcW(hwnd, msg, wparam, lparam),
    }
}

fn handle_tray_action(hwnd: HWND, action: TrayAction) {
    match action {
        TrayAction::Exit => unsafe {
            restore_system_cursors();
            let _ = DestroyWindow(hwnd);
        },
        other => {
            APP_STATE.with(|cell| {
                if let Ok(mut guard) = cell.try_borrow_mut() {
                    if let Some(app) = guard.as_mut() {
                        match other {
                            TrayAction::SelectCharacter(id) => app.switch_character(&id),
                            TrayAction::SetMode(mode) => app.set_mode(mode),
                            TrayAction::SetSize(sz) => app.set_size(sz),
                            TrayAction::RestoreCursor => app.emergency_restore(),
                            TrayAction::ReloadCharacters => app.reload_characters(),
                            TrayAction::Exit => {}
                        }
                    }
                }
            });
        }
    }
}

fn main() {
    // 1. Enable Per-Monitor V2 DPI awareness before any Win32 coordinate/window call
    enable_per_monitor_dpi_v2();

    // 2. Install panic hook to guarantee system cursor restoration on panic
    install_panic_restore_hook();

    let controller_hwnd = match create_controller_window() {
        Ok(h) => h,
        Err(e) => {
            eprintln!("[SilkCursor] fatal: {}", e);
            return;
        }
    };

    let overlay = match OverlayWindow::new() {
        Ok(w) => w,
        Err(e) => {
            eprintln!("[SilkCursor] fatal: {}", e);
            unsafe {
                let _ = DestroyWindow(controller_hwnd);
            }
            return;
        }
    };

    let characters_root = resolve_characters_root();
    let character_ids = discover_characters(&characters_root);
    let initial_id = if character_ids.iter().any(|s| s == "hornet") {
        "hornet".to_string()
    } else if let Some(first) = character_ids.first() {
        first.clone()
    } else {
        eprintln!(
            "[SilkCursor] fatal: no character packs found in {}",
            characters_root.display()
        );
        unsafe {
            let _ = DestroyWindow(controller_hwnd);
        }
        return;
    };

    let character = match load_character(&characters_root, &initial_id, None) {
        Ok(c) => c,
        Err(e) => {
            eprintln!("[SilkCursor] fatal: failed to load `{}`: {}", initial_id, e);
            unsafe {
                let _ = DestroyWindow(controller_hwnd);
            }
            return;
        }
    };

    // Default to Replace mode on startup (hide all 16 native system cursors behind our 9x9 precision dot)
    let mut cursor_guard = SystemCursorGuard::new();
    let initial_mode = match cursor_guard.enable_replace() {
        Ok(()) => AppMode::Replace,
        Err(e) => {
            eprintln!("[SilkCursor] initial replace mode warning: {}", e);
            cursor_guard.restore();
            AppMode::Follow
        }
    };

    let mut fsm = build_fsm(&character, initial_mode);
    if let Some((cx, cy)) = get_cursor_pos() {
        fsm.sync_position(cx as f32, cy as f32);
    }

    let tray_bgra = build_tray_icon_bgra();
    let tray = match TrayIcon::new(controller_hwnd, &tray_bgra, "SilkCursor (Ctrl+Alt+R 恢复指针)") {
        Ok(t) => Some(t),
        Err(e) => {
            eprintln!("[SilkCursor] tray init warning: {}", e);
            None
        }
    };

    // 3. Register global emergency hotkey Ctrl+Alt+R
    unsafe {
        if let Err(e) = RegisterHotKey(
            controller_hwnd,
            HOTKEY_RESTORE_ID,
            MOD_CONTROL | MOD_ALT | MOD_NOREPEAT,
            u32::from(b'R'),
        ) {
            eprintln!("[SilkCursor] RegisterHotKey(Ctrl+Alt+R) warning: {}", e);
        }
    }

    let state = AppState {
        characters_root,
        character_ids,
        active_char_id: initial_id,
        size_override: None,
        character,
        fsm,
        overlay,
        cursor_guard,
        tray,
        last_tick: Instant::now(),
        prev_left_down: false,
        tick_counter: 0,
        cached_scene: SceneHint::Normal,
        last_buf_ptr: 0,
        last_w: 0,
        last_h: 0,
        last_win_x: i32::MIN,
        last_win_y: i32::MIN,
    };

    APP_STATE.with(|cell| {
        *cell.borrow_mut() = Some(state);
    });

    // 4. High-precision 120Hz message + render loop (replaces jittery 15.6ms SetTimer)
    let _timer_guard = HighResTimerGuard::new();
    let mut next_frame = Instant::now();
    let mut running = true;
    unsafe {
        let mut msg = MSG::default();
        while running {
            while PeekMessageW(&mut msg, HWND::default(), 0, 0, PM_REMOVE).as_bool() {
                if msg.message == WM_QUIT {
                    running = false;
                    break;
                }
                let _ = TranslateMessage(&msg);
                DispatchMessageW(&msg);
            }
            if !running {
                break;
            }

            let now = Instant::now();
            if now >= next_frame {
                APP_STATE.with(|cell| {
                    if let Ok(mut guard) = cell.try_borrow_mut() {
                        if let Some(app) = guard.as_mut() {
                            app.tick();
                        }
                    }
                });
                next_frame += TARGET_FRAME_BUDGET;
                if next_frame < now {
                    next_frame = now + TARGET_FRAME_BUDGET;
                }
            }

            let wait_ms = next_frame
                .saturating_duration_since(Instant::now())
                .as_millis()
                .clamp(1, 8) as u32;
            MsgWaitForMultipleObjects(None, false, wait_ms, QS_ALLINPUT);
        }
        let _ = UnregisterHotKey(controller_hwnd, HOTKEY_RESTORE_ID);
    }

    // 5. Drop AppState explicitly (triggers SystemCursorGuard::drop & TrayIcon::drop)
    APP_STATE.with(|cell| {
        *cell.borrow_mut() = None;
    });
    restore_system_cursors();
}

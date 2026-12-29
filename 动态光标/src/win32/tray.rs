use crate::fsm::AppMode;
use crate::win32::cursor::get_cursor_pos;
use crate::win32::window::{to_wide, wide_ptr};
use std::ffi::c_void;
use std::ptr;
use windows::Win32::Foundation::{BOOL, HWND};
use windows::Win32::Graphics::Gdi::{
    CreateBitmap, CreateDIBSection, DeleteObject, GetDC, ReleaseDC, BITMAPINFO, BITMAPINFOHEADER,
    BI_RGB, DIB_RGB_COLORS,
};
use windows::Win32::UI::Shell::{
    Shell_NotifyIconW, NIF_ICON, NIF_MESSAGE, NIF_TIP, NIM_ADD, NIM_DELETE, NOTIFYICONDATAW,
};
use windows::Win32::UI::WindowsAndMessaging::{
    AppendMenuW, CreateIconIndirect, CreatePopupMenu, DestroyIcon, DestroyMenu, PostMessageW,
    SetForegroundWindow, TrackPopupMenuEx, HICON, ICONINFO, MF_CHECKED, MF_POPUP, MF_SEPARATOR,
    MF_STRING, TPM_BOTTOMALIGN, TPM_LEFTALIGN, TPM_RETURNCMD, TPM_RIGHTBUTTON, WM_APP, WM_NULL,
};

pub const WM_TRAY_CALLBACK: u32 = WM_APP + 1;

const CMD_MODE_FOLLOW: u32 = 1001;
const CMD_MODE_REPLACE: u32 = 1002;
const CMD_SIZE_48: u32 = 1101;
const CMD_SIZE_64: u32 = 1102;
const CMD_SIZE_96: u32 = 1103;
const CMD_SIZE_128: u32 = 1104;
const CMD_RESTORE_CURSOR: u32 = 1201;
const CMD_RELOAD_CHARS: u32 = 1202;
const CMD_EXIT: u32 = 1299;
const CMD_CHAR_BASE: u32 = 2000;

/// User command selected from the system tray context menu.
#[derive(Debug, Clone, PartialEq, Eq)]
pub enum TrayAction {
    SelectCharacter(String),
    SetMode(AppMode),
    SetSize(u32),
    RestoreCursor,
    ReloadCharacters,
    Exit,
}

/// Manages the Windows taskbar notification icon and right-click context menu.
pub struct TrayIcon {
    hwnd: HWND,
    uid: u32,
    hicon: HICON,
    installed: bool,
}

impl TrayIcon {
    pub fn new(hwnd: HWND, icon_bgra_32x32: &[u8], tooltip: &str) -> Result<Self, String> {
        let hicon = create_hicon_from_bgra(32, 32, icon_bgra_32x32)?;
        let uid = 1;

        let mut nid = NOTIFYICONDATAW {
            cbSize: std::mem::size_of::<NOTIFYICONDATAW>() as u32,
            hWnd: hwnd,
            uID: uid,
            uFlags: NIF_MESSAGE | NIF_ICON | NIF_TIP,
            uCallbackMessage: WM_TRAY_CALLBACK,
            hIcon: hicon,
            ..Default::default()
        };

        let tip_wide = to_wide(tooltip);
        let copy_len = tip_wide.len().min(nid.szTip.len());
        nid.szTip[..copy_len].copy_from_slice(&tip_wide[..copy_len]);
        if let Some(last) = nid.szTip.last_mut() {
            *last = 0;
        }

        let ok = unsafe { Shell_NotifyIconW(NIM_ADD, &nid).as_bool() };
        if !ok {
            unsafe {
                let _ = DestroyIcon(hicon);
            }
            return Err("Shell_NotifyIconW(NIM_ADD) failed".into());
        }

        Ok(Self {
            hwnd,
            uid,
            hicon,
            installed: true,
        })
    }

    /// Displays the dynamic context menu at the current cursor position and returns the chosen action.
    #[allow(dead_code)]
    pub fn show_context_menu(
        &self,
        characters: &[String],
        active_char: &str,
        mode: AppMode,
        active_size: u32,
    ) -> Option<TrayAction> {
        show_tray_context_menu(self.hwnd, characters, active_char, mode, active_size)
    }
}

/// Standalone helper so callers can drop any `RefCell` borrow before `TrackPopupMenuEx`
/// enters its nested Win32 modal message loop (which dispatches `WM_TIMER`).
pub fn show_tray_context_menu(
    hwnd: HWND,
    characters: &[String],
    active_char: &str,
    mode: AppMode,
    active_size: u32,
) -> Option<TrayAction> {
    unsafe {
            let root = CreatePopupMenu().ok()?;
            let char_menu = CreatePopupMenu().ok()?;
            let mode_menu = CreatePopupMenu().ok()?;
            let size_menu = CreatePopupMenu().ok()?;

            // 1. Character submenu
            for (idx, name) in characters.iter().enumerate() {
                let flags = if name == active_char {
                    MF_STRING | MF_CHECKED
                } else {
                    MF_STRING
                };
                let label = to_wide(name);
                let _ = AppendMenuW(
                    char_menu,
                    flags,
                    (CMD_CHAR_BASE as usize) + idx,
                    wide_ptr(&label),
                );
            }

            // 2. Mode submenu
            let follow_flags = if mode == AppMode::Follow {
                MF_STRING | MF_CHECKED
            } else {
                MF_STRING
            };
            let replace_flags = if mode == AppMode::Replace {
                MF_STRING | MF_CHECKED
            } else {
                MF_STRING
            };
            let lbl_follow = to_wide("跟随模式 (默认/安全)");
            let lbl_replace = to_wide("替换指针模式");
            let _ = AppendMenuW(mode_menu, follow_flags, CMD_MODE_FOLLOW as usize, wide_ptr(&lbl_follow));
            let _ = AppendMenuW(mode_menu, replace_flags, CMD_MODE_REPLACE as usize, wide_ptr(&lbl_replace));

            // 3. Size submenu
            let sizes: [(u32, u32, &str); 4] = [
                (CMD_SIZE_48, 48, "48 px"),
                (CMD_SIZE_64, 64, "64 px"),
                (CMD_SIZE_96, 96, "96 px"),
                (CMD_SIZE_128, 128, "128 px"),
            ];
            for (cmd, sz, text) in sizes {
                let flags = if active_size == sz {
                    MF_STRING | MF_CHECKED
                } else {
                    MF_STRING
                };
                let w = to_wide(text);
                let _ = AppendMenuW(size_menu, flags, cmd as usize, wide_ptr(&w));
            }

            // Assemble root menu
            let lbl_char = to_wide("切换角色");
            let lbl_mode = to_wide("运行模式");
            let lbl_size = to_wide("显示大小");
            let lbl_restore = to_wide("立即恢复系统默认指针 (Ctrl+Alt+R)");
            let lbl_reload = to_wide("重新加载角色目录");
            let lbl_exit = to_wide("退出程序");

            let _ = AppendMenuW(root, MF_POPUP, char_menu.0 as usize, wide_ptr(&lbl_char));
            let _ = AppendMenuW(root, MF_POPUP, mode_menu.0 as usize, wide_ptr(&lbl_mode));
            let _ = AppendMenuW(root, MF_POPUP, size_menu.0 as usize, wide_ptr(&lbl_size));
            let _ = AppendMenuW(root, MF_SEPARATOR, 0, windows::core::PCWSTR::null());
            let _ = AppendMenuW(root, MF_STRING, CMD_RESTORE_CURSOR as usize, wide_ptr(&lbl_restore));
            let _ = AppendMenuW(root, MF_STRING, CMD_RELOAD_CHARS as usize, wide_ptr(&lbl_reload));
            let _ = AppendMenuW(root, MF_SEPARATOR, 0, windows::core::PCWSTR::null());
            let _ = AppendMenuW(root, MF_STRING, CMD_EXIT as usize, wide_ptr(&lbl_exit));

            let (x, y) = get_cursor_pos().unwrap_or((0, 0));
            let _ = SetForegroundWindow(hwnd);
            let cmd = TrackPopupMenuEx(
                root,
                (TPM_LEFTALIGN | TPM_BOTTOMALIGN | TPM_RIGHTBUTTON | TPM_RETURNCMD).0,
                x,
                y,
                hwnd,
                None,
            );
            let _ = PostMessageW(hwnd, WM_NULL, windows::Win32::Foundation::WPARAM(0), windows::Win32::Foundation::LPARAM(0));
            let _ = DestroyMenu(root);

            let cmd_id = cmd.0 as u32;
            match cmd_id {
                0 => None,
                CMD_MODE_FOLLOW => Some(TrayAction::SetMode(AppMode::Follow)),
                CMD_MODE_REPLACE => Some(TrayAction::SetMode(AppMode::Replace)),
                CMD_SIZE_48 => Some(TrayAction::SetSize(48)),
                CMD_SIZE_64 => Some(TrayAction::SetSize(64)),
                CMD_SIZE_96 => Some(TrayAction::SetSize(96)),
                CMD_SIZE_128 => Some(TrayAction::SetSize(128)),
                CMD_RESTORE_CURSOR => Some(TrayAction::RestoreCursor),
                CMD_RELOAD_CHARS => Some(TrayAction::ReloadCharacters),
                CMD_EXIT => Some(TrayAction::Exit),
                id if id >= CMD_CHAR_BASE => {
                    let idx = (id - CMD_CHAR_BASE) as usize;
                    characters.get(idx).cloned().map(TrayAction::SelectCharacter)
                }
                _ => None,
            }
    }
}

impl Drop for TrayIcon {
    fn drop(&mut self) {
        unsafe {
            if self.installed {
                let nid = NOTIFYICONDATAW {
                    cbSize: std::mem::size_of::<NOTIFYICONDATAW>() as u32,
                    hWnd: self.hwnd,
                    uID: self.uid,
                    ..Default::default()
                };
                let _ = Shell_NotifyIconW(NIM_DELETE, &nid);
                self.installed = false;
            }
            if !self.hicon.is_invalid() {
                let _ = DestroyIcon(self.hicon);
                self.hicon = HICON::default();
            }
        }
    }
}

fn create_hicon_from_bgra(width: i32, height: i32, bgra: &[u8]) -> Result<HICON, String> {
    let expected = (width as usize) * (height as usize) * 4;
    if bgra.len() < expected {
        return Err("tray icon buffer too small".into());
    }
    unsafe {
        let screen_dc = GetDC(HWND::default());
        if screen_dc.is_invalid() {
            return Err("GetDC(NULL) failed".into());
        }

        let bmi = BITMAPINFO {
            bmiHeader: BITMAPINFOHEADER {
                biSize: std::mem::size_of::<BITMAPINFOHEADER>() as u32,
                biWidth: width,
                biHeight: -height,
                biPlanes: 1,
                biBitCount: 32,
                biCompression: BI_RGB.0,
                ..Default::default()
            },
            ..Default::default()
        };
        let mut bits: *mut c_void = ptr::null_mut();
        let color_bmp = CreateDIBSection(
            screen_dc,
            &bmi,
            DIB_RGB_COLORS,
            &mut bits,
            windows::Win32::Foundation::HANDLE::default(),
            0,
        );
        let _ = ReleaseDC(HWND::default(), screen_dc);
        let color_bmp = color_bmp.map_err(|e| format!("CreateDIBSection(icon) failed: {}", e))?;
        if !bits.is_null() {
            ptr::copy_nonoverlapping(bgra.as_ptr(), bits as *mut u8, expected);
        }

        let mask_stride = ((width + 31) / 32) * 4;
        let mask_bits = vec![0u8; (mask_stride * height) as usize];
        let mask_bmp = CreateBitmap(
            width,
            height,
            1,
            1,
            Some(mask_bits.as_ptr() as *const c_void),
        );
        if mask_bmp.is_invalid() {
            let _ = DeleteObject(color_bmp);
            return Err("CreateBitmap(icon mask) failed".into());
        }

        let ii = ICONINFO {
            fIcon: BOOL(1),
            xHotspot: 0,
            yHotspot: 0,
            hbmMask: mask_bmp,
            hbmColor: color_bmp,
        };
        let hicon = CreateIconIndirect(&ii);
        let _ = DeleteObject(mask_bmp);
        let _ = DeleteObject(color_bmp);
        hicon.map_err(|e| format!("CreateIconIndirect(tray) failed: {}", e))
    }
}

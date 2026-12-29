use std::ffi::c_void;
use std::ptr;
use std::sync::atomic::{AtomicBool, Ordering};
use windows::Win32::Foundation::{BOOL, HINSTANCE, POINT};
use windows::Win32::Graphics::Gdi::{
    CreateBitmap, CreateDIBSection, DeleteObject, GetDC, ReleaseDC, BITMAPINFO, BITMAPINFOHEADER,
    BI_RGB, DIB_RGB_COLORS,
};
use windows::Win32::UI::Input::KeyboardAndMouse::{GetAsyncKeyState, VK_LBUTTON};
use windows::Win32::UI::WindowsAndMessaging::{
    CreateIconIndirect, DestroyCursor, GetCursorInfo, GetCursorPos, GetForegroundWindow,
    GetWindowTextW, LoadCursorW, SetSystemCursor, SystemParametersInfoW, CURSORINFO, HCURSOR,
    ICONINFO, IDC_HAND, IDC_IBEAM, OCR_APPSTARTING, OCR_CROSS, OCR_HAND, OCR_IBEAM, OCR_NO,
    OCR_NORMAL, OCR_SIZEALL, OCR_SIZENESW, OCR_SIZENS, OCR_SIZENWSE, OCR_SIZEWE, OCR_UP, OCR_WAIT,
    SPI_SETCURSORS, SYSTEM_CURSOR_ID, SYSTEM_PARAMETERS_INFO_UPDATE_FLAGS,
};

/// All standard Windows 10/11 system cursor slots to replace so native cursor shapes
/// (text I-beam, link hand, resize arrows, busy spinner, forbidden, help, etc.) do not pop back out.
const ALL_SYSTEM_CURSOR_IDS: &[SYSTEM_CURSOR_ID] = &[
    OCR_NORMAL,               // 32512: Normal arrow
    OCR_IBEAM,                // 32513: Text select (I-beam)
    OCR_WAIT,                 // 32514: Busy spinner
    OCR_CROSS,                // 32515: Precision crosshair
    OCR_UP,                   // 32516: Alternate select up arrow
    OCR_SIZENWSE,             // 32642: Diagonal resize 1
    OCR_SIZENESW,             // 32643: Diagonal resize 2
    OCR_SIZEWE,               // 32644: Horizontal resize
    OCR_SIZENS,               // 32645: Vertical resize
    OCR_SIZEALL,              // 32646: Move / 4-way resize
    OCR_NO,                   // 32648: Unavailable / forbidden
    OCR_HAND,                 // 32649: Link select hand
    OCR_APPSTARTING,          // 32650: Working in background
    SYSTEM_CURSOR_ID(32651),  // OCR_HELP: Help select
    SYSTEM_CURSOR_ID(32671),  // OCR_PIN: Location select (Win10/11)
    SYSTEM_CURSOR_ID(32672),  // OCR_PERSON: Person select (Win10/11)
];

/// Contextual desktop activity detected from the active Win32 cursor shape and foreground window.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum SceneHint {
    Normal,
    Edit,
    Read,
}

/// Detects whether the user is currently editing text (`IDC_IBEAM`) or reading
/// (link hover `IDC_HAND`, or foreground browser/PDF/reader window).
pub fn detect_scene_hint() -> SceneHint {
    unsafe {
        let mut ci = CURSORINFO {
            cbSize: std::mem::size_of::<CURSORINFO>() as u32,
            ..Default::default()
        };
        if GetCursorInfo(&mut ci).is_ok() {
            if let Ok(ibeam) = LoadCursorW(HINSTANCE::default(), IDC_IBEAM) {
                if ci.hCursor == ibeam {
                    return SceneHint::Edit;
                }
            }
            if let Ok(hand) = LoadCursorW(HINSTANCE::default(), IDC_HAND) {
                if ci.hCursor == hand {
                    return SceneHint::Read;
                }
            }
        }

        let fg = GetForegroundWindow();
        if !fg.is_invalid() {
            let mut title_buf = [0u16; 256];
            let len = GetWindowTextW(fg, &mut title_buf);
            if len > 0 {
                let title = String::from_utf16_lossy(&title_buf[..len as usize]).to_lowercase();
                if title.contains("visual studio code")
                    || title.contains("notepad")
                    || title.contains("antigravity")
                    || title.contains("cursor")
                    || title.contains("word")
                    || title.contains("typora")
                    || title.contains("obsidian")
                    || title.contains("记事本")
                {
                    return SceneHint::Edit;
                }
                if title.contains("chrome")
                    || title.contains("edge")
                    || title.contains("firefox")
                    || title.contains(".pdf")
                    || title.contains("acrobat")
                    || title.contains("kindle")
                    || title.contains("reader")
                    || title.contains("阅读")
                    || title.contains("bilibili")
                    || title.contains("notion")
                {
                    return SceneHint::Read;
                }
            }
        }
    }
    SceneHint::Normal
}

static CURSOR_REPLACED: AtomicBool = AtomicBool::new(false);

/// Reads the current global screen-space cursor position.
pub fn get_cursor_pos() -> Option<(i32, i32)> {
    let mut pt = POINT::default();
    unsafe {
        if GetCursorPos(&mut pt).is_ok() {
            Some((pt.x, pt.y))
        } else {
            None
        }
    }
}

/// Polls whether the primary (left) mouse button is currently held down.
pub fn is_left_button_down() -> bool {
    unsafe { (GetAsyncKeyState(i32::from(VK_LBUTTON.0)) as u16 & 0x8000) != 0 }
}

/// Restores all default Windows system cursors via `SPI_SETCURSORS`.
/// Always safe to call from `Drop`, panic hooks, hotkeys, or tray actions.
pub fn restore_system_cursors() {
    unsafe {
        let _ = SystemParametersInfoW(
            SPI_SETCURSORS,
            0,
            None,
            SYSTEM_PARAMETERS_INFO_UPDATE_FLAGS(0),
        );
    }
    CURSOR_REPLACED.store(false, Ordering::SeqCst);
}

/// Installs a global panic hook that immediately restores system cursors before unwinding.
pub fn install_panic_restore_hook() {
    let prev_hook = std::panic::take_hook();
    std::panic::set_hook(Box::new(move |info| {
        restore_system_cursors();
        prev_hook(info);
    }));
}

/// Creates a crisp, 4×4 supersampled 18×18 Silksong-inspired mini bone-needle micro-cursor
/// (hotspot at top-left tip `(1, 1)`, silver-white blade + Hornet crimson tail accent + dark outline),
/// providing high contrast on both light and dark screens without stealing focus from the character.
fn create_mini_needle_cursor() -> Result<HCURSOR, String> {
    const SIZE: i32 = 18;
    const INV_SQRT2: f32 = std::f32::consts::FRAC_1_SQRT_2;

    let sample_needle = |px: f32, py: f32| -> (f32, f32, f32, f32) {
        // Axis from sharp tip (1.3, 1.3) pointing down-right at 45°
        let rx = px - 1.3;
        let ry = py - 1.3;
        let s = (rx + ry) * INV_SQRT2;
        let t = (-rx + ry) * INV_SQRT2;
        let abs_t = t.abs();

        // 1. Sleek tapered bone-needle blade (s in 0..10.6)
        let blade_sdf = if s < 0.0 {
            (rx * rx + ry * ry).sqrt()
        } else if s <= 10.6 {
            let half_w = if s < 7.8 {
                0.15 + (s / 7.8).powf(0.82) * 2.05
            } else {
                2.20 - ((s - 7.8) / 2.8) * 1.15
            };
            abs_t - half_w
        } else {
            let ds = s - 10.6;
            let dt = (abs_t - 1.05).max(0.0);
            (ds * ds + dt * dt).sqrt()
        };

        // 2. Crimson silk pommel jewel at tail (centered at s = 12.6, t = 0)
        let ps = s - 12.6;
        let pommel_sdf = (ps * ps + t * t).sqrt() - 2.15;
        let shape_sdf = blade_sdf.min(pommel_sdf);

        if shape_sdf <= 0.0 {
            if pommel_sdf <= 0.0 && pommel_sdf < blade_sdf + 0.35 {
                let hl = (ps + 0.6).hypot(t + 0.6);
                if hl < 0.85 {
                    (1.00, 0.42, 0.48, 1.0) // bright crimson highlight
                } else {
                    (0.84, 0.14, 0.24, 1.0) // deep Hornet crimson
                }
            } else if t < -0.15 {
                (0.98, 0.99, 1.00, 1.0) // bright silver-ivory bevel
            } else if t < 0.35 {
                (0.92, 0.94, 0.98, 1.0) // center ridge glint
            } else {
                (0.76, 0.80, 0.87, 1.0) // cool metallic bevel
            }
        } else if shape_sdf <= 1.15 {
            (0.08, 0.07, 0.11, 0.96) // crisp dark outline
        } else {
            // Subtle drop shadow offset slightly down-right
            let srx = (px - 0.8) - 1.3;
            let sry = (py - 1.0) - 1.3;
            let ss = (srx + sry) * INV_SQRT2;
            let st = (-srx + sry) * INV_SQRT2;
            let s_blade = if ss < 0.0 {
                (srx * srx + sry * sry).sqrt()
            } else if ss <= 10.6 {
                let hw = if ss < 7.8 {
                    0.15 + (ss / 7.8).powf(0.82) * 2.05
                } else {
                    2.20 - ((ss - 7.8) / 2.8) * 1.15
                };
                st.abs() - hw
            } else {
                let ds = ss - 10.6;
                let dt = (st.abs() - 1.05).max(0.0);
                (ds * ds + dt * dt).sqrt()
            };
            let s_pommel = (ss - 12.6).hypot(st) - 2.15;
            if s_blade.min(s_pommel) <= 1.4 {
                (0.0, 0.0, 0.0, 0.28)
            } else {
                (0.0, 0.0, 0.0, 0.0)
            }
        }
    };

    unsafe {
        let screen_dc = GetDC(windows::Win32::Foundation::HWND::default());
        if screen_dc.is_invalid() {
            return Err("GetDC(NULL) failed".into());
        }

        let bmi = BITMAPINFO {
            bmiHeader: BITMAPINFOHEADER {
                biSize: std::mem::size_of::<BITMAPINFOHEADER>() as u32,
                biWidth: SIZE,
                biHeight: -SIZE, // top-down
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
        let _ = ReleaseDC(windows::Win32::Foundation::HWND::default(), screen_dc);
        let color_bmp = color_bmp.map_err(|e| format!("CreateDIBSection(needle) failed: {}", e))?;

        if !bits.is_null() {
            let slice = std::slice::from_raw_parts_mut(bits as *mut u8, (SIZE * SIZE * 4) as usize);
            const SAMPLES: i32 = 4;
            const INV_TOTAL: f32 = 1.0 / (SAMPLES * SAMPLES) as f32;

            for y in 0..SIZE {
                for x in 0..SIZE {
                    let mut pr = 0.0_f32;
                    let mut pg = 0.0_f32;
                    let mut pb = 0.0_f32;
                    let mut pa = 0.0_f32;

                    for sy in 0..SAMPLES {
                        for sx in 0..SAMPLES {
                            let fx = x as f32 + (sx as f32 + 0.5) / SAMPLES as f32;
                            let fy = y as f32 + (sy as f32 + 0.5) / SAMPLES as f32;
                            let (r, g, b, a) = sample_needle(fx, fy);
                            pr += r * a;
                            pg += g * a;
                            pb += b * a;
                            pa += a;
                        }
                    }

                    let idx = ((y * SIZE + x) * 4) as usize;
                    slice[idx] = (pb * INV_TOTAL * 255.0).round().clamp(0.0, 255.0) as u8;
                    slice[idx + 1] = (pg * INV_TOTAL * 255.0).round().clamp(0.0, 255.0) as u8;
                    slice[idx + 2] = (pr * INV_TOTAL * 255.0).round().clamp(0.0, 255.0) as u8;
                    slice[idx + 3] = (pa * INV_TOTAL * 255.0).round().clamp(0.0, 255.0) as u8;
                }
            }
        }

        let mask_stride = ((SIZE + 31) / 32) * 4;
        let mask_bits = vec![0u8; (mask_stride * SIZE) as usize];
        let mask_bmp = CreateBitmap(
            SIZE,
            SIZE,
            1,
            1,
            Some(mask_bits.as_ptr() as *const c_void),
        );
        if mask_bmp.is_invalid() {
            let _ = DeleteObject(color_bmp);
            return Err("CreateBitmap(needle mask) failed".into());
        }

        let ii = ICONINFO {
            fIcon: BOOL(0), // FALSE => cursor
            xHotspot: 1,
            yHotspot: 1,
            hbmMask: mask_bmp,
            hbmColor: color_bmp,
        };
        let hicon = CreateIconIndirect(&ii);
        let _ = DeleteObject(mask_bmp);
        let _ = DeleteObject(color_bmp);

        let hicon = hicon.map_err(|e| format!("CreateIconIndirect(needle) failed: {}", e))?;
        Ok(HCURSOR(hicon.0))
    }
}

/// RAII guard owning the system cursor replacement state.
/// Dropping this guard guarantees `SPI_SETCURSORS` is called so the user never loses their cursor.
pub struct SystemCursorGuard {
    active: bool,
}

impl SystemCursorGuard {
    pub fn new() -> Self {
        Self { active: false }
    }

    /// Replaces all 16 standard Windows system cursor slots (`OCR_NORMAL`, `OCR_IBEAM`, `OCR_HAND`,
    /// resize arrows, busy spinners, forbidden, help, etc.) with our crisp 18×18 mini bone-needle cursor.
    pub fn enable_replace(&mut self) -> Result<(), String> {
        if self.active && CURSOR_REPLACED.load(Ordering::SeqCst) {
            return Ok(());
        }
        let mut replaced_any = false;
        for &cursor_id in ALL_SYSTEM_CURSOR_IDS {
            let needle = create_mini_needle_cursor()?;
            unsafe {
                // SetSystemCursor takes ownership and destroys `needle` on success.
                if let Err(e) = SetSystemCursor(needle, cursor_id) {
                    let _ = DestroyCursor(needle);
                    if cursor_id == OCR_NORMAL {
                        restore_system_cursors();
                        return Err(format!("SetSystemCursor(OCR_NORMAL) failed: {}", e));
                    }
                } else {
                    replaced_any = true;
                }
            }
        }
        if !replaced_any {
            return Err("failed to replace any system cursor".into());
        }
        self.active = true;
        CURSOR_REPLACED.store(true, Ordering::SeqCst);
        Ok(())
    }

    /// Restores the default Windows system cursors immediately.
    pub fn restore(&mut self) {
        restore_system_cursors();
        self.active = false;
    }
}

impl Drop for SystemCursorGuard {
    fn drop(&mut self) {
        if self.active || CURSOR_REPLACED.load(Ordering::SeqCst) {
            restore_system_cursors();
            self.active = false;
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn test_create_mini_needle_cursor() {
        let hcur = create_mini_needle_cursor().expect("create_mini_needle_cursor failed");
        assert!(!hcur.is_invalid());
        unsafe {
            let _ = DestroyCursor(hcur);
        }
    }

    #[test]
    fn test_all_system_cursor_slots_covered() {
        assert_eq!(ALL_SYSTEM_CURSOR_IDS.len(), 16);
        assert!(ALL_SYSTEM_CURSOR_IDS.contains(&OCR_NORMAL));
        assert!(ALL_SYSTEM_CURSOR_IDS.contains(&OCR_IBEAM));
        assert!(ALL_SYSTEM_CURSOR_IDS.contains(&OCR_HAND));
        assert!(ALL_SYSTEM_CURSOR_IDS.contains(&OCR_WAIT));
        assert!(ALL_SYSTEM_CURSOR_IDS.contains(&OCR_APPSTARTING));
        assert!(ALL_SYSTEM_CURSOR_IDS.contains(&OCR_SIZEWE));
        assert!(ALL_SYSTEM_CURSOR_IDS.contains(&OCR_SIZENS));
        assert!(ALL_SYSTEM_CURSOR_IDS.contains(&OCR_NO));
    }
}

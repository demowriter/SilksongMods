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

/// Distinct Silksong mini bone-needle cursor shapes so every interaction
/// (text editing, border resizing, link hovering, moving, busy, forbidden) has clear visual feedback.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
enum NeedleVariant {
    Normal,
    LinkHand,
    TextEdit,
    ResizeWE,
    ResizeNS,
    ResizeNWSE,
    ResizeNESW,
    MoveAll,
    Crosshair,
    Forbidden,
    Busy,
}

/// All 16 standard Windows 10/11 system cursor slots mapped to their cohesive Silksong bone-needle variant.
const SYSTEM_CURSOR_SLOTS: &[(SYSTEM_CURSOR_ID, NeedleVariant)] = &[
    (OCR_NORMAL, NeedleVariant::Normal),               // 32512: Normal arrow
    (OCR_IBEAM, NeedleVariant::TextEdit),              // 32513: Text select (I-beam)
    (OCR_WAIT, NeedleVariant::Busy),                   // 32514: Busy spinner
    (OCR_CROSS, NeedleVariant::Crosshair),             // 32515: Precision crosshair
    (OCR_UP, NeedleVariant::Normal),                   // 32516: Alternate select up arrow
    (OCR_SIZENWSE, NeedleVariant::ResizeNWSE),         // 32642: Diagonal resize ↖↘
    (OCR_SIZENESW, NeedleVariant::ResizeNESW),         // 32643: Diagonal resize ↗↙
    (OCR_SIZEWE, NeedleVariant::ResizeWE),             // 32644: Horizontal resize ←→
    (OCR_SIZENS, NeedleVariant::ResizeNS),             // 32645: Vertical resize ↑↓
    (OCR_SIZEALL, NeedleVariant::MoveAll),             // 32646: 4-way move ┼
    (OCR_NO, NeedleVariant::Forbidden),                // 32648: Unavailable / forbidden
    (OCR_HAND, NeedleVariant::LinkHand),               // 32649: Link select hand
    (OCR_APPSTARTING, NeedleVariant::Busy),            // 32650: Working in background
    (SYSTEM_CURSOR_ID(32651), NeedleVariant::Normal),  // OCR_HELP: Help select
    (SYSTEM_CURSOR_ID(32671), NeedleVariant::Normal),  // OCR_PIN: Location select
    (SYSTEM_CURSOR_ID(32672), NeedleVariant::Normal),  // OCR_PERSON: Person select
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

#[inline]
fn sd_segment(px: f32, py: f32, ax: f32, ay: f32, bx: f32, by: f32) -> f32 {
    let pax = px - ax;
    let pay = py - ay;
    let bax = bx - ax;
    let bay = by - ay;
    let denom = bax * bax + bay * bay;
    let h = if denom > 1e-6 {
        ((pax * bax + pay * bay) / denom).clamp(0.0, 1.0)
    } else {
        0.0
    };
    (pax - bax * h).hypot(pay - bay * h)
}

/// Signed distance for a symmetric double-ended bone-needle along local X axis (centered at 0,0).
#[inline]
fn sd_double_needle(lx: f32, ly: f32, half_len: f32) -> f32 {
    let ax = lx.abs();
    let ay = ly.abs();
    if ax > half_len {
        return (ax - half_len).hypot(ay);
    }
    // Sharp tapered tips at |x| = half_len, subtle flare near arrow barb, slim waist near center
    let dist_from_tip = half_len - ax;
    let half_w = if dist_from_tip < 3.4 {
        0.12 + (dist_from_tip / 3.4).powf(0.85) * 2.35
    } else if dist_from_tip < 4.6 {
        2.47 - ((dist_from_tip - 3.4) / 1.2) * 1.42
    } else {
        1.05
    };
    ay - half_w
}

/// Evaluates analytic RGBA (0..=1) for a specific Silksong bone-needle cursor variant.
fn sample_variant(variant: NeedleVariant, px: f32, py: f32) -> (f32, f32, f32, f32) {
    const OUTLINE: (f32, f32, f32, f32) = (0.08, 0.07, 0.11, 0.96);
    const IVORY_HI: (f32, f32, f32, f32) = (0.99, 0.99, 1.00, 1.0);
    const IVORY_MID: (f32, f32, f32, f32) = (0.91, 0.93, 0.97, 1.0);
    const IVORY_LO: (f32, f32, f32, f32) = (0.75, 0.79, 0.87, 1.0);
    const CRIMSON: (f32, f32, f32, f32) = (0.86, 0.15, 0.25, 1.0);
    const CRIMSON_HI: (f32, f32, f32, f32) = (1.00, 0.44, 0.50, 1.0);
    const SHADOW: (f32, f32, f32, f32) = (0.0, 0.0, 0.0, 0.26);
    const CLEAR: (f32, f32, f32, f32) = (0.0, 0.0, 0.0, 0.0);

    match variant {
        NeedleVariant::Normal | NeedleVariant::LinkHand | NeedleVariant::Busy => {
            let angle: f32 = if variant == NeedleVariant::LinkHand {
                36.0_f32.to_radians() // slightly steeper energetic angle on hoverable links
            } else {
                45.0_f32.to_radians()
            };
            let (sin_a, cos_a) = angle.sin_cos();

            let eval_sdf = |x: f32, y: f32| -> (f32, f32, f32, f32) {
                let rx = x - 1.3;
                let ry = y - 1.3;
                let s = rx * cos_a + ry * sin_a;
                let t = -rx * sin_a + ry * cos_a;
                let abs_t = t.abs();

                let blade = if s < 0.0 {
                    rx.hypot(ry)
                } else if s <= 10.6 {
                    let hw = if s < 7.8 {
                        0.15 + (s / 7.8).powf(0.82) * 2.05
                    } else {
                        2.20 - ((s - 7.8) / 2.8) * 1.15
                    };
                    abs_t - hw
                } else {
                    (s - 10.6).hypot((abs_t - 1.05).max(0.0))
                };
                let pommel = (s - 12.6).hypot(t) - 2.15;
                (blade, pommel, s, t)
            };

            let (blade, pommel, s, t) = eval_sdf(px, py);
            let mut shape = blade.min(pommel);

            // Busy variant adds a crisp crimson-ivory silk ring beside the tail
            let ring_sdf = if variant == NeedleVariant::Busy {
                let d = (px - 13.5).hypot(py - 5.5);
                (d - 2.4).abs() - 0.85
            } else {
                99.0
            };
            shape = shape.min(ring_sdf);

            if shape <= 0.0 {
                if variant == NeedleVariant::Busy && ring_sdf <= 0.0 {
                    if px > 13.5 {
                        CRIMSON_HI
                    } else {
                        IVORY_HI
                    }
                } else if pommel <= 0.0 && pommel < blade + 0.35 {
                    let hl = (s - 12.0).hypot(t + 0.6);
                    if hl < 0.85 {
                        CRIMSON_HI
                    } else {
                        CRIMSON
                    }
                } else if variant == NeedleVariant::LinkHand && s < 3.6 {
                    // Glowing crimson tip on clickable links/buttons
                    if t < 0.0 {
                        CRIMSON_HI
                    } else {
                        CRIMSON
                    }
                } else if t < -0.15 {
                    IVORY_HI
                } else if t < 0.35 {
                    IVORY_MID
                } else {
                    IVORY_LO
                }
            } else if shape <= 1.15 {
                OUTLINE
            } else {
                let (sb, sp, _, _) = eval_sdf(px - 0.8, py - 1.0);
                if sb.min(sp) <= 1.4 {
                    SHADOW
                } else {
                    CLEAR
                }
            }
        }

        NeedleVariant::TextEdit => {
            // Vertical slender bone-needle I-beam centered at (9.5, 9.5) with flared serifs & crimson core dot
            let eval_sdf = |x: f32, y: f32| -> (f32, f32) {
                let cx = x - 9.5;
                let cy = y - 9.5;
                let shaft = sd_segment(cx, cy, 0.0, -6.5, 0.0, 6.5) - 0.85;
                let top_serif = sd_segment(cx, cy, -3.2, -6.7, 3.2, -6.7) - 0.80;
                let bot_serif = sd_segment(cx, cy, -3.2, 6.7, 3.2, 6.7) - 0.80;
                let center_dot = cx.hypot(cy) - 1.65;
                (shaft.min(top_serif).min(bot_serif), center_dot)
            };

            let (beam, dot) = eval_sdf(px, py);
            let shape = beam.min(dot);
            if shape <= 0.0 {
                if dot <= 0.0 {
                    if px < 9.5 && py < 9.5 {
                        CRIMSON_HI
                    } else {
                        CRIMSON
                    }
                } else if px < 9.5 {
                    IVORY_HI
                } else {
                    IVORY_LO
                }
            } else if shape <= 1.1 {
                OUTLINE
            } else {
                let (sb, sd) = eval_sdf(px - 0.7, py - 0.9);
                if sb.min(sd) <= 1.25 {
                    SHADOW
                } else {
                    CLEAR
                }
            }
        }

        NeedleVariant::ResizeWE
        | NeedleVariant::ResizeNS
        | NeedleVariant::ResizeNWSE
        | NeedleVariant::ResizeNESW => {
            let angle: f32 = match variant {
                NeedleVariant::ResizeWE => 0.0,
                NeedleVariant::ResizeNS => std::f32::consts::FRAC_PI_2,
                NeedleVariant::ResizeNWSE => std::f32::consts::FRAC_PI_4,
                NeedleVariant::ResizeNESW => -std::f32::consts::FRAC_PI_4,
                _ => 0.0,
            };
            let (sin_a, cos_a) = angle.sin_cos();

            let eval_sdf = |x: f32, y: f32| -> (f32, f32, f32) {
                let dx = x - 9.5;
                let dy = y - 9.5;
                let lx = dx * cos_a + dy * sin_a;
                let ly = -dx * sin_a + dy * cos_a;
                let needle = sd_double_needle(lx, ly, 7.6);
                // Crimson diamond knot right at the center of the border
                let diamond = (lx.abs() + ly.abs()) * 0.707 - 1.85;
                (needle, diamond, ly)
            };

            let (needle, diamond, ly) = eval_sdf(px, py);
            let shape = needle.min(diamond);
            if shape <= 0.0 {
                if diamond <= 0.0 {
                    if ly < 0.0 {
                        CRIMSON_HI
                    } else {
                        CRIMSON
                    }
                } else if ly < 0.0 {
                    IVORY_HI
                } else {
                    IVORY_LO
                }
            } else if shape <= 1.1 {
                OUTLINE
            } else {
                let (sn, sd, _) = eval_sdf(px - 0.7, py - 0.9);
                if sn.min(sd) <= 1.25 {
                    SHADOW
                } else {
                    CLEAR
                }
            }
        }

        NeedleVariant::MoveAll => {
            // 4-way crossed double bone-needles centered at (9.5, 9.5)
            let eval_sdf = |x: f32, y: f32| -> (f32, f32) {
                let dx = x - 9.5;
                let dy = y - 9.5;
                let h = sd_double_needle(dx, dy, 7.4);
                let v = sd_double_needle(dy, dx, 7.4);
                let diamond = (dx.abs() + dy.abs()) * 0.707 - 2.05;
                (h.min(v), diamond)
            };

            let (cross, diamond) = eval_sdf(px, py);
            let shape = cross.min(diamond);
            if shape <= 0.0 {
                if diamond <= 0.0 {
                    if px < 9.5 && py < 9.5 {
                        CRIMSON_HI
                    } else {
                        CRIMSON
                    }
                } else if px + py < 19.0 {
                    IVORY_HI
                } else {
                    IVORY_LO
                }
            } else if shape <= 1.05 {
                OUTLINE
            } else {
                let (sc, sd) = eval_sdf(px - 0.7, py - 0.9);
                if sc.min(sd) <= 1.2 {
                    SHADOW
                } else {
                    CLEAR
                }
            }
        }

        NeedleVariant::Crosshair => {
            let cx = px - 9.5;
            let cy = py - 9.5;
            let h1 = sd_segment(cx, cy, -7.2, 0.0, -2.5, 0.0) - 0.75;
            let h2 = sd_segment(cx, cy, 2.5, 0.0, 7.2, 0.0) - 0.75;
            let v1 = sd_segment(cx, cy, 0.0, -7.2, 0.0, -2.5) - 0.75;
            let v2 = sd_segment(cx, cy, 0.0, 2.5, 0.0, 7.2) - 0.75;
            let arms = h1.min(h2).min(v1).min(v2);
            let dot = cx.hypot(cy) - 1.25;
            let shape = arms.min(dot);
            if shape <= 0.0 {
                if dot <= 0.0 {
                    CRIMSON_HI
                } else {
                    IVORY_HI
                }
            } else if shape <= 1.0 {
                OUTLINE
            } else {
                CLEAR
            }
        }

        NeedleVariant::Forbidden => {
            let cx = px - 9.5;
            let cy = py - 9.5;
            let ring = (cx.hypot(cy) - 5.6).abs() - 1.15;
            let slash = sd_segment(cx, cy, -3.9, -3.9, 3.9, 3.9) - 1.0;
            let shape = ring.min(slash);
            if shape <= 0.0 {
                if cx + cy < 0.0 {
                    CRIMSON_HI
                } else {
                    CRIMSON
                }
            } else if shape <= 1.05 {
                OUTLINE
            } else {
                CLEAR
            }
        }
    }
}

/// Builds a 4×4 supersampled 32-bit premultiplied BGRA Win32 cursor for the requested bone-needle variant.
fn create_needle_cursor(variant: NeedleVariant) -> Result<HCURSOR, String> {
    let (size, hx, hy) = match variant {
        NeedleVariant::Normal | NeedleVariant::LinkHand | NeedleVariant::Busy => (18i32, 1u32, 1u32),
        _ => (19i32, 9u32, 9u32),
    };

    unsafe {
        let screen_dc = GetDC(windows::Win32::Foundation::HWND::default());
        if screen_dc.is_invalid() {
            return Err("GetDC(NULL) failed".into());
        }

        let bmi = BITMAPINFO {
            bmiHeader: BITMAPINFOHEADER {
                biSize: std::mem::size_of::<BITMAPINFOHEADER>() as u32,
                biWidth: size,
                biHeight: -size, // top-down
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
            let slice = std::slice::from_raw_parts_mut(bits as *mut u8, (size * size * 4) as usize);
            const SAMPLES: i32 = 4;
            const INV_TOTAL: f32 = 1.0 / (SAMPLES * SAMPLES) as f32;

            for y in 0..size {
                for x in 0..size {
                    let mut pr = 0.0_f32;
                    let mut pg = 0.0_f32;
                    let mut pb = 0.0_f32;
                    let mut pa = 0.0_f32;

                    for sy in 0..SAMPLES {
                        for sx in 0..SAMPLES {
                            let fx = x as f32 + (sx as f32 + 0.5) / SAMPLES as f32;
                            let fy = y as f32 + (sy as f32 + 0.5) / SAMPLES as f32;
                            let (r, g, b, a) = sample_variant(variant, fx, fy);
                            pr += r * a;
                            pg += g * a;
                            pb += b * a;
                            pa += a;
                        }
                    }

                    let idx = ((y * size + x) * 4) as usize;
                    slice[idx] = (pb * INV_TOTAL * 255.0).round().clamp(0.0, 255.0) as u8;
                    slice[idx + 1] = (pg * INV_TOTAL * 255.0).round().clamp(0.0, 255.0) as u8;
                    slice[idx + 2] = (pr * INV_TOTAL * 255.0).round().clamp(0.0, 255.0) as u8;
                    slice[idx + 3] = (pa * INV_TOTAL * 255.0).round().clamp(0.0, 255.0) as u8;
                }
            }
        }

        let mask_stride = ((size + 31) / 32) * 4;
        let mask_bits = vec![0u8; (mask_stride * size) as usize];
        let mask_bmp = CreateBitmap(
            size,
            size,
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
            xHotspot: hx,
            yHotspot: hy,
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

    /// Replaces all 16 standard Windows system cursor slots with their matching Silksong bone-needle
    /// variants (normal needle, I-beam text needle, directional double-ended resize needles, link glow, etc.).
    pub fn enable_replace(&mut self) -> Result<(), String> {
        if self.active && CURSOR_REPLACED.load(Ordering::SeqCst) {
            return Ok(());
        }
        let mut replaced_any = false;
        for &(cursor_id, variant) in SYSTEM_CURSOR_SLOTS {
            let needle = create_needle_cursor(variant)?;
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
    fn test_create_all_needle_cursor_variants() {
        let variants = [
            NeedleVariant::Normal,
            NeedleVariant::LinkHand,
            NeedleVariant::TextEdit,
            NeedleVariant::ResizeWE,
            NeedleVariant::ResizeNS,
            NeedleVariant::ResizeNWSE,
            NeedleVariant::ResizeNESW,
            NeedleVariant::MoveAll,
            NeedleVariant::Crosshair,
            NeedleVariant::Forbidden,
            NeedleVariant::Busy,
        ];
        for v in variants {
            let hcur = create_needle_cursor(v).expect("create_needle_cursor failed");
            assert!(!hcur.is_invalid(), "invalid cursor handle for {:?}", v);
            unsafe {
                let _ = DestroyCursor(hcur);
            }
        }
    }

    #[test]
    fn test_all_system_cursor_slots_covered() {
        assert_eq!(SYSTEM_CURSOR_SLOTS.len(), 16);
        assert!(SYSTEM_CURSOR_SLOTS.iter().any(|&(id, v)| id == OCR_NORMAL && v == NeedleVariant::Normal));
        assert!(SYSTEM_CURSOR_SLOTS.iter().any(|&(id, v)| id == OCR_IBEAM && v == NeedleVariant::TextEdit));
        assert!(SYSTEM_CURSOR_SLOTS.iter().any(|&(id, v)| id == OCR_HAND && v == NeedleVariant::LinkHand));
        assert!(SYSTEM_CURSOR_SLOTS.iter().any(|&(id, v)| id == OCR_SIZEWE && v == NeedleVariant::ResizeWE));
        assert!(SYSTEM_CURSOR_SLOTS.iter().any(|&(id, v)| id == OCR_SIZENS && v == NeedleVariant::ResizeNS));
        assert!(SYSTEM_CURSOR_SLOTS.iter().any(|&(id, v)| id == OCR_SIZENWSE && v == NeedleVariant::ResizeNWSE));
        assert!(SYSTEM_CURSOR_SLOTS.iter().any(|&(id, v)| id == OCR_SIZENESW && v == NeedleVariant::ResizeNESW));
        assert!(SYSTEM_CURSOR_SLOTS.iter().any(|&(id, v)| id == OCR_SIZEALL && v == NeedleVariant::MoveAll));
        assert!(SYSTEM_CURSOR_SLOTS.iter().any(|&(id, v)| id == OCR_NO && v == NeedleVariant::Forbidden));
    }
}

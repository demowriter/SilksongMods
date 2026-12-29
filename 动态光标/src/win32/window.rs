use std::ffi::c_void;
use std::ptr;
use windows::core::{w, PCWSTR};
use windows::Win32::Foundation::{COLORREF, HINSTANCE, HWND, LPARAM, LRESULT, POINT, SIZE, WPARAM};
use windows::Win32::Graphics::Gdi::{
    CreateCompatibleDC, CreateDIBSection, DeleteDC, DeleteObject, GetDC, ReleaseDC, SelectObject,
    AC_SRC_ALPHA, AC_SRC_OVER, BITMAPINFO, BITMAPINFOHEADER, BI_RGB, BLENDFUNCTION, DIB_RGB_COLORS,
    HBITMAP, HDC, HGDIOBJ,
};
use windows::Win32::System::LibraryLoader::GetModuleHandleW;
use windows::Win32::UI::HiDpi::{
    SetProcessDpiAwarenessContext, DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2,
};
use windows::Win32::UI::WindowsAndMessaging::{
    CreateWindowExW, DefWindowProcW, DestroyWindow, RegisterClassExW, SetWindowPos, ShowWindow,
    UpdateLayeredWindow, HWND_TOPMOST, SWP_NOACTIVATE, SWP_NOMOVE, SWP_NOSIZE, SWP_NOZORDER,
    SW_SHOWNOACTIVATE, ULW_ALPHA, WNDCLASSEXW, WS_EX_LAYERED, WS_EX_NOACTIVATE, WS_EX_TOOLWINDOW,
    WS_EX_TOPMOST, WS_EX_TRANSPARENT, WS_POPUP, WS_VISIBLE,
};

/// Enables Per-Monitor V2 DPI awareness so cursor and window coordinates remain exact
/// across 125% / 150% / 200% scaling and multi-monitor setups.
pub fn enable_per_monitor_dpi_v2() {
    unsafe {
        let _ = SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);
    }
}

/// Borderless, topmost, click-through layered window backed by a reusable 32-bit BGRA DIB section.
pub struct OverlayWindow {
    hwnd: HWND,
    mem_dc: HDC,
    bitmap: HBITMAP,
    old_obj: HGDIOBJ,
    bits: *mut u8,
    width: u32,
    height: u32,
}

impl OverlayWindow {
    pub fn new() -> Result<Self, String> {
        unsafe {
            let hinst: HINSTANCE = GetModuleHandleW(PCWSTR::null())
                .map_err(|e| format!("GetModuleHandleW failed: {}", e))?
                .into();

            let class_name = w!("SilkCursorOverlayClass");
            let wc = WNDCLASSEXW {
                cbSize: std::mem::size_of::<WNDCLASSEXW>() as u32,
                lpfnWndProc: Some(overlay_wnd_proc),
                hInstance: hinst,
                lpszClassName: class_name,
                ..Default::default()
            };
            RegisterClassExW(&wc);

            let ex_style = WS_EX_LAYERED
                | WS_EX_TRANSPARENT
                | WS_EX_TOPMOST
                | WS_EX_TOOLWINDOW
                | WS_EX_NOACTIVATE;
            let style = WS_POPUP | WS_VISIBLE;

            let hwnd = CreateWindowExW(
                ex_style,
                class_name,
                w!("SilkCursorOverlay"),
                style,
                0,
                0,
                1,
                1,
                HWND::default(),
                windows::Win32::UI::WindowsAndMessaging::HMENU::default(),
                hinst,
                None,
            )
            .map_err(|e| format!("CreateWindowExW(overlay) failed: {}", e))?;

            let _ = ShowWindow(hwnd, SW_SHOWNOACTIVATE);

            Ok(Self {
                hwnd,
                mem_dc: HDC::default(),
                bitmap: HBITMAP::default(),
                old_obj: HGDIOBJ::default(),
                bits: ptr::null_mut(),
                width: 0,
                height: 0,
            })
        }
    }

    fn ensure_surface(&mut self, width: u32, height: u32) -> Result<(), String> {
        if self.width == width
            && self.height == height
            && !self.mem_dc.is_invalid()
            && !self.bitmap.is_invalid()
            && !self.bits.is_null()
        {
            return Ok(());
        }
        self.release_surface();

        unsafe {
            let screen_dc = GetDC(HWND::default());
            if screen_dc.is_invalid() {
                return Err("GetDC(NULL) failed".into());
            }
            let mem_dc = CreateCompatibleDC(screen_dc);
            let _ = ReleaseDC(HWND::default(), screen_dc);
            if mem_dc.is_invalid() {
                return Err("CreateCompatibleDC failed".into());
            }

            let bmi = BITMAPINFO {
                bmiHeader: BITMAPINFOHEADER {
                    biSize: std::mem::size_of::<BITMAPINFOHEADER>() as u32,
                    biWidth: width as i32,
                    biHeight: -(height as i32), // top-down DIB
                    biPlanes: 1,
                    biBitCount: 32,
                    biCompression: BI_RGB.0,
                    ..Default::default()
                },
                ..Default::default()
            };

            let mut bits_ptr: *mut c_void = ptr::null_mut();
            let bitmap = CreateDIBSection(
                mem_dc,
                &bmi,
                DIB_RGB_COLORS,
                &mut bits_ptr,
                windows::Win32::Foundation::HANDLE::default(),
                0,
            )
            .map_err(|e| {
                let _ = DeleteDC(mem_dc);
                format!("CreateDIBSection failed: {}", e)
            })?;

            if bits_ptr.is_null() {
                let _ = DeleteObject(bitmap);
                let _ = DeleteDC(mem_dc);
                return Err("CreateDIBSection returned null pixel buffer".into());
            }

            let old_obj = SelectObject(mem_dc, bitmap);
            self.mem_dc = mem_dc;
            self.bitmap = bitmap;
            self.old_obj = old_obj;
            self.bits = bits_ptr as *mut u8;
            self.width = width;
            self.height = height;
            Ok(())
        }
    }

    fn release_surface(&mut self) {
        unsafe {
            if !self.mem_dc.is_invalid() {
                if !self.old_obj.is_invalid() {
                    SelectObject(self.mem_dc, self.old_obj);
                    self.old_obj = HGDIOBJ::default();
                }
                if !self.bitmap.is_invalid() {
                    let _ = DeleteObject(self.bitmap);
                    self.bitmap = HBITMAP::default();
                }
                let _ = DeleteDC(self.mem_dc);
                self.mem_dc = HDC::default();
            }
            self.bits = ptr::null_mut();
            self.width = 0;
            self.height = 0;
        }
    }

    /// Commits a pre-baked 32-bit premultiplied BGRA frame at `(x, y)` with zero heap allocation.
    pub fn render(&mut self, x: i32, y: i32, width: u32, height: u32, premul_bgra: &[u8]) -> Result<(), String> {
        let expected_len = (width as usize) * (height as usize) * 4;
        if width == 0 || height == 0 || premul_bgra.len() < expected_len {
            return Err("invalid premultiplied BGRA frame buffer".into());
        }
        self.ensure_surface(width, height)?;

        unsafe {
            ptr::copy_nonoverlapping(premul_bgra.as_ptr(), self.bits, expected_len);

            let screen_dc = GetDC(HWND::default());
            if screen_dc.is_invalid() {
                return Err("GetDC(NULL) failed".into());
            }

            let pt_dst = POINT { x, y };
            let size = SIZE {
                cx: width as i32,
                cy: height as i32,
            };
            let pt_src = POINT { x: 0, y: 0 };
            let blend = BLENDFUNCTION {
                BlendOp: AC_SRC_OVER as u8,
                BlendFlags: 0,
                SourceConstantAlpha: 255,
                AlphaFormat: AC_SRC_ALPHA as u8,
            };

            let res = UpdateLayeredWindow(
                self.hwnd,
                screen_dc,
                Some(&pt_dst),
                Some(&size),
                self.mem_dc,
                Some(&pt_src),
                COLORREF(0),
                Some(&blend),
                ULW_ALPHA,
            );
            let _ = ReleaseDC(HWND::default(), screen_dc);

            res.map_err(|e| format!("UpdateLayeredWindow failed: {}", e))
        }
    }

    /// Fast-path position update without re-copying or re-uploading the 32-bit DIB texture.
    /// Eliminates DWM stall and ghosting during rapid 120Hz cursor drags.
    pub fn move_to(&self, x: i32, y: i32) {
        unsafe {
            if !self.hwnd.is_invalid() {
                let _ = SetWindowPos(
                    self.hwnd,
                    HWND::default(),
                    x,
                    y,
                    0,
                    0,
                    SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE,
                );
            }
        }
    }

    /// Periodically reinforces `HWND_TOPMOST` so fullscreen/taskbar popups don't bury the sprite.
    pub fn keep_topmost(&self) {
        unsafe {
            if !self.hwnd.is_invalid() {
                let _ = SetWindowPos(
                    self.hwnd,
                    HWND_TOPMOST,
                    0,
                    0,
                    0,
                    0,
                    SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE,
                );
            }
        }
    }
}

impl Drop for OverlayWindow {
    fn drop(&mut self) {
        self.release_surface();
        unsafe {
            if !self.hwnd.is_invalid() {
                let _ = DestroyWindow(self.hwnd);
                self.hwnd = HWND::default();
            }
        }
    }
}

unsafe extern "system" fn overlay_wnd_proc(
    hwnd: HWND,
    msg: u32,
    wparam: WPARAM,
    lparam: LPARAM,
) -> LRESULT {
    DefWindowProcW(hwnd, msg, wparam, lparam)
}

/// Helper to encode a Rust `&str` into a null-terminated UTF-16 buffer for Win32 wide APIs.
pub fn to_wide(s: &str) -> Vec<u16> {
    s.encode_utf16().chain(std::iter::once(0)).collect()
}

pub fn wide_ptr(buf: &[u16]) -> PCWSTR {
    PCWSTR(buf.as_ptr())
}

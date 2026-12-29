use crate::config::CharacterConfig;
use crate::fsm::{AnimState, Direction};
use image::imageops::{flip_horizontal, resize, FilterType};
use image::{GenericImageView, Rgba, RgbaImage};
use std::collections::HashMap;
use std::fs;
use std::path::{Path, PathBuf};

/// Pre-processed animation clip holding zero-allocation premultiplied BGRA frames.
#[derive(Debug, Clone)]
pub struct CachedClip {
    pub width: u32,
    pub height: u32,
    pub fps: f32,
    pub is_loop: bool,
    /// Premultiplied BGRA frames in default orientation.
    pub frames: Vec<Vec<u8>>,
    /// Horizontally mirrored premultiplied BGRA frames (pre-baked for zero-alloc rendering).
    pub flipped_frames: Vec<Vec<u8>>,
}

/// Loaded character bundle ready for 120fps rendering.
#[derive(Debug, Clone)]
pub struct LoadedCharacter {
    #[allow(dead_code)]
    pub id: String,
    pub config: CharacterConfig,
    pub active_render_size: u32,
    pub clips: HashMap<String, CachedClip>,
}

impl LoadedCharacter {
    pub fn has_clip(&self, name: &str) -> bool {
        self.clips.contains_key(name)
    }

    /// Resolves the best matching clip for `(state, direction)` with graceful fallback.
    pub fn resolve_clip(&self, state: AnimState, dir: Direction) -> Option<&CachedClip> {
        let base = match state {
            AnimState::Idle => "idle",
            AnimState::Move => "move",
            AnimState::Run => "run",
            AnimState::Read => "read",
            AnimState::Edit => "edit",
            AnimState::Sleep => "sleep",
            AnimState::Click => "click",
        };
        let directional = format!("{}_{}", base, dir.suffix());
        if let Some(clip) = self.clips.get(&directional) {
            return Some(clip);
        }
        if let Some(clip) = self.clips.get(base) {
            return Some(clip);
        }
        if state == AnimState::Run {
            let move_dir = format!("move_{}", dir.suffix());
            if let Some(clip) = self.clips.get(&move_dir).or_else(|| self.clips.get("move")) {
                return Some(clip);
            }
        }
        self.clips.get("idle").or_else(|| self.clips.values().next())
    }

    #[allow(dead_code)]
    pub fn active_hotspot(&self) -> [i32; 2] {
        self.config.scaled_hotspot(self.active_render_size)
    }
}

/// Multiplies an 8-bit color channel by an 8-bit alpha with nearest rounding.
#[inline]
pub fn premultiply_channel(c: u8, a: u8) -> u8 {
    ((u16::from(c) * u16::from(a) + 127) / 255) as u8
}

/// Converts an `RgbaImage` into a top-down 32-bit premultiplied BGRA byte vector
/// suitable for Win32 `UpdateLayeredWindow` (`AC_SRC_ALPHA`).
pub fn rgba_to_premultiplied_bgra(img: &RgbaImage) -> Vec<u8> {
    let raw = img.as_raw();
    let mut out = Vec::with_capacity(raw.len());
    for px in raw.chunks_exact(4) {
        let r = px[0];
        let g = px[1];
        let b = px[2];
        let a = px[3];
        out.push(premultiply_channel(b, a));
        out.push(premultiply_channel(g, a));
        out.push(premultiply_channel(r, a));
        out.push(a);
    }
    out
}

/// Slices an `RgbaImage` organized as a `rows × cols` grid into individual frame images.
/// Supports optional `row` (slice from a single row), `start_frame`, and `frame_count` truncation.
pub fn slice_grid(
    sheet: &RgbaImage,
    rows: u32,
    cols: u32,
    row: Option<u32>,
    start_frame: u32,
    frame_count: u32,
) -> Result<Vec<RgbaImage>, String> {
    if rows == 0 || cols == 0 {
        return Err(format!("invalid grid dimensions {}x{}", rows, cols));
    }
    let cell_w = sheet.width() / cols;
    let cell_h = sheet.height() / rows;
    if cell_w == 0 || cell_h == 0 {
        return Err(format!(
            "sheet {}x{} is too small for {}x{} grid",
            sheet.width(),
            sheet.height(),
            rows,
            cols
        ));
    }

    let (base_index, max_available) = if let Some(r) = row {
        if r >= rows {
            return Err(format!("row {} out of bounds (rows={})", r, rows));
        }
        let start = r * cols + start_frame;
        let avail = cols.saturating_sub(start_frame);
        (start, avail)
    } else {
        let total = rows * cols;
        if start_frame >= total {
            return Err(format!(
                "start_frame {} out of bounds (total={})",
                start_frame, total
            ));
        }
        (start_frame, total - start_frame)
    };

    let count = if frame_count == 0 {
        max_available
    } else {
        frame_count.min(max_available)
    };
    if count == 0 {
        return Err("resolved frame_count is 0".into());
    }

    let mut frames = Vec::with_capacity(count as usize);
    for i in 0..count {
        let idx = base_index + i;
        let r = idx / cols;
        let c = idx % cols;
        let sub = sheet.view(c * cell_w, r * cell_h, cell_w, cell_h).to_image();
        frames.push(sub);
    }
    Ok(frames)
}

fn bake_clip(
    raw_frames: Vec<RgbaImage>,
    target_size: u32,
    pixel_art: bool,
    fps: f32,
    is_loop: bool,
    force_flip_x: bool,
) -> CachedClip {
    let mut frames = Vec::with_capacity(raw_frames.len());
    let mut flipped_frames = Vec::with_capacity(raw_frames.len());

    for f in raw_frames {
        let oriented = if force_flip_x { flip_horizontal(&f) } else { f };
        let filter = if pixel_art || (target_size >= oriented.width() && target_size >= oriented.height()) {
            FilterType::Nearest
        } else {
            FilterType::Lanczos3
        };
        let scaled = if oriented.width() == target_size && oriented.height() == target_size {
            oriented
        } else {
            resize(&oriented, target_size, target_size, filter)
        };
        let mirrored = flip_horizontal(&scaled);
        frames.push(rgba_to_premultiplied_bgra(&scaled));
        flipped_frames.push(rgba_to_premultiplied_bgra(&mirrored));
    }

    CachedClip {
        width: target_size,
        height: target_size,
        fps,
        is_loop,
        frames,
        flipped_frames,
    }
}

/// Scans `./characters/` for subdirectories containing `config.json`.
pub fn discover_characters(characters_root: &Path) -> Vec<String> {
    let mut names = Vec::new();
    if let Ok(entries) = fs::read_dir(characters_root) {
        for entry in entries.flatten() {
            let path = entry.path();
            if path.is_dir() && path.join("config.json").is_file() {
                if let Some(name) = path.file_name().and_then(|s| s.to_str()) {
                    names.push(name.to_string());
                }
            }
        }
    }
    names.sort();
    names
}

/// Loads a character by directory ID from `characters_root`.
pub fn load_character(
    characters_root: &Path,
    id: &str,
    size_override: Option<u32>,
) -> Result<LoadedCharacter, String> {
    let char_dir = characters_root.join(id);
    let cfg_path = char_dir.join("config.json");

    if !cfg_path.is_file() {
        return Err(format!("missing config.json in {}", char_dir.display()));
    }

    let cfg = CharacterConfig::load_from_file(&cfg_path)?;
    let target_size = size_override.unwrap_or(cfg.render_size);

    let mut sheet_cache: HashMap<PathBuf, RgbaImage> = HashMap::new();
    let mut clips: HashMap<String, CachedClip> = HashMap::new();

    for (anim_name, anim_cfg) in &cfg.animations {
        let filename = match anim_cfg.file.as_deref().or(cfg.sheet.as_deref()) {
            Some(f) if !f.is_empty() => f,
            _ => continue,
        };
        let png_path = char_dir.join(filename);
        if !png_path.is_file() {
            continue;
        }
        let sheet = if let Some(cached) = sheet_cache.get(&png_path) {
            cached
        } else {
            let decoded = image::open(&png_path)
                .map_err(|e| format!("failed to decode {}: {}", png_path.display(), e))?
                .to_rgba8();
            sheet_cache.insert(png_path.clone(), decoded);
            &sheet_cache[&png_path]
        };

        let sliced = slice_grid(
            sheet,
            anim_cfg.rows,
            anim_cfg.cols,
            anim_cfg.row,
            anim_cfg.start_frame,
            anim_cfg.frame_count,
        )
        .map_err(|e| format!("animation `{}`: {}", anim_name, e))?;

        let clip = bake_clip(
            sliced,
            target_size,
            cfg.pixel_art,
            anim_cfg.fps,
            anim_cfg.should_loop(anim_name),
            anim_cfg.flip_x,
        );
        clips.insert(anim_name.clone(), clip);
    }

    if clips.is_empty() {
        return Err(format!(
            "no valid PNG animation clips loaded for character `{}`",
            id
        ));
    }

    Ok(LoadedCharacter {
        id: id.to_string(),
        config: cfg,
        active_render_size: target_size,
        clips,
    })
}

/// Generates a crisp 32×32 premultiplied BGRA Hornet-themed tray icon (white twin-horned mask + crimson cloak).
pub fn build_tray_icon_bgra() -> Vec<u8> {
    let mut img = RgbaImage::from_pixel(16, 16, Rgba([0, 0, 0, 0]));
    let outline = Rgba([22, 18, 26, 255]);
    let white = Rgba([245, 245, 248, 255]);
    let eye = Rgba([18, 16, 22, 255]);
    let crimson = Rgba([196, 38, 56, 255]);
    let crimson_dark = Rgba([142, 22, 38, 255]);

    let mut set_px = |x: u32, y: u32, c: Rgba<u8>| {
        if x < 16 && y < 16 {
            img.put_pixel(x, y, c);
        }
    };

    // Twin curved horns + white mask (rows 1..8)
    for &(x, y) in &[
        (4, 1), (11, 1), (4, 2), (5, 2), (10, 2), (11, 2),
        (5, 3), (6, 3), (9, 3), (10, 3),
    ] {
        set_px(x, y, white);
    }
    for y in 4..=8 {
        let (x0, x1) = match y {
            4 => (4, 11),
            5..=6 => (4, 11),
            7 => (5, 10),
            _ => (6, 9),
        };
        for x in x0..=x1 {
            set_px(x, y, white);
        }
    }
    // Dark expressive eyes
    set_px(6, 6, eye);
    set_px(9, 6, eye);
    set_px(6, 7, eye);
    set_px(9, 7, eye);

    // Crimson cloak (rows 9..14)
    for y in 9..=14 {
        let (x0, x1) = match y {
            9 => (5, 10),
            10 => (4, 11),
            11..=12 => (3, 12),
            13 => (3, 12),
            _ => (4, 11),
        };
        for x in x0..=x1 {
            let c = if x == x0 || x == x1 || y == 14 {
                outline
            } else if x >= 9 {
                crimson_dark
            } else {
                crimson
            };
            set_px(x, y, c);
        }
    }

    let scaled = resize(&img, 32, 32, FilterType::Nearest);
    rgba_to_premultiplied_bgra(&scaled)
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn test_slice_grid_and_frame_count_truncation() {
        let mut sheet = RgbaImage::new(6, 6);
        for r in 0..3u32 {
            for c in 0..3u32 {
                let id = (r * 3 + c + 1) as u8;
                for y in 0..2 {
                    for x in 0..2 {
                        sheet.put_pixel(c * 2 + x, r * 2 + y, Rgba([id * 20, 100, 50, 255]));
                    }
                }
            }
        }

        let frames = slice_grid(&sheet, 3, 3, None, 0, 7).expect("slice_grid failed");
        assert_eq!(frames.len(), 7);
        assert_eq!(frames[0].dimensions(), (2, 2));
        assert_eq!(frames[0].get_pixel(0, 0)[0], 20);
        assert_eq!(frames[6].get_pixel(0, 0)[0], 140);

        let row_frames = slice_grid(&sheet, 3, 3, Some(1), 0, 2).expect("row slice failed");
        assert_eq!(row_frames.len(), 2);
        assert_eq!(row_frames[0].get_pixel(0, 0)[0], 80);
        assert_eq!(row_frames[1].get_pixel(0, 0)[0], 100);
    }

    #[test]
    fn test_rgba_to_premultiplied_bgra_order_and_precision() {
        let mut img = RgbaImage::new(3, 1);
        img.put_pixel(0, 0, Rgba([200, 100, 50, 255]));
        img.put_pixel(1, 0, Rgba([200, 100, 50, 128]));
        img.put_pixel(2, 0, Rgba([255, 255, 255, 0]));

        let bgra = rgba_to_premultiplied_bgra(&img);
        assert_eq!(bgra.len(), 12);
        assert_eq!(&bgra[0..4], &[50, 100, 200, 255]);
        assert_eq!(&bgra[4..8], &[25, 50, 100, 128]);
        assert_eq!(&bgra[8..12], &[0, 0, 0, 0]);
    }
}

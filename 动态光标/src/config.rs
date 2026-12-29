use serde::{Deserialize, Serialize};
use std::collections::HashMap;
use std::fs;
use std::path::Path;

/// Direction mapping mode for movement animations.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize)]
#[serde(rename_all = "lowercase")]
pub enum DirectionMode {
    #[serde(rename = "2dir")]
    TwoDir,
    #[serde(rename = "4dir")]
    FourDir,
    #[serde(rename = "8dir")]
    EightDir,
}

impl Default for DirectionMode {
    fn default() -> Self {
        Self::TwoDir
    }
}

/// Default horizontal facing of raw sprite art (used by `2dir` auto-flip).
#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize)]
#[serde(rename_all = "lowercase")]
pub enum Facing {
    Right,
    Left,
}

impl Default for Facing {
    fn default() -> Self {
        Self::Right
    }
}

/// Configuration for a single animation clip sliced from an N×M PNG sprite sheet.
#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct AnimationConfig {
    /// Separate PNG file name for this animation. If omitted, falls back to top-level `sheet`.
    #[serde(default)]
    pub file: Option<String>,
    /// Total number of grid rows in the PNG sheet.
    #[serde(default = "default_one")]
    pub rows: u32,
    /// Total number of grid columns in the PNG sheet.
    #[serde(default = "default_one")]
    pub cols: u32,
    /// Optional 0-based row index to slice from a multi-row combined sheet.
    #[serde(default)]
    pub row: Option<u32>,
    /// Optional 0-based starting frame index (row-major, or column offset when `row` is set).
    #[serde(default)]
    pub start_frame: u32,
    /// Number of frames to extract. `0` means all available frames in the sheet/row.
    #[serde(default)]
    pub frame_count: u32,
    /// Playback frame rate in frames per second.
    #[serde(default = "default_fps")]
    pub fps: f32,
    /// Whether this animation loops. Defaults to `false` for `click*` and `true` otherwise.
    #[serde(default, rename = "loop")]
    pub is_loop: Option<bool>,
    /// Force horizontal mirror on all frames of this clip.
    #[serde(default)]
    pub flip_x: bool,
}

impl AnimationConfig {
    pub fn should_loop(&self, anim_name: &str) -> bool {
        self.is_loop
            .unwrap_or_else(|| !anim_name.starts_with("click"))
    }
}

/// Top-level character asset bundle configuration (`./characters/<name>/config.json`).
#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct CharacterConfig {
    pub name: String,
    #[serde(default = "default_render_size")]
    pub render_size: u32,
    /// If true, use nearest-neighbor scaling to keep pixel art crisp.
    /// Otherwise use high-quality Lanczos3 scaling (ideal for 512×512 HD-2D frames).
    #[serde(default)]
    pub pixel_art: bool,
    /// Hotspot `[x, y]` in `render_size` coordinates aligned to the true click point in Replace mode.
    #[serde(default = "default_hotspot")]
    pub hotspot: [i32; 2],
    /// Offset `[x, y]` relative to the real cursor in Follow mode.
    #[serde(default = "default_follow_offset")]
    pub follow_offset: [i32; 2],
    /// Movement speed (pixels/sec in linear mode, or smooth interpolation responsiveness).
    #[serde(default = "default_follow_speed")]
    pub follow_speed: f32,
    /// Idle seconds before transitioning into `sleep` state.
    #[serde(default = "default_sleep_timeout")]
    pub sleep_timeout_sec: f32,
    #[serde(default)]
    pub direction_mode: DirectionMode,
    #[serde(default)]
    pub default_facing: Facing,
    /// Optional shared sprite sheet PNG filename when animations don't specify `file`.
    #[serde(default)]
    pub sheet: Option<String>,
    #[serde(default)]
    pub animations: HashMap<String, AnimationConfig>,
}

fn default_one() -> u32 {
    1
}

fn default_fps() -> f32 {
    10.0
}

fn default_render_size() -> u32 {
    64
}

fn default_hotspot() -> [i32; 2] {
    [16, 16]
}

fn default_follow_offset() -> [i32; 2] {
    [40, 40]
}

fn default_follow_speed() -> f32 {
    360.0
}

fn default_sleep_timeout() -> f32 {
    10.0
}

impl CharacterConfig {
    pub fn load_from_file(path: &Path) -> Result<Self, String> {
        let raw = fs::read_to_string(path)
            .map_err(|e| format!("failed to read {}: {}", path.display(), e))?;
        let mut cfg: Self = serde_json::from_str(&raw)
            .map_err(|e| format!("failed to parse {}: {}", path.display(), e))?;
        cfg.normalize_and_validate()?;
        Ok(cfg)
    }

    pub fn normalize_and_validate(&mut self) -> Result<(), String> {
        if self.name.trim().is_empty() {
            return Err("character `name` must not be empty".into());
        }
        if !(16..=512).contains(&self.render_size) {
            return Err(format!(
                "render_size {} out of valid range [16, 512]",
                self.render_size
            ));
        }
        if self.follow_speed <= 0.0 {
            self.follow_speed = default_follow_speed();
        }
        if self.sleep_timeout_sec <= 0.0 {
            self.sleep_timeout_sec = default_sleep_timeout();
        }
        for (key, anim) in &mut self.animations {
            if anim.rows == 0 || anim.cols == 0 {
                return Err(format!(
                    "animation `{}` has invalid grid {}x{}",
                    key, anim.rows, anim.cols
                ));
            }
            if anim.fps <= 0.0 {
                anim.fps = default_fps();
            }
        }
        Ok(())
    }

    /// Scales the configured hotspot proportionally when the user switches display size at runtime.
    pub fn scaled_hotspot(&self, active_render_size: u32) -> [i32; 2] {
        if self.render_size == 0 || active_render_size == self.render_size {
            return self.hotspot;
        }
        let ratio = active_render_size as f32 / self.render_size as f32;
        [
            (self.hotspot[0] as f32 * ratio).round() as i32,
            (self.hotspot[1] as f32 * ratio).round() as i32,
        ]
    }
}

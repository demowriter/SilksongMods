use crate::config::{DirectionMode, Facing};
use crate::win32::cursor::SceneHint;
use std::f32::consts::PI;

/// High-level operating mode of SilkCursor.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum AppMode {
    /// Keep native Windows cursor; character smoothly follows nearby.
    Follow,
    /// Replace native arrow with precision dot; character smoothly tracks beside it.
    Replace,
}

/// Cardinal and intercardinal directions derived from screen-space `(dx, dy)` (`+X` right, `+Y` down).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Direction {
    Right,
    DownRight,
    Down,
    DownLeft,
    Left,
    UpLeft,
    Up,
    UpRight,
}

impl Direction {
    pub fn suffix(self) -> &'static str {
        match self {
            Direction::Right => "right",
            Direction::DownRight => "down_right",
            Direction::Down => "down",
            Direction::DownLeft => "down_left",
            Direction::Left => "left",
            Direction::UpLeft => "up_left",
            Direction::Up => "up",
            Direction::UpRight => "up_right",
        }
    }
}

/// Character animation FSM states.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum AnimState {
    Idle,
    Move,
    Run,
    Read,
    Edit,
    Sleep,
    Click,
}

/// Maps a screen-space displacement vector `(dx, dy)` to a discrete direction
/// according to `mode` (`2dir` / `4dir` / `8dir`).
pub fn map_direction(dx: f32, dy: f32, mode: DirectionMode, prev: Direction) -> Direction {
    const EPS: f32 = 1e-4;
    if dx.abs() < EPS && dy.abs() < EPS {
        return prev;
    }

    match mode {
        DirectionMode::TwoDir => {
            if dx < -EPS {
                Direction::Left
            } else if dx > EPS {
                Direction::Right
            } else {
                prev
            }
        }
        DirectionMode::FourDir => {
            let deg = dy.atan2(dx) * 180.0 / PI; // [-180, 180]
            if (-45.0..45.0).contains(&deg) {
                Direction::Right
            } else if (45.0..135.0).contains(&deg) {
                Direction::Down
            } else if (-135.0..-45.0).contains(&deg) {
                Direction::Up
            } else {
                Direction::Left
            }
        }
        DirectionMode::EightDir => {
            let deg = dy.atan2(dx) * 180.0 / PI; // [-180, 180]
            if (-22.5..22.5).contains(&deg) {
                Direction::Right
            } else if (22.5..67.5).contains(&deg) {
                Direction::DownRight
            } else if (67.5..112.5).contains(&deg) {
                Direction::Down
            } else if (112.5..157.5).contains(&deg) {
                Direction::DownLeft
            } else if (-67.5..-22.5).contains(&deg) {
                Direction::UpRight
            } else if (-112.5..-67.5).contains(&deg) {
                Direction::Up
            } else if (-157.5..-112.5).contains(&deg) {
                Direction::UpLeft
            } else {
                Direction::Left
            }
        }
    }
}

/// Output snapshot of a single FSM tick, instructing the renderer which clip/frame/flip to draw.
#[derive(Debug, Clone, PartialEq)]
pub struct FsmSnapshot {
    pub state: AnimState,
    pub direction: Direction,
    pub flip_x: bool,
    pub frame_index: usize,
    pub pos_x: f32,
    pub pos_y: f32,
}

/// Animation finite state machine + high-refresh smooth acceleration/deceleration kinematics.
pub struct CharacterFsm {
    pub state: AnimState,
    pub direction: Direction,
    pub mode: AppMode,
    pub direction_mode: DirectionMode,
    pub default_facing: Facing,
    pub sleep_timeout_sec: f32,
    pub follow_offset: [i32; 2],
    pub follow_speed: f32,
    pub has_run: bool,
    pub has_read: bool,
    pub has_edit: bool,
    pub has_sleep: bool,
    pub has_click: bool,

    pos_x: f32,
    pos_y: f32,
    vel_x: f32,
    vel_y: f32,
    initialized: bool,

    idle_elapsed: f32,
    frame_elapsed: f32,
    frame_index: usize,
    facing_left: bool,
}

impl CharacterFsm {
    #[allow(clippy::too_many_arguments)]
    pub fn new(
        mode: AppMode,
        direction_mode: DirectionMode,
        default_facing: Facing,
        sleep_timeout_sec: f32,
        follow_offset: [i32; 2],
        follow_speed: f32,
        has_run: bool,
        has_read: bool,
        has_edit: bool,
        has_sleep: bool,
        has_click: bool,
    ) -> Self {
        let initial_dir = match default_facing {
            Facing::Right => Direction::Right,
            Facing::Left => Direction::Left,
        };
        Self {
            state: AnimState::Idle,
            direction: initial_dir,
            mode,
            direction_mode,
            default_facing,
            sleep_timeout_sec,
            follow_offset,
            follow_speed,
            has_run,
            has_read,
            has_edit,
            has_sleep,
            has_click,
            pos_x: 0.0,
            pos_y: 0.0,
            vel_x: 0.0,
            vel_y: 0.0,
            initialized: false,
            idle_elapsed: 0.0,
            frame_elapsed: 0.0,
            frame_index: 0,
            facing_left: default_facing == Facing::Left,
        }
    }

    pub fn set_mode(&mut self, mode: AppMode) {
        self.mode = mode;
    }

    pub fn sync_position(&mut self, cursor_x: f32, cursor_y: f32) {
        let (tx, ty) = self.target_pos(cursor_x, cursor_y);
        self.pos_x = tx;
        self.pos_y = ty;
        self.vel_x = 0.0;
        self.vel_y = 0.0;
        self.initialized = true;
    }

    fn target_pos(&self, cursor_x: f32, cursor_y: f32) -> (f32, f32) {
        match self.mode {
            AppMode::Follow => (
                cursor_x + self.follow_offset[0] as f32,
                cursor_y + self.follow_offset[1] as f32,
            ),
            AppMode::Replace => (cursor_x, cursor_y),
        }
    }

    fn stationary_state(&self, scene: SceneHint) -> AnimState {
        match scene {
            SceneHint::Edit if self.has_edit => AnimState::Edit,
            SceneHint::Read if self.has_read => AnimState::Read,
            _ => AnimState::Idle,
        }
    }

    fn moving_state(&self, speed: f32, dist: f32) -> AnimState {
        if !self.has_run {
            return AnimState::Move;
        }
        let enter_speed = (self.follow_speed * 1.15).max(400.0);
        let exit_speed = (self.follow_speed * 0.72).max(240.0);
        if self.state == AnimState::Run {
            if speed >= exit_speed || dist > 140.0 {
                AnimState::Run
            } else {
                AnimState::Move
            }
        } else if speed >= enter_speed || dist > 180.0 {
            AnimState::Run
        } else {
            AnimState::Move
        }
    }

    /// Advances the FSM by `dt` seconds given current cursor position, left-click rising edge,
    /// desktop scene hint (`Normal`/`Read`/`Edit`), and a lookup returning `(frame_count, fps, is_loop)`.
    pub fn update<F>(
        &mut self,
        dt: f32,
        cursor_x: f32,
        cursor_y: f32,
        left_click_edge: bool,
        scene: SceneHint,
        clip_meta: F,
    ) -> FsmSnapshot
    where
        F: Fn(AnimState, Direction) -> (usize, f32, bool),
    {
        if !self.initialized {
            self.sync_position(cursor_x, cursor_y);
        }

        // Smooth ease-in acceleration -> high-speed sprint -> physics braking deceleration.
        // Used in both Follow and Replace modes so fast mouse drags stay silky smooth with zero teleporting.
        let (target_x, target_y) = self.target_pos(cursor_x, cursor_y);
        let to_x = target_x - self.pos_x;
        let to_y = target_y - self.pos_y;
        let dist = (to_x * to_x + to_y * to_y).sqrt();
        let cur_speed = (self.vel_x * self.vel_x + self.vel_y * self.vel_y).sqrt();

        const ARRIVE_DIST: f32 = 1.2;
        const ARRIVE_SPEED: f32 = 18.0;

        let (move_dx, move_dy, is_moving, speed_after) =
            if dist <= ARRIVE_DIST && cur_speed <= ARRIVE_SPEED {
                self.pos_x = target_x;
                self.pos_y = target_y;
                self.vel_x = 0.0;
                self.vel_y = 0.0;
                (0.0, 0.0, false, 0.0)
            } else {
                let (max_speed, accel, brake_decel) = match self.mode {
                    AppMode::Replace => (
                        (self.follow_speed * 4.5).max(1650.0),
                        6800.0_f32,
                        4800.0_f32,
                    ),
                    AppMode::Follow => (
                        (self.follow_speed * 3.8).max(1350.0),
                        4600.0_f32,
                        3200.0_f32,
                    ),
                };

                // Physics braking curve: v = sqrt(2 * a_brake * dist) yields smooth ease-out with zero overshoot
                let desired_speed = (2.0 * brake_decel * dist).sqrt().min(max_speed);
                let (des_vx, des_vy) = if dist > 1e-4 {
                    ((to_x / dist) * desired_speed, (to_y / dist) * desired_speed)
                } else {
                    (0.0, 0.0)
                };

                // Bounded acceleration yields smooth ease-in ramp-up from rest
                let dvx = des_vx - self.vel_x;
                let dvy = des_vy - self.vel_y;
                let dv = (dvx * dvx + dvy * dvy).sqrt();
                let max_dv = accel * dt;
                if dv > max_dv && dv > 1e-4 {
                    self.vel_x += (dvx / dv) * max_dv;
                    self.vel_y += (dvy / dv) * max_dv;
                } else {
                    self.vel_x = des_vx;
                    self.vel_y = des_vy;
                }

                let mut step_x = self.vel_x * dt;
                let mut step_y = self.vel_y * dt;
                let step_len = (step_x * step_x + step_y * step_y).sqrt();

                // Prevent overshooting past target on a single tick
                if step_len >= dist {
                    step_x = to_x;
                    step_y = to_y;
                    self.pos_x = target_x;
                    self.pos_y = target_y;
                    self.vel_x *= 0.25;
                    self.vel_y *= 0.25;
                } else {
                    self.pos_x += step_x;
                    self.pos_y += step_y;
                }

                let new_speed = (self.vel_x * self.vel_x + self.vel_y * self.vel_y).sqrt();
                let moved = (step_x * step_x + step_y * step_y).sqrt() > 0.2 || dist > ARRIVE_DIST;
                (step_x, step_y, moved, new_speed)
            };

        if is_moving {
            self.direction = map_direction(move_dx, move_dy, self.direction_mode, self.direction);
            if move_dx < -0.2 {
                self.facing_left = true;
            } else if move_dx > 0.2 {
                self.facing_left = false;
            }
        }

        // Trigger one-shot click animation on left-button rising edge
        if left_click_edge && self.has_click {
            self.enter_state(AnimState::Click);
            self.idle_elapsed = 0.0;
        }

        // State transitions
        match self.state {
            AnimState::Click => {
                self.idle_elapsed = 0.0;
                let (count, fps, _) = clip_meta(self.state, self.direction);
                let finished = self.advance_frame(dt, count, fps, false);
                if finished {
                    let next = if is_moving {
                        self.moving_state(speed_after, dist)
                    } else {
                        self.stationary_state(scene)
                    };
                    self.enter_state(next);
                }
            }
            AnimState::Move | AnimState::Run => {
                if !is_moving {
                    let next = self.stationary_state(scene);
                    self.enter_state(next);
                    self.idle_elapsed = 0.0;
                } else {
                    self.idle_elapsed = 0.0;
                    let desired = self.moving_state(speed_after, dist);
                    if self.state != desired {
                        self.enter_state(desired);
                    }
                    let (count, fps, is_loop) = clip_meta(self.state, self.direction);
                    self.advance_frame(dt, count, fps, is_loop);
                }
            }
            AnimState::Idle | AnimState::Read | AnimState::Edit => {
                if is_moving {
                    let next = self.moving_state(speed_after, dist);
                    self.enter_state(next);
                    self.idle_elapsed = 0.0;
                } else {
                    self.idle_elapsed += dt;
                    if self.has_sleep && self.idle_elapsed >= self.sleep_timeout_sec {
                        self.enter_state(AnimState::Sleep);
                    } else {
                        let desired = self.stationary_state(scene);
                        if self.state != desired {
                            self.enter_state(desired);
                        }
                        let (count, fps, is_loop) = clip_meta(self.state, self.direction);
                        self.advance_frame(dt, count, fps, is_loop);
                    }
                }
            }
            AnimState::Sleep => {
                if is_moving {
                    let next = self.moving_state(speed_after, dist);
                    self.enter_state(next);
                    self.idle_elapsed = 0.0;
                } else {
                    let (count, fps, is_loop) = clip_meta(self.state, self.direction);
                    self.advance_frame(dt, count, fps, is_loop);
                }
            }
        }

        let flip_x = if self.direction_mode == DirectionMode::TwoDir {
            match self.default_facing {
                Facing::Right => self.facing_left,
                Facing::Left => !self.facing_left,
            }
        } else {
            false
        };

        FsmSnapshot {
            state: self.state,
            direction: self.direction,
            flip_x,
            frame_index: self.frame_index,
            pos_x: self.pos_x,
            pos_y: self.pos_y,
        }
    }

    fn enter_state(&mut self, next: AnimState) {
        if self.state != next || next == AnimState::Click {
            self.state = next;
            self.frame_index = 0;
            self.frame_elapsed = 0.0;
        }
    }

    /// Advances the frame timer. Returns `true` if a non-looping clip has completed.
    fn advance_frame(&mut self, dt: f32, frame_count: usize, fps: f32, is_loop: bool) -> bool {
        if frame_count <= 1 || fps <= 0.0 {
            self.frame_index = 0;
            return !is_loop && dt > 0.0;
        }
        let frame_dur = 1.0 / fps;
        self.frame_elapsed += dt;
        while self.frame_elapsed >= frame_dur {
            self.frame_elapsed -= frame_dur;
            if self.frame_index + 1 >= frame_count {
                if is_loop {
                    self.frame_index = 0;
                } else {
                    self.frame_index = frame_count - 1;
                    return true;
                }
            } else {
                self.frame_index += 1;
            }
        }
        false
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn test_direction_mapping_2dir() {
        assert_eq!(
            map_direction(10.0, 2.0, DirectionMode::TwoDir, Direction::Left),
            Direction::Right
        );
        assert_eq!(
            map_direction(-5.0, -3.0, DirectionMode::TwoDir, Direction::Right),
            Direction::Left
        );
        assert_eq!(
            map_direction(0.0, 8.0, DirectionMode::TwoDir, Direction::Left),
            Direction::Left
        );
    }

    #[test]
    fn test_direction_mapping_4dir() {
        assert_eq!(
            map_direction(10.0, 0.0, DirectionMode::FourDir, Direction::Up),
            Direction::Right
        );
        assert_eq!(
            map_direction(0.0, 10.0, DirectionMode::FourDir, Direction::Up),
            Direction::Down
        );
        assert_eq!(
            map_direction(-10.0, 0.0, DirectionMode::FourDir, Direction::Up),
            Direction::Left
        );
        assert_eq!(
            map_direction(0.0, -10.0, DirectionMode::FourDir, Direction::Down),
            Direction::Up
        );
    }

    #[test]
    fn test_direction_mapping_8dir() {
        let cases = [
            (10.0, 0.0, Direction::Right),
            (10.0, 10.0, Direction::DownRight),
            (0.0, 10.0, Direction::Down),
            (-10.0, 10.0, Direction::DownLeft),
            (-10.0, 0.0, Direction::Left),
            (-10.0, -10.0, Direction::UpLeft),
            (0.0, -10.0, Direction::Up),
            (10.0, -10.0, Direction::UpRight),
        ];
        for (dx, dy, expected) in cases {
            assert_eq!(
                map_direction(dx, dy, DirectionMode::EightDir, Direction::Right),
                expected,
                "failed for ({}, {})",
                dx,
                dy
            );
        }
    }

    #[test]
    fn test_fsm_lifecycle_idle_move_idle_sleep_and_click() {
        let mut fsm = CharacterFsm::new(
            AppMode::Replace,
            DirectionMode::TwoDir,
            Facing::Right,
            2.0,
            [0, 0],
            300.0,
            true,
            true,
            true,
            true,
            true,
        );
        let meta = |state: AnimState, _dir: Direction| match state {
            AnimState::Click => (3, 10.0, false),
            _ => (4, 8.0, true),
        };

        // 1. Initial idle
        let s = fsm.update(0.1, 100.0, 100.0, false, SceneHint::Normal, meta);
        assert_eq!(s.state, AnimState::Idle);

        // 2. Short move left -> Move + flip_x = true
        let s = fsm.update(0.05, 80.0, 100.0, false, SceneHint::Normal, meta);
        assert_eq!(s.state, AnimState::Move);
        assert_eq!(s.direction, Direction::Left);
        assert!(s.flip_x);

        // 3. Let physics converge -> Idle
        for _ in 0..10 {
            fsm.update(0.05, 80.0, 100.0, false, SceneHint::Normal, meta);
        }
        assert_eq!(fsm.state, AnimState::Idle);

        // 4. Stay idle past sleep_timeout_sec (2.0s) -> Sleep
        for _ in 0..25 {
            fsm.update(0.1, 80.0, 100.0, false, SceneHint::Normal, meta);
        }
        assert_eq!(fsm.state, AnimState::Sleep);

        // 5. Left click wakes character into one-shot Click state
        let s = fsm.update(0.05, 80.0, 100.0, true, SceneHint::Normal, meta);
        assert_eq!(s.state, AnimState::Click);

        // 6. After 3 frames at 10fps (0.3s), returns to Idle
        for _ in 0..4 {
            fsm.update(0.1, 80.0, 100.0, false, SceneHint::Normal, meta);
        }
        assert_eq!(fsm.state, AnimState::Idle);
    }

    #[test]
    fn test_fsm_run_threshold_and_smooth_deceleration() {
        let mut fsm = CharacterFsm::new(
            AppMode::Follow,
            DirectionMode::TwoDir,
            Facing::Right,
            10.0,
            [0, 0],
            360.0,
            true,
            true,
            true,
            true,
            true,
        );
        let meta = |_state: AnimState, _dir: Direction| (6, 16.0, true);

        // Start at (100, 100)
        fsm.update(0.008, 100.0, 100.0, false, SceneHint::Normal, meta);
        assert_eq!(fsm.state, AnimState::Idle);

        // Sudden long drag to (900, 100) -> enters Run and smoothly accelerates then decelerates
        let mut saw_run = false;
        let mut prev_x = 100.0_f32;
        for _ in 0..200 {
            let s = fsm.update(0.008, 900.0, 100.0, false, SceneHint::Normal, meta);
            if s.state == AnimState::Run {
                saw_run = true;
            }
            // Monotonic approach with zero overshoot
            assert!(s.pos_x >= prev_x - 0.01 && s.pos_x <= 900.01);
            prev_x = s.pos_x;
        }
        assert!(saw_run, "expected Run state during fast long drag");
        assert!((prev_x - 900.0).abs() < 1.5, "expected smooth convergence to target");
        assert_eq!(fsm.state, AnimState::Idle);
    }

    #[test]
    fn test_fsm_scene_transitions_read_and_edit() {
        let mut fsm = CharacterFsm::new(
            AppMode::Follow,
            DirectionMode::TwoDir,
            Facing::Right,
            10.0,
            [0, 0],
            360.0,
            true,
            true,
            true,
            true,
            true,
        );
        let meta = |_state: AnimState, _dir: Direction| (4, 8.0, true);

        let s = fsm.update(0.05, 200.0, 200.0, false, SceneHint::Normal, meta);
        assert_eq!(s.state, AnimState::Idle);

        let s = fsm.update(0.05, 200.0, 200.0, false, SceneHint::Read, meta);
        assert_eq!(s.state, AnimState::Read);

        let s = fsm.update(0.05, 200.0, 200.0, false, SceneHint::Edit, meta);
        assert_eq!(s.state, AnimState::Edit);

        let s = fsm.update(0.05, 200.0, 200.0, false, SceneHint::Normal, meta);
        assert_eq!(s.state, AnimState::Idle);
    }
}

# 动态光标 · SilkCursor

轻量级 Windows 10/11 动态精灵光标与桌面宠物工具（*Hollow Knight: Silksong Hornet Animated Custom Cursor & Desktop Pet*，纯 Rust + 官方 `windows` crate）。通过无边框、置顶、鼠标点击穿透的透明分层窗口（`UpdateLayeredWindow` + 32 位预乘 Alpha BGRA），将《空洞骑士：丝之歌》大黄蜂（*Hornet*）或任意自定义角色的 PNG 精灵图集（Sprite Sheet）渲染为丝滑跟随的桌面动态指针。

## 功能特性

- **120Hz 高精度渲染与零卡顿拖动**：
  - 使用 `timeBeginPeriod(1)` + 120Hz `PeekMessageW` / `MsgWaitForMultipleObjects` 渲染循环，替代抖动的 16ms `SetTimer`。
  - 动画帧像素未变化时走 `SetWindowPos` 零重绘快速路径，消除快速拖动鼠标时的 DWM 卡顿与残影。
  - 引入平滑加速、高速冲刺与无过冲物理减速曲线（$v = \sqrt{2 a d}$），点击位置保持即时响应，大黄蜂平滑加速并减速追随至指针右侧。
- **迷你骨针微指针 & 全 16 种系统光标覆盖**：
  - 启动默认进入**替换模式**，自动将 Windows 10/11 全部 16 个系统光标槽位（普通箭头、文本 I 型、链接小手、窗口缩放、忙碌转圈、十字准星、禁止、帮助等）统一替换为 4×4 超采样抗锯齿 **18×18 迷你骨针微指针**（银白双面针尖 + 绯红尾珠 + 深墨描边，左上角 `(1, 1)` 精准点击）。
  - **三重防光标丢失兜底**：RAII `SystemCursorGuard`（退出自动恢复）、全局 `std::panic::set_hook` 异常恢复、全局热键 **`Ctrl + Alt + R`** 一键切回跟随模式并调用 `SPI_SETCURSORS` 恢复系统默认指针。
- **大黄蜂 7 套全场景动作 & 桌面状态感知**：
  - 内置大黄蜂（`characters/hornet/`）完整 7 套 3×3 透明精灵图：`idle`（待机）、`move`（步行）、`run`（高速奔跑冲刺）、`click`（左键攻击互动）、`read`（阅读）、`edit`（编辑）、`sleep`（久置打盹）。
  - 自动根据鼠标速度切换步行/奔跑，并根据当前指针形态与前台窗口自动切换阅读（浏览器 / PDF / 阅读器 / 悬停链接）与编辑（VS Code / 记事本 / Word / Obsidian / 文本输入区）场景动画。
- **高分屏多显示器 DPI 对齐**：
  - 入口启用 `DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2`，所有帧加载时预切帧、缩放、水平镜像并转换为 Premultiplied Alpha BGRA 缓存，125% / 150% / 200% 缩放下边缘无白边黑边、坐标不漂移。

## 编译与运行

### 环境要求
- Windows 10 / 11（64 位）
- Rust 工具链（`rustc` / `cargo`，edition 2021）

### 开发调试（保留控制台日志）
```powershell
cargo run
```

### 运行单元测试
```powershell
cargo test
```

### 编译发布版单文件绿色 `.exe`（无控制台黑框）
```powershell
cargo build --release
```
输出文件位于 `target\release\silkcursor.exe`。将其与 `characters\` 目录放在同一文件夹下即可直接双击运行。

## 目录结构

```text
动态光标/
├── Cargo.toml
├── Cargo.lock
├── README.md
├── characters/
│   └── hornet/
│       ├── config.json      # 大黄蜂全场景角色配置（默认角色）
│       ├── idle.png         # 待机 3×3 透明精灵图
│       ├── walk.png         # 步行 3×3 透明精灵图
│       ├── run.png          # 冲刺奔跑 3×3 透明精灵图
│       ├── attack.png       # 左键点击攻击 3×3 透明精灵图
│       ├── read.png         # 阅读场景 3×3 透明精灵图
│       ├── edit.png         # 编辑场景 3×3 透明精灵图
│       └── sleep.png        # 久置打盹 3×3 透明精灵图
└── src/
    ├── main.rs              # 入口、DPI 初始化、Panic Hook、全局热键、120Hz 渲染循环
    ├── config.rs            # config.json 数据模型、默认值与校验
    ├── sprite.rs            # PNG N×M 网格切帧、Lanczos3/最近邻缩放、预乘 Alpha BGRA 与托盘图标
    ├── fsm.rs               # 2dir / 4dir / 8dir 映射、加减速追随物理与 7 状态动画状态机
    └── win32/
        ├── mod.rs
        ├── window.rs        # WS_EX_LAYERED | WS_EX_TRANSPARENT 穿透悬浮窗、DIB 提交与快速位移
        ├── cursor.rs        # 18×18 迷你骨针光标、全 16 槽位替换、场景检测与 SPI_SETCURSORS 恢复
        └── tray.rs          # Shell_NotifyIconW 托盘图标与右键动态菜单
```

## 制作并导入自定义角色

在可执行文件同级 `characters/` 下新建子目录（例如 `characters/knight/`），放入 `config.json` 与透明背景 PNG 精灵图集，右键任务栏托盘图标点击 **「重新加载角色目录」** 即可热加载，无需重新编译。

### 方式一：分文件 3×3 九宫格单动作图集（推荐）

```json
{
  "name": "丝之歌 · 大黄蜂 (Hornet 全场景)",
  "render_size": 96,
  "pixel_art": false,
  "hotspot": [8, 8],
  "follow_offset": [56, 36],
  "follow_speed": 420.0,
  "sleep_timeout_sec": 12.0,
  "direction_mode": "2dir",
  "default_facing": "right",
  "animations": {
    "idle":  { "file": "idle.png",   "rows": 3, "cols": 3, "frame_count": 9, "fps": 8.0,  "loop": true  },
    "move":  { "file": "walk.png",   "rows": 3, "cols": 3, "frame_count": 9, "fps": 14.0, "loop": true  },
    "run":   { "file": "run.png",    "rows": 3, "cols": 3, "frame_count": 9, "fps": 20.0, "loop": true  },
    "click": { "file": "attack.png", "rows": 3, "cols": 3, "frame_count": 9, "fps": 20.0, "loop": false },
    "read":  { "file": "read.png",   "rows": 3, "cols": 3, "frame_count": 9, "fps": 6.0,  "loop": true  },
    "edit":  { "file": "edit.png",   "rows": 3, "cols": 3, "frame_count": 9, "fps": 12.0, "loop": true  },
    "sleep": { "file": "sleep.png",  "rows": 3, "cols": 3, "frame_count": 9, "fps": 4.0,  "loop": true  }
  }
}
```

### 方式二：单张大图集按行切片（N×M 合并图集）

支持在顶层配置 `"sheet": "spritesheet.png"`，并在每个动作中通过 `"row"`、`start_frame` 和 `frame_count` 从同一张图集中切片。

### 方向动画命名约定
- `2dir`：只需提供 `move` / `run` / `idle`，根据 `default_facing` 在左右移动时自动水平镜像。
- `4dir`：优先匹配 `move_up` / `move_down` / `move_left` / `move_right`，缺失时回退到 `move`。
- `8dir`：优先匹配 `move_up`、`move_up_right`、`move_right`、`move_down_right`、`move_down`、`move_down_left`、`move_left`、`move_up_left`，缺失时回退到 `move`。

## 快捷键与托盘操作

- **`Ctrl + Alt + R`**：全局紧急恢复热键，立即切回跟随模式并调用 `SPI_SETCURSORS` 恢复 Windows 全部默认光标。
- **右键任务栏托盘图标**：支持切换角色、切换运行模式（替换指针 / 跟随模式）、实时切换 48 / 64 / 96 / 128px 显示尺寸、立即恢复默认指针、重新加载角色目录及退出程序。

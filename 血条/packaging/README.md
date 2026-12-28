# 怪物血条 · SilkHealthBars

打开游戏主菜单或暂停菜单，进入 **选项 → 怪物血条**。用方向键或手柄上下选择、左右调整。也可以用鼠标点击箭头、点击选项或滚动滚轮。返回时自动保存。

- 小怪默认在受击后显示细血条。精英带面具标记，短暂显示当前与最大血量。
- 首领默认常驻，显示名称和血量。多首领同场时，主条跟随最近受击的目标，下方分条保留各自的血量。
- 每类可独立选择隐藏、常驻或击中后显示。时长为 0.1 至 5 秒，每次受击重新计时。精英常驻时，时长仍控制数值显示。
- 可选六个首领位置，默认下中。血条整体大小可在 75% 至 150% 之间调整。

需要 Windows 版《空洞骑士：丝之歌》和 BepInEx 5。手动安装时将 Nexus 包中的 `BepInEx` 文件夹合并到游戏目录。模组管理器用户选择 Thunderstore 包即可。两种安装方式任选一种，完成后重启游戏。

配置保存在当前 BepInEx 实例的 `config/local.silksong.silkhealthbars.cfg`。卸载时删除该实例的 `plugins/SilkHealthBars` 文件夹。保留配置可以在下次安装后继续使用。

## English

Open **Options → Enemy Health Bars** from the title screen or pause menu. Use up/down to select, left/right to adjust, or click and scroll with the mouse. Going back saves the settings.

- Choose Hidden, Always or On hit separately for regular enemies, elites and bosses. Each hit restarts the 0.1–5 second timer.
- Elite numbers appear briefly even when the bar is always visible. A gold trail shows recent damage.
- The main gauge follows the last boss hit. Each visible boss keeps a small gauge beneath it.
- Choose one of six boss positions and a global size from 75% to 150%.

Requires Windows Silksong and BepInEx 5. For manual installation, merge the Nexus archive's `BepInEx` folder into the game directory. For a mod manager, install the Thunderstore package instead. Restart the game after installation. To remove, delete `BepInEx/plugins/SilkHealthBars` from the active installation.

This standalone plugin only reads combat state. Display settings are stored outside game saves. Menu labels follow the game language for Chinese and otherwise use English. Boss names use journal translations where available.

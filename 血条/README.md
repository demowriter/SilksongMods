# 怪物血条 · SilkHealthBars

Windows 版丝之歌的独立 BepInEx 5 插件。主菜单与暂停菜单共用 **选项 → 怪物血条**。支持鼠标、键盘与手柄，无需额外的配置工具。玩家说明见 [安装与操作](packaging/README.md)。

![用模拟受击数据和实际图集合成的离线预览](docs/preview.png)

## 功能

| 对象 | 默认显示 | 可调项目 |
| --- | --- | --- |
| 小怪 | 受击后显示头顶细条 | 显示方式、时长 |
| 精英 | 受击后显示面具、血条和数值 | 显示方式、时长。常驻时只计时隐藏数值 |
| 首领 | 下中常驻，显示名称和血量 | 显示方式、时长、六个位置 |

总开关保留各档配置。三档都隐藏后重新开启总开关会恢复默认显示模式。全局比例为 75% 至 150%。主条优先显示最后命中的首领，分条保持出场顺序。

## 构建与交付

需要 .NET 8 SDK、本地 Windows Mono 游戏及 BepInEx 5。开发时将游戏根目录写入本项目下被忽略的 `GameDir.local.txt`，也可指定 `-GameDir` 或环境变量 `SILKSONG_GAME`。

```powershell
.\Build.ps1 -Test -Nexus -Thunderstore
.\Build.ps1 -Install
```

- `dist/Nexus` 为手动安装包，`Page` 目录提供简介和标明离线模拟的预览图。
- `dist/Thunderstore` 为模组管理器包。名称、图标、依赖在 `thunderstore` 目录维护。
- 版本号只改 `src/Plugin.cs` 中的 `Version`。两个包都带时间戳和外部 SHA256 文件。构建脚本仅按清单打包并逐项核验内容。
- 可用 `dotnet run --project tests/SilkHealthBars.Tests.csproj -c Release` 独立运行逻辑测试。指定已有目录作为测试程序的参数可导出两组示例绘制坐标。

## 维护

| 目录或文件 | 职责 |
| --- | --- |
| `src/Plugin.cs` | 插件入口、设置持久化、场景与资源生命周期 |
| `src/Options*.cs`、`src/OptionRow.cs` | 游戏原生选项列表、独立设置页、导航、语言 |
| `src/EnemyMonitor.cs`、`src/BossNames.cs` | 活跃敌人、受击事件、场景路径和图鉴名 |
| `src/EffigyGauge.cs` | 白焰灵偶四个灯臂的实际剩余耐久 |
| `src/Health.cs` | 受击计时、拖尾、分级与避让 |
| `src/BarCanvas.cs`、`src/HealthHud.cs` | 图集裁切、绘制和文字复用 |
| `assets/bars.png` | 手机版血条项目的首领外框、丝线与配套头顶装饰 |
| `tests` | 模拟游戏边界，直接测试生产代码中的追踪、布局及绘制参数 |

编译基准为 PC 1.1.33502。已知场景通过节点路径识别，其余按最大血量、体型与装甲类型判断。默认将最大生命值至少 180 的敌人归入首领，至少 60 的敌人归入精英。修改生命值的模组可能影响分级。没有真实生命值的剧情阶段不显示虚构血量。图鉴无名称时使用已知中文名或通用标签。

更新游戏后应复核 `MenuButtonList.entries`、选项模板路径、角色状态与敌人初始血量字段。离线测试不运行 Unity。发布前请在标题页、暂停页、双首领战及切换房间时检查实际表现，并确认同装模组的选项入口仍可用。

## 许可证

本项目与 [SilksongMods](../README.md) 仓库共用根目录的 [MIT 许可证](../LICENSE)。

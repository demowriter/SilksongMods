# 星之彩 · StarColor

在《空洞骑士：丝之歌》Windows 版里按 **F9** 调整皮肤、HUD 和招式配色。支持原版及使用相同角色渲染器的皮肤。界面可自动切换中英文，按标题拖动。打开面板会暂停角色输入，游戏时间仍按原有状态推进。

[中英文使用说明](packaging/README.md) · [版本记录](thunderstore/CHANGELOG.md) · [验证记录](docs/verification.txt)

![游戏中的星之彩面板、幻夜配色和深渊纹章 HUD](docs/ingame.png)

## 主要功能

按 **F9 → 分块特效**，左侧按星渊、万象、旧神分组，每组五套。「全部」可独立滚动。旧神五套为拉莱耶之梦、万门之钥、千面神使、森之黑山羊和盲目痴愚。选择整套会更新分块、部件、粒子和觉醒参数，保留已编辑的基础色卡。在右侧「装扮」里可以只换基础形态。

五套旧神在脱战后收翼，静止约三秒后合眼休眠。走动会唤醒装扮，接敌或攻击时展翼。刀光跟随「攻击」部件的配色，显圣和神罚时会压低角色附近的辉光。

**从旧版升级**时，已存方案和使魔参数会保留。要试新版配色，先保存当前方案，再到「分块特效 → 旧神」重新选择整套。自定义的招式或单招颜色优先。要试新的使魔节奏，点「使魔 → 行为 → 复原本页」，活动半径为 4.6，索敌距离为 10.5，攻速为 150%。该操作也会把待机位置恢复为「自由」。

![五套旧神的常态、重击和高速移动，独立 Unity 场景渲染](docs/myth-outfits.jpg)

- **[使魔契约](docs/pact.png)** 默认关闭。选择「跟随旧神」或单独召唤潮瞳、星钥、无相、棘灵、噬星。可先选「仅展示」，再切回自动战斗。使魔有独立的[外观](docs/pact-color.png)、[行为](docs/pact-range.png)和[联动](docs/pact-synergy.png)设置。显圣改变造型和攻击，神罚触发一次终结。联动设置仅保存在本机。检测到启用的 SSMP 插件时使魔仅展示。
- **试装** 能独立演练 11 种动作，选择「使魔」与「觉醒」可查看模拟命中及强化。支持慢放、明暗背景、按住对比和导出 1440 × 960 透明 PNG。方案和导入预览也可先试装。预览不改变玩家存档或对敌人造成伤害。
- **[混搭](docs/myth-mix.png)** 分别选择左翼、右翼、冠环和神眼的造型、位移、大小、角度、惯性与前后层。左右翼和每个觉醒阶段都能分别设置[独立材质](docs/pact-finish.png)、四色、流速和辉光。
- **[觉醒](docs/myth-phases.png)** 提供沉寂、注视、共鸣、显圣、震怒和神罚六种状态。逐态指定触发条件、外形、颜色、神眼、阵纹、画面边缘效果、速度和过渡时长。靠右的命中条件优先。单独指定部件时，部件造型优先于状态外形。
- **[神迹](docs/myth-omens.png)** 可叠加十种效果。自适应档随帧间隔调整部分粒子和神迹数量。战斗淡化、主角保护、危险保护和亮度限制可以单独设置。
- **[我的方案](docs/myth-profiles.png)** 保存配色和整套外观，支持新增、改名、复制、收藏、移动和删除。可撤销或重做最近 24 次造型编辑。`StarColor-3`、`StarColor-4` 支持新版安卓与 PC 互导，`StarColor-2` 只导入配色。

此前十套仍可使用。下图从上到下依次为月魄蝶梦、烬狱龙骨、天衡圣轮、幽冥魂幡、虹羽天演。三列依次为常态、重击和高速移动，使用 PC 插件在独立 Unity 空场景中渲染，仅展示装扮效果。

![五套新装扮的三种动作状态](docs/outfits.jpg)

- **细调** 支持六翼、光环、神眼、拖尾、外环、内环、脚环、移动、攻击、全屏。每件可独立设置四色、动态材质、流速和辉光。常态、蓄力和重击预览不会触发真实攻击。
- **阵纹** 有 13 种图案。外环、内环和脚环可同时开启，各自选择图案、大小和浓度。脚环起跳时隐去，落地后扩散。
- **行动** 支持移动与攻击各选一种粒子。普通攻击和丝技触发粒子，重击时增强。残影沿用当前皮肤。
- **全屏** 为常态、攻击、受伤、高速分别设置边缘效果。受伤优先，其次为攻击、高速与常态，一次只绘制一层。
- 12 张预设卡，8 种可混合的动态材质，四色、六色与静态或流动渐变。支持 HSV 取色、RGB 滑杆和十六进制色值。
- 角色、血条、纹章、缚丝球、丝轴、图标和招式独立设置。图标默认跟随丝轴。仅斗篷按原贴图色相选择布料，相近色可能一起命中。
- 普攻、冲刺、蓄力、上劈、下劈、飞针、缚丝和六项丝技可分别编辑。单项丝技依次继承全部丝技、全部招式、总体。可编辑内外层、高光和描边。
- 残血流焰、满丝星光、受击脉冲均可单独开关。「自动绑定」按纹章、皮肤、总体的顺序应用快照。可选用 Stitchwork 活跃包名或角色图集名称识别皮肤。
- 可选接入 Muziyun 的原版深渊纹章 2.1.1。通过版本、程序集和资源检查后才开启专用接入，三种形态共用绑定，支持额外眼层。其他皮肤及普通纹章无需安装深渊。

![12 套实机配色对照，角色与血条截自同一地点](docs/presets.png)

## 从源码构建

本目录是 [SilksongMods](../README.md) 中的独立 Windows PC 插件项目。目标游戏为 Windows x64 Mono 1.1.33502，使用 Direct3D 11 和 BepInEx 5。需要 .NET 8 SDK。从同一仓库的 `../血条/src/BossNames.cs` 编入场景与首领对照表，发布的插件无需另装血条。游戏程序集与加载器从本机游戏目录读取。仓库不包含游戏文件、原模组、个人设置或预编译着色器包。

第一次构建还需要 Python 3.10、Windows SDK 中的 x64 fxc。先在本目录运行以下命令并选择游戏根目录。根据提示输入实际目录，或在构建命令中使用 `-GameDir`。

```powershell
python -m venv .venv
.\.venv\Scripts\python.exe -m pip install -r .\shader\requirements.txt
$env:SILKSONG_GAME = Read-Host '游戏根目录'
.\Build.ps1 -Test -Nexus -Thunderstore
```

也可将根目录单独写在未入库的 `GameDir.local.txt` 第一行。解析顺序为命令行、环境变量、本地文本。脚本优先调用本目录的 Python 虚拟环境，着色器缺失或源码更新时自动重建。若更换游戏版本，运行一次 `-RebuildShader` 并重新核对兼容性。

| 命令 | 用途 |
| --- | --- |
| `dotnet run --project tests/StarColor.Tests.csproj -c Release` | 测试配色、十五套装扮、使魔、六态、动作粒子与全屏特效，不需要本机游戏 |
| `.\Build.ps1` | 生成普通手动安装包 |
| `.\Build.ps1 -Install` | 游戏关闭时安装插件和说明，保留已有配置 |
| `.\Build.ps1 -Test -Nexus` | 生成 Nexus 手动包和单独的页面材料 |
| `.\Build.ps1 -Test -Thunderstore` | 生成带图标、依赖、说明和版本记录的管理器包 |
| `.\Build.ps1 -Test -Nexus -Thunderstore -Install` | 一次构建、双平台打包并安装 |

可用 `-OutputDir` 指定本次发布目录，默认写入项目内的 `dist`。版本从 DLL 的程序集版本读取，发布时一并更新 `src/Plugin.cs` 中的模组版本和 `thunderstore/CHANGELOG.md`。两个平台共用 `packaging/README.md`。ZIP 每次带时间戳与旁置 SHA256，文件逐项校验。安装时只复制本模组到 `BepInEx/plugins/StarColor`。构建脚本没有上传功能。

| 目录 | 内容 |
| --- | --- |
| `src/` | 插件入口、编辑器、配色存储、角色与 HUD 注册、深渊适配 |
| `assets/` | 流光纹理、色卡和本地生成的着色器包 |
| `shader/` | HLSL、Python 构建脚本及依赖 |
| `tests/` | 纯 C# 回归检查 |
| `packaging/` | 双语说明和两种格式的文件清单 |
| `nexus/`、`docs/` | Nexus 页面文案、图片和验证记录 |
| `thunderstore/` | 图标、清单模板和更新日志，构建时补入版本号 |
| `dist/Nexus/`、`dist/Thunderstore/` | 本地发布物，分别选择对应 ZIP，避免重复安装 |

## 其他 PC 模组接入

仅登记实际绘制的本地实例。模组自行生成的模型、脱离角色层级的投射物和自绘特效需要额外接入。使用自定义的渲染器时可在实例启用后、回收前分别调用下列接口。

```csharp
PaletteApi.Register(renderer, PaletteApi.Target.Character);
PaletteApi.RegisterAttack(trailRenderer, PaletteApi.AttackKind.Dash, PaletteApi.Target.Additive);
// When these instances return to their pool
PaletteApi.Unregister(trailRenderer);
PaletteApi.Unregister(renderer);
```

`PaletteApi` 位于 `StarColor` 命名空间。普通攻击特效可省略第三个参数，单幅径向特效可用 `Target.Radial`。避免修改共用材质和纹理。深渊纹章的接入使用内存钩子，保留原插件文件。

## 许可证

本项目与 [SilksongMods](../README.md) 仓库共用根目录的 [MIT 许可证](../LICENSE)。

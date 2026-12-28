# 丝之歌 PC 模组 · SilksongMods

两个面向《空洞骑士：丝之歌》Windows 版的 BepInEx 5 插件。可以单独安装，也可以一起使用。每个子项目独立维护版本、测试和发布包。

| 模组 | 功能 | 游戏内入口 | 文档 |
| --- | --- | --- | --- |
| [星之彩 · StarColor](星之彩/) | 为角色、皮肤、HUD 和招式调色，按纹章切换方案 | 进入存档后按 **F9** | [使用说明 / Guide](星之彩/packaging/README.md) · [预览](星之彩/docs/presets.png) |
| [怪物血条 · SilkHealthBars](血条/) | 显示小怪、精英与首领的血量，支持多首领和受击拖尾 | 主菜单或暂停菜单 → **选项 → 怪物血条** | [使用说明 / Guide](血条/packaging/README.md) · [预览](血条/docs/preview.png) |

## 从源码构建

需要 .NET 8 SDK、Windows x64 Mono 版游戏及 BepInEx 5。当前编译基准为游戏 1.1.33502。星之彩使用 Direct3D 11，首次构建请先按[着色器构建说明](星之彩/README.md#从源码构建)准备 Python 环境和 Windows SDK。

在仓库根目录打开 PowerShell，按需运行任一项目的脚本。

```powershell
$env:SILKSONG_GAME = Read-Host '游戏根目录'
.\星之彩\Build.ps1 -Test -Nexus -Thunderstore
.\血条\Build.ps1 -Test -Nexus -Thunderstore
```

安装包分别输出至各子项目的 `dist/Nexus` 和 `dist/Thunderstore`。同一模组选一种方式安装即可。构建时可用 `-GameDir` 指定目录，或在对应子项目的 `GameDir.local.txt` 中保存本机路径。

仅运行离线测试时只需 .NET 8 SDK。

```powershell
dotnet run --project .\星之彩\tests\StarColor.Tests.csproj -c Release
dotnet run --project .\血条\tests\SilkHealthBars.Tests.csproj -c Release
```

## 许可证

本仓库的两个子项目统一采用 [MIT 许可证](LICENSE)。游戏、商标、截图中的游戏内容及第三方依赖的权利归各自权利人所有。游戏文件、BepInEx 和可选的深渊纹章模组需自行准备。

欢迎大家 Fork [GitHub 源码](https://github.com/demowriter/SilksongMods)，随意修改、继续更新，也希望大家免费分享，别把原版或修改版拿去卖。

# StarColor · 星之彩

**F9 opens the live palette editor in a save.** Pick a palette for a skin, give your attacks a different finish and keep the HUD readable. The editor follows the game language for Chinese and uses English otherwise. Click the language button to cycle through Auto, 中文 and EN.

## Installation

Use the Windows x64 Mono game with Direct3D 11 and BepInEx 5. This build targets game 1.1.33502 and BepInEx 5.4.23.6. The optional Abyss Crest integration is for Muziyun's original 2.1.1 build.

- **Mod manager** — Install StarColor in your Silksong profile and launch the modded profile.
- **Manual ZIP** — Close the game. Extract the Nexus archive beside the game executable. The path should be `BepInEx/plugins/StarColor/StarColor.dll`. BepInEx is a separate install.
- Use a single installation per profile. If the editor warns about graphics support, try the launch option `-force-d3d11`.

## Try a setup

Open **F9 → Split/FX**. Pick one of 15 looks on the left. Try **R’lyeh** for green fins and tendrils, **The Key** for orbiting stars, **Masks** for a golden fan of blades, **Black Goat** for a branching crown, or **Nucleus** for a blazing core. Equip a full look to replace the split, attachments, phases and effects. Edits to the base color cards are preserved. **Outfit** changes the base shape while keeping your colors. **Hide** temporarily hides ornaments. **Reset FX** clears the outfit and split.

- **Mix** selects separate artwork for each wing, crown and eye. Adjust offsets, scale, rotation, depth and inertia. Each wing can have its own tint and span. **Follow** restores the outfit or phase shape.
- **Phases** has six states. Start with Rest, press Preview, then select Manifest or Judgment. Outside the preview the rightmost matching state wins. Three hits require actual contact. A boss defeat depends on the recognized encounter list. A phase can change shape, tint, eye opening, wing span, sigil, particles and the screen effect.
- **Omens** stacks ten effects. Mirror appears on the ground. Rift opens during a dash. Adjust combat fading, brightness and visibility protection for the hero and incoming attacks. Adaptive quality adjusts some particle and omen counts. Device quality stays local.
- **Details** gives each of the ten pieces its own four colors, surface, speed and glow. Individual settings can follow the hero. Preview idle, charge and impact without firing an attack.
- **Sigils** lets you layer an outer ring, inner ring and floor ring. Pick any of 13 designs for each. The floor ring vanishes during jumps and expands on landing.
- **Actions** adds movement trails and bursts for attacks and Silk Skills. Choose crystals, petals, embers, lightning or drops for each trigger.
- **Screen** sets a separate edge effect for idle, attacks, damage and speed. Only one plays at a time, with damage taking priority. Turn off Screen to hide the effects while keeping your choices.

## Edit the base palette

1. Enter a save and press **F9**. The game keeps running unless you pause it first. The panel temporarily blocks character controls. Drag the title to move it.
2. Under **Editor → Global**, choose **Aurora**. Select **Flame** on the Mix row, then drag the mix slider. Click Flame again to remove the second layer.
3. Choose **Attacks → Basic** and pick Frost. Open the attack selector again and choose **Dash → Violet**. Set **All Silk Skills → Gilded**. Each individual Silk Skill can override that choice.
4. Click a color chip. Adjust with the picker, RGB sliders or a six-digit hex value. Six colors adds two intermediate tones. Attack outlines can be automatic or explicit. The lower left button restores the inherited palette for a component.
5. Open **Options** for HUD and attack sync, low-health flames, full Silk glints and the hit pulse. **Cloak only** selects fabric by original hue. Use 0° for the standard red cloak. Similar colors may be included, and grayscale skins may have little to select.
6. Save the result in **Profiles**. Press **F9** again to close and save. Use the Dye switch to go back to the original colors without losing edits.

## Profiles, sharing and crests

- Save your current edits in **Profiles** before loading another look. Add, rename, duplicate, favorite, reorder or delete saved looks. Undo and redo cover up to 24 edits while the panel is open. Library and binding changes are separate.
- **Profiles → Copy code** exports editor colors, split, attachments, phases and effects. **Paste code** displays a summary before confirmation. **StarColor-3** codes travel between PC and Android. Earlier codes only change colors. Bindings, hotkeys, quality and game data stay local. Files export to `BepInEx/config/StarColor/`. Place an incoming file at `BepInEx/config/StarColor/Import.starcolor`.
- **Bindings** can pin a snapshot to a crest or skin. Crest bindings take precedence over skin bindings, followed by the global look. Click the skin name to cycle active Stitchwork packs. When that integration is absent, StarColor tries the hero texture name. Shared texture names can refer to several skins. Rebind after editing to update a snapshot.
- Supported skins use the game's character renderer. An external mod drawing its own model, projectile or effect may need an integration. The HUD icons inherit the Silk spool until edited. Special status effects and cooldowns retain their cues.
- With the supported **Abyss Crest** installed, eye colors and a shared binding for its three forms become available. If the crest requests the original normal-form appearance, that setting takes precedence.

Hotkey settings live in `BepInEx/config/local.silksong.starcolor.cfg`. Palettes are stored separately from game saves in `BepInEx/config/StarColor.pal` with the previous save in `.bak`. To remove the mod, use your manager or close the game and remove the manual StarColor plugin folder.

## 中文使用说明

按 **F9 → 分块特效**，左侧两列可装配十五套主题。新增拉莱耶之梦、万门之钥、千面神使、森之黑山羊和盲目痴愚。选整套会更新分块、部件、觉醒和神迹，保留已编辑的基础色卡。在右侧「装扮」里可以只换基础形态。「临时隐藏」保留设置，「重置特效」清空分块和装扮。

- **混搭** 可分别设置左右翼、冠环和神眼的造型、位置、大小、转角、层次和惯性。左右翼可独立调整颜色和翼展。选择「随套装」恢复与觉醒外形联动。
- **觉醒** 选「沉寂」，点击「预览此态」，再切到「显圣」或「神罚」观察区别。退出预览后，六种状态按条件自动切换，靠右的状态优先。三连击需要真实命中，首领击破依赖已知场景和首领对照表。
- **神迹** 支持十种效果叠加，镜界倒影只在地面出现，空间裂隙随冲刺出现。可调整亮度、战斗淡化、主角和危险保护。自适应档随帧间隔调整部分粒子和神迹数量。
- **细调** 可分别调整十个部件的四色、动态材质、流速与辉光，也可单独跟随角色。常态、蓄力和重击预览只改变装扮。
- **阵纹** 支持外环、内环和脚环叠加。每层都能从 13 种图案中任选，独立调节大小和浓度。脚环起跳时隐去，落地时扩散。
- **行动** 可为移动和攻击分别选择星晶、花羽、焰烬、雷光或水滴。普攻和丝技触发粒子，重击时增强。
- **全屏** 可为常态、攻击、受伤和高速移动分别选择呼吸、液态、波动、碎镜或疾流。优先显示受伤效果，同时只显示一层。关掉总开关会保留各场景的选择。

Windows x64 版需要 Mono、Direct3D 11 和 BepInEx 5。使用模组管理器时，在对应配置里安装并以模组模式启动。手动安装时先退出游戏，将 Nexus 版 ZIP 解压到游戏根目录，检查 `BepInEx/plugins/StarColor/StarColor.dll`。同一配置只安装一份。

1. 进入存档后按 **F9**。首次默认保留原色。点击左侧色卡启用调色，拖动左上标题移动面板。打开时会阻止角色操作，时间仍按游戏状态推进，在战斗中请先暂停。顶部语言按钮可在自动、中文和英文间切换。
2. 「组件细调」里选「总体 → 极光」，再点副材质「流焰」调整混合比例。再次点击可取消混合。点选色块后可使用取色器、RGB 滑杆或六位十六进制色值。六色模式增加两个过渡色。
3. 点「招式」选择分组，例如普攻选霜月、冲刺选紫霆、全部丝技选鎏金。单项丝技能继续覆盖，描边也可独立设置。图标默认跟随丝轴。左下角可恢复组件跟随关系。
4. 「配置开关」可分别控制血条和招式同步、残血流焰、满丝星光、受击脉冲。仅斗篷模式按原始色相筛选，原版红色选 0°。相近色也可能命中，灰度贴图的效果有限。
5. 「我的方案」保存配色和整套装扮，可新增、改名、复制、收藏、排序和删除。本次打开面板后可撤销、重做最近 24 次造型编辑。方案库和绑定操作单独保存。导入前先保存自己的修改。`StarColor-3` 方案与安卓版互通，旧分享码只替换配色。文件导入时放到 `BepInEx/config/StarColor/Import.starcolor`。设备档位、绑定、热键和游戏存档不随方案分享。
6. 「自动绑定」按纹章、皮肤、总体的顺序应用快照。点击皮肤名可轮换当前已启用的 Stitchwork 包。无法读取时尝试用角色图集名识别，共用图集名的皮肤可能共用绑定。修改方案后需重新绑定。再按 F9 收起并保存。

支持沿用原角色渲染器的换肤。第三方独立模型、投射物或自行绘制的特效可能需要单独接入。安装并识别 Muziyun 的深渊纹章 2.1.1 后，额外开放眼睛配色和三形态共用的纹章绑定。若深渊常态外观设为原版，将保留该外观。

配色保存在 `BepInEx/config/StarColor.pal`，上一次保存保留为 `.bak`。卸载时通过管理器移除，手动安装则在退出游戏后删除星之彩插件目录。无需修改游戏存档。

## Credits

Thanks to Team Cherry, the BepInEx team, the Silksong modding community and Muziyun. Abyss Crest and BepInEx are separate downloads. AI tools assisted with code, artwork, tests and documentation.

# StarColor · 星之彩

**F9 opens the live palette editor in a save.** Pick a palette for a skin, give your attacks a different finish and keep the HUD readable. The editor follows the game language for Chinese and uses English otherwise. Click the language button to cycle through Auto, 中文 and EN.

## Installation

Use the Windows x64 Mono game with Direct3D 11 and BepInEx 5. The live test used game 1.1.33502 and BepInEx 5.4.23.6. The optional Abyss Crest integration is for Muziyun's original 2.1.1 build.

- **Mod manager** — Install StarColor in your Silksong profile and launch the modded profile.
- **Manual ZIP** — Close the game. Extract the Nexus archive beside the game executable. The path should be `BepInEx/plugins/StarColor/StarColor.dll`. BepInEx is a separate install.
- Use a single installation per profile. If the editor warns about graphics support, try the launch option `-force-d3d11`.

## Try a setup

**F9 → Split/FX** includes four outfits below Astral. Eclipse pairs a fiery crown with rising gold wings. Tempest combines ice blades with two crossed orbits. Undertow drapes jade fins over violet thorns. Rose Rite scatters petals from butterfly wings. Each outfit replaces your current split, piece settings and particle selection, while keeping edits to the underlying color cards. Use **Aura & Wings → Form** to change the silhouette and motion alone.

**F9 → Split/FX → Astral → Equip set** selects the Aurora card and equips Six Wings, Crown, Oracle Eye, Astral Rift and a background sigil. This replaces the current FX combination and turns off split rendering. To keep your colors, split and particles, toggle individual pieces in **Aura & Wings**. You can layer ripples, flames, lightning, crystals, drifting petals and snapshots of your current skin. With action response on, double jump to unfold the wings or charge to open the eye. These visual settings apply across palettes and are stored locally, outside share codes and profile slots.

In **Split/FX → Details**, choose Wings, Crown, Oracle Eye, Rift or Sigil. Set four colors with the picker or a preset, then select a surface, speed and glow. Each control can follow the hero separately. Idle, Charge and Impact preview only the ornament. The seal opens during charge. A confirmed charged slash contracts the pupil and sends the sigil outwards. Pick one of four patterns in **Sigils** and adjust its size and opacity.

1. Enter a save and press **F9**. The game keeps running unless you pause it first. The panel temporarily blocks character controls. Drag the title to move it.
2. Under **Editor → Global**, choose **Aurora**. Select **Flame** on the Mix row, then drag the mix slider. Click Flame again to remove the second layer.
3. Choose **Attacks → Basic** and pick Frost. Open the attack selector again and choose **Dash → Violet**. Set **All Silk Skills → Gilded**. Each individual Silk Skill can override that choice.
4. Click a color chip. Adjust with the picker, RGB sliders or a six-digit hex value. Six colors adds two intermediate tones. Attack outlines can be automatic or explicit. The lower left button restores the inherited palette for a component.
5. Open **Options** for HUD and attack sync, low-health flames, full Silk glints and the hit pulse. **Cloak only** selects fabric by original hue. Use 0° for the standard red cloak. Similar colors may be included, and grayscale skins may have little to select.
6. Save the result in **Profiles**. Press **F9** again to close and save. Use the Dye switch to go back to the original colors without losing edits.

## Profiles, sharing and crests

- Each global preset remembers its edits. The four profile slots save independent copies. Loading or importing replaces the editor palette for that preset. Save your current edits in a slot before replacing them.
- **Profiles → Copy code** copies one palette. **Paste code** previews it before you confirm. Exported files go to `BepInEx/config/StarColor/`. For file import, place the file at `BepInEx/config/StarColor/Import.starcolor`. Shares contain component colors, materials and options. They exclude saves, hotkeys and crest bindings.
- **Crests** can follow the global palette, keep original colors or use a snapshot. Pin the current editor palette or copy a profile into a crest. The Editor and Options tabs preview your edits. Pin again to update a snapshot. A custom crest can be selected while equipped.
- Supported skins use the game's character renderer. An external mod drawing its own model, projectile or effect may need an integration. The HUD icons inherit the Silk spool until edited. Special status effects and cooldowns retain their cues.
- With the supported **Abyss Crest** installed, eye colors and a shared binding for its three forms become available. If the crest requests the original normal-form appearance, that setting takes precedence.

Hotkey settings live in `BepInEx/config/local.silksong.starcolor.cfg`. Palettes are stored separately from game saves in `BepInEx/config/StarColor.pal` with the previous save in `.bak`. To remove the mod, use your manager or close the game and remove the manual StarColor plugin folder.

## 中文使用说明

**F9 → 分块特效** 左侧有四套主题。日蚀圣裁向上收拢金翼，霜雷天罚让双环沿冰刃交错旋转，冥海挽歌让翡翠翼尖在紫色荆棘间起伏，绯樱神祭从蝶翼洒落花瓣。点击主题会替换当前分块、部件配色、材质和粒子，保留各张基础色卡上的编辑。只想换轮廓和动作时，请用 **特效与装扮 → 形态**。

**F9 → 分块特效 → 星渊 → 一键显现** 会选择「极光」色卡，关闭分块，换上六翼、古神光环、神眼、星河裂隙与阵纹。要保留当前配色、分块和粒子，请在「特效与装扮」中逐件开启。水滴涟漪、流焰、电弧、冰晶、花瓣和随当前皮肤变化的残影可叠加。打开动作联动后，二段跳展翼，蓄力或施法睁眼。装扮和分块设置全局共用，独立保存在本机，不随方案位或分享码切换。

**分块特效 → 部件细调** 下可分别开关和调节六翼、光环、神眼、拖尾与阵纹。点击色卡或调整暗部、主色、流光、星芒即可单独配色。颜色、动态材质、流速、辉光均可独立跟随角色。常态、蓄力和重击预览只改变装扮。待机显示星印，蓄力开眼，游戏确认释放蓄力斩时收瞳、展翼、阵纹扩散。**背景阵纹** 下可选择四种阵纹、调整大小和浓度。

Windows x64 版需要 Mono、Direct3D 11 和 BepInEx 5。使用模组管理器时，在对应配置里安装并以模组模式启动。手动安装时先退出游戏，将 Nexus 版 ZIP 解压到游戏根目录，检查 `BepInEx/plugins/StarColor/StarColor.dll`。同一配置只安装一份。

1. 进入存档后按 **F9**。首次默认保留原色。点击左侧色卡启用调色，拖动左上标题移动面板。打开时会阻止角色操作，时间仍按游戏状态推进，在战斗中请先暂停。顶部语言按钮可在自动、中文和英文间切换。
2. 「组件细调」里选「总体 → 极光」，再点副材质「流焰」调整混合比例。再次点击可取消混合。点选色块后可使用取色器、RGB 滑杆或六位十六进制色值。六色模式增加两个过渡色。
3. 点「招式」选择分组，例如普攻选霜月、冲刺选紫霆、全部丝技选鎏金。单项丝技能继续覆盖，描边也可独立设置。图标默认跟随丝轴。左下角可恢复组件跟随关系。
4. 「配置开关」可分别控制血条和招式同步、残血流焰、满丝星光、受击脉冲。仅斗篷模式按原始色相筛选，原版红色选 0°。相近色也可能命中，灰度贴图的效果有限。
5. 「我的方案」可保存四份完整快照，支持分享码和文件导入导出。确认导入会覆盖对应预设的编辑内容，建议先存到空位。文件导入时放到 `BepInEx/config/StarColor/Import.starcolor`。分享内容不含存档、热键和纹章绑定。
6. 「纹章绑定」可跟随总体、保留原色、绑定当前编辑或从方案复制。编辑页与开关页预览当前编辑，退出后恢复已绑定的快照。想更新快照，需要重新绑定。再按 F9 收起并保存。

支持沿用原角色渲染器的换肤。第三方独立模型、投射物或自行绘制的特效可能需要单独接入。安装并识别 Muziyun 的深渊纹章 2.1.1 后，额外开放眼睛配色和三形态共用的纹章绑定。若深渊常态外观设为原版，将保留该外观。

配色保存在 `BepInEx/config/StarColor.pal`，上一次保存保留为 `.bak`。卸载时通过管理器移除，手动安装则在退出游戏后删除星之彩插件目录。无需修改游戏存档。

## Credits

Thanks to Team Cherry, the BepInEx team, the Silksong modding community and Muziyun. Abyss Crest and BepInEx are separate downloads. AI tools assisted with code, tests and documentation.

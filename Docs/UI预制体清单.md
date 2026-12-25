# UI 预制体清单与修改入口

本次将运行时创建控件的界面改为真实 UI 预制体。位置、尺寸、锚点、字体、字号、背景图和普通颜色都保存在预制体中；运行时代码只绑定事件、填入任务/收藏资料以及更新交互状态。

## 原来由代码生成或强制排版的界面

| 界面 | 原控制脚本 | 现在直接编辑的预制体 |
| --- | --- | --- |
| 第一关顶部提示、拼图入口、九宫格修砖、修复完成页、耕民/耕具标签 | `LevelBase.cs`、`FarmingPuzzle.cs` | `Assets/Project/Resources/UI/FarmingLevelUI.prefab` |
| 第二关顶部提示、拼图入口、九宫格修砖、修复完成页、厨人/器物/饭店标签 | `LevelBase.cs`、`CookingPuzzle.cs` | `Assets/Project/Resources/UI/CookingLevelUI.prefab` |
| 食器用途配对：器物卡、位置卡、提示和返回 | `CookingPuzzle.cs` | `Assets/Project/Resources/UI/CookingMatching.prefab` |
| 手机方向键和交互键 | `CookingPuzzle.cs` | `Assets/Project/Resources/UI/CookingTouchControls.prefab` |
| 入场视频画面、失败提示、重试和返回选关 | `LevelVideoEntrance.cs` | `Assets/Project/Resources/UI/VideoEntrance.prefab` |
| 重新开始游戏确认窗口 | `IndexMainMenu.cs` | `Assets/Project/Resources/UI/NewGameConfirmation.prefab` |
| 通关收藏奖励：提示、滚动列表、卡片模板 | `BrickRewardView.cs` | `Assets/Project/Resources/BrickRewardView.prefab` |
| 奖励列表单张卡片的图片、名称、宽度 | `BrickRewardView.cs` | `Assets/Project/Resources/UI/RewardCard.prefab` |
| F8 调试入口、关卡解锁窗口和按钮 | `DebugUnlockPanel.cs` | `Assets/Project/Resources/DebugUnlockPanel.prefab` |
| 第一关任务列表（原本会被 `LevelBase` 在运行时重设排版） | `LevelBase.cs` 的原 `ConfigureTaskPanel` | `Assets/Project/Resources/UI/Level1TaskPanel.prefab` |
| 第二关任务列表（原本会被 `LevelBase` 在运行时重设排版） | 同上 | `Assets/Project/Resources/UI/Level2TaskPanel.prefab` |

`FarmingLevelUI` 与 `CookingLevelUI` 内嵌各自关卡的布局；第二关又嵌套配对和触屏预制体。两关 UI 已接到 `Assets/Project/Prefabs/Level1.prefab` 和 `Level2.prefab`，运行时优先使用这些预制体实例，不再创建第二套界面。

## 怎么修改

1. 在 Project 搜索上表中的预制体名称，双击进入 Prefab Mode。也可使用菜单 **Tools → 尘封砖语 → UI → 定位预制体文件夹**。
2. 展开控件层级，直接改 `Rect Transform`、`Text`、`Image`、`Button` 等组件。
3. 拼图面板位于 `BrickRestoration`。编辑时可暂时打开它；`ArrangeFragments` 是拼图页，`RestoredBrick` 是完成页。保存前可关闭面板；进入关卡时脚本也会关闭它。
4. 第二关的 `器物配对` 和 `移动端操作` 默认隐藏，编辑时临时打开。触屏方向在各按钮的 `CookingTouchMove.direction` 中配置，运行时只补上玩家引用。
5. 奖励卡片改 `RewardCard.prefab`；父列表中的 `奖励卡片模板` 是其嵌套实例。条目间距由 `HorizontalLayoutGroup` 控制，宽度由卡片 `LayoutElement` 控制，脚本不再计算并覆盖。
6. 世界标签跟随 NPC 的屏幕位置属于正常逻辑。偏移量改 `LevelUIView.worldLabelOffset`，文本尺寸和字号改各自标签组件。
7. 图片选中/缺片、配对选中、调试解锁状态的颜色，在对应 View 组件的颜色字段修改。
8. 如果某个场景/关卡实例对 UI 留有 Override，实例会优先使用自己的 Override；需要全局同步时检查并清除对应 Override。

## 已经可以在编辑器修改的界面

这些不是本次新增的运行时生成界面，仍沿用原有资源：

- `Assets/Project/Prefabs/RecordUI.prefab`：画像砖录、砖画详情与大图查看；列表从已有模板实例化。
- `Assets/Project/Resources/CompanionJournal.prefab`：伙伴列表、详情与对话回顾；列表从已有模板实例化。
- `Assets/Project/Resources/IndexPrologue.prefab`：入画序章。
- `Assets/Project/Prefabs/Canvas.prefab` 及关卡中的对话 Canvas：对话文本、选项与已有菜单。
- `Assets/Project/Scenes/Index.unity`：主页、设置等原有场景 UI；新增游戏确认框已单独拆成预制体。
- `PlayerNameWindow`、选关页等已有场景控件继续在原场景/预制体编辑。

动态任务内容、拼图图片顺序、锁定状态、视频宽高比，以及安全区适配仍由代码管理；这些不会重新创建静态控件，也不会覆盖普通排版。重复数据列表仍会克隆已编辑的卡片模板，这是正常的数据展示流程。

## 验证和备份

- 编辑器菜单：**Tools → 尘封砖语 → UI → 验证可编辑预制体**。
- 检查记录：`Artifacts/EditableUI/validation.txt`。
- 界面渲染：`Artifacts/EditableUI/Previews/`。
- 本次修改前的资源备份：`Artifacts/EditableUI/Before/`。
- 工具不会在启动或脚本编译时自动重建 UI，不会悄悄覆盖美术修改。


## 后续补齐：四处运行时组件兼容逻辑

四处运行时补挂已全部移除。使用现有控件和预制体，没有再增加新的界面预制体。

| 位置 | 处理结果 | 修改入口 |
| --- | --- | --- |
| `IndexMainMenu` 伙伴头像 | Button 已在场景中预置；运行时只绑定打开资料页的回调，不再设置射线、目标图片或过渡样式 | `Index.unity` → `UIMainview/CharacterLayer/Companions` 下各伙伴头像的 Button 和 Image |
| `LevelRecordItem` 砖画条目 | 使用条目模板已有 Button；重复绑定只替换自身的回调，保留其他监听和持久事件；不再覆盖高亮或射线配置 | `RecordUI.prefab` → `Panel/Scroll View/Viewport/Content/RecordItemTemplate` |
| `SwitchSceneOnFrame` 选关返回 | Canvas 和 GraphicRaycaster 已预置，独立排序初始值为 250；运行时不再增添组件或重设排序 | `Select.unity` → `BackButton` 的 Canvas、GraphicRaycaster |
| `LevelBase.HideLegacyOverlay` 旧对话提示 | 两关的提示对象已补齐 CanvasGroup；运行时只控制显隐与输入阻挡 | `Level1.prefab` / `Level2.prefab` → `DialogueCanvas/InteractionHint` |

后续验证入口：**Tools → 尘封砖语 → UI → 验证预置交互组件**。验证记录保存在 `Artifacts/EditableUI/Components/validation.txt`，本阶段资源与脚本备份保存在 `Artifacts/EditableUI/Components/Before/`。这套工具只在明确执行菜单时处理，不会在项目启动或编译时自动补挂组件。

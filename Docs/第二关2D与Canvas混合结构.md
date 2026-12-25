# 第二关：原生俯视角 2D 探索 + Canvas 弹窗

入口为构建列表启用的 `Assets/Project/Scenes/Reforged/Level2.unity`，引用 `Assets/Project/Prefabs/Reforged/Level2.prefab`。

## 场景结构

`第二关_原生2D场景` 是普通 Transform 层级，包含背景、两位庖厨、案板、原生主角、实体障碍、调查点和正交相机。场景对象使用 SpriteRenderer，调查点名称使用 TextMesh。名称只在靠近时显示。

主角使用动态 Rigidbody2D、零重力、冻结旋转、连续碰撞检测，以及独立的脚底 BoxCollider2D。`ReforgeKitchenMotor` 直接设置刚体速度，读取 WASD、方向键和触屏方向按钮，不再用 UI 坐标、UI 寻路区域或 Image 带动角色。

墙体、灶台、三张宴桌、储物架、舞台、庖厨案板、庖厨脚下和陶罐竹筐都有非 Trigger 的 BoxCollider2D。调查点点击范围是独立 Trigger，不阻挡行走。场景第 30 层用于实体障碍，第 29 层用于主角，第 28 层用于调查点。物理查询排除 Trigger 和玩家自身。

点击空地或物件时，依据物理碰撞体查询可走位置并规划路线；手动方向输入会取消路线。E 与 Canvas 的交互按钮统一查找最近调查点。相机负责渲染场景，Canvas 只负责 HUD、对话、机关、手记、地图、暂停和修复等界面。打开弹窗、测试台、失去焦点或暂停时停止移动与待执行的到达交互。

旧的 `全屏世界视口` 留在预制体中作为旧版备份，默认停用，第二关运行时不再构建该 UI 地图。`ReforgeWalker` 对第二关仅提供既有调用接口，其位置、前往和瞬移均转给原生控制器。其余关卡沿用原实现。

## 编辑方式

安装菜单：`Tools/尘封砖语/第二关/安装原生2D探索与碰撞`。

安装结果保存在现有第二关预制体中。调整障碍时直接移动或缩放带 `_Collider2D` 名称的物体，或编辑 BoxCollider2D 的 Size。调整交互位置时修改对应站立点和 Trigger；调整主角出生点使用根节点 ReforgeGame 的 Player Start，单位仍为原地图的像素坐标（向下为负）。编辑后保存预制体即可，不需要重装。

原生相机与角色使用每 100 地图像素对应 1 世界单位。地图大小 19.2×10.8 世界单位。第 30、29、28 层在本关用于上述用途。

## 地面和上方基底

`Resources/Reforge/Art/kitchen-stone.png` 保留原尺寸、透明通道与 .meta/GUID，用第一关现有图片中的空白土地纹理进行局部像素合成。地面与上方浅色空白基底统一为浅赭色细颗粒，深色轮廓和饱和赭红色区域受到保护，建筑、器物与桌案的几何布局不变。

原图片和原预制体备份放在 `Artifacts/Level2Native/Before/`。对比图为 `base-unified-before-after.png`（左旧右新）；合成脚本也存放在该目录。图像处理使用现有素材，不调用图像生成服务。

## 验证

运行时与编辑器代码使用项目现有 Unity 2022.3 编译参数验证。

物理验证菜单（播放模式执行）：`Tools/尘封砖语/第二关/验证原生移动与碰撞（不存档）`。它在独立 PhysicsScene2D 中检查原生主角、实体碰撞体、七个调查点的可达性、自由移动、桌案阻挡、墙体阻挡和弹窗停止移动，并保存原生相机预览。检查不使用正式玩家存档。报告与截图输出至 `Artifacts/Level2Native/`。

本次隔离播放模式验证已通过：14 个实体障碍、七个调查点的真实刚体行走与到达回调、桌案及墙体阻挡，以及九个 Canvas 面板的打开、移动锁定和关闭恢复。记录见 verification.txt。

## 角色走路颤动修复

原控制器每个渲染帧比较 Rigidbody2D.position 是否改变来判断行走状态。渲染帧率高于 50Hz 的物理步频时，部分渲染帧没有新的物理位移，错误地切回待机精灵，形成走路/待机反复闪切。

现改为依据刚体实际速度判断行走和朝向，动画使用独立的连续计时，仅在待机/行走状态真正切换时重置，保留 Rigidbody2D 插值。现有 16 张待机与走路精灵均为 320×400，验证中角色缩放和脚底锚点在切帧时保持稳定。

隔离播放模式通过了 30、60、120、240 FPS 的多渲染帧/无物理更新回归检查，以及停止进入待机、插值保持、原有碰撞、七个调查点实际到达和 Canvas 弹窗检查。记录在 `Artifacts/Level2Native/WalkingFix/`。

## 庖厨切菜动画

两位庖厨已分别接入 Animator，使用项目已有 `Art/Characters/Actions/切菜/Start.anim` 的 12 帧时间点与 12 FPS、一秒循环设置。为避免原动画的整幅纸底和桌案遮住场景，动画图像仅裁出两位庖厨、去除外围纸底，保存为 `Resources/Reforge/ChefAnimations/left_01…12.png` 与 `right_01…12.png`。原始动画与序列不修改。

`LeftChef.controller` 和 `RightChef.controller` 各自驱动一个 SpriteRenderer。角色位置、缩放和脚底不参与动画；原有案板及实体 Collider2D 保留。打开 Canvas 弹窗时暂停两位庖厨的 Animator，关闭后继续。主角尺寸未因接入庖厨动画而调整。

验证包括两位庖厨各 12 帧的实际 Animator 播放与循环、固定 Transform、弹窗暂停/恢复，以及主角多帧率行走、七个调查点的刚体到达和现有 Canvas 弹窗。结果和两张相位不同的场景截图位于 `Artifacts/Level2Native/ChefAnimation/`。

主角尺寸核对：五关的 UI 主角部件预制体均为 135×180、Local Scale 为 1。第二关实际启用的是原生主角，其 Sprite Size 为 1.35×1.8（每 100 像素对应 1 世界单位），与默认尺寸等价。屏幕适配和相机仍可能造成观感差异，本次未统一各关相机。

## 当前版本：替换为用户指定的 V3 完整八帧

当前启用的是 `output/animation/paochu-chopping-v3-transparent/paochu-transparent-8frames/frames/` 中的 8 张完整透明 PNG，逐文件复制至 `Resources/Reforge/ChefAnimations/V3/`，像素内容未修改。

`庖厨切菜_完整8帧` 使用一个 SpriteRenderer 与 Animator 同步播放两位庖厨、案板、桌腿、盘子及掉落食材。旧的两位庖厨和案板显示节点停用，其独立碰撞体仍启用。新动画以原案板的宽度、水平中心和上沿定位，保持场景站立点及交互位置。

播放间隔为 120、140、80、120、140、140、140、120 毫秒，一秒循环。Unity 精灵轨道在最后一帧增加保持键，避免自动末帧延长改变周期。打开 Canvas 弹窗时暂停，关闭后继续。

当前控制器为 `PaochuChoppingV3.controller`。上文所述两组 12 帧分拆动画仅为旧版记录，不再用于当前场景显示。

检查已通过：8 帧原文件哈希一致、全部动画帧与原时长、固定 Transform、14 个实体 Collider2D、七个调查点实际到达、主角多帧率行走和 Canvas 弹窗。报告与场景截图见 `Artifacts/Level2Native/ChefV3/`。

## 灶台入口交互范围修复

灶台现在按实体 Collider2D 的边缘距离判断 E 交互，炉体与烟囱均纳入点击区域。靠近时点击直接打开烟道；远处点击仍先走到原来的安全站立点，再打开。场景碰撞不变。

已实际检查灶台前方、右前方、右侧和左前方四处可站立位置；三个炉体/烟囱点击点；远处点击自动前往后打开；弹窗拦截；14 个实体障碍与完整移动/弹窗回归。记录见 Artifacts/Level2Native/StoveInteraction/。

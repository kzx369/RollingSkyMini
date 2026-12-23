# RollingSkyMini

一个基于 **Unity 2022.3** 制作的《滚动的天空（Rolling Sky）》风格 3D 无限跑酷小游戏。所有材质、8 种赛道预制体、UI 与音效均内置于工程中，无需额外音频/美术资源包，打开即玩。

## 核心玩法与特性

- **双操作手感**（`PlayerController`）
  - 默认 `SmoothDragAndKeys` 模式：支持 **鼠标左键按住左右拖拽**（反向拖拽即时响应）与 **键盘 `A`/`D` 或方向键** 连续平滑横移。
  - 可在 Inspector 中切换为 `LaneSwitch` 五道分道切换模式。
  - 内置 **土狼时间（0.12s）**、**跳跃缓冲（0.12s）** 与下落重力加倍，跳跃手感干脆。
- **无限动态赛道与对象池复用**（`TrackGenerator` / `TrackChunk`）
  - 前方自动拼接生成赛道，后方自动回收并重置机关状态（`IChunkResettable`），减少 GC 卡顿。
  - 内置 8 种预制赛道段（`Assets/Prefabs/Chunks/`）：
    - `Chunk_00_SafeStart`：安全起步段
    - `Chunk_01_SlalomPillars`：绕桩障碍柱
    - `Chunk_02_JumpGap`：断层跳跃段
    - `Chunk_03_MovingGates`：左右往复移动挡板（`ObstacleHazard`）
    - `Chunk_04_NarrowBridge`：窄桥挑战段
    - `Chunk_05_FragilePath`：踩踏后短暂抖动并坍塌掉落的脆砖（`FallingTile`）
    - `Chunk_06_DoubleJumpRamp`：黄色弹跳板连跳段（`JumpPad`）
    - `Chunk_07_SplitLanes`：分岔路径段
- **进度与动态氛围**（`GameManager` / `CameraFollow`）
  - 推进速度随时间从 `10.5` 逐步提升至 `18.5`，沿途可收集悬浮钻石（`CollectibleGem`）。
  - 每前进 `120 m` 平滑切换天空与雾效主题配色（4 套配色循环），通过 `PlayerPrefs` 本地保存最高距离纪录。
  - 第三人称平滑跟拍视角，支持撞击碎裂粒子与微震屏反馈。
- **纯代码合成音效与节拍**（`SimpleSynthAudio`）
  - 运行时通过 `AudioClip.Create` 合成跳跃、弹跳板、收集钻石、撞击音效以及 `128 BPM` 电子节拍，无需导入外部音频文件。
- **编辑器一键重建场景**（`RollingSkySceneSetup`）
  - 支持在 Unity 编辑器菜单栏一键重建材质、赛道预制体与 `MainGame` 场景。

## 操作说明

| 操作 | 按键 / 方式 |
| :--- | :--- |
| 开始游戏 | `Space` / `Enter` 或点击界面开始按钮 |
| 左右移动 | `A` / `D`、`←` / `→` 或鼠标左键按住左右拖动 |
| 跳跃 | `Space` / `W` / `↑` |
| 快速重开 | 游戏中或结算界面按 `R`（结算界面也可按 `Space` / `Enter`） |

## 环境与运行方式

- **Unity 版本**：`2022.3.62f3c1`（见 `ProjectSettings/ProjectVersion.txt`）
- **运行步骤**：
  1. 使用 Unity Hub 打开项目根目录。
  2. 打开场景 `Assets/Scenes/MainGame.unity`，点击 **Play** 即可开始试玩。
  3. 如需重新生成默认材质、预制体和场景，可在顶部菜单点击 `RollingSky -> Rebuild MainGame Scene & Prefabs`。

## 目录结构

```text
Assets/
├── Editor/
│   └── RollingSkySceneSetup.cs       # 一键生成材质、赛道预制体与 MainGame 场景
├── Materials/                        # 小球、地板、障碍、弹跳板、脆砖、钻石、拖尾材质
├── Prefabs/Chunks/                   # 8 种赛道预制体片段
├── Scenes/
│   └── MainGame.unity                # 主游戏场景
└── Scripts/
    ├── GameManager.cs                # 状态机、HUD、最高纪录与天空主题渐变
    ├── PlayerController.cs           # 横向拖拽/按键、跳跃调优、落地检测与碰撞
    ├── TrackGenerator.cs             # 赛道无限拼接与对象池回收
    ├── TrackChunk.cs                 # 赛道段长度定义与元素重置接口
    ├── CameraFollow.cs               # 第三人称平滑跟拍与震屏
    ├── Audio/
    │   └── SimpleSynthAudio.cs       # 程序化合成音效与节拍
    ├── Collectibles/
    │   └── CollectibleGem.cs         # 旋转钻石收集
    └── Obstacles/
        ├── FallingTile.cs            # 踩踏后抖动坍塌的脆砖
        ├── JumpPad.cs                # 高弹跳跳板
        └── ObstacleHazard.cs         # 静态/左右巡逻障碍物
```

[한국어](../../docs/experiments/SCENE04_CUSTOM_BACKGROUND_TEST.md) · [English](../../docs-en/experiments/SCENE04_CUSTOM_BACKGROUND_TEST.md) · [日本語](../../docs-ja/experiments/SCENE04_CUSTOM_BACKGROUND_TEST.md) · [简体中文](SCENE04_CUSTOM_BACKGROUND_TEST.md)

> 本文档为韩语原版的翻译。

# scene_04 背景精灵按名称匹配替换实验（实测，2026-11-14）

本实验用于验证将 `scene_04` 背景中的精灵替换为**同名 PNG** 后，在游戏中是否能正常显示。
结果为成功，实验代码在实测后已回退（提交记录保留在 `feature/scene04-custom-background` 分支）。

## 1. 目的

- 验证最简单的自定义背景方案（A 方案：精灵名称 → PNG 替换）是否能在实际游戏中正常运行
- 验证跟随原始 PPU 与 pivot 时，是否能够保持世界尺寸和基准点不变
- 验证查找场景根节点的方法（`Resources.FindObjectsOfTypeAll<SceneSubControl>()`）是否能实际捕获到目标

## 2. 方法

- 目标场景：官方曲目的 `scene_04`（排除自定义谱面，仅在 `ShouldApplyExperimentChart == false` 时生效）
- 注入时机：`GameMusicScene.InitSceneObject(name, isActive)` Postfix
- 输入文件夹：`{游戏根目录}\skin test\custom_background\`
  - 文件名必须与原始精灵名称一致。例如：`s04_building_b1.png`
  - 放入的文件：`s04_building_a1`、`a2`、`a3`、`b1`、`c1`、`c2`、`c3`（7 个 PNG，宽 120~167px，高 163~775px）
- 替换规则
  - 若存在与原始精灵同名的 PNG 则替换；若不存在则保留原始精灵。
  - PPU = 原始 PPU × 新宽度 ÷ 原始宽度。因此横向宽度（世界尺寸）与原版一致，纵向则遵循 PNG 纵横比。
  - pivot = 原始 pivot ÷ 原始 rect 尺寸（归一化）。
  - 同一 PNG 仅读取一次并缓存。
- 确认方式：单行日志输出与画面肉眼确认

## 3. 实测结果

日志（`MelonLoader/Latest.log`，13:28:01）：

```
[SceneBackgroundSwap] scene_04: 씬 루트 2개, PNG로 교체 332개 (SpriteRenderer 전체 660개):
  s04_building_b1x128, s04_building_a2x24, s04_building_a1x72,
  s04_building_c1x28, s04_building_c2x56, s04_building_c3x24
```

| 项目 | 值 |
| --- | --- |
| 场景根节点数量 | 2（推测为本次加载的根节点与之前残留的根节点，未核查加载次数） |
| `SpriteRenderer` 总数 | 660（2 个根节点 × 330） |
| 替换为 PNG 的数量 | 332（2 个根节点 × 166） |
| 每个根节点的替换数 | b1 64, a1 36, c2 28, c1 14, c3 12, a2 12 |
| `[ERROR]` 行数 | 0 |

- 每个根节点的替换数与场景调查文档（[CUSTOM_BACKGROUND_OTHER_SCENES.md](CUSTOM_BACKGROUND_OTHER_SCENES.md)）中的精灵数量一致：`s04_building_b1` 64、`a1` 36、`c2` 28、`c1` 14、`c3` 12、`a2` 12。
- 未测量执行前后的耗时。
- 肉眼确认：替换后的建筑以原本大小显示在原位。用户确认“正确贴上去了”。

## 4. 结论

- A 方案（按名称匹配替换为 PNG）在 `scene_04` 上可正常工作。
- 场景根节点可通过 `FindObjectsOfTypeAll<SceneSubControl>()` + 名称比对捕获。之前加载留下的根节点也会被一并抓到，但由于已替换过的精灵名称为空，因此不会重复替换两次。
- 即使 PNG 分辨率小于原版，通过 PPU 补偿也能保持世界尺寸不变。

## 5. 失败与绕过记录（同次实验中）

- **隐藏（`enabled = false`）**：日志显示成功，但并非预期效果。
- **着色（`color`）与描边（放在背后的放大子节点）**：功能上可行，但在视觉确认阶段回退了。
- **名称部分匹配 `building`**：误匹配到了猫咪剪影 `s04_building_b4`。即使游戏内名称包含 `building`，实际图像也未必是建筑。部分匹配会导致误判，使用精确名称列表更安全。

## 6. 局限与后续步骤

- 仅对官方曲目启用，尚未提供通过自定义谱面（`info.txt` 选项）开启的方式。
- 若 PNG 分辨率低于原版，清晰度可能会下降，目前尚未制定图像分辨率标准。
- 由于会残留多个场景根节点，重复加载时每次都会扫描旧根节点；根节点增多后开销可能变大。
- 尚未验证 `scene_04` `_christmas` 版本以及其他场景（`01`~`12`）。

## 相关文件

- 实验代码：位于提交 `e8af072`（分支 `feature/scene04-custom-background`），由于随后的回退提交，目前已不在 `main` 分支中。

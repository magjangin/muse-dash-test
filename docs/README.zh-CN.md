[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> 本文档为韩语原版的翻译。

# 📚 文档目录 (Docs Index)

`muse-dash-custom-chart` 文档根据阅读目的分为以下 7 个文件夹（包含 `archive/` 过往审查归档）。
如果是初次阅读，建议按 **getting-started → architecture → guides** 的顺序阅读。

---

## 🚪 getting-started/ — 入门必读

| 文档 | 内容 |
| --- | --- |
| [MODDING_MINDSET.zh-CN.md](getting-started/MODDING_MINDSET.zh-CN.md) | 模组开发真正重要的事（不是语法，而是探索与解决问题） |
| [ANALOGIES.zh-CN.md](getting-started/ANALOGIES.zh-CN.md) | 用比喻理解模组结构 |
| [MODDING.zh-CN.md](getting-started/MODDING.zh-CN.md) | 实验模组完整指南（构建与联动基础） |

## 🏛️ architecture/ — 系统架构与代码地图

| 文档 | 内容 |
| --- | --- |
| [ARCHITECTURE.zh-CN.md](architecture/ARCHITECTURE.zh-CN.md) | 维护地图与阅读起点 |
| [MOD_SYSTEM_BLUEPRINT.zh-CN.md](architecture/MOD_SYSTEM_BLUEPRINT.zh-CN.md) | 综合系统设计图与技术规格书 |
| [CODE_REFERENCE.zh-CN.md](architecture/CODE_REFERENCE.zh-CN.md) | 按 C# 文件划分的职责、类与流程参考 |
| [HANDOVER_NOTES.zh-CN.md](architecture/HANDOVER_NOTES.zh-CN.md) | 详细设计意图、实测记录与死胡同（Dead Ends）汇总 |
| [CAST_AND_CUSTOM_TAG_GUIDE.zh-CN.md](architecture/CAST_AND_CUSTOM_TAG_GUIDE.zh-CN.md) | 通用包装器模式与自定义标签动态注入结构 |
| [SPINE_STRUCTURE.zh-CN.md](architecture/SPINE_STRUCTURE.zh-CN.md) | 游戏全量 Spine 资源与骨骼结构地图（共 909 个）、动作契约、PMA 与 ½ 坐标实测、对续作的启示、`tools/spine/` 用法 |
| [AUDIT_2026-11-14.zh-CN.md](architecture/AUDIT_2026-11-14.zh-CN.md) | 稳定化与全面审查（第 1~25 次）累积记录 |

## 📦 archive/ — 过往审查快照（归档保留，韩文）

| 文档 | 内容 |
| --- | --- |
| [PERFORMANCE_REVIEW_2026-09-20.md](archive/PERFORMANCE_REVIEW_2026-09-20.md) | 全部追踪文件性能检索、瓶颈候选、运行依据与验证结果（文末含后续处理状态表） |
| [PERFORMANCE_REVIEW_2026-10-25.md](archive/PERFORMANCE_REVIEW_2026-10-25.md) | 后续审查：确认前 7 项问题已解决，以及关闭功能的常驻输入 Hook、未使用场景追踪器等新候选 |
| [CODE_REVIEW_2026-11-10.md](archive/CODE_REVIEW_2026-11-10.md) | 代码审查：准备面板查找饥饿 bug、BGM 源引用对比、死去的 `GameBindings` 常量清理、缩写纠偏误报等已修复与保留项 |
| [PERFORMANCE_REVIEW_2026-09-20_FILES.md](archive/PERFORMANCE_REVIEW_2026-09-20_FILES.md) | 上述审查的文件列表快照（基于基准提交时点，后续已删除或移动的文件以反引号标注） |

## 🛠️ guides/ — 制作、配置与运维指南

| 文档 | 内容 |
| --- | --- |
| [CUSTOM_CHART_GUIDE.zh-CN.md](guides/CUSTOM_CHART_GUIDE.zh-CN.md) | 自制曲目/谱面/音源/BGA 制作及文件夹结构 |
| [BMS_PARSING.zh-CN.md](guides/BMS_PARSING.zh-CN.md) | BMS 解析/映射规则与单元格代码规范 |
| [NOTE_REFERENCE.zh-CN.md](guides/NOTE_REFERENCE.zh-CN.md) | **音符词典（表）** — NoteType、UID 系列、`yy` 代码、预制体名称、Boss 动作编号 |
| [GIMMICK_NOTES.zh-CN.md](guides/GIMMICK_NOTES.zh-CN.md) | **机制音符词典** — 画面演出、隐藏、停止、自动打击、问答等 45 种按编号划分的演出与 BMS 编写规则 |
| [SCENE_CHANGE_NOTES.zh-CN.md](guides/SCENE_CHANGE_NOTES.zh-CN.md) | 在曲目中途切换背景的 `0004yy` 音符写法与 `ibms_id` 表 |
| [DT_RECOMMENDED_TABLE.zh-CN.md](guides/DT_RECOMMENDED_TABLE.zh-CN.md) | 音符 dt 推荐表、谱师容差范围、info.txt `dt를 권장 표로 고치기` 选项 |
| [OFFLINE_CUSTOM_SANDBOX_GUIDE.zh-CN.md](guides/OFFLINE_CUSTOM_SANDBOX_GUIDE.zh-CN.md) | 离线沙盒配置与标志设置 |
| [DISCORD_RICH_PRESENCE.zh-CN.md](guides/DISCORD_RICH_PRESENCE.zh-CN.md) | Discord Rich Presence 集成规范 |
| [LOGGING_AND_TROUBLESHOOTING.zh-CN.md](guides/LOGGING_AND_TROUBLESHOOTING.zh-CN.md) | 日志阅读方法与故障排查顺序 |
| [MOBILE_TOUCH_AND_INPUT_GUIDE.zh-CN.md](guides/MOBILE_TOUCH_AND_INPUT_GUIDE.zh-CN.md) | 移动端触控设置窗口恢复与游戏内鼠标/触控桥接规范 |
| [CUSTOM_SKIN_GUIDE.zh-CN.md](guides/CUSTOM_SKIN_GUIDE.zh-CN.md) | 角色与音符 Spine 皮肤制作方法及**倍率惯例**（皮肤文件 ½ 坐标 ↔ 模组原版 scale × 2）、文件放置、动画名称与日志确认 |
| [CHECKLIST.zh-CN.md](guides/CHECKLIST.zh-CN.md) | 变更与发布前检查清单（仅收录实际踩坑点） |

## 🧪 experiments/ — 分功能实验记录

| 文档 | 内容 |
| --- | --- |
| [NOTE_EXPERIMENTS.zh-CN.md](experiments/NOTE_EXPERIMENTS.zh-CN.md) | 使用 `ExperimentNotes` 数组生成音符的实验方法 |
| [BOSS_EXPERIMENTS.zh-CN.md](experiments/BOSS_EXPERIMENTS.zh-CN.md) | Boss 动作触发与 Boss 预制体替换 |
| [SCENE_BACKGROUND_SWAP.zh-CN.md](experiments/SCENE_BACKGROUND_SWAP.zh-CN.md) | 仅替换背景同时保留音符本体的场景替换原理 |
| [UID_INJECTION.zh-CN.md](experiments/UID_INJECTION.zh-CN.md) | 虚拟曲目 UID 注册的早期设计与探索笔记 |
| [DIALOG_INJECTION.zh-CN.md](experiments/DIALOG_INJECTION.zh-CN.md) | 自制曲目台词（Dialog）注入设计与实测记录（暂缓） |
| [GHOST_NOTE_ALPHA_HOLD.zh-CN.md](experiments/GHOST_NOTE_ALPHA_HOLD.zh-CN.md) | 防止幽灵音符消失的 Spine Alpha 键重写原理及缓存失效（指针键）解决记录 |
| [NOTE_SPEED_DT.zh-CN.md](experiments/NOTE_SPEED_DT.zh-CN.md) | 按音符速度划分的 dt 实测 — uid `yy` 的速度位与 Spine 登场动画长度（帧/30） |
| [HOLD_BAR_LENGTH_DT.zh-CN.md](experiments/HOLD_BAR_LENGTH_DT.zh-CN.md) | 按音符系列划分的最终 dt 表（全系列实机确认）、长条长度与 dt 错位导致尾部提前经过的原因及修复 |
| [ARKNIGHTS_SCENE_INTRO.zh-CN.md](experiments/ARKNIGHTS_SCENE_INTRO.zh-CN.md) | 明日方舟曲目的 `OPERATION 0-2` 开场卡片逻辑（曲目 uid → 行动编号表，随专辑开启），以及在自制曲目中的预期表现（仅调研） |
| [CHARACTER_SKILL_LOGIC.zh-CN.md](experiments/CHARACTER_SKILL_LOGIC.zh-CN.md) | 角色与精灵技能写入 `BattleProperty` 的全量数值表、小恶魔玛莉嘉扣血路径 |
| [JUDGMENT_BAR_TIMING.zh-CN.md](experiments/JUDGMENT_BAR_TIMING.zh-CN.md) | 使用 REA 将判定条误差计算与游戏判定逻辑对照的核查记录（时钟相同，读取时机与颜色基准存在差异） |
| [NOTE_SKIN_INJECTION.zh-CN.md](experiments/NOTE_SKIN_INJECTION.zh-CN.md) | 音符 Spine 皮肤替换可行性：音符生成路径（`PreloadGameObject` → `Init`）、各预制体动作契约（动画名称）表、原版资源格式（二进制 `.skel`，scale 0.005，共用图集）、`skin test/note/{骨骼名}/` 注入实现（2026-11-11 场景 04 实机确认） |
| [CUSTOM_BACKGROUND_FEASIBILITY.zh-CN.md](experiments/CUSTOM_BACKGROUND_FEASIBILITY.zh-CN.md) | 自定义战斗背景可行性（以 `scene_10` 为基准，含 `scene_12` 背景 Spine 19 个及明日方舟场景彩蛋）：`InitSceneObject` 单一生成路径、`CryptonSceneHandler` 的 miku/rin_len 变体选择、图层结构（`SpriteRenderer` + 新型 `Scrollable` 滚动、重复间隔/速度表）、确认无精灵曲线、精灵替换/添加图层/完全自定义场景 3 种方案、大厅背景主题路径（仅调研） |
| [SCENE04_CUSTOM_BACKGROUND_TEST.zh-CN.md](experiments/SCENE04_CUSTOM_BACKGROUND_TEST.zh-CN.md) | 用同名 PNG 替换 `scene_04` 背景精灵的实测（方案 A）：日志显示替换 332/660、`[ERROR]` 0、肉眼确认、隐藏/着色/描边失败记录 |
| [CUSTOM_BACKGROUND_OTHER_SCENES.zh-CN.md](experiments/CUSTOM_BACKGROUND_OTHER_SCENES.zh-CN.md) | 自定义背景可行性：`scene_10` 以外其余场景（`01`~`09`、`11`、`touhou_black`、`_cy`/`_fool`/`dave`/`common` AssetBundle）全量调研：全场景精灵替换曲线为 0、`01`~`09` 旧版 Animator 滚动 vs `10`~`12` 新版 Scrollable、各场景 Spine/变体/大精灵表、`scene_11` 复用 `scene_10` 美术资源（52/53）、起始候选 `04` 与 `touhou_black`（仅调研，`scripts/scene_survey.py`） |
| [NOTE_COLOR_TINTING.zh-CN.md](experiments/NOTE_COLOR_TINTING.zh-CN.md) | 按音符类型进行色调（Tint）调制的可行性实测（仅供参考代码，未包含在当前模组中） |
| [HIDDEN_SHEET_LOGIC.zh-CN.md](experiments/HIDDEN_SHEET_LOGIC.zh-CN.md) | 隐藏谱面触发方式（长按封面、连按、切换难度顺序、日期）、提示弹窗/Tips 系统（含 `mopemope` 红字彩蛋）及游玩时 `_map4` 替换路径 ISIL 判读（仅调研） |
| [CHARACTER_SKILL_IDEAS.zh-CN.md](experiments/CHARACTER_SKILL_IDEAS.zh-CN.md) | 不良少女凛·机器兔-233 次数 999、梦（Yume）锯齿破坏设想及 ISIL 与实测记录（暂缓，代码仅保留在本地分支） |
| [ACHIEVEMENT_CARD_LOGIC.zh-CN.md](experiments/ACHIEVEMENT_CARD_LOGIC.zh-CN.md) | 成就与个人资料卡片数据及显示路径分析 |
| [CUSTOM_ROLE_SLOT_EXPERIMENT.zh-CN.md](experiments/CUSTOM_ROLE_SLOT_EXPERIMENT.zh-CN.md) | 自定义角色槽位扩展可行性调研与实验笔记 |

## 🔮 muse-dash-2/ — 面向续作的分析

| 文档 | 内容 |
| --- | --- |
| [MUSE_DASH_2_SPECULATIVE_GUIDE.zh-CN.md](muse-dash-2/MUSE_DASH_2_SPECULATIVE_GUIDE.zh-CN.md) | Muse Dash 2（喵斯快跑2）模组开发先行指南与 ILSpy 搜索策略 |
| [MD2_TAG_RETARGET_MAP.zh-CN.md](muse-dash-2/MD2_TAG_RETARGET_MAP.zh-CN.md) | 标签/分类系统 MD2 重定向对照地图 |

## 🔍 inferred_game_code/ — 游戏原生代码逆向推断

本目录收录探讨游戏内部类的文档。**仅有 `CollabExpiration_Reconstruction.zh-CN.md` 是在实际游戏中实测得到的记录**，其余 5 篇（`DBStageInfo`、`GameMusicScene`、`NoteController`、`SaveDataManager`、`StageBattleComponent`）是根据补丁代码推测编写的**伪代码（猜测）**。将其作为依据之前，请先阅读 [inferred_game_code/README.zh-CN.md](inferred_game_code/README.zh-CN.md) 的说明。

| 文档 | 性质 |
| --- | --- |
| [CollabExpiration_Reconstruction.zh-CN.md](inferred_game_code/CollabExpiration_Reconstruction.zh-CN.md) | 实测（联动到期日判定） |
| [DBStageInfo](inferred_game_code/DBStageInfo_Reconstruction.zh-CN.md) · [GameMusicScene](inferred_game_code/GameMusicScene_Reconstruction.zh-CN.md) · [NoteController](inferred_game_code/NoteController_Reconstruction.zh-CN.md) · [SaveDataManager](inferred_game_code/SaveDataManager_Reconstruction.zh-CN.md) · [StageBattleComponent](inferred_game_code/StageBattleComponent_Reconstruction.zh-CN.md) | 推测伪代码 |

[한국어](../../docs/experiments/ARKNIGHTS_SCENE_INTRO.md) · [English](../../docs-en/experiments/ARKNIGHTS_SCENE_INTRO.md) · [日本語](../../docs-ja/experiments/ARKNIGHTS_SCENE_INTRO.md) · [简体中文](ARKNIGHTS_SCENE_INTRO.md)

> 本文档为韩语原版的翻译。

# 明日方舟背景的“OPERATION”开场（仅调查）

调查在明日方舟联动曲目开局时显示的 `OPERATION 0-2 / ManiFesto:` 标题卡片是如何决定的记录。**未修改 Mod 代码。**

> **勘误记录**：起初曾误记该卡片归属于 `씬번호: 12`，这是错误的。12 号是翡翠乐园（实机确认），而明日方舟曲目在配置中使用 1、2、4 号等普通场景。明日方舟演出并非由场景开启，而是由**专辑**开启（第 2-1 节）。

- 调查日期：2026-10-25，游戏 6.7.0（IL2CPP）
- 方法：通过 Cpp2IL ISIL 阅读 `ArkNightGameSceneStartControl` 的 `.ctor`/`Start`/`Update` 方法体，并通过 `ilspycmd -t ArkNightGameSceneStartControl` 确认 `cpp2il_out` 中的字段偏移。

---

## 1. 负责类

`ArkNightGameSceneStartControl`（`Assets/Scripts/GameCore/GameObjectLogics/ExtraControl/`）

| 字段 | 偏移 | 用途 |
| --- | --- | --- |
| `gaussionDuration` (float) | 0x18 | 背景模糊程度 |
| `m_LevelTMP` (TextMeshProUGUI) | 0x20 | 中间大字 `0-2` |
| `m_SongNameTMP` (TextMeshProUGUI) | 0x28 | 下方曲名 `ManiFesto:` |
| `m_SongInfo` (RectTransform) | 0x30 | 文字组布局 |
| `m_StartBg` (Image) | 0x38 | 模糊背景图 |
| `m_BgMat` (Material) | 0x40 | 模糊着色器材质 |
| `m_SongUidDic` (Dictionary<string, string>) | 0x48 | 曲目 uid → 行动代号 |

## 2. 行为（ISIL 确认）

**构造函数**填充 `m_SongUidDic`，包含两组明日方舟联动曲目：

| 曲目 uid | 行动代号 |
| --- | --- |
| `59-0` ~ `59-7` | `0-1` ~ `0-8` |
| `82-0` ~ `82-8` | `1-1` ~ `1-9` |

**`Start()`**

```
music = GlobalDataBase.dbMusicTag.CurMusicInfo();
if (m_SongUidDic.TryGetValue(music.uid, out level)) m_LevelTMP.text = level;   // 例: 59-1 → "0-2"
else                                                 m_LevelTMP.text = music.uid; // 不在表中则直接显示 uid
m_SongNameTMP.text = music.GetLocal(...).name;       // 曲名
LayoutRebuilder.ForceRebuildLayoutImmediate(m_SongInfo);
```

**`Update()`**：每帧调用 `m_BgMat.SetFloat("_Size", gaussionDuration)` 更新背景模糊。`gaussionDuration` 应由动画修改（静态未确认）。

`OPERATION` 字样、红色条带以及后方的 `MUSE DASH` 字样未出现在代码中，应是直接做在预制体里的贴图。

## 2-1. 判断是否为明日方舟曲目的位置（ISIL 确认）

- `StageBattleComponent.EnterGameBattle()` 在进入战斗时调用 `GlobalDataBase.dbOther.CheckIsArkNightSong()`。
- `DBOther.CheckIsArkNightSong()` 检查当前曲目所属专辑（`DBConfigAlbums.GetAlbumInfoByMusicInfo(CurMusicInfo())`）的 uid 若为 `music_package_59` 或 `music_package_82`，则置 `IsArkNightSong = true`。
- 读取该值的地方已找到 `PnlVictory2dManager.Init`（结算界面）与 `ChangeScoreValue.InitUi`（分数 UI）；卡片（`ArkNightGameSceneStartControl`）本身在何处开启尚未追踪。
- 加载界面图片（`loadinginterlude_assets_interlude_arknights_1~4` 资源包）也有明日方舟专用版本。

## 3. 在自定义曲目中会发生什么（推测，未实机确认）

- 自定义曲目属于 Mod 创建的虚拟专辑（`1999-0`），因此 `IsArkNightSong` 为 false，**无论场景号是多少，预计都不会出现该卡片与明日方舟结算界面**。
- 如果强行开启该卡片，由于自定义曲目 uid（`1999-N`）不在行动代号表中，中间会原样显示 `1999-N`，而曲名会因 Mod 拦截的 `MusicInfo.GetLocal` 正常显示自定义标题。

## 4. 若要修改（仅构想）

- 行动代号：在 `ArkNightGameSceneStartControl.Start` Postfix 中对自定义曲目将 `m_LevelTMP.text` 改为 `info.txt` 中的新值（如 `작전번호: 2-1`），或者在 Prefix 中往 `m_SongUidDic` 写入 `1999-N → 值` 让游戏代码直接读取；写入字典对游戏流程干扰更小。
- 随同同一主题的明日方舟要素还有阿米娅专用的 `ArkNightsAmiyaFeverManager`、`ArkNightsAmiyaBattleSubControl`（角色 `Character_22`），因属于角色侧故不予改动（[CHARACTER_SKILL_LOGIC.md](CHARACTER_SKILL_LOGIC.md)）。

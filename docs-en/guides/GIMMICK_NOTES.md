[한국어](../../docs/guides/GIMMICK_NOTES.md) · [English](GIMMICK_NOTES.md) · [日本語](../../docs-ja/guides/GIMMICK_NOTES.md) · [简体中文](../../docs-zh-CN/guides/GIMMICK_NOTES.md)

> This is a translation of the Korean document.

# Gimmick Note Reference

A catalog and BMS usage guide for the 45 note types that **trigger visual effects, hiding, pausing, auto-play, or quizzes rather than being hit** (scene-switching `0004yy` notes are documented separately in [SCENE_CHANGE_NOTES.md](SCENE_CHANGE_NOTES.md)).

## Sources & Verification Scope

| Item | Source |
| --- | --- |
| UID · NoteType · iBMS ID · **In-Game Name** | `uid`, `type`, `ibms_id`, and `des` fields from Muse Dash 6.7.0 `notedata` bundle (`config_others_assets_notedata_*.bundle`). Cross-checked on 2026-12-15 against all 45 entries in [BmsGimmickNotes.cs](../../muse%20dash%20test/Bms/BmsGimmickNotes.cs); 100% match |
| Effect Description (English) | Translated from the original in-game names (Simplified Chinese in the bundle) |
| Actual In-Game Visuals | **Not yet individually verified in-game.** Duration, intensity, and overlapping behavior are still unconfirmed |

If you verify an effect in-game, please append notes to its table description along with `"In-game verified"` and the date.

## How to Use in BMS

In `#WAVxx`, specify a **filename starting with the 6-digit UID**, then place that cell code at the desired tick:

```text
#WAV0A 000811_번쩍 시작.wav
#WAV0B 000812_번쩍 최고.wav
#WAV0C 000813_번쩍 끝.wav

#00113:0A0B0C00
```

| Rule | Details |
| --- | --- |
| Channels | Only `13`, `14`, `15`, and `18` are read as notes. Notes placed on other channels are discarded |
| Detection Key | The **leading 6-digit UID** of the filename. Any description after it is free-form |
| iBMS ID | Automatically populated from the UID by the mod. Writing only the iBMS ID like `27` in the filename **will not be recognized** |
| `dt` | Defaults to `0` if omitted (executes immediately on that tick). Only `001102` defaults to `1.467` |
| Ground / Air | Ignored. Forced to ground (`pathway=0`) by the mod |
| Pairing | Unlike long notes, these are not auto-paired. Effects with start/end states **require manually placing an "end" note** to turn off |

## Full List

### Auto-Hit (Autoplay Toggle)

| UID | Effect | In-Game Name | NoteType | iBMS ID |
| --- | --- | --- | --- | --- |
| `000501` | Enable auto-hit | 自动打开启_1 | `10` | `2Y` |
| `000502` | Disable auto-hit | 自动打关闭_1 | `11` | `2Z` |

When an official chart contains these notes, the mod bypasses `config.txt` play-assist options (Autoplay, Force Perfect, Disable Fever Charge). Custom charts do not trigger this bypass.

### Chart & Boss Hiding

| UID | Effect | In-Game Name | NoteType | iBMS ID |
| --- | --- | --- | --- | --- |
| `000601` | Hide chart (notes) | 谱面消失_1 | `12` | `1J` |
| `000602` | Show chart (notes) | 谱面复现_1 | `13` | `1K` |
| `000603` | Hide boss | BOSS消失_1 | `14` | `1L` |
| `000604` | Show boss | BOSS复现_1 | `15` | `1M` |

### Background Hiding

| UID | Effect | In-Game Name | NoteType | iBMS ID |
| --- | --- | --- | --- | --- |
| `000701` | Hide background (scene) | 场景消失_1 | `16` | `25` |
| `000702` | Show background (scene) | 场景复现_1 | `17` | `26` |

### Screen Effects

| UID | Effect | In-Game Name | NoteType | iBMS ID |
| --- | --- | --- | --- | --- |
| `000800` | Scroll screen upward | 画面向上滚动 | `18` | `27` |
| `000801` | Scroll screen downward | 画面向下滚动 | `19` | `28` |
| `000802` | Stop screen scrolling | 画面滚动关闭 | `20` | `29` |
| `000803` | Enable random ripple | 随机波纹 | `21` | `2A` |
| `000804` | Disable random ripple | 随机波纹关闭 | `22` | `2B` |
| `000805` | Enable RGB split (chromatic aberration) | RGB分离 | `23` | `2C` |
| `000806` | Disable RGB split | RGB分离关闭 | `24` | `2D` |
| `000807` | Enable vignette (dark edges) | 暗边 | `25` | `2E` |
| `000808` | Disable vignette | 暗边关闭 | `26` | `2F` |
| `000809` | Enable screen glitch | 花屏 | `27` | `2G` |
| `000810` | Disable screen glitch | 花屏关闭 | `28` | `2H` |
| `000811` | Flash start | 闪光开始 | `29` | `2I` |
| `000812` | Flash peak | 闪光高峰 | `30` | `2J` |
| `000813` | Flash end | 闪光结束 | `31` | `2K` |

### Freeze / Pause

| UID | Effect | In-Game Name | NoteType | iBMS ID |
| --- | --- | --- | --- | --- |
| `000901` | Note freeze start | Note停滞 | `32` | `2L` |
| `000902` | Note freeze end | note停滞结束 | `32` | `2M` |
| `000903` | Background freeze start | 背景停滞 | `32` | `2N` |
| `000904` | Background freeze end | 背景停滞结束 | `32` | `2O` |

All four share NoteType `32`, so they are distinguished by UID and iBMS ID rather than NoteType alone.

### Filters

| UID | Effect | In-Game Name | NoteType | iBMS ID |
| --- | --- | --- | --- | --- |
| `001001` | Pixelation (mosaic) start | 像素化开始 | `33` | `2P` |
| `001002` | Pixelation end | 像素化结束 | `34` | `2Q` |
| `001003` | Black & white filter start | 黑白滤镜开始 | `35` | `2R` |
| `001004` | Black & white filter end | 黑白滤镜结束 | `36` | `2S` |
| `001016` | Retro (sepia/vintage) filter start | 怀旧滤镜开始 | `48` | `2W` |
| `001017` | Retro filter end | 怀旧滤镜结束 | `49` | `2X` |

### Speed Lines

| UID | Effect | In-Game Name | NoteType | iBMS ID |
| --- | --- | --- | --- | --- |
| `001005` | Black speed lines | 速度线_黑 | `37` | `2T` |
| `001006` | White speed lines | 速度线_白 | `38` | `2U` |
| `001007` | Speed lines end | 速度线结束 | `39` | `2V` |

### Flash Colors

| UID | Color | In-Game Name | NoteType | iBMS ID |
| --- | --- | --- | --- | --- |
| `001008` | White | 闪光颜色白 | `40` | `CM` |
| `001009` | Black | 闪光颜色黑 | `41` | `CN` |
| `001010` | Red | 闪光颜色红 | `42` | `CO` |
| `001011` | Green | 闪光颜色绿 | `43` | `CP` |
| `001012` | Blue | 闪光颜色蓝 | `44` | `CQ` |
| `001013` | Cyan | 闪光颜色青 | `45` | `CR` |
| `001014` | Magenta | 闪光颜色洋红 | `46` | `CS` |
| `001015` | Yellow | 闪光颜色黄 | `47` | `CT` |

Judging by their names, these set the color for flash effects (`000811`–`000813`). Whether a color note must precede the flash note is **inferred and unverified**.

### Quiz Battle (2025 April Fools)

| UID | Effect | In-Game Name | NoteType | iBMS ID | Default `dt` |
| --- | --- | --- | --- | --- | --- |
| `001101` | Quiz start signal | 问答开始 | `50` | `40` | `0` |
| `001102` | Incoming answer note | 问答结束 | `51` | `41` | `1.467` |

- Out of all 45 types, only `001102` is a **hittable note** (score `250`, damage `30`). Its in-game name is "问答结束" (Q&A End).
- Prefabs for `001102` are `001102_double_nor_1`, `_2`, and `_3` per speed. Default is `_1`; for other speeds, write the full prefab pattern in the filename like `001102_double_nor_2_dt1.28.wav`.
- Custom questions: in a custom song folder using host `84-0`, place `questions.txt` (or `quiz.txt`) formatted as `Question | Correct Answer | Wrong Answer`. See [CUSTOM_CHART_GUIDE.md](CUSTOM_CHART_GUIDE.md) for song setup.
- Diagnostic logging: set `EnableQuizDiagnostics=true` in `UserData/MelonPreferences.cfg`.

## Internal Mod Handling

| File | Responsibility |
| --- | --- |
| [BmsGimmickNotes.cs](../../muse%20dash%20test/Bms/BmsGimmickNotes.cs) | Table of UID, NoteType, iBMS ID, prefab, and default `dt` for all 45 types |
| [BmsWavParser.cs](../../muse%20dash%20test/Bms/BmsWavParser.cs) | Checks the gimmick table first so they are not misread as boss projectiles (`xx=06`–`09`) |
| [BmsDtTable.cs](../../muse%20dash%20test/Bms/BmsDtTable.cs) | Classifies all 44 types other than `001102` as fixed events with `dt=0` |
| [DBStageInfoExperimentChart.Bms.cs](../../muse%20dash%20test/Patches/Chart/DBStageInfoExperimentChart.Bms.cs) | Assigns `ibms_id`, prefab, and `pathway=0` |

## Special Effects Not Yet Cataloged

The `LogUnregisteredOriginalChartNotes` detector (`[OfficialSceneContext]` log) continues collecting unlisted UIDs and NoteTypes from the following official charts:

- `ペロペロ in the Universe` - 立秋 feat.ちょこ
- `Saishuu kichiku imouto Flandre-S` (最終鬼畜妹フランドール・S) - ビートまりお
- `Spider's Thread` (蜘蛛の糸) - kikuo×cosMo@Bousou-P feat.kagenui hana
- `喵斯摇 (feat. 春哥，渊神)` (Pero Shake) - DJ怪哥/DJ鹏哥
- `Ruler Of My Heart` (VIVINOS - 'Alien Stage Pt5') - STUDIO LICO
- `Nyan Cat` - daniwell
- `Cubibibibism` (きゅびびびびずむ) - Needy Streamer Overload

[한국어](../../docs/experiments/BOSS_EXPERIMENTS.md) · [English](BOSS_EXPERIMENTS.md) · [日本語](../../docs-ja/experiments/BOSS_EXPERIMENTS.md) · [简体中文](../../docs-zh-CN/experiments/BOSS_EXPERIMENTS.md)

> This is a translation of the Korean document.

# Boss Experiment Guide

In boss experiments, you must treat "boss action triggers" and the "actual boss prefab" separately. They may look similar, but their roles are different.

> [!NOTE]
> The `ExperimentNotes` examples below are used **only on songs without a BMS**. When authoring as a BMS chart, represent the same triggers using the 6-digit UID at the front of the WAV filename (last 4 digits `0101` = enter, `0102` = exit, etc., e.g. `010101_boss_enter_dt0.wav`) ([BMS_PARSING.md](../guides/BMS_PARSING.md)).

| Role | Edit Location | Meaning |
| --- | --- | --- |
| Boss action trigger | `ExperimentNotes` in `DBStageInfoPatch.cs` (`Patches/Chart/`) | Executes boss actions such as `in`, `boss_far_atk_1_start`, `boss_far_atk_2_start`, `out` |
| Actual boss prefab | First `in` note in the BMS chart (`BossPatch.cs` `TryGetFirstBmsBoss`; dynamic swap in `BossPatch.DynamicSwap.cs`) | Determines the visible boss object on screen |

## Core Concept

A boss action trigger note is not a visible note on screen. Instead, an empty trigger with `prefab_name=empty_000` is placed in the chart, and that trigger sends commands like `in`, `boss_far_atk_1_start`, `boss_far_atk_2_start`, or `out` to the boss.

The actual boss model/object does not come from `empty_000`. The actual boss is spawned when the game calls `Boss.InitBossObject(name, scene, isLast)`. Therefore, to load a boss from another scene, you must change `name` and `scene` in `BossPatch.cs`.

## Creating Boss Action Triggers

Edit location:

```text
muse dash test/Patches/Chart/DBStageInfoPatch.cs
```

Examples:

```csharp
new ExperimentNoteSpec { Label = "보스 등장", Uid = "050101", NoteType = 0, Pathway = 0, BossAction = "in", StartTick = 15.0 },
new ExperimentNoteSpec { Label = "보스 원거리1 시작", Uid = "050107", NoteType = 0, Pathway = 0, BossAction = "boss_far_atk_1_start", StartTick = 16.0 },
new ExperimentNoteSpec { Label = "보스 원거리1 후속(종료)", Uid = "050108", NoteType = 0, Pathway = 0, BossAction = "boss_far_atk_1_end", StartTick = 17.0 },
new ExperimentNoteSpec { Label = "보스 원거리2 시작", Uid = "050109", NoteType = 0, Pathway = 0, BossAction = "boss_far_atk_2_start", StartTick = 18.0 },
new ExperimentNoteSpec { Label = "보스 원거리2 후속(종료)", Uid = "050110", NoteType = 0, Pathway = 0, BossAction = "boss_far_atk_2_end", StartTick = 19.0 },
new ExperimentNoteSpec { Label = "보스 퇴장", Uid = "050102", NoteType = 0, Pathway = 0, BossAction = "out", StartTick = 22.0 },
```

When you set `BossAction` on a `NoteType=0` boss action trigger, the following values apply automatically:

- `prefab_name=empty_000`
- `key_audio=""`
- `boss_action` is set to your specified value
- `dt=0` if `Dt` is omitted
- `showTick=tick`

Boss projectiles follow a different rule. The `xx=06/07/08`, `yy=01/04` family consists of visible normal notes with `NoteType=1`. They can carry a `BossAction`, yet their prefab is not `empty_000`, but a normal-note prefab such as `{uid}_road_nor_1` or `{uid}_air_nor_1`. A `Dt` around `0.7` is appropriate. To create a projectile without triggering a boss action, leave `BossAction` blank or omit it.

```csharp
new ExperimentNoteSpec { Label = "보스 발사체만 1개", Uid = "070601", NoteType = 1, Pathway = 0, StartTick = 20.0, BossAction = "" },
new ExperimentNoteSpec { Label = "보스 단타 노트 1개", Uid = "070601", NoteType = 1, Pathway = 0, StartTick = 20.0, PrefabName = "070601_road_nor_1", BossAction = "boss_far_atk_1_R", Dt = 0.7 },
new ExperimentNoteSpec { Label = "보스 단타 노트 1개", Uid = "070701", NoteType = 1, Pathway = 0, StartTick = 20.0, BossAction = "boss_far_atk_2", Dt = 0.7 },
```

Verified projectile actions:

| UID Pattern | Pathway | Example Prefab | `BossAction` |
| --- | --- | --- | --- |
| `**0601` | `0` | `070601_road_nor_1` | `boss_far_atk_1_R` |
| `**0604` | `1` | `070604_air_nor_1` | `boss_far_atk_1_L` |
| `**0701` | `0` | `070701_road_nor_1` | `boss_far_atk_2` |

If you want to set the note's `scene` directly, supply `Scene`. This overwrites only `noteData.scene`, independently of `BossAction`.

```csharp
new ExperimentNoteSpec { Label = "보스 등장 씬 테스트", Uid = "050101", NoteType = 0, Pathway = 0, BossAction = "in", Scene = "scene_00", StartTick = 15.0 },
```

If you specify `Dt` explicitly, the explicit value takes precedence.

```csharp
new ExperimentNoteSpec { Label = "보스 등장 dt 테스트", Uid = "050101", NoteType = 0, Pathway = 0, BossAction = "in", StartTick = 15.0, Dt = 0.25 },
```

Scene switch notes belong to the `0004xx` family. For an actual switch to occur, `ibms_id` must match a key in the `sceneInfo` dictionary.

```csharp
new ExperimentNoteSpec { Label = "씬 변환 노트", Uid = "000401", NoteType = 9, Pathway = 0, StartTick = 20.0, PrefabName = "000401", KeyAudio = "0", IbmsId = "1O" },
```

> [!WARNING]
> Older examples set `BossAction = "0", Scene = "0"` together, but **setting `Scene` directly to `"0"` registers a nonexistent `scene_00` and produces a purple (magenta) screen.** Leave `Scene` blank so it inherits the actual scene of the cloned source note (see the [Scene Switch Notes section of NOTE_EXPERIMENTS.md](NOTE_EXPERIMENTS.md#scene-switch-notes)).

`000401` has `IbmsId = "1O"`, and logs show it maps as `sceneInfo[1O]=1`. On a scene transition, `Boss.SceneBossChange` is also called, but the current `Boss_SceneBossChange_Patch` **only logs the call as Verbose for observation** without changing the index, so the boss persists.

Observed `IbmsId` mappings:

| UID | `IbmsId` | `sceneInfo` |
| --- | --- | --- |
| `000401` | `1O` | `1` |
| `000402` | `1P` | `2` |
| `000403` | `1Q` | `3` |
| `000404` | `1R` | `4` |
| `000405` | `1S` | `5` |
| `000406` | `1T` | `6` |
| `000407` | `1U` | `7` |
| `000408` | `1V` | `8` |
| `000409` | `1W` | `9` |
| `000410` | `1X` | `10` |
| `000412` | `1Y` | `12` |

## UID Notes

The first two digits `zz` of the UID are the scene family. Boss tokens were observed as follows based on the trailing 4 digits (`xxyy`):

| Trailing 4 Digits | Observed Action |
| --- | --- |
| `0101` | `in` |
| `0107` | `boss_far_atk_1_start` |
| `0108` | `boss_far_atk_1_end` |
| `0109` | `boss_far_atk_2_start` |
| `0110` | `boss_far_atk_2_end` |
| `0102` | `out` |

It is usually safest to place `in -> action -> out` in order for testing. Placing them at ticks that are too far apart can make verifying behavior confusing, so at first it is better to group them in a close time window.

### How to Read Boss UIDs

Boss action UIDs also follow the full `zzxxyy` format:

```text
050101
││└─ 01 = Specific action value
│└── 01 = Boss action family
└─── 05 = Scene family
```

That means looking only at the last 4 digits of `050101`, `040101`, and `070101`, all three are `0101`, the boss entrance action. However, because the leading 2 digits `zz` represent the scene family, putting a value too far removed from the current chart/scene may mismatch the loading flow.

> [!WARNING]
> In the game's official data, **scenes `07` and `08` use different boss action numbers** (`070107` is ranged attack **2** start). The table below lists the numbers the mod uses in BMS and the official numbers for scene `05`. For a per-scene comparison, see [Section 6 of NOTE_REFERENCE.md](../guides/NOTE_REFERENCE.md#6-boss-actions-xx01).

Values treated as most important in current experiments:

| Example UID | Trailing 4 Digits | `BossAction` | `prefab_name` | Default `dt/showTick` | Notes |
| --- | --- | --- | --- | --- | --- |
| `050101` | `0101` | `in` | `empty_000` | `dt=0`, `showTick=tick` | Boss enter |
| `050107` | `0107` | `boss_far_atk_1_start` | `empty_000` | `dt=0`, `showTick=tick` | Boss ranged attack 1 start |
| `050108` | `0108` | `boss_far_atk_1_end` | `empty_000` | `dt=0`, `showTick=tick` | Boss ranged attack 1 end |
| `050109` | `0109` | `boss_far_atk_2_start` | `empty_000` | `dt=0`, `showTick=tick` | Boss ranged attack 2 start |
| `050110` | `0110` | `boss_far_atk_2_end` | `empty_000` | `dt=0`, `showTick=tick` | Boss ranged attack 2 end |
| **`020113`** | **`0113`** | **`multi_atk_48`** | `boss_multihit_160` | `type=8`, `configLength > 0` | **Boss sandbag / multi-hit start** |
| **`020114`** | **`0114`** | **`multi_atk_48_end`** | `boss_multihit_160` | `type=8`, `configLength > 0` | **Boss sandbag / multi-hit end** |
| `050102` | `0102` | `out` | `empty_000` | `dt=0`, `showTick=tick` | Boss exit |

> [!IMPORTANT]
> **Boss Sandbag / Multi-Hit Real-Data Specification Confirmed (`zz0113` & `zz0114`)**
> - **Boss sandbag start (`zz0113`)**: `type=8` (Sandbag), `boss_action="multi_atk_48"`, `prefab_name="boss_multihit_160"`, `configData.length > 0`
> - **Boss sandbag end (`zz0114`)**: `type=8` (Sandbag), `boss_action="multi_atk_48_end"`, `prefab_name="boss_multihit_160"`, `configData.length > 0`
> - Sandbag notes are generated with a **"single `MusicData` slot + `configData.length`"** structure with no middle rows.
> - **⚠️ Normal Sandbag Note**: Unlike boss sandbags, **normal sandbags (monster-shaped mashers)** have too many per-scene/stage/design monster prefabs and UID candidates (`010401`, `020401`, `030401`, etc.) to pinpoint to a single specification.

`empty_000` is the prefab name of a boss action note. The name can make it look like a boss prefab, but its actual role is "invisible action trigger."

### Difference Between Boss Notes and Boss Actions

When reading docs or logs, it is important to separate the following families:

| Family | UID Pattern | Typical `type` | Meaning |
| --- | --- | --- | --- |
| Boss action trigger | `**0101`, `**0107`, `**0108`, `**0109`, `**0110`, `**0102` | `0` | Boss enter / ranged attack / exit command |
| Boss projectile | `**0601`, `**0604`, `**0701`, `**0704`, `**0801`, `**0804` | `1` | Normal-type note fired by the boss; uses normal note prefabs instead of `empty_000` |
| Boss gear | `**09yy` | `2` | Gear family coupled with boss presentation |
| Boss 1-hit strike | Original boss hit family | `5` | Boss strike note separate from projectiles |
| Sandbag / multi-hit | `**04yy` | `8` | Single-slot multi-hit with duration |

Accordingly, "boss does not appear" issues usually fall into these categories:

- Boss action trigger missing: inspect `ExperimentNotes` in `DBStageInfoPatch.cs` (`Patches/Chart/`) and `empty_000` logs.
- Actual boss model did not swap to the desired one: inspect the first `in` note in the BMS (`BmsBossSwapPlanner`) and `Boss.InitBossObject` logs. (The old static `BossRewriteRules` fallback array was removed, so charts without an `in` note keep the host's original boss name.)
- Suspected boss scene switch: inspect `Boss.SceneBossChange` logs (`LogLevel = "Verbose"`). During custom chart play (`!IsDynamicBossSwap`), `Boss_SceneBossChange_Patch` blocks the original call (`return false`) so background scene-switch notes do not turn off the current boss. During official songs and `swap:` dynamic swaps, the original `SceneBossChange` executes normally.
- To verify whether the music scene itself loads differently, inspect `[GameMusicScene.LoadScene]` logs. For custom songs, the scene name is swapped to the `씬번호` (`scene_NN`) setting from `info.txt` (`GameMusicScenePatch.cs`).

## Boss Note Gear Candidate UIDs

Candidate UIDs observed for boss note gears based on `xxyy`:

| `xxyy` | Notes |
| --- | --- |
| `0902` | Boss note gear candidate UID |
| `0903` | Boss note gear candidate UID, likely `boss_far_atk_1_R` |
| `0906` | Boss note gear candidate UID, likely `boss_far_atk_1_L` |
| `0908` | Boss note gear candidate UID |
| `0909` | Boss note gear candidate UID, likely `boss_far_atk_2` |
| `0911` | Boss note gear candidate UID |
| `0912` | Boss note gear candidate UID, likely `boss_far_atk_2` |

Prefab and ground/air pairing observed alongside logs:

| `xxyy` | `pathway` | Meaning | Example Prefab |
| --- | --- | --- | --- |
| `0902` | `0` | Ground | `090902_road_1_nor_2` |
| `0903` | `0` | Ground | `010903_road_1_nor_3` |
| `0906` | `1` | Air | `010906_air_1_nor_3` |
| `0908` | `0` | Ground | `090908_road_2_nor_2` |
| `0909` | `0` | Ground | `010909_road_2_nor_3` |
| `0911` | `1` | Air | `090911_air_2_nor_2` |
| `0912` | `1` | Air | `010912_air_2_nor_3` |

Here `pathway=0` is ground (`road`) and `pathway=1` is air (`air`). Prefabs generally look like `{uid}_{road/air}_{nor/up/down}_{variant}`, where the trailing number (`2`, `3`, etc.) appears to be a variant number.

`0902 = boss_far_atk_1_R`, `0908 = boss_far_atk_2`, and `0911 = boss_far_atk_2` are likely.

`boss_far_atk_1_R` is likely ground and `boss_far_atk_1_L` is likely air. `boss_far_atk_2` has not yet been fully decoded.

`boss_far_atk_2` likely corresponds to `_road_2_nor_2` or `_air_2_nor_2` prefabs.

To spawn without a boss action, leave `BossAction` blank or omit it.

Example:

```csharp
new ExperimentNoteSpec { Label = "보스 기어 노트 070902", Uid = "070902", NoteType = 2, Pathway = 0, PrefabName = "070902_road_1_nor_2", KeyAudio = "sfx_jump", BossAction = "boss_far_atk_1_R", StartTick = 20.0, Dt = 0.7 },
```

## Changing the Actual Boss Prefab

Implementation files:

```text
muse dash test/Patches/Battle/Scene/BossPatch.cs
muse dash test/Patches/Battle/Scene/BossPatch.DynamicSwap.cs
```

> [!NOTE]
> When applying a custom chart, `Boss.InitBossObject` reads and applies the boss name and scene number from the **first `in` note in the BMS chart** (`TryGetFirstBmsBoss`), and preloads subsequent bosses used by `swap:` via `PrewarmBmsBosses`. (The old static `BossRewriteRules` / `BossRule` fallback array has been removed, so charts without an `in` note keep the host's original boss. On songs with the Christmas setting enabled, scene 5's boss is normalized to `0501_boss_christmas`.) Nothing is altered on official songs (when no custom chart is applied).

Placing a boss entrance note in BMS `#WAVxx` such as `040101_등장.wav` (first 2 digits `04` = `scene 4` → `0401_boss`, trailing 4 digits `0101` = `in`) automatically selects that boss prefab. (When testing with experiment notes, use an `in` WAV definition or `swap:0401_boss:4` action.)

## Checking Logs

When an actual boss prefab swap applies, output looks like this:

```text
Il2Cpp.Boss.InitBossObject 호출: name=0501_boss, scene=5, isLast=True, instance=...
Il2Cpp.Boss.InitBossObject: BMS 첫 'in' 노트를 통한 동적 보스 매핑 적용 -> name=0401_boss, scene=4
Il2Cpp.Boss.InitBossObject 완료: name=0401_boss, scene=4, isLast=True
```

On official songs (or runs where custom chart is not applied), the `호출` line is followed by `Il2Cpp.Boss.InitBossObject: 변경 건너뜀 (...)`, and the values remain unchanged. Starting 2026-11-12, both `호출` and `변경 건너뜀` lines appear only when `LogLevel = "Verbose"`.

When boss action triggers are added, they also appear in note logs:

```text
실험 노트 추가: 보스 등장 #1/1, objId=1, tick=15, dt=0, showTick=15, speed=..., uid=050101, type=0, pathway=0, prefab=empty_000
```

## Common Misconceptions

`empty_000` is not a boss prefab. It is an empty trigger that executes a boss action. The actual boss model is determined by `NewName` and `NewScene` in `BossPatch.cs`.

`zz` is the scene family. Providing a UID with mismatched leading two digits may conflict with the currently loaded boss flow and prevent rendering.

It is normal for `NoteType=0` boss action triggers not to appear on screen like normal notes. Boss projectiles use `NoteType=1` and normal prefabs even when `BossAction` is set, so they do appear on screen.

## Checklist When Boss Fails to Appear

- Whether `BossAction="in"` was actually included in `ExperimentNotes`
- For an action trigger, whether `실험 노트 추가` log shows `prefab=empty_000`
- For a boss projectile, whether a normal prefab such as `prefab=070601_road_nor_1` and `dt=0.7` are logged
- Whether `dt=0`, `dt=0.7`, or your explicit `Dt` is logged as intended
- Whether the `Boss.InitBossObject: … 매핑 적용` log prints (`변경 건너뜀` means the run did not apply a custom chart)
- Whether the `NewName` and `NewScene` combination is an actually existing boss
- Whether the `in -> action -> out` sequence is sensible
- Whether the game is actually at a timing where it initializes the boss in that segment

## Recommended Experiment Order

At first, insert only a single boss action (`ExperimentNotes` or the first BMS `in` note):

```csharp
new ExperimentNoteSpec { Label = "보스 등장", Uid = "050101", NoteType = 0, Pathway = 0, BossAction = "in", StartTick = 15.0 },
```

To spawn a boss from another scene, specify the 2-digit scene code on the first BMS `in` note (`040101`, etc.) or use dynamic swap `BossAction = "swap:0401_boss:4"`.

Once the boss appears, add `boss_far_atk_1_start`, `boss_far_atk_1_end`, `boss_far_atk_2_start`, `boss_far_atk_2_end`, and `out`. Changing too many variables at once makes root-cause analysis difficult.

## Dynamic Boss Swap

After one boss exits mid-stage, you can achieve a presentation that **swaps in a completely different boss in real time**.

### How It Works

1. **Use the `swap:[boss_name]:[scene]` keyword**:
   Writing `swap:<boss_name>:<scene_number>` (e.g., `swap:0401_boss:4`) in the chart's boss action (`BossAction`) attribute causes the mod to detect it.
2. **Automatic reactivation after `out` exit deactivation**:
   When the previous boss plays `out` and leaves the screen, the boss object is deactivated (`SetActive(false)`). As soon as the `swap:` keyword arrives, the mod forces the boss object and its parent active (`SetActive(true)`) before injecting the new boss.

   > ⚠️ **`Il2Cpp.Boss` is not a `MonoBehaviour`.**
   > Decompilation confirms `public class Boss : Il2CppSystem.Object`. Therefore,
   > `boss.Cast<UnityEngine.Component>()` can never succeed and always throws
   > `Can't cast object of type Boss to type UnityEngine.Component`.
   > (This document also stated for a while that it "wakes it via Unity component casting,"
   > but that exception was swallowed by a `catch` block and **that code never actually executed once.**)
   >
   > Obtain the boss's `GameObject` via **`boss.m_CurBossObject`** (the `GameObject` field holding the boss instance currently on screen).
   >
   > Related state members you can use alongside it: `m_BossObjects` (`Dictionary<int, GameObject>`),
   > `m_CurBossIndex`, `curBossIsIn`, `BossHasEntered`, `m_DisappearBoss`, `SetDisappear(bool)`.
   >
   > Because `InitBossObject` swaps `m_CurBossObject` to the new boss,
   > **you must activate both before and after `InitBossObject`** so the new object is turned on too.

   > ⚠️ **Never access `boss.go` during a swap.**
   > Although `Boss` exposes a `GameObject go` property, calling it during a swap
   > throws `KeyNotFoundException` (`Dictionary.get_Item`).
   > Boss's only dictionary is `m_BossObjects` (keyed by **scene number**), whereas
   > in measurements the keys were `[9, 8]` while `m_CurBossIndex` was `2`.
   > Thus `m_CurBossIndex` is not a key in `m_BossObjects`, so `get_go` fails.
   > In fact, `m_CurBossObject` alone is all you need to revive the boss.

   **Measured logs (when working properly)** — all three stages print under `[DynamicSwap.State]`:

   ```text
   ① swap 요청 직전   : curBossObject='0901_boss'(self=True,  hierarchy=True ), curBossIndex=2, bossObjects=1개[9],   curBossIsIn=False
   ② InitBossObject 직후: curBossObject='0801_boss'(self=False, hierarchy=False), curBossIndex=2, bossObjects=2개[9,8], curBossIsIn=False
      [DynamicSwap] InitBossObject 후/m_CurBossObject: '0801_boss'이(가) 꺼져 있어 강제로 켰습니다.
   ③ Play(in) 직후    : curBossObject='0801_boss'(self=True,  hierarchy=True ), curBossIndex=2, bossObjects=2개[9,8], curBossIsIn=True
   ```

   How to read it:
   - At ②, the new boss is created **turned off**. If you do not activate it here, the swap will not appear on screen.
   - At ③, if `self`/`hierarchy` are `True` and `curBossIsIn` is `True`, it succeeded.
   - If `self=False` even at ③, activation was blocked; if `curBossIsIn=False`, `Play("in")` did not take effect.
3. **Bypassing redirection filters**:
   To prevent `InitBossObject` called during a dynamic swap from hitting the BMS first `in` note mapping or `SceneBossChange` block again, it bypasses them via the `CustomPlaySession.Current.IsDynamicBossSwap` flag (cleared in `finally` when the swap call completes).
4. **Automatic entrance presentation**:
   As soon as the new boss prefab is assembled, its entrance animation (`Play("in")`) is triggered internally so it immediately flies smoothly onto the screen.

### Real-Time Swap Configuration Example (`DBStageInfoPatch.cs`)

The timeline below is a textbook example of a high-difficulty tag-match presentation where the first Black Tiger boss **exits completely (`out`)** after attacking, and then swaps to a new pink music boss:

```csharp
private static readonly ExperimentNoteSpec[] ExperimentNotes =
{
    // [1] 보스1 등장 및 1페이즈 공격 후 완전 퇴장 (22.0초)
    new ExperimentNoteSpec { Label = "보스1 등장", Uid = "050101", NoteType = 0, Pathway = 0, StartTick = 15.0, BossAction = "in" },
    new ExperimentNoteSpec { Label = "보스1 공격", Uid = "050107", NoteType = 0, Pathway = 0, StartTick = 17.5, BossAction = "boss_far_atk_1_start" },
    new ExperimentNoteSpec { Label = "보스1 퇴장", Uid = "050102", NoteType = 0, Pathway = 0, StartTick = 22.0, BossAction = "out" },

    // [2] 24.0초에 보스2(0401_boss)로 교체 및 자동 등장
    new ExperimentNoteSpec { Label = "보스2 교체", Uid = "050101", NoteType = 0, Pathway = 0, StartTick = 24.0, BossAction = "swap:0401_boss:4" },

    // [3] 보스2 공격 후 퇴장 (31.0초)
    new ExperimentNoteSpec { Label = "보스2 공격", Uid = "050107", NoteType = 0, Pathway = 0, StartTick = 26.5, BossAction = "boss_far_atk_1_start" },
    new ExperimentNoteSpec { Label = "보스2 퇴장", Uid = "050108", NoteType = 0, Pathway = 0, StartTick = 31.0, BossAction = "boss_far_atk_1_end" },
};
```

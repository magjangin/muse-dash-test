[한국어](../../docs/guides/SCENE_CHANGE_NOTES.md) · [English](SCENE_CHANGE_NOTES.md) · [日本語](../../docs-ja/guides/SCENE_CHANGE_NOTES.md) · [简体中文](../../docs-zh-CN/guides/SCENE_CHANGE_NOTES.md)

> This is a translation of the Korean document.

# Scene Transition Notes (`0004yy`)

The `0004xx` family consists of scene transition notes (`NoteType=9`). The last 2 digits of the UID (`yy`) specify the **target scene number (`sceneInfo`)**. When this note reaches its scheduled tick, the game's `SceneChangeController.ChangeScene/ChangeNote` is called to switch the in-game background. Matching the UID/prefab like a normal note is not enough—**`ibms_id` must also match a dictionary key in `sceneInfo`** for the transition to actually trigger.

## Method 1 — Creating via BMS File (Recommended)

Name the WAV file `0004{2-digit scene number}_..._dt0.wav` and place it as a note at the desired tick in your chart. Any note channel among `13`, `14`, `15`, or `18` works (scene transition notes are injected singly and do not require pairing).

```text
000401_1번 씬으로 전환_dt0.wav    → Switch to Scene 1
000407_7번 씬으로 전환_dt0.wav    → Switch to Scene 7
```

What the mod handles automatically:

- `0004` prefix → classified as `NoteType=9` (even though middle `xx=04` overlaps with Sandbag, the `0004` prefix takes precedence)
- Auto-maps `ibms_id` from the last 2 digits of the UID (`000407` → `1U`, see table below)
- Sets `prefab_name` to the raw UID and `key_audio` to silent (`"0"`)
- **Leaves the `scene` tag untouched, inheriting the host song's real scene** → prevents purple/magenta screens

Expected log output:

```text
[ExperimentChart.Bms.SceneToggle] uid=000407, ibms_id=1U, prefab=000407, ...
SceneChangeController.ChangeNote Prefix: sceneInfo=7   ← Game actually executes the switch
```

## Method 2 — Creating via `ExperimentNotes` Array

```csharp
new ExperimentNoteSpec { Label = "씬 변환 노트", Uid = "000401", NoteType = 9, Pathway = 0, StartTick = 20.0, PrefabName = "000401", KeyAudio = "0", IbmsId = "1O" },
```

> [!WARNING]
> Setting `Scene = "0"` directly as in older examples causes a **purple/magenta screen**. Because `"0"` / `scene_00` is not an existing scene, the game cannot find the shader for that background and renders with a magenta error material. **Leave `Scene` empty**—it inherits the real scene of the template note being cloned.

## Last 2 UID Digits (`yy`) → `ibms_id` Mapping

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

> Scene `11` is omitted because no mapping was identified. Using an unsupported number logs the warning `[ExperimentChart.Bms] 씬 전환 ibms_id 매핑을 찾지 못했습니다`.

## If You See a Purple (Magenta) Screen

Purple = **a background whose shader Unity could not find**. If `noteData.scene` on a scene transition note is pinned to a non-existent scene (`scene_00`, `"0"`, etc.), the game renders that fake scene as the background, which turns purple because no shader exists. The key is keeping two scene concepts separate:

- **Destination scene** (where to transition to) = determined by `ibms_id`
- **Scene the note belongs to** (`noteData.scene`) = must be a real, loaded scene → which is why `Scene` is left empty to inherit the cloned template's scene

## Boss Interaction Caution

During a scene transition, `Boss.SceneBossChange` is also invoked. While playing a custom chart (`!IsDynamicBossSwap`), `Boss_SceneBossChange_Patch` blocks the original execution so a simple background transition note does not turn off or erase the active boss (original execution is allowed on official charts and during `swap:` dynamic swaps; logged under `LogLevel = "Verbose"`). When diagnosing boss or scene transitions, set `LogLevel = "Verbose"` and check `[SceneFlow.*]` and `Boss.SceneBossChange` logs.

## Related Documents

- [SCENE_BACKGROUND_SWAP.md](../experiments/SCENE_BACKGROUND_SWAP.md): How only the background is swapped while preserving note identity, plus past experiment logs
- [GIMMICK_NOTES.md](GIMMICK_NOTES.md): 45 gimmick note types including screen effects

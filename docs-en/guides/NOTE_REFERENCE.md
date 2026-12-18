[한국어](../../docs/guides/NOTE_REFERENCE.md) · [English](NOTE_REFERENCE.md) · [日本語](../../docs-ja/guides/NOTE_REFERENCE.md) · [简体中文](../../docs-zh-CN/guides/NOTE_REFERENCE.md)

> This is a translation of the Korean document.

# Note Reference (Tables)

A collection of lookup tables for note UIDs, types, and prefabs.

| What You Want to Know | Document |
| --- | --- |
| Which note a UID maps to, its NoteType, and prefab name | This document |
| Screen effects, hide, freeze, auto-hit, and quiz notes | [GIMMICK_NOTES.md](GIMMICK_NOTES.md) |
| Switching background mid-song (`0004yy`) | [SCENE_CHANGE_NOTES.md](SCENE_CHANGE_NOTES.md) |
| Rules the mod uses to read BMS files | [BMS_PARSING.md](BMS_PARSING.md) |
| Recommended `dt` values per note | [DT_RECOMMENDED_TABLE.md](DT_RECOMMENDED_TABLE.md) |
| Creating and experimenting with notes in code | [NOTE_EXPERIMENTS.md](../experiments/NOTE_EXPERIMENTS.md) |
| Placing and testing boss actions | [BOSS_EXPERIMENTS.md](../experiments/BOSS_EXPERIMENTS.md) |

> [!NOTE]
> These tables are based on the Muse Dash 6.7.0 `notedata` bundle (extracted 2026-12-15) and the mod's source code. Columns marked "mod" reflect code inspection rather than in-game verification.

## 1. UID Structure

6 digits in `zzxxyy` format, e.g., `051004`.

| Part | Meaning | Example |
| --- | --- | --- |
| `zz` | Scene number. `00` = special items/gimmicks | `05` → `scene_05` |
| `xx` | Note family | `10` → Normal Monster 1 |
| `yy` | Lane, motion, and speed. For boss actions (`xx=01`), action index | `04` → Air Default Speed 1 |

## 2. NoteType

| `type` | Kind | Representative UID |
| --- | --- | --- |
| `0` | Empty trigger (boss entrance, exit, ranged attack) | `050101` |
| `1` | Hittable normal note (monster, dual, boss projectile, hammer, etc.) | `051001` |
| `2` | Gear / orb, boss gear, boss split shot | `050301` |
| `3` | Long note (hold) | `050201` |
| `4` | Ghost | `051701` |
| `5` | Boss melee attack (hit the boss directly) | `050103` |
| `6` | Heart | `000201` |
| `7` | Music note | `000301` |
| `8` | Sandbag / mash (including boss mash) | `050401` |
| `9` | Scene toggle | `000401` |
| `10`–`11` | Auto-hit on/off | `000501` |
| `12`–`15` | Chart / boss hide & restore | `000601` |
| `16`–`17` | Background hide & restore | `000701` |
| `18`–`31` | Screen effects | `000800` |
| `32` | Note / background freeze | `000901` |
| `33`–`36` | Pixelation / B&W filter | `001001` |
| `37`–`39` | Speed lines | `001005` |
| `40`–`47` | Flash colors | `001008` |
| `48`–`49` | Retro filter | `001016` |
| `50`–`51` | Quiz battle | `001101` |
| `52`–`54` | Fish-filleting demo/rating, customer rating (Scene `20`) | `200005` |

Descriptions for types `10` through `51` are in [GIMMICK_NOTES.md](GIMMICK_NOTES.md).

## 3. Note Families (`xx`)

Families across scenes `01`–`12`. Monster visuals vary by scene.

| `xx` | Family | `type` | Keysounds (`key_audio`) | Available Scenes |
| --- | --- | --- | --- | --- |
| `01` | Boss action / melee / mash | `0`·`5`·`8` | By action | All except 11 |
| `02` | Long note | `3` | `sfx_press_top` | All except 11 |
| `03` | Gear / orb | `2` | `sfx_jump` | All except 11 |
| `04` | Sandbag / mash | `8` | `sfx_mezzo_1` | All except 11 |
| `05` | Dual (simultaneous) | `1` | `sfx_mezzo_1` | All except 11 |
| `06` | Boss projectile, ranged attack 1 | `1` | `sfx_mezzo_1` | All except 11 |
| `07` | Boss projectile, ranged attack 2 | `1` | `sfx_mezzo_1` | All except 11 |
| `08` | Boss projectile, ranged attack 2 (alt shape) | `1` | `sfx_mezzo_1` | All except 11 |
| `09` | Boss gear | `2` | `sfx_jump` | All except 11 |
| `10` | Normal Monster 1 | `1` | `sfx_mezzo_1` | All |
| `11` | Normal Monster 2 | `1` | `sfx_mezzo_1` | All |
| `12` | Normal Monster 3 | `1` | `sfx_mezzo_1` | All |
| `13` | Big Note 1 | `1` | `sfx_piano_2` | All except 11 |
| `14` | Big Note 2 | `1` | `sfx_forte_2` | All except 11 |
| `15` | Hammer (pendulum) | `1` | `sfx_forte_3` | All except 11 |
| `16` | Raider (ambush monster) | `1` | `sfx_piano_2` | All except 11 |
| `17` | Ghost | `4` | `sfx_mezzo_3` | All except 11 |
| `20`–`22` | 3 Boss split-shot types | `2` | `sfx_jump` | `08` only |

`20`–`22` have no special rule in the mod's WAV filename parser, so they are read as normal notes (`type=1`).

## 4. `yy` Codes

### Standard Movement (`xx` = `10`, `11`, `12`)

| Lane & Motion | Speed 1 | Speed 2 | Speed 3 | Prefab Fragment |
| --- | --- | --- | --- | --- |
| Ground default | `01` | `02` | `03` | `road_nor` |
| Air default | `04` | `05` | `06` | `air_nor` |
| Ground rising | `07` | `08` | `09` | `road_up` |
| Air rising | `10` | `11` | `12` | `air_up` |
| Ground descending | `13` | `14` | `15` | `road_down` |
| Air descending | `16` | `17` | `18` | `air_down` |

`xx` = `02`, `05`, `06`, `07`, `08`, `13`, `14`, `17` only use **default (`01`–`06`)** from the table above.
`03` (gear) and `05` (dual) also have scene-specific variant numbers (`_hint` prefabs).

### Hammer & Raider (`xx` = `15`, `16`)

| `yy` (Speed 1/2/3) | `15` Hammer | `16` Raider |
| --- | --- | --- |
| `01`/`02`/`03` | Ground descending | Ground rising |
| `04`/`05`/`06` | Air descending | Air rising |
| `07`/`08`/`09` | Ground rising | Ground descending |
| `10`/`11`/`12` | Air rising | Air descending |

### Sandbag & Boss Gear (`xx` = `04`, `09`)

| `yy` (Speed 1/2/3) | `04` Sandbag | `09` Boss Gear |
| --- | --- | --- |
| `01`/`02`/`03` | Ground `nor` | Ground, Ranged 1 |
| `04`/`05`/`06` | Descending `down` | Air, Ranged 1 |
| `07`/`08`/`09` | — | Ground, Ranged 2 |
| `10`/`11`/`12` | — | Air, Ranged 2 |

## 5. Prefab Names

| Family | Formula | Example |
| --- | --- | --- |
| Normal / Long / Dual / Ghost / Big Note | `{uid}_{road\|air}_{nor\|up\|down}_{speed}` | `051001_road_nor_1` |
| Boss Projectile (`06`–`08`) | Same as above (separate `_fool` variants exist for April Fools) | `070601_road_nor_1` |
| Gear (`03`) | `yy` `07`–`12` are `nor`, `13`–`18` are `up` | `050313_road_up_1` |
| Sandbag (`04`) | `{uid}_{nor\|down}_{speed}` (no `road`/`air`) | `010401_nor_1` |
| Boss Gear (`09`) | `{uid}_{road\|air}_{1\|2}_nor_{speed}` | `010901_road_1_nor_1` |
| Hammer (`15`) | `yy` `01`–`06` are `down`, `07`–`12` are `up` | `011507_road_up_1` |
| Raider (`16`) | `yy` `01`–`06` are `up`, `07`–`12` are `down` | `011607_road_down_1` |
| Boss Melee / Mash | `empty_160`, `empty_080`, `boss_multihit_160` | `empty_160` |
| Empty Trigger | `empty_000` | `050101` |

When a WAV filename only has the UID (and Korean description), the mod builds the prefab name using the rules above for `yy` `01`–`18` ([BmsPrefabNames.cs](../../muse%20dash%20test/Bms/BmsPrefabNames.cs); `03`, `04`, `09`, `15`, and `16` added in v0.18.4, unverified in-game). If the filename writes the exact prefab name with no Hangul, spaces, or parentheses (e.g., `010901_road_1_nor_1.wav`), that name is used directly.

## 6. Boss Actions (`xx=01`)

**Scenes `07` and `08` use different numbers.**

| `yy` | Game: Scenes `01`–`06`, `09`, `10`, `12` | Game: Scenes `07`, `08` | Action Assigned by Mod from BMS (Scene-Independent) |
| --- | --- | --- | --- |
| `01` | Enter `in` | Enter `in` | `in` |
| `02` | Exit `out` | Exit `out` | `out` |
| `03` | Melee 1 | Melee 1 | None |
| `04` | — | Melee 2 | None |
| `05` | Melee 2 | Ranged 1 start | None |
| `06` | — | Ranged 1 end | None |
| `07` | Ranged 1 start | **Ranged 2 start** | Ranged 1 start |
| `08` | Ranged 1 end | **Ranged 2 end** | Ranged 1 end |
| `09` | Ranged 2 start | **Ranged 1→2 switch** | Ranged 2 start |
| `10` | Ranged 2 end | **Ranged 2→1 switch** | Ranged 2 end |
| `11` | Ranged 1→2 switch | — | None |
| `12` | Ranged 2→1 switch | — | None |
| `13` | Mash `multi_atk_48` (`type=8`) | Same | `multi_atk_48` (`type=0`) |
| `14` | Mash then exit `multi_atk_48_end` (`type=8`) | Same | `multi_atk_48_end` (`type=0`) |

- Regardless of scene, the mod uses the numbers in the rightmost column. Copying official chart numbers from Scenes `07` or `08` verbatim will trigger different actions. In BMS, choose numbers **based on the rightmost column**.
- This discrepancy is preserved intentionally: existing custom chart WAVs for Scenes `07` and `08` were authored using the rightmost column (`080109` = Ranged 2 start). The BMS editor's boss labels also follow the rightmost column.
- Game action names: melee `boss_close_atk_1`/`_2`, ranged `boss_far_atk_1_start`/`_end` and `boss_far_atk_2_start`/`_end`, switch `atk_1_to_2`/`atk_2_to_1`.

## 7. Items & Other Special UIDs

| UID | Kind | `type` | Keysounds |
| --- | --- | --- | --- |
| `000201`–`000203` | Heart, ground (Speed 1–3) | `6` | `sfx_hp` |
| `000204`–`000206` | Heart, air (Speed 1–3) | `6` | `sfx_hp` |
| `000301`–`000303` | Music note, ground (Speed 1–3) | `7` | `sfx_score` |
| `000304`–`000306` | Music note, air (Speed 1–3) | `7` | `sfx_score` |
| `0004yy` | Scene toggle | `9` | None |
| `0005xx`–`0011xx` | Gimmick / quiz | `10`–`51` | None |
| `0800…`, `2000xx` | Scene `08`/`20` exclusive (collab items, fish filleting) | `1`, `3`, `6`, `7`, `52`–`54` | — |

## 8. BMS Channels

The mod only reads notes from channels `13`, `14`, `15`, and `18`. Cells on any other channel are discarded.

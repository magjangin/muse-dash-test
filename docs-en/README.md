[한국어](../docs/README.md) · [English](README.md) · [日本語](../docs-ja/README.md) · [简体中文](../docs-zh-CN/README.md)

> This is a translation of the Korean document.

# 📚 Documentation Index

The `muse-dash-custom-chart` documentation is organized into the 7 folders below according to purpose (including `archive/` for preserved past reviews).
If you are new here, we recommend reading in the order **getting-started → architecture → guides**.

---

## 🚪 getting-started/ — Start Here

| Document | Contents |
| --- | --- |
| [MODDING_MINDSET.md](getting-started/MODDING_MINDSET.md) | What really matters in modding (exploration and problem solving, not syntax) |
| [ANALOGIES.md](getting-started/ANALOGIES.md) | Understanding the mod architecture through analogies |
| [MODDING.md](getting-started/MODDING.md) | Complete guide to the experiment mod (build and integration basics) |

## 🏛️ architecture/ — System Architecture & Code Map

| Document | Contents |
| --- | --- |
| [ARCHITECTURE.md](architecture/ARCHITECTURE.md) | Maintenance map and where to start reading |
| [MOD_SYSTEM_BLUEPRINT.md](architecture/MOD_SYSTEM_BLUEPRINT.md) | Integrated system blueprint and technical specification |
| [CODE_REFERENCE.md](architecture/CODE_REFERENCE.md) | Per-file C# reference: roles, classes, and flows |
| [HANDOVER_NOTES.md](architecture/HANDOVER_NOTES.md) | Detailed design intent, measured records, and dead ends |
| [CAST_AND_CUSTOM_TAG_GUIDE.md](architecture/CAST_AND_CUSTOM_TAG_GUIDE.md) | Universal wrapper pattern and dynamic custom tag injection architecture |
| [SPINE_STRUCTURE.md](architecture/SPINE_STRUCTURE.md) | Full game Spine asset & skeleton map (all 909 assets), action contracts, PMA & ½ coordinate measurements, implications for Muse Dash 2, and `tools/spine/` usage |
| [AUDIT_2026-11-14.md](architecture/AUDIT_2026-11-14.md) | Cumulative record of stabilization and full audits (rounds 1–25) |

## 📦 archive/ — Past Review Snapshots (Preserved, in Korean)

| Document | Contents |
| --- | --- |
| [PERFORMANCE_REVIEW_2026-09-20.md](../docs/archive/PERFORMANCE_REVIEW_2026-09-20.md) | Performance search across tracked files, bottleneck candidates, runtime evidence, and verification results (includes follow-up status table at the end) |
| [PERFORMANCE_REVIEW_2026-10-25.md](../docs/archive/PERFORMANCE_REVIEW_2026-10-25.md) | Follow-up review: confirmation of the previous 7 items resolved, plus new candidates such as always-on input hooks for disabled features and unused scene trackers |
| [CODE_REVIEW_2026-11-10.md](../docs/archive/CODE_REVIEW_2026-11-10.md) | Code review: preparation panel search starvation bug, BGM source reference comparison, cleanup of dead `GameBindings` constants, false positives in contraction correction, and what was fixed vs. left as-is |
| [PERFORMANCE_REVIEW_2026-09-20_FILES.md](../docs/archive/PERFORMANCE_REVIEW_2026-09-20_FILES.md) | Snapshot of the file list from the review above (as of the baseline commit; files deleted or moved later are in backticks) |

## 🛠️ guides/ — Authoring, Configuration & Operations Guides

| Document | Contents |
| --- | --- |
| [CUSTOM_CHART_GUIDE.md](guides/CUSTOM_CHART_GUIDE.md) | Creating custom songs, charts, audio, and BGA, and folder layout |
| [BMS_PARSING.md](guides/BMS_PARSING.md) | BMS parsing/mapping rules and cell code specification |
| [NOTE_REFERENCE.md](guides/NOTE_REFERENCE.md) | **Note Reference (Tables)** — NoteType, UID families, `yy` codes, prefab names, and boss action numbers |
| [GIMMICK_NOTES.md](guides/GIMMICK_NOTES.md) | **Gimmick Note Reference** — Per-number effects and BMS authoring rules for 45 screen effects, hidden, stop, auto-hit, and quiz notes |
| [SCENE_CHANGE_NOTES.md](guides/SCENE_CHANGE_NOTES.md) | How to write `0004yy` notes that change backgrounds mid-song, and the `ibms_id` table |
| [DT_RECOMMENDED_TABLE.md](guides/DT_RECOMMENDED_TABLE.md) | Recommended note `dt` table, charter tolerance range, and `info.txt` `dt를 권장 표로 고치기` option |
| [OFFLINE_CUSTOM_SANDBOX_GUIDE.md](guides/OFFLINE_CUSTOM_SANDBOX_GUIDE.md) | Offline sandbox configuration and flag setup |
| [DISCORD_RICH_PRESENCE.md](guides/DISCORD_RICH_PRESENCE.md) | Discord Rich Presence integration specification |
| [LOGGING_AND_TROUBLESHOOTING.md](guides/LOGGING_AND_TROUBLESHOOTING.md) | How to read logs and troubleshooting order |
| [MOBILE_TOUCH_AND_INPUT_GUIDE.md](guides/MOBILE_TOUCH_AND_INPUT_GUIDE.md) | Restored mobile touch settings panel and in-game mouse/touch bridge specification |
| [CUSTOM_SKIN_GUIDE.md](guides/CUSTOM_SKIN_GUIDE.md) | How to create character & note Spine skins, **scale conventions** (skin file ½ coordinates vs. mod original scale × 2), file placement, animation names, and log checks |
| [CHECKLIST.md](guides/CHECKLIST.md) | Pre-change and pre-release checklist (only real incident points included) |

## 🧪 experiments/ — Per-Feature Experiment Records

| Document | Contents |
| --- | --- |
| [NOTE_EXPERIMENTS.md](experiments/NOTE_EXPERIMENTS.md) | How to experiment with spawning notes via the `ExperimentNotes` array |
| [BOSS_EXPERIMENTS.md](experiments/BOSS_EXPERIMENTS.md) | Boss action triggers and boss prefab swapping |
| [SCENE_BACKGROUND_SWAP.md](experiments/SCENE_BACKGROUND_SWAP.md) | How scene swapping changes only the background while preserving note identity |
| [UID_INJECTION.md](experiments/UID_INJECTION.md) | Early design and exploration notes for virtual song UID registration |
| [DIALOG_INJECTION.md](experiments/DIALOG_INJECTION.md) | Design and measured records for custom song dialog injection (on hold) |
| [GHOST_NOTE_ALPHA_HOLD.md](experiments/GHOST_NOTE_ALPHA_HOLD.md) | How rewriting Spine alpha keys keeps ghost notes visible, and fixing cache invalidation (pointer key) |
| [NOTE_SPEED_DT.md](experiments/NOTE_SPEED_DT.md) | Measured `dt` by note speed — speed digit in UID `yy` and Spine appear animation length (frames/30) |
| [HOLD_BAR_LENGTH_DT.md](experiments/HOLD_BAR_LENGTH_DT.md) | Final `dt` table per note family (verified in-game across all families), and root cause/fix for hold bar tails passing early due to `dt` mismatch |
| [ARKNIGHTS_SCENE_INTRO.md](experiments/ARKNIGHTS_SCENE_INTRO.md) | `OPERATION 0-2` intro card logic for Arknights songs (song UID → operation number table, enabled by album), and expected behavior in custom songs (research only) |
| [CHARACTER_SKILL_LOGIC.md](experiments/CHARACTER_SKILL_LOGIC.md) | Full table of values character & Elfin skills write to `BattleProperty`, and Little Devil Marija HP drain path |
| [JUDGMENT_BAR_TIMING.md](experiments/JUDGMENT_BAR_TIMING.md) | Verification record comparing JudgmentBar error calculation against game judgment logic via REA (same clock, difference in read timing and color criteria) |
| [NOTE_SKIN_INJECTION.md](experiments/NOTE_SKIN_INJECTION.md) | Feasibility of note Spine skin replacement: note spawn path (`PreloadGameObject` → `Init`), per-prefab action contracts (animation names), original asset format (binary `.skel`, scale 0.005, shared atlas), and `skin test/note/{skeleton_name}/` injection implementation (verified in-game on Scene 04, 2026-11-11) |
| [CUSTOM_BACKGROUND_FEASIBILITY.md](experiments/CUSTOM_BACKGROUND_FEASIBILITY.md) | Custom battle background feasibility (based on `scene_10`, including 19 `scene_12` background Spines and Arknights scene Easter eggs): single `InitSceneObject` spawn path, `CryptonSceneHandler` `miku`/`rin_len` variant selection, layer structure (`SpriteRenderer` + new `Scrollable` scroll, repeat interval/speed table), confirmation of no sprite curves, 3 options (sprite replacement / layer addition / fully custom scene), lobby background theme path (research only) |
| [SCENE04_CUSTOM_BACKGROUND_TEST.md](experiments/SCENE04_CUSTOM_BACKGROUND_TEST.md) | In-game measurement of replacing `scene_04` background sprites with same-named PNGs (Option A): 332/660 replaced in logs, 0 `[ERROR]`, visual confirmation, and failed attempts for hiding/tinting/outlines |
| [CUSTOM_BACKGROUND_OTHER_SCENES.md](experiments/CUSTOM_BACKGROUND_OTHER_SCENES.md) | Custom background feasibility: exhaustive survey of remaining scene bundles outside `scene_10` (`01`–`09`, `11`, `touhou_black`, `_cy`/`_fool`/`dave`/`common` bundles): 0 sprite replacement curves across all scenes, legacy `Animator` scroll in `01`–`09` vs. new `Scrollable` in `10`–`12`, per-scene Spine/variant/large sprite tables, `scene_11` reusing `scene_10` art (52/53), starting candidates `04` and `touhou_black` (research only, `scripts/scene_survey.py`) |
| [NOTE_COLOR_TINTING.md](experiments/NOTE_COLOR_TINTING.md) | Measurements on tinting note colors by note type (reference code only, not included in the current mod) |
| [HIDDEN_SHEET_LOGIC.md](experiments/HIDDEN_SHEET_LOGIC.md) | Hidden chart activation methods (long-press jacket, rapid taps, difficulty switch sequence, date), popup/tip system (including the `mopemope` red text Easter egg), and IL analysis of the `_map4` swap path during play (research only) |
| [CHARACTER_SKILL_IDEAS.md](experiments/CHARACTER_SKILL_IDEAS.md) | Ideas, IL analysis, and measurements for Bad Girl Rin / Robot-233 999 count and Yume gear breaking (on hold, code on local branch only) |
| [ACHIEVEMENT_CARD_LOGIC.md](experiments/ACHIEVEMENT_CARD_LOGIC.md) | Analysis of achievement & profile card data and display paths |
| [CUSTOM_ROLE_SLOT_EXPERIMENT.md](experiments/CUSTOM_ROLE_SLOT_EXPERIMENT.md) | Feasibility investigation and experiment notes for expanding custom character slots |

## 🔮 muse-dash-2/ — Preparing for the Sequel

| Document | Contents |
| --- | --- |
| [MUSE_DASH_2_SPECULATIVE_GUIDE.md](muse-dash-2/MUSE_DASH_2_SPECULATIVE_GUIDE.md) | Preliminary modding guide and ILSpy search strategy for Muse Dash 2 |
| [MD2_TAG_RETARGET_MAP.md](muse-dash-2/MD2_TAG_RETARGET_MAP.md) | Tag/category system retargeting comparison map for MD2 |

## 🔍 inferred_game_code/ — Reverse-Inferred Original Game Code

A collection of documents covering internal game classes. **Only `CollabExpiration_Reconstruction.md` is a record measured directly from the actual game**, while the remaining five (`DBStageInfo`, `GameMusicScene`, `NoteController`, `SaveDataManager`, `StageBattleComponent`) are **pseudocode (guesses)** inferred from patch code. Before relying on them as evidence, read the notice in [inferred_game_code/README.md](inferred_game_code/README.md) first.

| Document | Nature |
| --- | --- |
| [CollabExpiration_Reconstruction.md](inferred_game_code/CollabExpiration_Reconstruction.md) | Measured (collaboration expiration date check) |
| [DBStageInfo](inferred_game_code/DBStageInfo_Reconstruction.md) · [GameMusicScene](inferred_game_code/GameMusicScene_Reconstruction.md) · [NoteController](inferred_game_code/NoteController_Reconstruction.md) · [SaveDataManager](inferred_game_code/SaveDataManager_Reconstruction.md) · [StageBattleComponent](inferred_game_code/StageBattleComponent_Reconstruction.md) | Inferred pseudocode |

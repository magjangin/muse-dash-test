[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> This is a translation of the Korean document.

# 📚 Documentation Index

The `muse-dash-custom-chart` documentation is organized into the 7 folders below according to purpose (including `archive/` for preserved past reviews).
If you are new here, we recommend reading in the order **getting-started → architecture → guides**.

---

## 🚪 getting-started/ — Start Here

| Document | Contents |
| --- | --- |
| [MODDING_MINDSET.en.md](getting-started/MODDING_MINDSET.en.md) | What really matters in modding (exploration and problem solving, not syntax) |
| [ANALOGIES.en.md](getting-started/ANALOGIES.en.md) | Understanding the mod architecture through analogies |
| [MODDING.en.md](getting-started/MODDING.en.md) | Complete guide to the experiment mod (build and integration basics) |

## 🏛️ architecture/ — System Architecture & Code Map

| Document | Contents |
| --- | --- |
| [ARCHITECTURE.en.md](architecture/ARCHITECTURE.en.md) | Maintenance map and where to start reading |
| [MOD_SYSTEM_BLUEPRINT.en.md](architecture/MOD_SYSTEM_BLUEPRINT.en.md) | Integrated system blueprint and technical specification |
| [CODE_REFERENCE.en.md](architecture/CODE_REFERENCE.en.md) | Per-file C# reference: roles, classes, and flows |
| [HANDOVER_NOTES.en.md](architecture/HANDOVER_NOTES.en.md) | Detailed design intent, measured records, and dead ends |
| [CAST_AND_CUSTOM_TAG_GUIDE.en.md](architecture/CAST_AND_CUSTOM_TAG_GUIDE.en.md) | Universal wrapper pattern and dynamic custom tag injection architecture |
| [SPINE_STRUCTURE.en.md](architecture/SPINE_STRUCTURE.en.md) | Full game Spine asset & skeleton map (all 909 assets), action contracts, PMA & ½ coordinate measurements, implications for Muse Dash 2, and `tools/spine/` usage |
| [AUDIT_2026-11-14.en.md](architecture/AUDIT_2026-11-14.en.md) | Cumulative record of stabilization and full audits (rounds 1–25) |

## 📦 archive/ — Past Review Snapshots (Preserved, in Korean)

| Document | Contents |
| --- | --- |
| [PERFORMANCE_REVIEW_2026-09-20.md](archive/PERFORMANCE_REVIEW_2026-09-20.md) | Performance search across tracked files, bottleneck candidates, runtime evidence, and verification results (includes follow-up status table at the end) |
| [PERFORMANCE_REVIEW_2026-10-25.md](archive/PERFORMANCE_REVIEW_2026-10-25.md) | Follow-up review: confirmation of the previous 7 items resolved, plus new candidates such as always-on input hooks for disabled features and unused scene trackers |
| [CODE_REVIEW_2026-11-10.md](archive/CODE_REVIEW_2026-11-10.md) | Code review: preparation panel search starvation bug, BGM source reference comparison, cleanup of dead `GameBindings` constants, false positives in contraction correction, and what was fixed vs. left as-is |
| [PERFORMANCE_REVIEW_2026-09-20_FILES.md](archive/PERFORMANCE_REVIEW_2026-09-20_FILES.md) | Snapshot of the file list from the review above (as of the baseline commit; files deleted or moved later are in backticks) |

## 🛠️ guides/ — Authoring, Configuration & Operations Guides

| Document | Contents |
| --- | --- |
| [CUSTOM_CHART_GUIDE.en.md](guides/CUSTOM_CHART_GUIDE.en.md) | Creating custom songs, charts, audio, and BGA, and folder layout |
| [BMS_PARSING.en.md](guides/BMS_PARSING.en.md) | BMS parsing/mapping rules and cell code specification |
| [NOTE_REFERENCE.en.md](guides/NOTE_REFERENCE.en.md) | **Note Reference (Tables)** — NoteType, UID families, `yy` codes, prefab names, and boss action numbers |
| [GIMMICK_NOTES.en.md](guides/GIMMICK_NOTES.en.md) | **Gimmick Note Reference** — Per-number effects and BMS authoring rules for 45 screen effects, hidden, stop, auto-hit, and quiz notes |
| [SCENE_CHANGE_NOTES.en.md](guides/SCENE_CHANGE_NOTES.en.md) | How to write `0004yy` notes that change backgrounds mid-song, and the `ibms_id` table |
| [DT_RECOMMENDED_TABLE.en.md](guides/DT_RECOMMENDED_TABLE.en.md) | Recommended note `dt` table, charter tolerance range, and `info.txt` `dt를 권장 표로 고치기` option |
| [OFFLINE_CUSTOM_SANDBOX_GUIDE.en.md](guides/OFFLINE_CUSTOM_SANDBOX_GUIDE.en.md) | Offline sandbox configuration and flag setup |
| [DISCORD_RICH_PRESENCE.en.md](guides/DISCORD_RICH_PRESENCE.en.md) | Discord Rich Presence integration specification |
| [LOGGING_AND_TROUBLESHOOTING.en.md](guides/LOGGING_AND_TROUBLESHOOTING.en.md) | How to read logs and troubleshooting order |
| [MOBILE_TOUCH_AND_INPUT_GUIDE.en.md](guides/MOBILE_TOUCH_AND_INPUT_GUIDE.en.md) | Restored mobile touch settings panel and in-game mouse/touch bridge specification |
| [CUSTOM_SKIN_GUIDE.en.md](guides/CUSTOM_SKIN_GUIDE.en.md) | How to create character & note Spine skins, **scale conventions** (skin file ½ coordinates vs. mod original scale × 2), file placement, animation names, and log checks |
| [CHECKLIST.en.md](guides/CHECKLIST.en.md) | Pre-change and pre-release checklist (only real incident points included) |

## 🧪 experiments/ — Per-Feature Experiment Records

| Document | Contents |
| --- | --- |
| [NOTE_EXPERIMENTS.en.md](experiments/NOTE_EXPERIMENTS.en.md) | How to experiment with spawning notes via the `ExperimentNotes` array |
| [BOSS_EXPERIMENTS.en.md](experiments/BOSS_EXPERIMENTS.en.md) | Boss action triggers and boss prefab swapping |
| [SCENE_BACKGROUND_SWAP.en.md](experiments/SCENE_BACKGROUND_SWAP.en.md) | How scene swapping changes only the background while preserving note identity |
| [UID_INJECTION.en.md](experiments/UID_INJECTION.en.md) | Early design and exploration notes for virtual song UID registration |
| [DIALOG_INJECTION.en.md](experiments/DIALOG_INJECTION.en.md) | Design and measured records for custom song dialog injection (on hold) |
| [GHOST_NOTE_ALPHA_HOLD.en.md](experiments/GHOST_NOTE_ALPHA_HOLD.en.md) | How rewriting Spine alpha keys keeps ghost notes visible, and fixing cache invalidation (pointer key) |
| [NOTE_SPEED_DT.en.md](experiments/NOTE_SPEED_DT.en.md) | Measured `dt` by note speed — speed digit in UID `yy` and Spine appear animation length (frames/30) |
| [HOLD_BAR_LENGTH_DT.en.md](experiments/HOLD_BAR_LENGTH_DT.en.md) | Final `dt` table per note family (verified in-game across all families), and root cause/fix for hold bar tails passing early due to `dt` mismatch |
| [ARKNIGHTS_SCENE_INTRO.en.md](experiments/ARKNIGHTS_SCENE_INTRO.en.md) | `OPERATION 0-2` intro card logic for Arknights songs (song UID → operation number table, enabled by album), and expected behavior in custom songs (research only) |
| [CHARACTER_SKILL_LOGIC.en.md](experiments/CHARACTER_SKILL_LOGIC.en.md) | Full table of values character & Elfin skills write to `BattleProperty`, and Little Devil Marija HP drain path |
| [JUDGMENT_BAR_TIMING.en.md](experiments/JUDGMENT_BAR_TIMING.en.md) | Verification record comparing JudgmentBar error calculation against game judgment logic via REA (same clock, difference in read timing and color criteria) |
| [NOTE_SKIN_INJECTION.en.md](experiments/NOTE_SKIN_INJECTION.en.md) | Feasibility of note Spine skin replacement: note spawn path (`PreloadGameObject` → `Init`), per-prefab action contracts (animation names), original asset format (binary `.skel`, scale 0.005, shared atlas), and `skin test/note/{skeleton_name}/` injection implementation (verified in-game on Scene 04, 2026-11-11) |
| [CUSTOM_BACKGROUND_FEASIBILITY.en.md](experiments/CUSTOM_BACKGROUND_FEASIBILITY.en.md) | Custom battle background feasibility (based on `scene_10`, including 19 `scene_12` background Spines and Arknights scene Easter eggs): single `InitSceneObject` spawn path, `CryptonSceneHandler` `miku`/`rin_len` variant selection, layer structure (`SpriteRenderer` + new `Scrollable` scroll, repeat interval/speed table), confirmation of no sprite curves, 3 options (sprite replacement / layer addition / fully custom scene), lobby background theme path (research only) |
| [SCENE04_CUSTOM_BACKGROUND_TEST.en.md](experiments/SCENE04_CUSTOM_BACKGROUND_TEST.en.md) | In-game measurement of replacing `scene_04` background sprites with same-named PNGs (Option A): 332/660 replaced in logs, 0 `[ERROR]`, visual confirmation, and failed attempts for hiding/tinting/outlines |
| [CUSTOM_BACKGROUND_OTHER_SCENES.en.md](experiments/CUSTOM_BACKGROUND_OTHER_SCENES.en.md) | Custom background feasibility: exhaustive survey of remaining scene bundles outside `scene_10` (`01`–`09`, `11`, `touhou_black`, `_cy`/`_fool`/`dave`/`common` bundles): 0 sprite replacement curves across all scenes, legacy `Animator` scroll in `01`–`09` vs. new `Scrollable` in `10`–`12`, per-scene Spine/variant/large sprite tables, `scene_11` reusing `scene_10` art (52/53), starting candidates `04` and `touhou_black` (research only, `scripts/scene_survey.py`) |
| [NOTE_COLOR_TINTING.en.md](experiments/NOTE_COLOR_TINTING.en.md) | Measurements on tinting note colors by note type (reference code only, not included in the current mod) |
| [HIDDEN_SHEET_LOGIC.en.md](experiments/HIDDEN_SHEET_LOGIC.en.md) | Hidden chart activation methods (long-press jacket, rapid taps, difficulty switch sequence, date), popup/tip system (including the `mopemope` red text Easter egg), and IL analysis of the `_map4` swap path during play (research only) |
| [CHARACTER_SKILL_IDEAS.en.md](experiments/CHARACTER_SKILL_IDEAS.en.md) | Ideas, IL analysis, and measurements for Bad Girl Rin / Robot-233 999 count and Yume gear breaking (on hold, code on local branch only) |
| [ACHIEVEMENT_CARD_LOGIC.en.md](experiments/ACHIEVEMENT_CARD_LOGIC.en.md) | Analysis of achievement & profile card data and display paths |
| [CUSTOM_ROLE_SLOT_EXPERIMENT.en.md](experiments/CUSTOM_ROLE_SLOT_EXPERIMENT.en.md) | Feasibility investigation and experiment notes for expanding custom character slots |

## 🔮 muse-dash-2/ — Preparing for the Sequel

| Document | Contents |
| --- | --- |
| [MUSE_DASH_2_SPECULATIVE_GUIDE.en.md](muse-dash-2/MUSE_DASH_2_SPECULATIVE_GUIDE.en.md) | Preliminary modding guide and ILSpy search strategy for Muse Dash 2 |
| [MD2_TAG_RETARGET_MAP.en.md](muse-dash-2/MD2_TAG_RETARGET_MAP.en.md) | Tag/category system retargeting comparison map for MD2 |

## 🔍 inferred_game_code/ — Reverse-Inferred Original Game Code

A collection of documents covering internal game classes. **Only `CollabExpiration_Reconstruction.en.md` is a record measured directly from the actual game**, while the remaining five (`DBStageInfo`, `GameMusicScene`, `NoteController`, `SaveDataManager`, `StageBattleComponent`) are **pseudocode (guesses)** inferred from patch code. Before relying on them as evidence, read the notice in [inferred_game_code/README.en.md](inferred_game_code/README.en.md) first.

| Document | Nature |
| --- | --- |
| [CollabExpiration_Reconstruction.en.md](inferred_game_code/CollabExpiration_Reconstruction.en.md) | Measured (collaboration expiration date check) |
| [DBStageInfo](inferred_game_code/DBStageInfo_Reconstruction.en.md) · [GameMusicScene](inferred_game_code/GameMusicScene_Reconstruction.en.md) · [NoteController](inferred_game_code/NoteController_Reconstruction.en.md) · [SaveDataManager](inferred_game_code/SaveDataManager_Reconstruction.en.md) · [StageBattleComponent](inferred_game_code/StageBattleComponent_Reconstruction.en.md) | Inferred pseudocode |

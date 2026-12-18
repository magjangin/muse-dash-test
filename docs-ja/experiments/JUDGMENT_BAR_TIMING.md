[한국어](../../docs/experiments/JUDGMENT_BAR_TIMING.md) · [English](../../docs-en/experiments/JUDGMENT_BAR_TIMING.md) · [日本語](JUDGMENT_BAR_TIMING.md) · [简体中文](../../docs-zh-CN/experiments/JUDGMENT_BAR_TIMING.md)

> このドキュメントは韓国語版の翻訳です。

# 判定バー誤差計算点検（REA）

判定バー（[JudgmentBar.cs](../../muse%20dash%20test/Patches/Battle/Hud/JudgmentBar.cs)）が表示する誤差がゲームが実際に判定へ使った誤差と同じか、ゲーム本体を REA（Ghidra）で逆コンパイルして対照した記録です。

- 点検日：2026-10-25、ゲーム 6.7.0（IL2CPP）、MOD v0.11.0
- 手法：`GameAssembly.dll` から対象関数のみ `rea-hwa/tools/pe_slice.py` で切り出し REA `open_binary`（provider `ghidra`） → `procedure_pseudo_code`。フィールド位置は `cpp2il_out` を `ilspycmd -t` で確認しました。
- **静的解析のみ行いました。** 下記「要確認」項目は実機ログで確定する必要があります。MOD コードは変更していません。

---

## 1. ゲームが判定する方式（確認済み）

| 段階 | ゲーム関数 | 行うこと |
| --- | --- | --- |
| 基準時計 | `GameGlobal.stopwatch`（`System.Diagnostics.Stopwatch`） | 曲開始から流れた実時間 |
| 曲時刻 | `StageBattleComponent.timeFromMusicStart`（RVA `0x1D77440`） | `stopwatch.ElapsedMilliseconds / 1000`（秒、float） |
| 入力時刻 | `TouchScript.KeyHandler`（RVA `0x531CE0`） | キーを押したその場で `TouchScript.tickTime = timeFromMusicStart` |
| 判定マス照会 | `GameTouchPlay.TouchActionResult`（RVA `0x1E684A0`） → `StageBattleComponent.GetTimeNodeByTick(float)`（RVA `0x1D71C30`） | `GameGlobal.gTouch.tickTime` を `(int)(tick * 1000)` ms キーへ変換し `m_TimeNodeOrders` からその ms の判定マス一覧を探索 |
| 判定マス | `TimeNodeOrderFactory.CreateNoteTicks` → `TimeNodeOrder.CopyTimeNodeOrder` | ノーツ時刻前後に **1ms 間隔** マスを作り、マスの ms 誤差がそのノーツのパーフェクト範囲を超えると `result = Great(3)`、そうでなければ `Prefect(4)` |
| 判定範囲 | `NoteConfigData.left/right_perfect_range`、`left/right_great_range` ＋ `BattleProperty.hitRangeAddValue`（`TimeNodeOrderFactory.RangeFixed`） | **ノーツごとに** 範囲が別々にあり、キャラスキルで広がり得る（例：`BlackSkill` +0.01秒） |
| 結果伝達 | `GameTouchPlay.TouchResult(idx, resultCode, actionType, tno, ...)` | 見つけたマスの `result` を `resultCode` として渡す |

すなわちゲームが実際に使った誤差は **`tickTime − ノーツ時刻`（1ms 単位）** であり、判定ランクはその誤差を **ノーツ別範囲** と比較して決まります。

## 2. 判定バーが行っていた方式

```csharp
float gap = (GameGlobal.gGameMusic.m_LastMusicTick / 1000f) - (float)tno.md.tick;   // TouchResult Postfix
// 色: |gap| <= 50ms 金、<= 130ms 緑、それ以外は早い(青)/遅い(赤)
```

- `GameMusic.m_LastMusicTick` は `GameMusicFixTimerUpdate`（RVA `0x4956F0`）と `GameMusicTimerUpdate`（RVA `0x4957D0`）が `(float)StageBattleComponent.realTimeTick` で埋めます。`realTimeTick`（RVA `0x1D772A0`）は `stopwatch.ElapsedMilliseconds` です。

## 3. 対照結果

| 項目 | 判定 | 内容 |
| --- | --- | --- |
| 時計 | ✅ 同じ | 両方とも `GameGlobal.stopwatch`。単位（ms → 秒変換）も合っています。 |
| 読取時点 | ⚠️ 異なる（要確認） | ゲームは **キーを押した瞬間** `tickTime` に格納し、判定バーは **最後の GameMusic タイマー更新時** に格納された `m_LastMusicTick` を使います。同フレーム内ならほぼ差はありませんが、更新順・周期によっては最大1更新間隔分ずれ得ます。大きさは実測が必要です。ゲームが判定に使った値そのままが欲しければ `GameGlobal.gTouch.tickTime − md.tick` が正確です。 |
| 判定マス単位 | ✅ 問題なし | ゲームマスが 1ms 間隔のため判定バーの ms 表示と桁が合っています。 |
| 色基準（±50 / ±130ms） | ⚠️ ゲームと異なり得る | ゲームはノーツごとにパーフェクト・グレート範囲が別にありスキル（`hitRangeAddValue`）で広がります。判定バーは固定値のため実判定と色が食い違い得ます（例：ブラックマリヤでパーフェクトなのに緑）。ノーツ別実値は静的に未確認。実ランクを使うなら `resultCode`（または `tno.result`）で色を選ぶ方が正確です。 |
| 強制パーフェクトとの関係 | ✅ 問題なし | 色が誤差だけ見て決まるため、強制パーフェクトが `resultCode` を変えても判定バーは実際のタイミングを表示します（意図通り）。 |
| ホールド・連打除外 | ✅ 正しい | ホールド中間・末尾と連打は `OnControllerHit` が押している間マスごとに `TouchResult` を呼ぶため（`LongPressController` ISIL）、`isLongPressing`/`isLongPressEnd`/`isMuling` マスを弾くのが正しいです。ホールド頭は通常打撃と同様に記録されます。 |
| コメント誤り | 📝 コードコメント | フックの `// Miss(0)` コメントは誤りです。`TaskResult` は `None=0, Miss=1, Cool=2, Great=3, Prefect=4` です。コードは `resultCode == 0`（None）のみ弾き、マスのない入力は `TouchResult` まで来ません。 |

## 4. 結論

誤差の **時計と単位は合っています。** ただし2点はゲームが判定に使った値と異なり得ます。

1. 読取時点：`m_LastMusicTick` の代わりに `GameGlobal.gTouch.tickTime` を使えばゲームと同じ値になります。
2. 色基準：固定 ±50/±130ms の代わりに `resultCode` でランクを選べばノーツ別範囲とスキル補正まで反映されます。

両方ともコード修正が必要なため今回の点検では記録のみ行いました。直す前に実機ログで1番の実際のずれ大きさ（`m_LastMusicTick` vs `tickTime`）を測れば優先順位を決められます。

---

## 5. 2026-11-29 修正反映（`fix/judgment-detection`）

上記結論1・2および `resultCode` フィルタリング誤りを `JudgmentBar.cs` に反映しました。

- **打撃判定フィルタリング**：`resultCode == 0` のみ弾いていたのを、実際の打撃判定（`Cool=2`、`Great=3`、`Prefect=4`）のみ通すよう修正（`None=0`、`Miss=1`、`JumpOver=5`、`Fever=6` 除外）。
- **入力時刻補正**：`GameGlobal.gTouch.tickTime` を優先使用しつつ、オートプレイ等 `KeyHandler` を通らない経路で更新されていない古い `tickTime` を使わないよう `m_LastMusicTick / 1000f` と 0.25秒以内のときのみ採用し、それ以外は `m_LastMusicTick / 1000f` へフォールバック。
- **色・文言基準**：通常プレイでは `resultCode`（`Prefect` / `Great` / `Cool`）に従いノーツ別判定範囲とスキル補正を反映し、強制パーフェクト（`ForcePerfect`）がオンの間のみ従来誤差基準（±50/±130ms）で実タイミングを表示します。

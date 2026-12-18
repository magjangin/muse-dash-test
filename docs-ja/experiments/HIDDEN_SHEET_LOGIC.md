[한국어](../../docs/experiments/HIDDEN_SHEET_LOGIC.md) · [English](../../docs-en/experiments/HIDDEN_SHEET_LOGIC.md) · [日本語](HIDDEN_SHEET_LOGIC.md) · [简体中文](../../docs-zh-CN/experiments/HIDDEN_SHEET_LOGIC.md)

> このドキュメントは韓国語版の翻訳です。

# 隠し譜面（Hidden Sheet）ロジック — ISIL 読解記録

ゲームがいつ隠し譜面を解放し、解放後に何を変更し、プレイ時にどの譜面を読み込むのかを ISIL で読み取った記録です。
**調査のみ行いました。** Mod コードには何も反映しておらず、ゲーム内での実測も行っていません。

- 調査日：2026-11-08
- ゲーム：Muse Dash 6.7.0（`H:\muse dash hwa`、Il2Cpp）
- 出典
  - ISIL：`Cpp2IL.exe --game-path "H:/muse dash hwa" --output-as isil` → `IsilDump/Assembly-CSharp/SpecialSongManager.txt`、`SpecialSongManager_NestedType___c__DisplayClass41_0.txt`、`Assets/Scripts/UI/Panels/PnlStage.txt`、`StageBtnPlaySpecial.txt`
  - フィールドオフセット：`cpp2il_out/Assembly-CSharp.dll` に対して `ilspycmd -t <型>`

読解が不確実な箇所は**（推定）**と表記しています。

---

## 1. 登場する型とフィールド

### `HideMusicInfo`（`DBConfigHideMusic` の行、サーバー/設定由来）

| オフセット | フィールド | 意味 |
|---|---|---|
| 0x20 | `musicUid` | 曲 uid |
| 0x28 | `invokeType` | 発動方式。`HideMapInvokeType`：0 None、1 LongPress（アルバムカバー/ジャケット長押し）、2 DifficultySwitch、3 MultiClick、4 Other |
| 0x2C | `diffIndex` | 隠し譜面が掛かる難易度枠（1 Easy、2 Hard、3 Master） |
| 0x30 | `hideShowMaster` | （今回の読解経路では未使用） |
| 0x34 | `changedIndex` | 実際に読み込む譜面番号。通常 4 → `<曲>_map4` |
| 0x38 | `handleType` | 発動後の処理方式。0 なら曲別ハードコーディング分岐、0 以外なら一般経路（6節） |

`DBConfigHideMusic`：`m_Items`（0x38、`List<HideMusicInfo>`）、`m_HideMusicObjectMapping`（0x40、uid → `HideMusicInfo`）。

### `SpecialSongManager.HideBmsInfo`（マネージャが生成するランタイムコピー）

| オフセット | フィールド | 値 |
|---|---|---|
| 0x10 | `musicUid` | |
| 0x18 | `triggerDiff` | `HideMusicInfo.diffIndex`。-1 なら難易度不問 |
| 0x20 | `extraCondition` | `Func<bool>` |
| 0x28 | `resultMapName` | 差し替えて読み込む譜面アセット名 |
| 0x30 | `m_HideDiff` | `HideMusicInfo.changedIndex` |

コンストラクタ：`HideBmsInfo(string musicUid, int triggerDiff, int hideDiff, string resultMap, Func<bool> extraCondition = null)`

### `SpecialSongManager` 主なフィールド

| オフセット | フィールド | 用途 |
|---|---|---|
| 0x28 | `m_HideBmsInfos` | uid → `HideBmsInfo` |
| 0x30 | `m_ConfigHideMusic` | `DBConfigHideMusic` |
| 0x40 | `m_RecordChangedValue` | 難易度切り替え履歴文字列（DifficultySwitch） |
| 0x48 | `m_IsInvokeHideDic` | uid → 発動済みかどうか |
| 0x50 | `m_PrevMusicUid` | 連打カウント基準曲 |
| 0x5C | `m_ClickTglIndex` | 連打カウント基準難易度タブ |
| 0x60 | `m_DiffTglClickCount` | 連打カウント |
| 0x68 | `m_GameInTime` | 日付イベント判定時刻（`InitHideBmsInfoDic` にて `DateTime.Now`） |

---

## 2. データ準備 — `InitHideBmsInfoDic()`

1. `InitManager()` を呼び、`m_GameInTime = DateTime.Now` を保存します。
2. `m_HideBmsInfos` がすでにあれば終了します。1回だけ作成します。
3. `m_ConfigHideMusic.m_HideMusicObjectMapping` を巡回し、曲ごとに：
   - `diffIndex` と `changedIndex` が**両方 -1** ならスキップします。
   - `musicInfo = DBMusicTag.GetMusicInfoFromAll(uid)`
   - `resultMapName = string.Format("{0}{1}", musicInfo.mapName, changedIndex)` → 例：`xxx_map` + `4`
   - `extraCondition` = `<>c__DisplayClass41_0.<InitHideBmsInfoDic>b__2`
   - `new HideBmsInfo(uid, diffIndex, changedIndex, resultMapName, extraCondition)` を辞書に登録します。
4. 日付イベントの2曲をコード内で直接追加します。

| uid | triggerDiff | hideDiff | resultMap | extraCondition |
|---|---|---|---|---|
| `4-5` | 2 (Hard) | 4 | `goodtek_map4` | `b__41_0`：`m_GameInTime` が **4月1日** |
| `8-3` | -1 (不問) | 4 | `sweet_witch_girl_map4` | `b__41_1`：`m_GameInTime` が **11月1日** |

`b__2` の本体は `return __4__this.IsInvokeHideBms(pair.Key);` です。巡回対象曲のキーで該当曲がすでに発動済みかを判定します。

---

## 3. プレイ時点での譜面差し替え — `HideBmsCheck(MusicInfo selectedMusic, ref int selectedDifficulty)` → `string`

1. `InitHideBmsInfoDic()`（1回のみ作成される）
2. グローバルフラグ（`GlobalDataBase` 静的フィールド 0x38 オブジェクトの 0x10 bool、**（推定）弾幕モード**）がオンであり、`DBMusicTagDefine.GetBarrageIndex(uid) >= 0` であれば
   `selectedDifficulty = 5`、`return null`。
3. `m_HideBmsInfos.TryGetValue(uid, out info)` が失敗すれば `null`。
4. `extra = info.extraCondition?.Invoke() ?? true`
   `diffOk = info.triggerDiff == -1 || info.triggerDiff == selectedDifficulty`
5. `extra && diffOk` なら `selectedDifficulty = info.m_HideDiff` に変更して `info.resultMapName` を返します。そうでなければ `null`。

すなわち発動済みの曲を指定難易度枠で開始すると、難易度番号が 4 に変わり `<曲>_map4` が読み込まれます。

---

## 4. 発動方式

### 3 `MultiClick` — `OnDiffToggleClicked(int tglIndex, bool isOn)`

条件：現在の曲の `invokeType == 3`、`isOn`、未発動。

```
if (m_PrevMusicUid != uid) { m_DiffTglClickCount = 1; m_PrevMusicUid = uid; }
if (m_ClickTglIndex != tglIndex) { m_DiffTglClickCount = 1; m_ClickTglIndex = tglIndex; }
m_DiffTglClickCount++;
if (m_DiffTglClickCount >= 10) InvokeHideBms(music);
```

同じ曲で同じ難易度タブを連続タップすると発動します。リセット直後は 1 からすぐ 2 になるため、**約9回クリック**です。
`OnDiffClicked(MusicInfo, int, bool)` も同じカウントロジックですが、こちらには `invokeType` チェックがありません（呼び出し側で弾いていると見られる、**（推定）**）。

### 2 `DifficultySwitch` — `OnDifficultyChanged(sender, rev, args)`

条件：`invokeType == 2`、未発動。曲が変わると履歴をクリアします。
難易度が変わるたびに現在の難易度番号を `m_RecordChangedValue` の末尾へ追加し、履歴に **`"321232123"`** が含まれていれば `InvokeHideBms` を呼びます。
達人（Master）→ 玄人（Hard）→ 達人以外（Easy）→ Hard → Master → Hard → Easy → Hard → Master の順です。

### 1 `LongPress`（アルバムカバー/ジャケット長押し）— `StageBtnPlaySpecial.Update` → `HandleHideBms`

ゲーム内選曲画面でプレイヤーが**曲のアルバムカバー（ジャケットイラスト）領域を長押ししている**と発動するロジックです。
コード上ではカバー領域にオーバーレイされたコンポーネント名が `StageBtnPlaySpecial` となっているため「プレイボタン」のように見えますが、実際には**カバー（ジャケット）を長押しするインタラクション**です。

- `SpecialSongManager.IsSpecialMusic()` な曲でカバー領域（`StageBtnPlaySpecial`）を押し続けると、円形リングゲージ（`Image.fillAmount`、`btnPress`）が溜まります。ゲージが満タン（フィールド 0x24 の値に到達）になると `HandleHideBms` が実行されます。
- 押したままドラッグして指定距離（フィールド 0x38、`m_DeadDistance`）を外れると発動がキャンセルされます。
- **ゲージが満タンになるまでに必要なホールド時間**は C# コードではなくプレハブのシリアライズ値であるため実測が必要です。
- `86-0`、`86-1`、`86-4`（Rotaeno コラボ等）は `HandleHideBms` 内で別分岐に入り、`PnlRotaenoSpecial` パネルを開く特殊演出があります。
- `PnlStage.OnInvokeLongPressHideBms` は解放後すぐに `OnBtnPlayClicked()` を呼び出してバトルへ突入します。

### 専用ジェスチャ — `InputListener()`

現在の曲がまだ未発動のとき：
- `22-1`：`UpdateFDInput()`。画面4象限ベースの入力記録（`RecordFDInput`、`GetScreenQuadrant`、`SetFDOperationInfo`）
- `34-5`：`UpdateXInput()`。X字入力（`XInputCalc`）

詳細パターン（`m_OperationInfos`、`m_CircleData`）は今回読んでいません。

### 日付による強制発動 — `PnlStage.SetHideDifficulty()`

- `BattleHelper.isFool` なら `InvokeHideBms(4-5)`
- `BattleHelper.isHalloween` なら `InvokeHideBms(8-3)`

---

## 5. 発動状態 — `IsInvokeHideBms(string musicUid)`

| uid | 結果 |
|---|---|
| `42-0` | グローバルフラグ（3節2番と同じフラグ、**（推定）弾幕モード**）がオンなら `true`。オフなら下の辞書参照へ進みます |
| `39-0`、`0-54`、`0-56`、`0-58`、`0-60` | 常に `false` |
| その他 | `m_IsInvokeHideDic.TryGetValue(uid)` の値 |

`InitHideInvoke()` は `DBMusicTagDefine.GetAllHiddenMusicUids(buffer, normalHide, touhou)` で隠し曲一覧を受け取り、`m_IsInvokeHideDic` を埋めます。

---

## 6. 発動処理 — `InvokeHideBms(MusicInfo musicInfo, bool forceSet = false)`

共通の前処理：
1. すでに発動済みの曲かつ `forceSet` が false なら終了。
2. 弾幕フラグがオンかつ `DBMusicTagDefine.IsContainsBarrageSong(uid)` なら `m_DiffTglClickCount = 0` にして終了。
3. `m_ConfigHideMusic` マッピングから `HideMusicInfo` を探し、`m_IsInvokeHideDic[uid] = true` を書き込む。

### `handleType != 0` — 一般経路

```
musicInfo.AddMaskValue($"difficulty{diffIndex}", musicInfo.difficulty4);
musicInfo.SetDifficulty(diffIndex, 4);
if (handleType == 1) musicInfo.AddMaskValue($"levelDesigner{diffIndex}", musicInfo.levelDesigner4);
if (invokeType == 1) EventManager.Invoke("UI/OnSpecialsMusic", ...);
if (!forceSet)
{
    // DBConfigLocalHideMusicTip 参照後に PnlSpecialsBmsAsk ポップアップ呼び出し（7節参照）
}
```

指定難易度枠の表示レベルと（任意で）譜面制作者を隠し譜面の値で覆います。`AddMaskValue` なので元のフィールドを書き換えずにマスクで上書き表示します。

### `handleType == 0` — 曲別ハードコーディング分岐

uid 文字列ハッシュで分岐する switch です。読んだ分岐：

| uid | 処理 |
|---|---|
| `60-4` | `difficulty2` マスク、`SetDifficulty`、`selectedDiffTglIndex` 変更 |
| `43-71`、`35-4` | `levelDesigner2`、`difficulty2` マスク、`SetDifficulty` |
| `0-60` | `DBMusicTag.ReplaceMusic(..., "0-59")`、タブ変更 |
| `66-5` | `difficulty3` マスク、`SetDifficulty` |
| `51-4` | `"UI/OnSpecialsMusic"` イベント、音源名に `"2"` を付けて `AudioManager.PlayBGM`、`music` マスク |
| `0-56` | `"0-55"` に差し替え |
| `39-0` | `"39-8"` へ `ReplaceMusic`、タブ変更、音源再生 |
| `0-58` | `"0-57"` に差し替え |
| `0-54` | `"0-53"` に差し替え |
| `41-0` / `41-5` | `difficulty2` マスク、`music` を `"heracles_sp_music"` に |
| `4-5`、`8-3` | `difficulty1`/`difficulty3` を `"0"` に、`difficulty2` マスク |
| `21-2` | アルバムローカライズ（`GetLocalAlbumInfoByIndex`）参照後 `name` を `"Irreplaceable feat.AKINO with bless4"` に |

分岐ごとの詳細な値（どのマスクに何を入れるか）は一部のみ確認しました。実際に使う場合は該当分岐を再度読む必要があります。

---

## 7. 隠し解禁案内ポップアップ（`ShowSpecialsBmsPopUp`）ともぺもぺ（`35-4`）イースターエッグ

プレイヤーが隠し譜面条件を満たしたときに画面へ表示される案内ポップアップシステムの内部構造です。

```mermaid
sequenceDiagram
    participant Player as プレイヤー（ジャケット長押し / タブ連打など）
    participant SSM as SpecialSongManager
    participant TipDB as DBConfigLocalHideMusicTip
    participant PTM as PnlTipsManager
    participant PopUp as ShowSpecialsBmsPopUp (PnlSpecialsBmsAsk)

    Player->>SSM: 隠し条件を満たす（invokeType トリガー）
    SSM->>SSM: InvokeHideBms(musicInfo, forceSet: false)
    SSM->>TipDB: GetHideTipsByMusicUid(musicInfo.uid)
    TipDB-->>SSM: string tipContent を返却
    SSM->>PTM: instance.GetMessageBox("PnlSpecialsBmsAsk")
    PTM-->>SSM: GameObject / AbstractMessageBox
    SSM->>PopUp: Show(tipContent, musicInfo)
    alt musicInfo.uid == "35-4"（もぺもぺ mopemope）
        PopUp->>PopUp: txtContent.color = Color.red（血のような赤イースターエッグ！）
    else 一般の隠し曲
        PopUp->>PopUp: txtContent.color = m_DefTextColor
    end
    PopUp->>Player: ポップアップ有効化＆案内メッセージ表示
```

### 1) `ShowSpecialsBmsPopUp` コンポーネント構造

- **プレハブ**：`PnlSpecialsBmsAsk`（UI ポップアップボックス）
- **継承**：`AbstractMessageBox`
- **主なフィールド**：
  - `0x68`（`104`）：`txtContent`（`Text` / `TextMeshProUGUI`）
  - `0xE9`（`233`）：`byte` 初期化フラグ
  - `0xF0`（`240`）：`m_DefTextColor`（`UnityEngine.Color`、デフォルトテキスト色）

### 2) `Show(string info, MusicInfo musicInfo)` ロジックともぺもぺ（`35-4`）イースターエッグ

`ShowSpecialsBmsPopUp.txt` の ISIL 読解結果：

```csharp
public override void Show(string info, MusicInfo musicInfo)
{
    // 1. 안내 메시지 텍스트 세팅
    base.MessageBoxText = info;

    // 2. 모페모페(35-4) 전용 하드코딩 이스터에그 검사
    if (musicInfo != null && musicInfo.uid == "35-4")
    {
        // 모페모페의 기괴하고 그로테스크한 악곡 분위기에 맞춰 글자색을 핏빛 빨간색으로 강제 변경
        this.txtContent.color = Color.red;
    }
    else
    {
        // 일반 곡은 프리팹 원본의 기본 텍스트 색상 적용
        this.txtContent.color = this.m_DefTextColor;
    }

    // 3. 팝업창 활성화 및 표시
    base.Show();
}
```

> [!NOTE]
> `35-4`（`mopemope`）は花が咲く可愛いアニメーションの後に急変するホラー・グロテスク演出で有名な楽曲です。制作陣はこの演出を最大化するため、隠しポップアップのテキスト描画コード自体に `if (musicInfo.uid == "35-4")` 分岐をハードコーディングし、**赤い文字（`Color.red`）**でポップアップを出す特別扱いを入れています。

### 3) 隠し案内メッセージデータ（`DBConfigLocalHideMusicTip`）

実際のゲームアセットバンドル（`config_korean_assets_hidemusictip_korean`）に登録された主な楽曲の案内文例：

| 曲 uid | 曲名（参考） | 発動タイプ | ゲーム内表示メッセージ（`tipContent`） |
|---|---|---|---|
| `10-6` | Lights of Muse | LongPress (カバー) | `` `자켓을 꾹 눌러 숨겨진 난이도를 해금하세요.` ``（ジャケットを長押しして隠された難易度を解放してください。） |
| `35-4` | mopemope（もぺもぺ） | MultiClick | `` `꽃을 연속으로 터치하여 난이도를 해금하세요.` ``（花を連続でタッチして難易度を解放してください。）*（赤文字で出力！）* |
| `43-71` | XODUS | DifficultySwitch | `` `상하로 빠르게 전환하여 난이도를 해금하세요.` ``（上下に素早く切り替えて難易度を解放してください。） |
| `60-4` | Cthugha | MultiClick | `` `난이도를 반복해서 터치하여 해금하세요.` ``（難易度を繰り返しタッチして解放してください。） |
| `86-0` | Rotaeno コラボ曲 | LongPress (カバー) | ジャケットを長押しして特殊演出パネル（`PnlRotaenoSpecial`）へ進入 |

`DBConfigLocalHideMusicTip` はクライアントのローカライズテキストテーブルであり、`GetHideTipsByMusicUid(uid)` は曲 uid をキーとして検索し該当言語のヒント文字列を返します。未登録の曲または空文字列の場合はポップアップなしで即座に発動処理のみ完了します。

---

## 8. カスタム曲に使う際の参考

- カスタム曲が隠し譜面を持つには `m_ConfigHideMusic` マッピングに行が必要です。`m_HideBmsInfos` は1回生成されると作り直されないため、追加するには `InitHideBmsInfoDic` **より前**に `DBConfigHideMusic` へ行を入れるか、後から `m_HideBmsInfos` へ直接入れる必要があります**（推定、未実験）**。
- 差し替え譜面名は `musicInfo.mapName + changedIndex` です。当 Mod の仮想曲はホスト譜面アセットを枠として使うため（`AGENTS.md` 3節、`GetMusicDataFromStageInfo` Prefix）、`_map4` がホストに無い場合は同様の代替処理が必要です。
- `HideBmsCheck` が `selectedDifficulty` を 4 に変えるため、難易度別 BMS（`BmsChartSet`）と記録キーも 4番難易度へ進みます。
- 判定条件が上位メソッドに明記されていない場合、コンパイラ生成クラス（`__c__DisplayClassNN_0`）内部の呼び出し経路も併せて確認する必要があります。

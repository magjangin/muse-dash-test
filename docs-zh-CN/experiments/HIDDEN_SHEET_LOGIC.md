[한국어](../../docs/experiments/HIDDEN_SHEET_LOGIC.md) · [English](../../docs-en/experiments/HIDDEN_SHEET_LOGIC.md) · [日本語](../../docs-ja/experiments/HIDDEN_SHEET_LOGIC.md) · [简体中文](HIDDEN_SHEET_LOGIC.md)

> 本文档为韩语原版的翻译。

# 隐藏谱面（Hidden Sheet）逻辑 — ISIL 反编译解读记录

本文记录了通过 ISIL 读取的游戏隐藏谱面触发时机、解锁后修改的内容以及游玩时加载哪张谱面的过程。
**仅做了调查。** 尚未向 Mod 代码中写入任何实现，也未在游戏内实测。

- 调查日期：2026-11-08
- 游戏版本：Muse Dash 6.7.0（`H:\muse dash hwa`，Il2Cpp）
- 来源
  - ISIL：`Cpp2IL.exe --game-path "H:/muse dash hwa" --output-as isil` → `IsilDump/Assembly-CSharp/SpecialSongManager.txt`、`SpecialSongManager_NestedType___c__DisplayClass41_0.txt`、`Assets/Scripts/UI/Panels/PnlStage.txt`、`StageBtnPlaySpecial.txt`
  - 字段偏移：对 `cpp2il_out/Assembly-CSharp.dll` 执行 `ilspycmd -t <类型>`

解读尚不确定的部分已标注**（推测）**。

---

## 1. 相关类型与字段

### `HideMusicInfo`（`DBConfigHideMusic` 的行，来自服务端/配置）

| 偏移 | 字段 | 含义 |
|---|---|---|
| 0x20 | `musicUid` | 曲目 uid |
| 0x28 | `invokeType` | 触发方式。`HideMapInvokeType`：0 None、1 LongPress（长按专辑封面/曲绘）、2 DifficultySwitch、3 MultiClick、4 Other |
| 0x2C | `diffIndex` | 挂载隐藏谱面的难度槽位（1 Easy、2 Hard、3 Master） |
| 0x30 | `hideShowMaster` | （本次解读路径中未使用） |
| 0x34 | `changedIndex` | 实际要加载的谱面编号。通常为 4 → `<曲目>_map4` |
| 0x38 | `handleType` | 触发后的处理方式。为 0 则走按曲目硬编码分支，非 0 则走通用路径（第 6 节） |

`DBConfigHideMusic`：`m_Items`（0x38，`List<HideMusicInfo>`）、`m_HideMusicObjectMapping`（0x40，uid → `HideMusicInfo`）。

### `SpecialSongManager.HideBmsInfo`（管理器创建的运行时副本）

| 偏移 | 字段 | 值 |
|---|---|---|
| 0x10 | `musicUid` | |
| 0x18 | `triggerDiff` | `HideMusicInfo.diffIndex`。为 -1 时不限难度 |
| 0x20 | `extraCondition` | `Func<bool>` |
| 0x28 | `resultMapName` | 要替换加载的谱面资源名 |
| 0x30 | `m_HideDiff` | `HideMusicInfo.changedIndex` |

构造函数：`HideBmsInfo(string musicUid, int triggerDiff, int hideDiff, string resultMap, Func<bool> extraCondition = null)`

### `SpecialSongManager` 主要字段

| 偏移 | 字段 | 用途 |
|---|---|---|
| 0x28 | `m_HideBmsInfos` | uid → `HideBmsInfo` |
| 0x30 | `m_ConfigHideMusic` | `DBConfigHideMusic` |
| 0x40 | `m_RecordChangedValue` | 难度切换记录字符串（DifficultySwitch） |
| 0x48 | `m_IsInvokeHideDic` | uid → 是否已触发 |
| 0x50 | `m_PrevMusicUid` | 连点计数基准曲目 |
| 0x5C | `m_ClickTglIndex` | 连点计数基准难度标签页 |
| 0x60 | `m_DiffTglClickCount` | 连点计数 |
| 0x68 | `m_GameInTime` | 日期活动判定时间（在 `InitHideBmsInfoDic` 中取 `DateTime.Now`） |

---

## 2. 数据准备 — `InitHideBmsInfoDic()`

1. 调用 `InitManager()` 并保存 `m_GameInTime = DateTime.Now`。
2. 若 `m_HideBmsInfos` 已存在则直接返回。只构建一次。
3. 遍历 `m_ConfigHideMusic.m_HideMusicObjectMapping`，针对每首曲目：
   - 若 `diffIndex` 和 `changedIndex` **均为 -1** 则跳过。
   - `musicInfo = DBMusicTag.GetMusicInfoFromAll(uid)`
   - `resultMapName = string.Format("{0}{1}", musicInfo.mapName, changedIndex)` → 例如：`xxx_map` + `4`
   - `extraCondition` = `<>c__DisplayClass41_0.<InitHideBmsInfoDic>b__2`
   - 将 `new HideBmsInfo(uid, diffIndex, changedIndex, resultMapName, extraCondition)` 存入字典。
4. 在代码中直接添加两首日期活动曲目：

| uid | triggerDiff | hideDiff | resultMap | extraCondition |
|---|---|---|---|---|
| `4-5` | 2 (Hard) | 4 | `goodtek_map4` | `b__41_0`：`m_GameInTime` 为 **4 月 1 日** |
| `8-3` | -1 (不限) | 4 | `sweet_witch_girl_map4` | `b__41_1`：`m_GameInTime` 为 **11 月 1 日** |

`b__2` 的方法体为 `return __4__this.IsInvokeHideBms(pair.Key);`，通过被遍历曲目的键判定该曲目是否已经触发。

---

## 3. 游玩时谱面替换 — `HideBmsCheck(MusicInfo selectedMusic, ref int selectedDifficulty)` → `string`

1. `InitHideBmsInfoDic()`（仅构建一次）
2. 若全局标志（`GlobalDataBase` 静态字段 0x38 对象的 0x10 bool，**（推测）弹幕模式**）开启且 `DBMusicTagDefine.GetBarrageIndex(uid) >= 0`，
   则 `selectedDifficulty = 5`，`return null`。
3. 若 `m_HideBmsInfos.TryGetValue(uid, out info)` 失败则返回 `null`。
4. `extra = info.extraCondition?.Invoke() ?? true`
   `diffOk = info.triggerDiff == -1 || info.triggerDiff == selectedDifficulty`
5. 若 `extra && diffOk`，将 `selectedDifficulty = info.m_HideDiff` 并返回 `info.resultMapName`，否则返回 `null`。

即已触发的曲目在指定难度槽位开始游玩时，难度编号会变成 4 并加载 `<曲目>_map4`。

---

## 4. 触发方式

### 3 `MultiClick` — `OnDiffToggleClicked(int tglIndex, bool isOn)`

条件：当前曲目 `invokeType == 3`、`isOn`、尚未触发。

```
if (m_PrevMusicUid != uid) { m_DiffTglClickCount = 1; m_PrevMusicUid = uid; }
if (m_ClickTglIndex != tglIndex) { m_DiffTglClickCount = 1; m_ClickTglIndex = tglIndex; }
m_DiffTglClickCount++;
if (m_DiffTglClickCount >= 10) InvokeHideBms(music);
```

在同一曲目中连续点击同一个难度标签页即可触发。重置后从 1 立刻变成 2，因此**约需点击 9 次**。
`OnDiffClicked(MusicInfo, int, bool)` 也使用相同的计数逻辑，且此处没有 `invokeType` 检查（估计由调用方过滤，**（推测）**）。

### 2 `DifficultySwitch` — `OnDifficultyChanged(sender, rev, args)`

条件：`invokeType == 2`，尚未触发。切换曲目时会清空记录。
每次切换难度都会将当前难度编号追加到 `m_RecordChangedValue` 末尾，当记录中包含 **`"321232123"`** 时调用 `InvokeHideBms`。
对应顺序为：Master → Hard → Easy → Hard → Master → Hard → Easy → Hard → Master。

### 1 `LongPress`（长按专辑封面/曲绘）— `StageBtnPlaySpecial.Update` → `HandleHideBms`

在选曲界面中，玩家**长按住曲目的专辑封面（曲绘插画）区域**时触发的逻辑。
代码上叠加在封面区域的组件名为 `StageBtnPlaySpecial`，看起来像“开始按钮”，但实际上是**长按封面（曲绘）的交互**。

- 在 `SpecialSongManager.IsSpecialMusic()` 为真的曲目中按住封面区域（`StageBtnPlaySpecial`），圆形环形进度条（`Image.fillAmount`、`btnPress`）会逐渐蓄满。蓄满后（达到字段 0x24 的值）执行 `HandleHideBms`。
- 按住期间拖动超出指定距离（字段 0x38，`m_DeadDistance`）则会取消触发。
- **蓄满进度条所需的按住时长**并非 C# 代码而是预制体序列化值，需要实测。
- `86-0`、`86-1`、`86-4`（Rotaeno 联动等）在 `HandleHideBms` 内部走独立分支，具有弹出 `PnlRotaenoSpecial` 面板的特殊演出。
- `PnlStage.OnInvokeLongPressHideBms` 在解锁后立刻调用 `OnBtnPlayClicked()` 直接进入战斗。

### 专用手势 — `InputListener()`

当前曲目尚未触发时：
- `22-1`：`UpdateFDInput()`。基于屏幕象限的输入记录（`RecordFDInput`、`GetScreenQuadrant`、`SetFDOperationInfo`）
- `34-5`：`UpdateXInput()`。X 形输入（`XInputCalc`）

具体模式（`m_OperationInfos`、`m_CircleData`）本次未读取。

### 日期强制触发 — `PnlStage.SetHideDifficulty()`

- 若 `BattleHelper.isFool` 则 `InvokeHideBms(4-5)`
- 若 `BattleHelper.isHalloween` 则 `InvokeHideBms(8-3)`

---

## 5. 触发状态 — `IsInvokeHideBms(string musicUid)`

| uid | 结果 |
|---|---|
| `42-0` | 若全局标志（与第 3 节第 2 点相同的标志，**（推测）弹幕模式**）开启则返回 `true`。关闭则继续走下方字典查询 |
| `39-0`、`0-54`、`0-56`、`0-58`、`0-60` | 始终 `false` |
| 其他 | `m_IsInvokeHideDic.TryGetValue(uid)` 的值 |

`InitHideInvoke()` 通过 `DBMusicTagDefine.GetAllHiddenMusicUids(buffer, normalHide, touhou)` 获取隐藏曲目列表并填充 `m_IsInvokeHideDic`。

---

## 6. 触发处理 — `InvokeHideBms(MusicInfo musicInfo, bool forceSet = false)`

公共前半部分：
1. 若已触发过且 `!forceSet` 则结束。
2. 若弹幕标志开启且 `DBMusicTagDefine.IsContainsBarrageSong(uid)`，将 `m_DiffTglClickCount = 0` 后结束。
3. 在 `m_ConfigHideMusic` 映射中查找 `HideMusicInfo`，并写入 `m_IsInvokeHideDic[uid] = true`。

### `handleType != 0` — 通用路径

```
musicInfo.AddMaskValue($"difficulty{diffIndex}", musicInfo.difficulty4);
musicInfo.SetDifficulty(diffIndex, 4);
if (handleType == 1) musicInfo.AddMaskValue($"levelDesigner{diffIndex}", musicInfo.levelDesigner4);
if (invokeType == 1) EventManager.Invoke("UI/OnSpecialsMusic", ...);
if (!forceSet)
{
    // 查询 DBConfigLocalHideMusicTip 后调用 PnlSpecialsBmsAsk 弹窗（参见第 7 节）
}
```

用隐藏谱面的值遮盖目标难度槽位的显示等级与（可选）谱师名。由于使用 `AddMaskValue`，不会篡改原始字段，而是以掩码覆盖。

### `handleType == 0` — 按曲目硬编码分支

按 uid 字符串哈希跳转的 switch。已读分支：

| uid | 处理 |
|---|---|
| `60-4` | 掩码 `difficulty2`、`SetDifficulty`、修改 `selectedDiffTglIndex` |
| `43-71`、`35-4` | 掩码 `levelDesigner2` 与 `difficulty2`、`SetDifficulty` |
| `0-60` | `DBMusicTag.ReplaceMusic(..., "0-59")`、切换标签页 |
| `66-5` | 掩码 `difficulty3`、`SetDifficulty` |
| `51-4` | `"UI/OnSpecialsMusic"` 事件、音源名拼 `"2"` 后调用 `AudioManager.PlayBGM`、掩码 `music` |
| `0-56` | 替换为 `"0-55"` |
| `39-0` | `ReplaceMusic` 为 `"39-8"`、切换标签页、播放音源 |
| `0-58` | 替换为 `"0-57"` |
| `0-54` | 替换为 `"0-53"` |
| `41-0` / `41-5` | 掩码 `difficulty2`、将 `music` 设为 `"heracles_sp_music"` |
| `4-5`、`8-3` | 将 `difficulty1`/`difficulty3` 设为 `"0"`、掩码 `difficulty2` |
| `21-2` | 查询专辑本地化（`GetLocalAlbumInfoByIndex`）后将 `name` 设为 `"Irreplaceable feat.AKINO with bless4"` |

各分支的具体参数值（向哪个掩码填入什么值）仅核对了一部分。若需使用须重新阅读对应分支。

---

## 7. 隐藏解锁提示弹窗（`ShowSpecialsBmsPopUp`）与 mopemope（`35-4`）彩蛋

玩家满足隐藏谱面条件时屏幕上显示的提示弹窗系统内部结构如下。

```mermaid
sequenceDiagram
    participant Player as 玩家（长按曲绘 / 连点标签页等）
    participant SSM as SpecialSongManager
    participant TipDB as DBConfigLocalHideMusicTip
    participant PTM as PnlTipsManager
    participant PopUp as ShowSpecialsBmsPopUp (PnlSpecialsBmsAsk)

    Player->>SSM: 满足隐藏条件（invokeType 触发）
    SSM->>SSM: InvokeHideBms(musicInfo, forceSet: false)
    SSM->>TipDB: GetHideTipsByMusicUid(musicInfo.uid)
    TipDB-->>SSM: 返回 string tipContent
    SSM->>PTM: instance.GetMessageBox("PnlSpecialsBmsAsk")
    PTM-->>SSM: GameObject / AbstractMessageBox
    SSM->>PopUp: Show(tipContent, musicInfo)
    alt musicInfo.uid == "35-4"（mopemope）
        PopUp->>PopUp: txtContent.color = Color.red（血红色彩蛋！）
    else 普通隐藏曲目
        PopUp->>PopUp: txtContent.color = m_DefTextColor
    end
    PopUp->>Player: 激活弹窗并显示提示文本
```

### 1) `ShowSpecialsBmsPopUp` 组件结构

- **预制体**：`PnlSpecialsBmsAsk`（UI 弹窗框）
- **继承**：`AbstractMessageBox`
- **主要字段**：
  - `0x68`（`104`）：`txtContent`（`Text` / `TextMeshProUGUI`）
  - `0xE9`（`233`）：`byte` 初始化标志
  - `0xF0`（`240`）：`m_DefTextColor`（`UnityEngine.Color`，默认文本颜色）

### 2) `Show(string info, MusicInfo musicInfo)` 逻辑与 mopemope（`35-4`）彩蛋

`ShowSpecialsBmsPopUp.txt` 的 ISIL 解读结果：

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
> `35-4`（`mopemope`）以可爱花朵动画后画风骤变的恐怖猎奇演出闻名。制作组为了最大化这一演出效果，直接在隐藏弹窗文本渲染代码中硬编码了 `if (musicInfo.uid == "35-4")` 分支，给予其以**红色文字（`Color.red`）**弹出提示的特殊待遇。

### 3) 隐藏提示消息数据（`DBConfigLocalHideMusicTip`）

实际游戏资源包（`config_korean_assets_hidemusictip_korean`）中登记的主要曲目提示文案示例：

| 曲目 uid | 曲名（参考） | 触发类型 | 局内展示提示文本（`tipContent`） |
|---|---|---|---|
| `10-6` | Lights of Muse | LongPress（封面） | `` `자켓을 꾹 눌러 숨겨진 난이도를 해금하세요.` ``（长按曲绘以解锁隐藏难度。） |
| `35-4` | mopemope | MultiClick | `` `꽃을 연속으로 터치하여 난이도를 해금하세요.` ``（连续点击花朵以解锁难度。）*（以红色文字输出！）* |
| `43-71` | XODUS | DifficultySwitch | `` `상하로 빠르게 전환하여 난이도를 해금하세요.` ``（快速上下切换以解锁难度。） |
| `60-4` | Cthugha | MultiClick | `` `난이도를 반복해서 터치하여 해금하세요.` ``（反复点击难度以解锁。） |
| `86-0` | Rotaeno 联动曲 | LongPress（封面） | 长按曲绘进入特殊演出面板（`PnlRotaenoSpecial`） |

`DBConfigLocalHideMusicTip` 是客户端本地化文本表，`GetHideTipsByMusicUid(uid)` 以曲目 uid 为键查询并返回对应语言的提示字符串。若曲目未登记或为空字符串，则不弹弹窗直接完成触发处理。

---

## 8. 用于自定义曲目时的参考

- 要让自定义曲目拥有隐藏谱面，`m_ConfigHideMusic` 映射中必须有对应行。`m_HideBmsInfos` 一旦构建便不会重建，因此若要注入，必须在 `InitHideBmsInfoDic` **之前**向 `DBConfigHideMusic` 插入行，或在之后直接写入 `m_HideBmsInfos`**（推测，未实验）**。
- 替换谱面名称为 `musicInfo.mapName + changedIndex`。由于本 Mod 的虚拟曲目以宿主谱面资源为模板（`AGENTS.md` 第 3 节，`GetMusicDataFromStageInfo` Prefix），若宿主没有 `_map4`，同样需要对应的兜底替换处理。
- 由于 `HideBmsCheck` 会把 `selectedDifficulty` 改为 4，按难度划分的 BMS（`BmsChartSet`）与成绩记录键也会进入第 4 难度。
- 若判定条件未在外层方法中明写，还需一并核查编译器生成类（`__c__DisplayClassNN_0`）内部的调用路径。

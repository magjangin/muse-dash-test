[한국어](../../docs/experiments/ACHIEVEMENT_CARD_LOGIC.md) · [English](../../docs-en/experiments/ACHIEVEMENT_CARD_LOGIC.md) · [日本語](../../docs-ja/experiments/ACHIEVEMENT_CARD_LOGIC.md) · [简体中文](ACHIEVEMENT_CARD_LOGIC.md)

> 本文档为韩语原版的翻译。

# PnlAchCard（综合成就 · 个人资料卡）系统与离线保存逻辑分析

首次撰写：2026-11-10  
目标游戏：Muse Dash（PC 6.7.0 / Android 6.8.0，Unity 2019.4.41f1，Il2Cpp）  
分析依据：`Assembly-CSharp.dll` Cpp2IL RVA 分析及 `IsilDump` 反汇编追踪

---

## 1. 概述 (Overview)

从局内菜单（成就选项卡等）打开的**综合个人资料与成绩卡**（Achievement Card）由 `Assets.Scripts.UI.Panels.PnlAchCard` 类驱动。  
该卡片将玩家的等级、昵称、头像、各难度通关曲数（`Clear Stats`）、各评级数量（`Rating Stats`）、最近游玩的 4 首曲目记录（`Latest Records`）、最常用角色（`Favorite Characters`）以及自定义背景与贴纸装饰汇总渲染于同一界面，并支持隐藏操作按钮保存干净的高分辨率截图。

---

## 2. PnlAchCard vs PnlReportCard 的差异

| 区分 | `PnlAchCard`（综合个人资料卡） | `PnlReportCard`（单曲成绩报告卡） |
| :--- | :--- | :--- |
| **目标界面** | 菜单中的成就（Achievement）分页 | 结算（Victory）界面的下载成绩单按钮 |
| **主要内容** | 全账号统计（总通关数、S/SS/SSS 总数、最近 4 曲、最爱角色） | 刚刚游玩的单首曲目得分、准确率、连击、排名 |
| **是否联网通信** | **0 次服务器通信（100% 纯本地数据）** | `GetRankFromPeroServer`（需异步查询服务器排名） |
| **离线行为** | **无需网络/服务器即可完全独立运行** | 离线时显示查排名失败提示（`txtGetRankMsgFail`） |

---

## 3. 核心结构与字段（`PnlAchCard`）

```csharp
namespace Assets.Scripts.UI.Panels
{
    public class PnlAchCard : BaseMessageBox
    {
        // 1. 角色 / 精灵 / 背景
        public Image imgCharacter;              // 左侧角色立绘
        public Image imgElfin;                  // 右下角精灵立绘
        public Image imgBg;                     // 卡片背景插画
        public Image imgBgUI;                   // UI 背景边框
        public Image imgBgShine;                // 背景反光

        // 2. 玩家基本信息
        public Text txtPlayerName;              // 玩家昵称
        public Text txtPlayerLevel;             // 玩家等级（例：LV.628）
        public Image imgPlayerHead;             // 玩家头像图标

        // 3. Clear Stats（分难度通关曲数）
        public Text txtNumEasy;                 // EASY 通关曲数
        public Text txtNumHard;                 // HARD 通关曲数
        public Text txtNumMaster;               // MASTER 通关曲数

        // 4. Rating Stats（判定评级统计）
        public Text txtNumFC;                   // Full Combo 总次数
        public Text txtRedS;                    // 粉 S 总次数
        public Text txtNumSilverS;              // 银 SS 总次数
        public Text txtNumGoldS;                // 金 SSS 总次数

        // 5. Latest Records（最近通关 4 曲）
        public GameObject NewPassMusicCellRootUp;    // 上排 2 曲槽位根节点
        public GameObject NewPassMusicCellRootDown;  // 下排 2 曲槽位根节点
        public List<NewPassMusicCell> newPassMusicCells; // 单曲单元格（封面、曲名、难度星级、评级）

        // 6. Favorite Characters（最常游玩角色）
        public GameObject NewFavoriteCharacterCellRoot;
        public List<NewFavoriteCharacterCell> newFavoriteCharacterCells;

        // 7. 贴纸与截图
        public Image imgStickerTop;             // 左上角贴纸（例：医生布若）
        public Image imgStikerDown;             // 右下角贴纸（例：愚蠢幽灵）
        public ScreenShotSaver shotSaver;       // 截屏保存器
        public Button btnChangeBg;              // 更换背景按钮
        public Button btnChangeSticker;         // 更换贴纸按钮
        public Button btnSaveImg;               // 保存截图按钮
    }
}
```

---

## 4. 数据来源与 ISIL 反汇编分析

`PnlAchCard` 的全部数据均直接提取自本地存档与管理器对象，无需调用任何外部 API：

### (1) 玩家资料（`RefreshBgAndPlayerData`，RVA：`0x1ECF0C0`）
* **昵称（`txtPlayerName`）**：
  调用 `ToolsMgr.GetPlayerName()`（RVA：`0x1DC52A0`）。
  - 若存在登录账号信息（`Account`）则返回账号昵称，否则返回平台（Steam 等）昵称或本地默认值。
* **等级（`txtPlayerLevel`）**：
  将 `DataHelper.level`（本地存档数据）转为字符串并格式化为 `"LV.{0}"`。
* **头像（`imgPlayerHead`）**：
  从 `ToolsMgr.GetCurSelectedHeadImg()`（RVA：`0x1DC4BA0`）获取当前选中的头像精灵。

### (2) Clear Stats（`RefreshLevelPassStatistic`，RVA：`0x1ECFBE0`）
* `DataHelper.globalAchiEasyPass` → `txtNumEasy.text`
* `DataHelper.globalAchiHardPass` → `txtNumHard.text`
* `DataHelper.globalAchiMasterPass` → `txtNumMaster.text`
* 原样展示本地存档中累计的各难度通关曲数。

### (3) Rating Stats（`RefreshLevelEvaluteUI`，RVA：`0x1ECFA30`）
* `DataHelper.fullComboMusic` → `txtNumFC.text`（Full Combo 次数）
* `DataHelper.GetTargetEvaluateTotalNum(4)` → `txtRedS.text`（S 级）
* `DataHelper.GetTargetEvaluateTotalNum(5)` → `txtNumSilverS.text`（SS 级）
* `DataHelper.GetTargetEvaluateTotalNum(6)` → `txtNumGoldS.text`（SSS 级）

### (4) Latest Records（`RefreshNewPassRecord`，RVA：`0x1ED00A0`）
* 从本地最近通关队列（`DataHelper.newPassMusic`）取前 4 项，调用 `NewPassMusicCell.Refresh(musicUid, evaluate, resultIndex)`（RVA：`0x206A1B0`）。
* 在单元格内设置曲绘封面（`imgCover`）、曲名（`longSongNameController`）、难度星数（`starTxtValues`）及评级文本（`txtGrade`）。

### (5) Favorite Characters（`RefreshNewFavoriteCharacterDatas`，RVA：`0x1ECFE30`）
* 按角色累计游玩次数排序提取前列角色，通过 `NewFavoriteCharacterCell.Refresh(characterUid, skinIndex)`（RVA：`0x2069F20`）显示头像与角色名称。

### (6) 截图捕获流程（`OnClickSaveCardImg`，RVA：`0x1ECEDB0`）
```
OnClickSaveCardImg()
  ├── StartScreenShot()
  │     └── 对 UI 按钮（btnChangeBg、btnChangeSticker、btnSaveImg 等）执行 SetActive(false)
  ├── shotSaver.Save()
  │     └── 将 UI 渲染纹理编码为高分辨率 PNG 文件并写入磁盘
  └── EndScreenShot()
        └── 通过 SetActive(true) 恢复被隐藏的 UI 按钮
```
得益于这套捕获流程，玩家可导出没有任何控制按钮、画面干净完整的资料卡图片。

---

## 5. 从永久离线保存（Archive）角度的启示

1. **彻底的离线独立性**：
   - `PnlAchCard` 本身就没有任何网络请求代码，完全依靠本地数据库（`DataHelper`）即可稳定运行。
   - 因此在基于 Goldberg Emulator 的离线环境或无 DRM 环境中也能零故障运行。

2. **通过 Mod 拓展的未来潜力（路线图）**：
   - **离线快捷键呼出（Quick Profile Card）**：
     无需层层点击复杂菜单树，在选曲界面或战斗暂停窗口按下快捷键（如 `F8`）即可直接触发 `UIManager.instance.Show("PnlAchCard")` 随时查看资料卡。
   - **离线自定义昵称联动**：
     在无网络、无 Steam 的环境下，可用 Harmony Prefix 拦截 `ToolsMgr.GetPlayerName`，固定输出 `config.txt` 中指定的作者专属昵称（例如 `"화영왕"`）。
   - **自定义曲目统计虚拟汇总**：
     目前 Mod 为避免污染官方存档，将自定义曲目通关记录与官方 DB 隔离保存（`RecordStorage`）。可实现仅在打开此卡片时将隔离的自定义曲目统计虚拟累加展示的选项。

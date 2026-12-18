[한국어](../../docs/experiments/DIALOG_INJECTION.md) · [English](../../docs-en/experiments/DIALOG_INJECTION.md) · [日本語](../../docs-ja/experiments/DIALOG_INJECTION.md) · [简体中文](DIALOG_INJECTION.md)

> 本文档为韩语原版的翻译。

# 自定义台词（Dialog）注入 — 搁置的设计

> **状态：搁置（Shelved）。** 曾开发并验证了可运行的原型，但评估现阶段不宜加入主干功能而从本体移除。本文档旨在记录细节，以便日后重新引入时**无需从头重新逆向挖掘**。

## 代码恢复方法

完整原型保留在提交 `0220555` 中。该提交原属于 `backup/local-main-20260809` 分支，由于该分支已并入 main 历史（`d0652a4`，工作树无改动），无需分支即可直接从 main 提取。恢复方式如下：

```bash
git show 0220555 --stat
```

```bash
git checkout 0220555 -- "muse dash test/Patches/Media/HwaDialogFile.cs" "muse dash test/Patches/Chart/DialogInjectPatch.cs" "muse dash test/Patches/Chart/DBStageInfoDialogClearPatch.cs"
```

恢复前请先阅读下文 **[重新引入前必须修复的问题](#重新引入前必须修复的问题)**，其中包含一个已知的解析 Bug。

---

## 1. 问题定义

自定义谱面注入**只替换音符**，导致原曲附带的台词数据仍残留在内存中，游玩时会在屏幕上弹出与新谱面毫无关系的台词。

需要做的有两件事：

1. 游玩自定义谱面时**清空原曲台词**
2. 若曲目文件夹中存在 `dialog.txt`，则**将其内容注入为台词**

---

## 2. 游戏侧数据模型（已验证）

> 本节中的 `../../Decompiled/...` 链接**仅限本地**。`Decompiled/` 受 `.gitignore` 忽略而不包含在仓库中——它是反编译 Il2CppInterop 生成的代理程序集得到的参考资料；打不开时请本地自行转储。正文已确保仅凭类型与成员名即可理清逻辑。

台词保存在 `DBStageInfo` 的两个字典中：

| 成员 | 类型 | 职责 |
|---|---|---|
| `sceneDialogEvents` | `Dictionary<string, List<GameDialogArgs>>` | **按语言**区分的原始台词，键为 `"English"`、`"Korean"` 等 |
| `sceneDialogDictionary` | `Dictionary<Decimal, List<GameDialogArgs>>` | **按时间**区分的台词，Tick 触发器实际查询此字典 |

两者均为自动属性——`DBStageInfo.cs` 中存在 `<sceneDialogEvents>k__BackingField` 与 `<sceneDialogDictionary>k__BackingField`。**直接写入后备字段与调用属性 setter 完全等价，没有任何额外逻辑被跳过。**（因 setter 为 `protected`，直接写后备字段更方便。）

### `GameDialogArgs` 字段

作为 IL2CPP struct，互操作层会生成 `sealed class GameDialogArgs : ValueType`，并且在**加入 `List` 的瞬间按值拷贝**。因此必须填完所有字段后再 `Add`：

| 字段 | 备注 |
|---|---|
| `index` | 原型全部填 `0` 且运行正常；游戏是否用其排序或识别尚待确认 |
| `time` | `Decimal`，须与按时间字典的键一致 |
| `dialogType` | 选择气泡精灵样式 |
| `dialogIndex` | 气泡位置（上/下） |
| `dialogState` | `None` / `Show` / `Hide` — `DialogState.cs` |
| `text`、`speed`、`fontSize`、`textColor`、`bgColor`、`dialogSize`、`alignment` | 显示属性 |

### 不要硬编码类型/方向常量

`GameDialogArgs` **直接公开了静态常量**：

- `DIALOG_TYPE_ROLE`、`DIALOG_TYPE_BOSS`、`DIALOG_TYPE_UI`
- `DIALOG_UP`、`DIALOG_DOWN`

原型把实测的 `0`/`1`/`2` 硬编码进了 `DialogTypeCodes` / `DialogDirCodes`。**重新引入时请在运行时读取游戏常量**，这样游戏版本更新也能继续生效。

### 实测样式值（官方曲 `how_to_make_otoge_kyoku`）

| 项目 | 值 |
|---|---|
| 字体颜色 | 白色 |
| 对齐方式 | `Center` |
| 显示速度 | `1.0` |
| 默认框尺寸 | `300x150` |
| 仅 UI **下方**气泡 | 宽 `400` |
| 游戏钳位范围 | `150x100` ~ `1200x200`（`DialogSubControl`） |
| `bgColor` | `(0, 0, 0, 0.498)` — **不会反映到画面上。** 气泡实际由预制体精灵（`TalkBaseImg` 的 roleLT/roleLB、bossRT/bossRB、asideUp/asideDown）绘制 |

展开气泡的那一行须与原版一致，**在同一时刻拆成 `Show` + `None` 两条**。

---

## 3. 挂钩点与顺序（核心所在）

| 目标 | 时机 | 作用 |
|---|---|---|
| `DBStageInfo.SetDialogArgs` | **Postfix** | 移除原曲台词 |
| `DBStageInfo.DialogDataToDic` | **Postfix** | 同上（覆盖通过其他路径重建的场景） |
| `GameMusicScene.InitTimer(Decimal)` | **Prefix** | 注入 `dialog.txt` 台词 |

### 必须在 `InitTimer` **紧前**注入

`InitTimer` 构建 tick 时间轴时，**只会为当时已存在的台词时刻注册触发器**；之后再填字典永远不会触发 `DialogEventTrigger`（已实测验证）。

由此衍生出一个推论，见下文 [开放问题](#5-开放问题重新引入时核查) (B)。

### 为什么用新字典替换而不是 `Clear()`

传入 `SetDialogArgs` 的原字典可能在其他地方被缓存或共享；调用 `Clear()` 有**波及原版官方曲游玩**的风险。改用空字典**替换**后原对象依然健在，下次加载曲目时原版数据即可正常回填。

### 补丁签名注意事项

`InitTimer` 必须显式指定参数类型：

```csharp
[HarmonyPatch(typeof(Il2CppGameLogic.GameMusicScene), "InitTimer", new Type[] { typeof(Il2CppSystem.Decimal) })]
```

`GameMusic.InitTimer(Decimal)` 与 `MainManager.InitTimer()` 也叫同名字；而 `SetDialogArgs` / `DialogDataToDic` 各自只有一个重载，仅写字符串名字不会产生歧义。

---

## 4. `dialog.txt` 格式

以斜杠分隔，后面列可省略：

```text
// 时间 / 类型 / 方向 / 状态 / 字体 / 框尺寸 / 文本
5초    / ui   / 아래 / 활성화   / 30 / 400x150 / 첫 줄입니다
7.25초 /      /      /          /    /         / 두 번째 줄
9초    /      /      / 비활성화 /
```

- **留空类型/方向/字体/框尺寸时会继承上一行的值**，因此只写 `5초 / 你好` 两列也可以。
- **留空状态时**，若气泡关闭则打开它，若已打开则替换文字。
- **最后一列永远被视作文本。** 因此只指定状态而不写文本时，**必须在末尾多打一个斜杠**造出空文本列（如上方 `9초` 那行）。漏写会导致状态关键字直接当台词打印出来 — 参见 [下文 Bug](#重新引入前必须修复的问题)。
- 若想在文本中使用斜杠，请填满前面 6 列（留空也可，打够斜杠即可），第 7 列起包括斜杠在内整段视为文本。
- 文本中的 `\n` 会转为换行。
- 空行及以 `//` 或 `#` 开头的行忽略。
- **请将文件保存为 UTF-8。** 解析器使用 `File.ReadAllLines`，用 CP949（ANSI）保存的韩文会无异常静默乱码。

### 可用关键字

| 列 | 值 |
|---|---|
| 类型 | `ui`·`방백` / `boss`·`보스` / `role`·`캐릭터`·`주인공` |
| 方向 | `위`·`up`·`위쪽` / `아래`·`down`·`아래쪽` |
| 状态 | `활성화`·`show`·`열기`·`표시` / `비활성화`·`hide`·`숨김`·`닫기` / `유지`·`갱신`·`update`·`none`（或留空） |
| 框尺寸 | `400x150` 或仅宽度 `400` |

### 时间精度

游戏按时间字典的键保留两位小数，解析器也必须四舍五入至两位小数才能精确对齐 tick。

注意原型使用了 `Math.Round(double, 2, AwayFromZero)`，因 double 精度误差会让 `0.145 → 0.14`；要严格保证两位小数含义请**直接按 `decimal` 解析**。

---

## 重新引入前必须修复的问题

### 状态词被当成台词文本输出的解析 Bug

原型解析器**始终把最后一列当作文本**。因此写成 `9초 / / / 비활성화` 这类 4 列写法时，状态列（index 3）越界变为空，最终导致：

- 状态 → 继承空值 → 槽位还开着故触发 `Update`
- 文本 → `"비활성화"`

即**气泡不仅没关闭，反而弹出写着 `"비활성화"` 的气泡。** `5초 / hide` 同理。

实际行为如下表：

| 输入 | 列数 | 状态列 | 文本 | 结果 |
|---|---|---|---|---|
| `9초 / / / 비활성화` | 4 | （继承空） | `비활성화` | ❌ 当成文本输出 |
| `9초 / / / 비활성화 /` | 5 | `비활성화` | （空） | ✅ 正常结束 |

根因在于 `HwaDialogFile.Column()` 中的 `lastMiddle = columns.Length - 2`。上文 §4 已给出正确写法（多加一个 `/`），重新引入时请加上守卫：**当文本恰好等于状态关键字且状态列为空时打印警告**，避免重蹈覆辙。

---

## 5. 开放问题（重新引入时核查）

### (A) `delay` 与台词时间对齐

原版存在 `GameDialogArgs.FixDialogDelay(argsDic, Decimal delay)`，说明**数据结构本身预设要对台词时间做 delay 修正**。

当前构建中显示 `CallerCount(0)` 似乎未被调用，因此直接采用 `dialog.txt` 原始秒数的原型正常运行了。

**但本 Mod 会直接覆写虚拟曲目的 `DBStageInfo.delay` getter**（`Patches/Diagnostics/OffsetHookPatches.cs`）。若音符时间轴吃到了 `delay` 而台词没吃到，两者就会**刚好错开 `delay` 的时长**。

> 验证方式：在清单 `delay` 填入约 2 秒做 A/B 对比，看音符与台词是否同步偏移。

### (B) 注入后若再次调用 `SetDialogArgs` 会永久丢失台词

原方法签名为 `SetDialogArgs(dialogArgs, bool isRefresh)`，**存在刷新路径**。

顺序为 `移除(Postfix)` → `注入(InitTimer Prefix)`，若 `InitTimer` 之后再次调用 `SetDialogArgs`，移除补丁会清空注入内容；并且按 §3 结论（`InitTimer` 之后填入不再注册触发器），**就算重新注入也救不回来**。

> 应对：记录已注入标志，若其后再次触发移除补丁则打印告警日志，避免静默消失。

### (C) 语言键共享同一个 `List` 实例

原型向 5 个语言键（`English`、`ChineseS`、`ChineseT`、`Japanese`、`Korean`）塞入了**同一个 `List` 对象**。本意是不论用哪种语言游玩都显示相同台词，但若游戏重新跑 `GameDialogArgs.Format` 会对该列表修改 5 次；为每种语言各建一份独立列表几乎零成本。

---

## 6. 关于高层 / 低层钩子的澄清

此功能**不存在单独的“低层解法”**，因为写成高层形式的 Harmony 补丁**本质上就已经是原生 Detour**：

依据（以已安装二进制为准，MelonLoader 0.7.3）：

| 检查目标 | 发现内容 |
|---|---|
| `Il2CppInterop.HarmonySupport.dll` | `Il2CppDetourMethodPatcher`、`nativeDetour` |
| `MelonLoader.dll` | `il2CppDetourMethodPatcher`、`NativeDetour`、`NativeHookAttach`、`NativeHookDetach`、`NativeUtils` |

并且 Detour 挂载所用的 **C++ 原方法指针直接暴露在互操作程序集中**（`DBStageInfo.cs`）：

```text
NativeMethodInfoPtr_SetDialogArgs_Public_Void_Dictionary_2_String_List_1_GameDialogArgs_Boolean_0
```

`[HarmonyPatch(typeof(DBStageInfo), "SetDialogArgs")]` → HarmonySupport 取出该 `IntPtr` → 安装原生 Detour。自己手写 `MelonUtils.NativeHookAttach` 打的也是**完全相同的地址**，而且只有坏处没有好处：必须手动封送末尾隐藏的 `MethodInfo*` 参数、手动管理 GC 句柄，还会失去 Harmony 按补丁粒度的异常隔离。

### 真正需要手写低层钩子的条件

1. 没有互操作代理的目标 — 因 AOT 内联而无独立原生函数（`CallerCount(0)`）、被混淆或未生成的泛型实例
2. 如 `il2cpp_*` 运行时导出那样的**非托管**函数
3. Harmony 无法封送的签名（byref struct、非标准调用约定）

台词挂钩点三者都不占：`GameMusicScene.InitTimer` 是 `CallerCount(2)`，`SetDialogArgs` 与 `DialogDataToDic` 的代理和方法指针也均正常。

### 容易误以为是“低层”的操作

- **直接写入 `_sceneDialogEvents_k__BackingField`** — 这是写字段而**不是拦截**，绕过的只是属性而不是运行时。
- **使用 `Il2CppSystem.*` 类型** — 只是普通的互操作类型。

---

## 相关文档

- [CUSTOM_CHART_GUIDE.md](../guides/CUSTOM_CHART_GUIDE.md) — 自定义谱面目录结构与资源规范
- [MOD_SYSTEM_BLUEPRINT.md](../architecture/MOD_SYSTEM_BLUEPRINT.md) — 全部挂钩点列表
- [BMS_PARSING.md](../guides/BMS_PARSING.md) — 音符时间基准（与台词时间同一基准）

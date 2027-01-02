[한국어](../../docs/guides/CHECKLIST.md) · [English](../../docs-en/guides/CHECKLIST.md) · [日本語](../../docs-ja/guides/CHECKLIST.md) · [简体中文](CHECKLIST.md)

> 本文档为韩语原版的翻译。

# 修改 · 发布检查清单

修改代码或准备发版前快速浏览的清单。
每一条均仅收录**本仓库中真实出过事故的地方**，不列泛泛而谈的通则。
括号中注明设立该条目的原因；若对应根因已不复存在，请一并删除该条目。

---

## 1. 修改代码时

- [ ] **覆写游戏原版字段前，是否确认过该字段的真正用途？**
      不要用显示文本覆盖资产键。`MusicInfo.music` 是音源资产键（`iyaiya_music`）而非标题，画面上显示的标题由 `MusicInfo.GetLocal` 与 `DBConfigLocalALBUM.GetLocalAlbumInfoByIndex` 钩子应答。
      （v0.9.2~v0.9.5：用显示标题覆写 `music` 导致 `PnlBattle.MusicProgressInit` 抛 NRE。提交 `6025537`）
      也不要望文生义去改判定标志。`TimeNodeOrder.isPerfectNode` 并非“Perfect 判定”，而是“精确时刻”标记，在长按尾部则是长按完成信号（`LongPressController.TouchEndResult`）。
      （2026-10-25：强制 Perfect 对所有槽位开启 `true` 导致长按在尾部判定窗第一格提前结束）

- [ ] **改名之后，除了写入的字段，是否也确认过画面所读取的本地化查询？**
      记忆口诀：**“歌曲用 name，专辑用 title，画面读 Local。”** 原始值分别是歌曲的 `MusicInfo.name` 与专辑的 `AlbumsInfo.title`，但画面读取的是 `MusicInfo.GetLocal(语言).name` 与 `DBConfigLocalAlbums.GetLocalTitleByIndex(编号)`。
      `LocalALBUMInfo`、`DBConfigLocalALBUM`（大写 `ALBUM`）存放的是**歌曲**翻译而非专辑翻译，其行号是 `listIndex` 而不是 `musicIndex`。
      修改后请切换游戏语言确认。若日志已是新名字而画面仍是旧名字，先怀疑本地化。
      （2026-08-12：专辑 `title` 正确，曲包名却显示为默认曲包。2026-10-23：把 `musicIndex` 当作行号，显示了别的歌曲标题）

- [ ] **为抗更新而改走反射时，失败默认值是否会误让判定变成“真”？**
      `ModReflection.GetInt` 的默认回退值是 0。若直接用于“Great 0 · Miss 0 即 AP”这种 0 代表通过的判定，游戏更新改名成员当天所有 Full Combo 都会变成 AP。这类位置必须传入 `-1`（`AccuracyMath.UnreadableJudgeCount`）并将读不到的值视为不通过；仅在写回存档记录时另行转为 0（`AccuracyMath.CountForRecord`）。
      （2026-11-29 审计第 17 轮：将直接访问 `m_GreatResult`/`m_MissResult` 改为 `GetInt` 时回退 0 混入三处 AP 判定；第 18 轮统一收口至 `VictoryDataCache.IsAllPerfect` 并改用 `-1`）

- [ ] **是否通过实测定位确定了根因？** 不要凭症状武断猜测。
      修复后请在**同一序列位置**对比修改前/后日志。

- [ ] **是否在替换流式 `AudioClip` 后立即调用了 `Destroy`？**
      `streamAudio = true` 的剪辑在 FMOD 异步流读取器仍在读缓冲时被销毁会直接 `0xc0000005` 崩溃。
      被挤出的剪辑在菜单（`HwaMenuBgmController`）与战斗（`HwaBattleMediaController`）均须放入退役列表，等待宽限期（`RetireGraceSeconds`，3 秒）后再销毁。
      此外 `MelonCoroutines.Stop` 不会执行 C# 迭代器的 `finally`，协程内的 `UnityWebRequest` 需用静态引用跟踪并在停止时显式 `Abort()`/`Dispose()`。
      也不要退回全量解码（`streamAudio = false`）逃避问题：`GetContent` 会在主线程解整首歌导致按曲长比例卡顿；`compressed = true` 在当前游戏版本中无效。

- [ ] **是否踩中了 IL2CPP 补丁陷阱？**
      `private` + `out` 组合或 `virtual` 方法补丁会不留一行日志直接原生崩溃；单行 setter 会被内联导致钩子根本不生效。补丁健康检查变绿并不保证执行（仅表示目标存在，不代表编译成功或实际会运行）。
      补丁主体能否在当前游戏构建上编译由启动时 `PatchInstaller` 单独检查，编不过的类会跳过并打印 `[PatchInstaller]` 告警。
      相反，**红灯现在可以信赖**（2026-08-28 已修复此前漏读类级与方法级组合特性的误报）。

- [ ] **是否对 IL2CPP 值类型字段直接写了 `a.b.c = x`？**
      `MusicData` / `NoteConfigData` / `MusicConfigData` 全都是值类型（`: ValueType`），Il2CppInterop 生成的 getter 返回的是**用 `il2cpp_value_box` 复制出的新装箱副本**而非原对象引用。
      因此 `note.noteData.id = x` 只改了临时装箱并被**静默丢弃**——不报错、无异常、无日志。必须先存为局部变量修改后再通过 setter 写回：

      ```csharp
      var nd = note.noteData;   // 副本
      nd.id = newId;
      note.noteData = nd;       // ← 没有这行，上一行毫无意义
      ```

      同理，`note.noteData != null` 之类的判空永远为真；从列表取出的音符也是副本，同样需要 `list[i] = note` 写回。

- [ ] **是否让深度反射扫描 IL2CPP 对象的诊断代码保持默认开启？**
      不只补丁有风险，**只读探针也会直接干掉进程**（2026-08-20：`SceneZzTransformTracker` 在多音符曲目遍历 501 个 `objCtrls` 到第 193 个时进程直接消失）。
      诊断只保留**规模摘要**（数量与分布），不要写逐对象详情转储；若确有必要须默认关闭且严禁开着提交。

- [ ] **是否按 UID 绑定了自定义曲目数据？那个 UID 只是文件夹序号。**
      `CreateVirtualSongUid(i)` 的 `i` 只是 `hwa` 文件夹按名称排序后的索引；增删改名文件夹会导致后面 UID 整体顺移。仅按 UID 作键会把别人的数据挂过来。
      **键请用非顺位标识（成绩用曲目文件夹名 → `ResolveRecordKey`），并同时记录与校验所属谱面指纹（BMS 哈希 → `ChartFingerprint`）。**

- [ ] **读取难度的地方是在菜单还是在战斗中？**
      `DBBattleStage.selectedDifficulty` 仅在准备战斗场景时赋值，在菜单切页时仍保留上一局战斗的值。
      菜单请用 `ResolveSelectedDifficulty`，战斗请用 `ResolveBattleDifficulty`。

- [ ] **是否把自定义曲目的新难度踩到了宿主本身没有的难度上？**
      宿主 `0-4`、`0-0` 没有 Master；游戏查找 `<曲目>_map3` 抛出 NRE 并卡在紫屏，且 Mod 日志一无所有（通过 `BmsHostMaps` 借用已有难度资产解决）。

- [ ] **关闭功能的门控是否只加在了“消费端”？**
      仓库有三个关闭入口：`config.txt`、MelonPreferences 与读取两者的 `FeatureGuard`。若只在消费端（绘制/应用）拦截而放任生产端（Harmony 钩子）继续跑，关闭期间数据会无限堆积且清理代码永不执行；若清理代码放在消费端 early return **之后**尤为危险。

- [ ] **是否靠名称子串匹配挑选游戏对象？只要游戏自身持有引用就直接使用它。**
      游戏更新若新增相似名称对象（如 6.7.0 新增 `BGM_OneShot`），子串匹配就会静默抓错对象导致重音。更新后第一时间用 `SignatureDumper` 重转储并对比差异。

- [ ] **向游戏 UI 添加新文字时，是否检查了 Mask 与 Canvas 排序顺序？**
      “代码跑了没报错但屏幕上看不见”通常就是被父级 `Mask` 裁掉，或压在了 `sortingOrder` 更高的嵌套 `Canvas` 下面。先打印包含 `[Mask]`/`[Canvas order]` 的祖先链再决定挂载节点（见 `HiddenUnlockGuide.Placement.cs`）。

- [ ] **世界渲染器的排序层名在该游戏中是否真实存在？**
      写入不存在的 `sortingLayerName` 不会抛异常而是静默退回 `Default`（ID 0），使你以为“放到背景后面”的物体反而盖住角色层。请在运行时回读 `sortingLayerName` 并对照角色影子 `-21`、精灵 `-20` 与场景背景 `<= -27` 确定顺序（BGA 四边形据此改设为 `-22`）。

- [ ] **复制其他音符来制作新种类音符时，是否连判定字段也对齐为该种类的官方值？**
      只改 `NoteConfigData` 的 uid/type 不够，判定范围、分数、伤害仍残留模板值；请通过 `NoteDataMananger.instance.GetNoteByUid(uid)` 获取官方行（如区分 `m_MusicCount` 与 `m_BluePoint`）。

- [ ] **如果实测只是“两个值碰巧相等”，是否排除了巧合？**
      不要因为测一次相等就断定某字段是源头；请在分叉条件下复测或直接看 ISIL（`Cpp2IL.exe --game-path "H:/muse dash hwa" --output-as isil`）。

- [ ] **是否遵守了自定义皮肤（Spine）的缩放惯例？** 皮肤文件为原版 ½ 坐标，Mod 以原版 `scale` × 2 读取（[CUSTOM_SKIN_GUIDE.md](CUSTOM_SKIN_GUIDE.md)）。

- [ ] **运行时创建替换游戏资产时，是否继承了原版材质（着色器与属性）并在销毁时释放了下级资源？**
      传原版 `AtlasAssetBase.PrimaryMaterial` 给 `SpineAtlasAsset.CreateRuntimeInstance`；按本体/分身拆分缓存键；销毁带 `DontUnloadUnusedAsset` 的资产必须调用 `CustomSkinInjector.DestroyRuntimeAsset`；音符皮肤因对象池复用须推迟到切场销毁（`NoteSkinInjector.RetiredAssets`）。

- [ ] **存档清理是否也捕获了通过“值”而非“键”指向虚拟内容的数据？**
      只删键名含虚拟 UID 的条目会漏掉 `Account.SelectedAlbumTagIndex=1999` 这类值引用；必须拆掉 Mod 用纯原版启动检查一次（`SaveSelectionGuard`）。

- [ ] **是否仅用 `Path.GetFileName*` 切分从谱面或配置读取的路径？**
      .NET 的 `Path` 只认当前 OS 分隔符；Windows 谱面里的 `폴더\파일.wav` 在 Linux/Android 上不会被切开。请直接按 `'\'` 与 `'/'` 截断。

- [ ] **是否仍用固定 UTF-8 或简单顺序回退读取用户文本文件？**
      CP949 字节范围会吞掉大量 Shift-JIS 假名/汉字，必须使用带字符集打分的 `TextFileDecoder.ReadAllText`。

- [ ] **使用 `FileSystemWatcher` · `Threading.Timer` 时是否处理了 `Error` 事件与回调重入？**

- [ ] **新增 `.cs` 源文件是否已登记在 `docs/architecture/CODE_REFERENCE.md` 第 12 节？** CI 通过 `tools/check-code-reference.ps1` 检查，遗漏即失败。

- [ ] **拦截原版方法时，是否提供了替代行为？** 没有替代实现时不要空拦截。

- [ ] **拦截条件中是否误放入了 `-1` 这类“当前项”哨兵值？** 须先解析为真实目标值再判断拦截（`TagRefreshRules`）。

- [ ] **修饰性 `Regex` 的超时异常是否可能泄漏到调用方（如谱面解析）？** 留足 1 秒超时并在 `try` 中回退原文。

- [ ] **每击打/每帧/每音符调用的钩子 `catch` 是否会每次都打满整段堆栈？** 请改用 `ModLogger.ErrorOnce`/`WarningOnce`。

---

## 2. 构建 · 发布

- [ ] **是否亲眼确认了 `Mods` 文件夹？** `[AutoDeploy] Successfully deployed` 仅在确实复制成功时输出，构建后仍建议检查：

      ```bash
      ls -la "H:/muse dash hwa/Mods/"
      ```

- [ ] **`Mods` 文件夹中是否只有一个本 Mod 的 DLL？**
- [ ] **提交前 `git diff --stat` 中是否有整文件全部改动的假象？** 用 `git ls-files --eol` 检查换行符是否损坏。
- [ ] **`AssemblyName` 中是否没有空格？** GitHub 会把发布附件名里的空格自动换成点号，请保持连字符 `muse-dash-custom-chart`。
- [ ] **上传发布的产物是否使用 `-c Release` 构建？**

      ```bash
      dotnet build "muse dash test/muse dash test.csproj" -c Release
      ```

---

## 3. 运行验证

- [ ] **是否检查了日志中的 `[ERROR]`？**

      ```bash
      grep -c "\[ERROR\]" "H:/muse dash hwa/MelonLoader/Latest.log"
      ```

- [ ] **是否实际走通了回退路径？** ← 最容易漏掉的检查项

      | 状态 | 构造方式 | 日志验证 |
      | --- | --- | --- |
      | 正常（有专辑） | `hwa/` 内有带 BMS 的曲目 | `주입 시도 === sourceUid=0-4` 等实际宿主曲目 |
      | 回退（无专辑） | 清空 `hwa/` 或选无 BMS 槽位 | `원본 곡을 찾지 못하여 기본 곡(0-0)으로 폴백` |

      **不要停在选曲界面**，必须真正进入战斗跑完 `InitData` → `GameStart` → `MusicProgressInit`。

- [ ] **自定义曲目开局时是否听到错位声音？** 日志应有 `레디·고 감지, 커스텀 미디어 주입을 시작합니다`（需同时挂钩 `FixedOffset` 与 `FixedMusicOffset`）。
- [ ] **观察用 Postfix 日志是否正常打印？** 原方法抛异常会跳过 Postfix，“该有的日志没出现”本身就是异常信号。

---

## 4. 发布前

`.\tools\release.ps1`（仅校验）→ `.\tools\release.ps1 -Publish`（打标签与 GitHub 发布）会自动校验前两项及版本号/`CHANGELOG.md` 一致性。发布前请一并提升 `ModInfo.Version` 与 `CHANGELOG.md` 的 `## [<版本>]` 条目，其余各项仍需人工确认：

- [ ] **`git fetch origin` 后是否确认了 ahead/behind？**
- [ ] **CI 是否为绿灯？** `gh run list --limit 3`。
- [ ] **标签是否真正包含目标提交？**

      ```bash
      git tag --contains <提交> --sort=creatordate
      ```

- [ ] **发布说明的影响范围是否依据 `--contains` 输出而非记忆或日期填写？**
- [ ] **重新上传资产时是否先核对了现有文件？** `--clobber` 会替换文件并将下载次数清零：

      ```bash
      gh api repos/magjangin/muse-dash-test/releases/tags/<标签> --jq '.assets[] | {name, size, updated_at, download_count}'
      ```

---

## 5. 游戏更新后

若启动日志出现 `[GameVersion] 게임이 …으로 업데이트되었습니다` 警告，从本节开始排查：

- [ ] **是否先读了 `[PatchInstaller]`/`[PatchHealth]` 警告？** 目标消失的补丁会在此点名。
- [ ] **是否意识到“即便零警告，内部行为仍可能变化”？** 6.7.0 未删除方法却新增 `BGM_OneShot` 造成重叠；请用 `SignatureDumper` 重新转储对比。
- [ ] **实机验证通过后，是否同步更新了 `GameVersionCheck.VerifiedGameVersion`（以及必要时的 `VerifiedLoaderVersion`/`VerifiedGameAssemblySize`）与 [AGENTS.md](../../AGENTS.md) 交接摘要第 1 条？**

---

## 相关文档

- [LOGGING_AND_TROUBLESHOOTING.md](LOGGING_AND_TROUBLESHOOTING.md) — 日志阅读方法与各日志含义
- [CUSTOM_CHART_GUIDE.md](CUSTOM_CHART_GUIDE.md) — `hwa` 文件夹配置（构建回退路径测试状态时参考）
- [CAST_AND_CUSTOM_TAG_GUIDE.md](../architecture/CAST_AND_CUSTOM_TAG_GUIDE.md) — 包装器模式与虚拟曲目注入架构

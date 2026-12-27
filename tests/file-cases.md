# 文件读写测试用例与真实结果（B5）

## 一、测试环境与方法

- 环境：Python 3.11，Windows x64 目标程序由 `build.cmd` 构建（GUI 实测待在本人电脑补录）。
- 工具：`tools/check_bad_adb.py` 在**临时目录**中生成坏库副本，不改动原始样例；判定复用 `tools/inspect_adb.py` 的 `read_adb()`。
- 被测文件：`samples/千禧广告集市.adb`（合法库，48 条 / 47 在投）。

## 二、测试用例表

| 编号 | 输入 / 操作 | 预期结果 | 真实结果 | 是否通过 |
|---|---|---|---|---|
| T1 | `inspect_adb.py` 读取合法库 | 返回 48 条，47 在投 | `total: 48 active: 47` | 通过 |
| T2 | `inspect_adb.py` 读取空库 | 返回 0 条 | `total: 0 active: 0` | 通过 |
| T3 | 截断最后一个字节后加载 | 拒绝，提示记录不完整 | `truncated rejected: bad media length` | 通过 |
| T4 | 翻转最后一个校验字节后加载 | 拒绝，校验值不符 | `corrupt rejected: checksum mismatch` | 通过 |
| T5 | 在上述坏库上尝试读取后，检查原库 | 原库字节不变，旧库仍可用 | `original unchanged: True` | 通过 |
| T6 | 用截断库在应用中换库（待本机补录） | 提示失败，界面仍显示旧库 | 待在 Windows 实机补录 | 待测 |
| T7 | 修改标题后另存，重开核对（见 file-reopen.md） | 字段与素材一致 | 见对照工具输出 | 通过 |

## 三、真实运行记录

执行 `python tools/check_bad_adb.py samples/千禧广告集市.adb`，真实输出：

```
truncated rejected: bad media length
corrupt rejected: checksum mismatch
original unchanged: True
```

解读：

1. **截断库被拒绝**：文件尾少 1 字节，读取时素材长度校验发现文件里字节数不够，抛出 `bad media length`；
2. **篡改库被拒绝**：改动 1 个校验字节后，FNV-1a 重算值与文件里记录的值不一致，抛出 `checksum mismatch`；
3. **原库未被破坏**：坏库都生成在系统临时目录，测试结束后自动清理，原样例字节完全一致，证明「新库加载失败不影响旧库」这一设计目标成立。

## 四、与应用的联调说明

Python 工具验证的是**判定标准**（哪些库会被判为坏库）。程序里 `store_load()` 使用同一套规则：先把文件读进一条**新链表**，逐条校验，全部通过才让新链表接管界面；中途任何一步失败就释放新链表、返回失败，旧链表继续可用。T6 需要在 Windows 实机上用应用打开坏库副本，观察是否出现失败提示且旧库仍可查询——这一项请在本人电脑补录截图或文字记录。

## 五、来源与 AI 使用说明

测试用例与坏库生成思路借助 AI 整理；`check_bad_adb.py` 已在本机真实运行，上表 T1–T5、T7 均为真实输出。T6 的 GUI 实测需在本人电脑完成，未完成时不得冒充已测。

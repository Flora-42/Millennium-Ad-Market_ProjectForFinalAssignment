# file-io

# 保存与加载

`src/adstore_file.inc` 由 `src/adstore.c` 通过 `#include` 引入，不能单独编译。

## 保存流程（store_save）

先写同目录临时文件，检查写入、刷新、关闭，再 `MoveFileExW` 替换；失败删除临时文件，原库不动。

1. 遍历链表统计条数 `count` 与预计总字节 `total = 12 + Σ(sizeof(Info) + 8 + length)`；超过 `MAX_DB` 或 `MAX_ROWS` 直接返回 0。
2. 用「原路径 + 进程 ID + 时钟 + `.tmp`」在同目录生成临时文件名，以 `_wfopen(tmp, L"wbx")` 排他新建，避免多进程冲突。
3. 依次写入文件头 `ADWALL01`(8 字节)、记录数 `count`(4 字节)；每条记录写 `Info`、`length`、`check(n)` 算出的哈希、`pixels`，每步用 `write_n` 检查是否写满。
4. `fflush` + `_commit` 确保落盘，`fclose` 检查返回值。  
   |  |  |  
   | --- | --- |
5. 全部成功才用 `MoveFileExW(tmp, path, MOVEFILE_REPLACE_EXISTING | MOVEFILE_WRITE_THROUGH)` 原子替换正式库；任何一步失败就 `DeleteFileW(tmp)` 删除临时文件并返回 0，旧库保持不变。

同目录临时文件是原子替换的前提：只有源和目标在同一磁盘分区，`MoveFileExW` 才能一次性改名覆盖。

## 加载流程（store_load）

读取时使用新建的独立链表，逐项校验文件头、大小上限、记录数、字段合法性、编号唯一性、素材长度和每条记录的校验和；全部通过才返回新链表，失败则释放新链表并返回 NULL，不影响当前正在使用的库。详细的字段与校验规则见 `docs/adb-format.md`。

## 本机验证

用 VS 2022（x64，C11）编译 `src/adstore.c` 与辅助测试程序，运行 8 项检查：

| 编号 | 检查项                                 | 预期结果       |
| -- | ----------------------------------- | ---------- |
| 1  | 加载 `samples/千禧广告集市.adb`             | 48 条，47 在投 |
| 2  | 加载 `samples/empty.adb`              | 0 条        |
| 3  | 加载不存在的路径                            | 返回 NULL    |
| 4  | `store_save` 另存为 `samples/另存副本.adb` | 返回 1       |
| 5  | 重新加载另存副本                            | 48 条，47 在投 |
| 6  | 逐条对照记录字段与素材字节                       | 48 条全部一致   |
| 7  | 加载截断 10 字节的坏库                       | 返回 NULL    |
| 8  | 加载篡改 1 字节的坏库                        | 返回 NULL    |


> 2026-12-28 使用 64 位 Python 调用实际编译的 C 动态库复核以上八项。[运行记录](../tests/evidence/io.txt)。

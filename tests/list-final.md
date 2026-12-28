# 链表边界与恢复

2026-12-28 · [e48a347](https://github.com/Flora-42/Millennium-Ad-Market_ProjectForFinalAssignment/commit/e48a3477c7934f83056caf92f283e4c4cbd7107a) · Windows x64 自动化实测。

插入 1、2、3，重复编号被拒绝。编号降序为 3、2、1，标题相同时排序保持旧顺序。恢复升序后删首尾，向不存在的 nonexistent-dir-for-list-test 目录保存失败，仍能查到编号 2。最后删除唯一结点，查询为 0。verify.cmd 中 list_test.exe 正常返回 0。

[自动化明细](evidence/checks.txt)

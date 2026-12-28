# 异常文件

2026-12-28 · [e48a347](https://github.com/Flora-42/Millennium-Ad-Market_ProjectForFinalAssignment/commit/e48a3477c7934f83056caf92f283e4c4cbd7107a) · Windows x64 自动化实测。

不存在的路径、截去末尾 10 字节、修改最后一个字节均返回 NULL。界面从空库尝试打开损坏库后保留原库。Python 工具另测截短 1 字节，返回 bad media length，改末字节返回 checksum mismatch。原件未变。见 [8 项读写记录](evidence/io.txt) 与 [错误提示](evidence/损坏库.png)。

[自动化明细](evidence/checks.txt)

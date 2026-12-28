# 版本验收

2026-12-28 · [e48a347](https://github.com/Flora-42/Millennium-Ad-Market_ProjectForFinalAssignment/commit/e48a3477c7934f83056caf92f283e4c4cbd7107a) · Windows x64 自动化实测。

- Windows 10.0.26300.10253，GCC 16.2.0，C# 编译器 14.8.10001.0，64 位。
- [原仓库 47 项](evidence/baseline.txt)和独立 C 断言通过。M3 更新后常规 70 项，扩展模式 [72 项](evidence/checks.txt)通过。另有 [文件读写检查](evidence/io.txt)。这些断言与 24 个验收场景不是一一对应关系。
- [用例表](acceptance-cases.csv)中 23 项有通过的自动化证据，21 号只验证了指定路径启动。小组于 2026-12-28 完成第 20–22 项人工复验，三项均通过。结合自动化与人工结果，24 项验收用例均通过。
- 两个进程使用同一临时副本，启动第一个时创建对应锁，第二个显示启动失败并返回 1。第一个仍能接收 F12，正常退出码 0。自动化测试传入完整路径，人工复验另从资源管理器将 .adb 文件拖到 EXE 图标，首屏正确载入指定库的在投广告。大厅 10秒，位置数 217，方向分量反转 5；充值页 10秒，位置数 227，方向分量反转 9。
- [查询](evidence/查询.png) · [排序](evidence/排序.png) · [统计](evidence/统计.png) · [发布](publish-final.md) · [退出](window-cases.md)。截图由测试窗体绘制。
- 在命令提示符运行下列命令。应使用样例副本。运行结果写入 test-output 最新 run 目录，Python 读写检查需 64 位 Python 3。M3（213b5c2）已在干净目录重建，扩展检查通过。

```bat
set ADMARKET_EXTENDED=1
verify.cmd
python -B tests/io_check.py
```

## 人工复验记录（2026-12-28）

|编号|复验操作与实际结果|结论|
|---|---|---|
|20|两个实例打开同一广告库，第二个提示无法访问，第一个仍可用。|通过|
|21|拖动 .adb 到程序图标，启动后显示指定库的在投广告。|通过|
|22|大厅和模拟充值页分别观察 10 秒，红色关闭键持续移动并改变方向。|通过|

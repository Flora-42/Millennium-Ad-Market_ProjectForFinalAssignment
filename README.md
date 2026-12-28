# Millennium-Ad-Market_ProjectForFinalAssignment
An Advertising Information Management System Based on a Singly Linked List
# 千禧广告大集市 2003

这是《高级语言程序设计》课程设计。系统用于管理和展示广告，支持文件导入、单链表维护、查询、增加、删除、修改、排序与统计。特色流程把图片或GIF定尺裁剪，经模拟充值后加入广告库。

五人分工：李乐阳负责单链表，张子悦负责文件读写，毛一鸣负责管理界面，石亦涵负责素材发布，李仁欣负责广告墙、退出、构建测试及交付。

## 里程碑

M1 完成场景、数据格式、模块图和样例。
M2 将基础函数接入程序并验证读写和增删改查。
M3 完成全部功能、测试和课程设计报告。

## 编译与样例

Windows x64，准备 GCC MinGW-w64 UCRT64 及 .NET Framework 4.x。基础实现合并后，在源码根目录执行 `build.cmd`，启动 `AdMarket.exe`。运行包需包含同目录的 `adstore.dll` 和 `samples/`。按 F12 退出。
示例库 `samples/千禧广告集市.adb` 含虚构广告 48 条，其中 47 条在投、1 条下架。另外一张 PNG 和一幅 GIF 供导入测试。

## 最终打包

项目通过 Windows PowerShell 运行 `powershell -ExecutionPolicy Bypass -File scripts/package.ps1` 生成最终文件。打包内容包括项目源码、可运行程序、样例文件及相关说明，统一保存在 `submissions` 目录下。

## M3 集成说明

M2 快照缺少排序入口。M3 中 src/adstore.c 引入 adstore_interface.h、adstore_file.inc 和 adstore_sort.inc。两个 inc 是 C 源码的一部分，只编译一次。单链表负责记录管理、多字段查询、尺寸与状态统计、文件读写和稳定归并排序。C# 负责界面、分类汇总和媒体处理。

在 Windows 命令提示符运行 verify.cmd，依次重建、执行独立 C 测试和应用自测。检查 test-output 下本次生成的 checks.txt。自动化验收与人工复验清单见 tests/final-results.md。请在样例副本上操作。


## 测试证据与开发说明

[24 项验收用例](tests/acceptance-cases.csv) · [调试日志](docs/dev-log.md) · [实际贡献核对](docs/contributions.md) · [编译运行](docs/run.md)

## AI 使用说明

我们使用 AI 辅助前端设计、链表与文件模块的集成修复、素材校验、测试编写与执行，以及文档整理。具体改动见[开发日志](docs/dev-log.md)和[分工表](docs/contributions.md)。

# Millennium-Ad-Market_ProjectForFinalAssignment
An Advertising Information Management System Based on a Singly Linked List
# 千禧广告大集市 2003

这是《高级语言程序设计》（GBK1235001）课程设计。系统用于管理和展示广告，支持文件导入、单链表维护、查询、增加、删除、修改、排序与统计。特色流程把图片或 GIF 定尺裁剪，经模拟充值后加入广告库。

小组成员及分工见实际填写的贡献表。五人分工：A 单链表，B 文件读写，C 管理界面，D 素材发布，EF 广告墙、退出、构建测试及交付。参考工程为 AI 辅助原型；核心 C 由成员手写替换后验收。

## 里程碑

M1 完成场景、数据格式、模块图和样例。M2 将基础函数接入程序并验证读写和增删改查。M3 完成全部功能、测试和课程设计报告。按真实成果标记同名标签。

## 编译与样例

Windows x64，准备 GCC MinGW-w64 UCRT64 及 .NET Framework 4.x。基础实现合并后，在源码根目录执行 `build.cmd`，启动 `AdMarket.exe`。运行包需包含同目录的 `adstore.dll` 和 `samples/`。按 F12 退出。

示例库 `samples/千禧广告集市.adb` 含虚构广告 48 条，其中 47 条在投、1 条下架。另外一张 PNG 和一幅 GIF 供导入测试。示例素材来自项目参考原型，可由组员继续完善。

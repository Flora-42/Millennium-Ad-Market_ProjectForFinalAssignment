# 图片与 GIF

2026-12-28 · [e48a347](https://github.com/Flora-42/Millennium-Ad-Market_ProjectForFinalAssignment/commit/e48a3477c7934f83056caf92f283e4c4cbd7107a) · Windows x64 自动化实测。

四种尺寸分别裁剪 PNG 和 GIF，输出尺寸和帧数均符合预期。红蓝 PNG 左右裁剪中心颜色正确。构造的有限循环 GIF 在 20000 ms 时间点首次预览从红帧开始，循环字段 3，延时 170/310 ms。拒绝 0、7 和 16777217 字节输入。[裁剪界面](evidence/裁剪工作台.png)

[自动化明细](evidence/checks.txt)

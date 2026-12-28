# 编译运行说明

## 运行已编译的程序

1. Windows 10 或 Windows 11 64 位。使用系统内置 .NET Framework 4.x。
2. 解压运行包，保留 `AdMarket.exe`、`adstore.dll` 和 `samples/` 的相对位置。双击 EXE。
3. 首次启动将示例库复制到本用户工作目录。点“打开库”可选择其他具有读写权限的 `.adb` 文件。
4. 测试时点“发布广告”，输入标题和广告主，从 samples 选择横幅动画.gif，裁成 120×90，再点模拟充值。用“广告库管理”查询新条目，点保存并重开验证。
5. **F12 退出**。红色移动关闭键也可退出。

## 从源码构建

安装 64 位 MinGW-w64 UCRT64 GCC，并将 gcc.exe 加入 PATH。构建脚本也会查找 `C:\msys64\ucrt64\bin\gcc.exe`。Windows 的 C# 编译器路径使用 `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`。

在源码目录用 PowerShell 执行：

```powershell
.\build.cmd
.\AdMarket.exe
```

构建产物为同目录的 EXE 和 DLL。自动回归测试可用以下命令，检查此次新建目录内的 checks.txt 或 failure.txt。

```powershell
$p = Start-Process .\AdMarket.exe -ArgumentList '--test ".\test-output"' -PassThru -Wait
$p.ExitCode
```

最终交付时从最终标签重新构建并记录该版本的实际测试结果。


## 测试入口

在解压后的源码根目录打开 cmd，执行 verify.cmd。完整计时测试先运行 set ADMARKET_EXTENDED=1 再运行 verify.cmd，耗时额外约 20 秒。64 位 Python 3 可运行 python -B tests/io_check.py 复核文件读写。界面启动时全屏，按 F12 退出。可用 AdMarket.exe "样例副本.adb" 指定初始库。

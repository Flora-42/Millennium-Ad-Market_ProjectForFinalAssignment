@echo off
setlocal
cd /d "%~dp0"
set "CC=gcc"
where gcc.exe >nul 2>nul
if errorlevel 1 if exist "C:\msys64\ucrt64\bin\gcc.exe" set "CC=C:\msys64\ucrt64\bin\gcc.exe"
"%CC%" -std=c11 -O2 -Wall -Wextra -Werror -shared -static-libgcc -o adstore.dll src\adstore.c
if errorlevel 1 exit /b 1
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
"%CSC%" /nologo /target:winexe /platform:x64 /optimize+ /utf8output /out:AdMarket.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll src\*.cs
if errorlevel 1 exit /b 1
echo Built AdMarket.exe and adstore.dll.
exit /b 0
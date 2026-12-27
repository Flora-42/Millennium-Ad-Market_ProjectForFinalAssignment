@echo off
setlocal
cd /d "%~dp0"
where gcc.exe >nul 2>nul || set "PATH=C:\msys64\ucrt64\bin;%PATH%"
call build.cmd || exit /b 1
if not exist test-output mkdir test-output
gcc -std=c11 -Wall -Wextra -Werror tests/list_regression.c src/adstore.c -o test-output/list_test.exe || exit /b 1
test-output\list_test.exe || exit /b 1
start "" /wait AdMarket.exe --test test-output
if errorlevel 1 exit /b 1
echo PASS - inspect test-output for details

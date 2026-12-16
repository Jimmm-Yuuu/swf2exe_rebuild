@echo off
setlocal
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo 找不到 .NET Framework 编译器：%CSC%
    exit /b 1
)
set "SRC=%~dp0src"
set "BIN=%~dp0bin"
if not exist "%BIN%" mkdir "%BIN%"
"%CSC%" /nologo /codepage:65001 /target:exe /platform:anycpu /optimize+ /langversion:5 ^
 /resource:"%~dp0kernels\flash-32.0-sa.exe",kernels.flash-32.0-sa.exe ^
 /resource:"%~dp0kernels\flash-11.4-sa.exe",kernels.flash-11.4-sa.exe ^
 /out:"%BIN%\tests.exe" ^
 /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
 "%SRC%\Core\*.cs" "%~dp0tests\Tests.cs"
if errorlevel 1 exit /b 1
"%BIN%\tests.exe"
exit /b %errorlevel%

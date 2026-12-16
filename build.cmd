@echo off
setlocal
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo 找不到 .NET Framework 编译器：%CSC%
    exit /b 1
)
set "SRC=%~dp0src"
"%CSC%" /nologo /codepage:65001 /target:winexe /platform:anycpu /optimize+ /langversion:5 ^
 /win32manifest:"%SRC%\assets\app.manifest" /win32icon:"%SRC%\assets\app.ico" ^
 /resource:"%~dp0kernels\flash-32.0-sa.exe",kernels.flash-32.0-sa.exe ^
 /resource:"%~dp0kernels\flash-11.4-sa.exe",kernels.flash-11.4-sa.exe ^
 /out:"%~dp0swf2exe_rebuild.exe" ^
 /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
 "%SRC%\Program.cs" "%SRC%\MainForm.cs" "%SRC%\Theme.cs" "%SRC%\Localization.cs" ^
 "%SRC%\Ui\*.cs" "%SRC%\Core\*.cs" "%SRC%\Native\*.cs"
if errorlevel 1 exit /b 1
echo 已生成 %~dp0swf2exe_rebuild.exe

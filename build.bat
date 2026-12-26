@echo off
chcp 65001 >nul
setlocal
cd /d "%~dp0"

REM ============================================================
REM  PCL ReBorn Windows 一键构建脚本
REM  要求：.NET SDK 9 及以上（https://dotnet.microsoft.com/zh-cn/download/dotnet/9.0）
REM  产物：Plain Craft Launcher 2\bin\Plain Craft Launcher 2.exe
REM ============================================================

REM [1/3] 检查 dotnet 是否存在
where dotnet >nul 2>nul
if errorlevel 1 (
    echo 错误：未找到 dotnet 命令。请先安装 .NET SDK 9 及以上版本：
    echo     https://dotnet.microsoft.com/zh-cn/download/dotnet/9.0
    pause
    exit /b 1
)

REM [2/3] 检查 SDK 版本是否达到 9+
dotnet --list-sdks 2>nul | findstr /r /c:"^9\." /c:"^1[0-9]\." >nul
if errorlevel 1 (
    echo 错误：dotnet SDK 版本过低（需要 9 及以上）。当前已安装：
    dotnet --list-sdks
    echo 请从 https://dotnet.microsoft.com/zh-cn/download/dotnet/9.0 安装 SDK。
    pause
    exit /b 1
)

REM [3/3] 检查随包附带的 .NET Framework 4.8 引用程序集
if not exist "%~dp0net48ref\build\" (
    echo 错误：未找到 net48ref\build\ 文件夹（.NET Framework 4.8 引用程序集）。
    echo 请确认解压完整，不要单独删除 net48ref 目录。
    pause
    exit /b 1
)

echo [1/2] 还原 NuGet 依赖与项目引用...
dotnet restore PCLCS\PCLCS.csproj -p:TargetFrameworkRootPath="%~dp0net48ref\build"
if errorlevel 1 goto fail
dotnet restore "Plain Craft Launcher 2\Plain Craft Launcher 2.vbproj" -p:TargetFrameworkRootPath="%~dp0net48ref\build"
if errorlevel 1 goto fail

echo [2/2] 编译 Release...
dotnet msbuild "Plain Craft Launcher 2\Plain Craft Launcher 2.vbproj" -p:Configuration=Release -p:TargetFrameworkRootPath="%~dp0net48ref\build" -p:IncludePackageReferencesDuringMarkupCompilation=false
if errorlevel 1 goto fail

echo.
echo 构建完成：Plain Craft Launcher 2\bin\Plain Craft Launcher 2.exe
echo 运行 exe 时需带上同目录的 MeloongCore.dll、PCLCS.dll 等依赖文件。
pause
exit /b 0

:fail
echo.
echo 构建失败，请检查上方错误信息。
pause
exit /b 1

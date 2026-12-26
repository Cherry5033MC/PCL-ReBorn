#!/usr/bin/env bash
# PCL ReBorn 一键构建脚本（Linux/macOS，.NET SDK 9 及以上）
# 用法：在源码根目录执行 ./build.sh
# 产物：Plain Craft Launcher 2/bin/Plain Craft Launcher 2.exe
set -e
cd "$(dirname "$0")"

# 自动挑选 .NET SDK 9+ 的 dotnet
find_dotnet() {
    local candidates=("${DOTNET9:-}" "dotnet" "/usr/share/dotnet/dotnet" "/usr/lib/dotnet/dotnet" "$HOME/.dotnet/dotnet" "/tmp/dotnet9/dotnet")
    for c in "${candidates[@]}"; do
        [ -z "$c" ] && continue
        if command -v "$c" > /dev/null 2>&1; then
            if "$c" --list-sdks 2>/dev/null | grep -qE '^9\.'; then
                echo "$c"; return 0
            fi
        fi
    done
    return 1
}

DOTNET=$(find_dotnet) || {
    echo "错误：未找到 .NET SDK 9 及以上版本。请安装 .NET SDK 9+，" >&2
    echo "或将其 dotnet 可执行文件路径写入环境变量 DOTNET9 后重试。" >&2
    exit 1
}
echo "==> 使用 $DOTNET ($($DOTNET --version))"

REFROOT="$(pwd)/net48ref/build/"
if [ ! -d "$REFROOT" ]; then
    echo "错误：未找到 net48ref/build/（.NET Framework 4.8 引用程序集）" >&2
    exit 1
fi

echo "==> 还原 NuGet 依赖与项目引用"
"$DOTNET" restore PCLCS/PCLCS.csproj -p:TargetFrameworkRootPath="$REFROOT"
"$DOTNET" restore "Plain Craft Launcher 2/Plain Craft Launcher 2.vbproj" -p:TargetFrameworkRootPath="$REFROOT"

echo "==> 编译 Release"
"$DOTNET" msbuild "Plain Craft Launcher 2/Plain Craft Launcher 2.vbproj" \
    -p:Configuration=Release \
    -p:TargetFrameworkRootPath="$REFROOT" \
    -p:IncludePackageReferencesDuringMarkupCompilation=false

echo
echo "构建完成：Plain Craft Launcher 2/bin/Plain Craft Launcher 2.exe"

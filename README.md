![PCL2 ReBorn](docs/img/logo-128.png)

# PCL2 ReBorn

**让 Minecraft 下载回来。**

Plain Craft Launcher 2 的第三方修改版，基于官方 2.99.0.0 正式版源码构建。

[![Release](https://img.shields.io/github/v/release/Cherry5033MC/PCL-ReBorn?label=Release&labelColor=444444&color=1F883D)](https://github.com/Cherry5033MC/PCL-ReBorn/releases/latest)
[![Build](https://github.com/Cherry5033MC/PCL-ReBorn/actions/workflows/build.yml/badge.svg)](https://github.com/Cherry5033MC/PCL-ReBorn/actions/workflows/build.yml)
[![Stars](https://img.shields.io/github/stars/Cherry5033MC/PCL-ReBorn?labelColor=444444&color=eac54f)](https://github.com/Cherry5033MC/PCL-ReBorn/stargazers)
[![Forks](https://img.shields.io/github/forks/Cherry5033MC/PCL-ReBorn?labelColor=444444&color=4c8eda)](https://github.com/Cherry5033MC/PCL-ReBorn/network/members)
[![Issues](https://img.shields.io/github/issues/Cherry5033MC/PCL-ReBorn?labelColor=444444&color=1F883D)](https://github.com/Cherry5033MC/PCL-ReBorn/issues)
[![Downloads](https://img.shields.io/github/downloads/Cherry5033MC/PCL-ReBorn/total?labelColor=444444&color=0aa1dd)](https://github.com/Cherry5033MC/PCL-ReBorn/releases)
[![Last Commit](https://img.shields.io/github/last-commit/Cherry5033MC/PCL-ReBorn?labelColor=444444)](https://github.com/Cherry5033MC/PCL-ReBorn/commits)
[![Platform](https://img.shields.io/badge/Platform-Windows%207%2B-0078D6?labelColor=444444)](#系统要求)
[![.NET](https://img.shields.io/badge/.NET%20Framework-4.8-512BD4?labelColor=444444)](#系统要求)
[![License](https://img.shields.io/badge/License-PCL%20%E5%88%86%E5%8F%91%E6%9C%89%E9%99%90%E8%AE%B8%E5%8F%AF-946ce6?labelColor=444444)](#许可证)

[下载](#下载) · [功能](#功能特性) · [构建](#从源码构建) · [贡献](#参与贡献) · [常见问题](#常见问题)

---

> **⚠️ 重要：ReBorn 是非官方修改版，与龙腾猫跃没有任何关联。**
>
> ReBorn 特有的问题请提交到[本仓库 Issues](https://github.com/Cherry5033MC/PCL-ReBorn/issues)，**不要**提交到[官方仓库](https://github.com/Meloong-Git/PCL/issues)。PCL2 及其源码版权归龙腾猫跃所有，本仓库仅供学习交流。

![PCL2 ReBorn 下载页](docs/img/shot-download.jpg)

---

## 目录

- [为什么有 ReBorn](#为什么有-reborn)
- [功能特性](#功能特性)
- [界面预览](#界面预览)
- [下载](#下载)
- [系统要求](#系统要求)
- [从源码构建](#从源码构建)
- [项目结构](#项目结构)
- [参与贡献](#参与贡献)
- [路线图](#路线图)
- [常见问题](#常见问题)
- [关于 Minecraft2Shell（CVE-2026-10701）](#关于-minecraft2shellcve-2026-10701)
- [更新日志](#更新日志)
- [致谢](#致谢)
- [许可证](#许可证)

---

## 为什么有 ReBorn

官方 PCL2 因合规原因关闭了 Minecraft 的下载入口——原版游戏、加载器、整合包、Mod、资源包、光影、数据包都只能手动导入。

**ReBorn 存在的全部理由，就是把这个入口重新接通。** 其余改动都排在它后面，属于「顺手做的事」，而不是项目的出发点。

恢复下载不等于鼓励无授权分发：请自行确认并遵守你所在地区的法律法规，ReBorn 只负责恢复被移除的功能。

## 功能特性

### 核心

| 功能 | 说明 |
| :-- | :-- |
| **MC 下载** | 原版游戏、Forge / Fabric / NeoForge / LiteLoader / OptiFine 加载器、整合包、Mod、资源包、光影、数据包全部恢复为可直接安装；支持 CurseForge 与 Modrinth 资源 |

### 附赠

| 功能 | 说明 |
| :-- | :-- |
| **Mod 前置自动补全** | 读取 Modrinth / CurseForge 的前置信息，递归补齐缺失的前置（含前置的前置），按目标游戏版本与加载器挑选合适版本，并排除已安装项 |
| **AI 日志分析** | 游戏崩溃后在崩溃窗口点「分析日志」，把日志交给 OpenAI 兼容接口解读；可选用内置公共密钥，或填写自己的接口地址 / Key / 模型（模型列表自动拉取） |
| **GitHub + Gitee 双源更新** | 并行查询两个仓库的 Release，取版本更高的一边下载；退出时自动替换旧文件并重启 |
| **百宝箱** | 「今日人品」以日期 + 用户名为种子、当天结果稳定；「自定义下载」多线程下载引擎 + 任务栏进度；「新年回声洞」限时开放的社区留言卡片 |
| **多语言与语言包** | 界面文本全部走语言文件，内置简体 / 繁体 / 英文，支持导入 ZIP 语言包并调整加载优先级（仍在完善） |
| **崩溃修复** | 修复资源页可能触发的 `Embedded resource "Resource\WikiEntries.txt" was not found` 崩溃：资源读取改为多级回退，最坏情况只损失 Mod 中文译名，不再崩溃 |
| **跨平台构建** | 提供在 Linux / macOS 上用 .NET SDK 构建本 .NET Framework 4.8 WPF 工程的完整方案，Windows 构建行为不变 |

### 安全

| 功能 | 说明 |
| :-- | :-- |
| **Minecraft2Shell 缓解** | 把存在漏洞的 `lwjgl-freetype` 原生库替换为 Mojang 重新构建的修复版，并防止「忽略文件检查」把补丁跳过，详见[专门说明](#关于-minecraft2shellcve-2026-10701) |

### 品牌与工程

- 主窗口标题、单实例检测窗口名、关于页均已更名为 **Plain Craft Launcher 2 ReBorn**
- 关于页新增 ReBorn 版作者信息，并保留原作者与协力开发者
- 标题栏 PCL 标志右侧新增 **ReBorn** 徽标
- 反馈入口改为本仓库 Issue；版本号采用 `2.99.0.0-reborn.x.x.x.x(N.x)` 体系
- 自动更新仅在作者发布的成品中启用；从源码构建的为开源版，检查更新时会提示前往 GitHub

## 界面预览

| 下载 | 模组管理 |
| :--: | :--: |
| ![下载页](docs/img/shot-download.jpg) | ![模组管理](docs/img/shot-mod.jpg) |

| 整合包 | 设置 |
| :--: | :--: |
| ![整合包](docs/img/shot-modpack.jpg) | ![设置](docs/img/shot-settings.jpg) |

截图取自 `2.99.0.0-reborn.1.1.1.0(3.a)` 发行版，新版本界面可能略有差异。

## 下载

| 渠道 | 说明 |
| :-- | :-- |
| [GitHub Releases](https://github.com/Cherry5033MC/PCL-ReBorn/releases/latest) | 主发布渠道，含更新日志与校验信息 |
| [Gitee Releases](https://gitee.com/Cherry5033MC_gitee/PCL-ReBorn/releases) | 国内镜像，访问更稳定 |
| [项目主页](docs/index.html) | 功能对照与版本说明 |

下载后得到单个 `Plain Craft Launcher 2.exe`，免安装，放到有写权限的目录直接运行。

> **提示：** 建议放在**独立的空文件夹**中运行，PCL 会在同目录生成日志、缓存等文件。

## 系统要求

| 项目 | 要求 |
| :-- | :-- |
| 操作系统 | Windows 7 SP1 及以上 |
| 运行环境 | .NET Framework 4.8（Win10 1903+ 已内置，低版本首次运行会引导安装） |
| 磁盘 | 约 10 MB（不含游戏与资源） |
| 网络 | 下载与检查更新需要联网；已安装的版本可离线启动 |

## 从源码构建

源码不含任何第三方闭源组件，可完整复现构建。

### 前置依赖

- [.NET SDK 9](https://dotnet.microsoft.com/zh-cn/download/dotnet/9.0)（x64）及以上
- .NET Framework 4.8 引用程序集，二选一：
  - **方式 A**：安装 [.NET Framework 4.8 Developer Pack](https://dotnet.microsoft.com/zh-cn/download/dotnet-framework/net48)
  - **方式 B**：NuGet 包 `Microsoft.NETFramework.ReferenceAssemblies.net48` 解压后取 `build/` 目录（**完整源码包已附带 `net48ref/`**，无需重复下载）

### 一键构建

- Windows：双击 `build.bat`
- Linux / macOS：运行 `./build.sh`

脚本会自动定位 .NET SDK、还原依赖并编译 Release；找不到 SDK 时会报错（可用环境变量 `DOTNET9` 指定路径）。

### 手动构建

**Windows**（方式 B，`net48ref` 为引用程序集解压目录）：

1. `dotnet restore PCLCS\PCLCS.csproj`
2. `dotnet msbuild "Plain Craft Launcher 2\Plain Craft Launcher 2.vbproj" -p:Configuration=Release -p:TargetFrameworkRootPath=%cd%\net48ref\build -p:IncludePackageReferencesDuringMarkupCompilation=false`

**Linux / macOS**：

1. `dotnet restore PCLCS/PCLCS.csproj`
2. `dotnet msbuild "Plain Craft Launcher 2/Plain Craft Launcher 2.vbproj" -p:Configuration=Release -p:TargetFrameworkRootPath="$PWD/net48ref/build" -p:IncludePackageReferencesDuringMarkupCompilation=false`

补充说明：

- 用方式 A（Developer Pack）时，去掉 `-p:TargetFrameworkRootPath` 参数即可。
- 也可用 Visual Studio 打开 `Plain Craft Launcher 2.sln` 直接生成（需 .NET Framework 4.8 Targeting Pack）。
- 工程内置的 `Directory.Build.targets` 通过 `$(MSBuildSDKsPath)` 自动定位 WPF 编译目标，Windows 与 Linux 通用，**请勿删除**。

### 产物与验证

产物路径：`Plain Craft Launcher 2\bin\Plain Craft Launcher 2.exe`，约 7.6 MB，单文件且内嵌全部依赖。

编译应为 0 错误；仅剩两条与改动无关的既有警告，可以忽略：

- `MSB3884`：找不到规则集文件 `BasicDesignGuidelineRules.ruleset`
- `BC42305`：`ModLanguage.vb` 中 XML 注释块重复

运行级检查（Windows）：

1. 关于页显示原作者、协力开发者、ReBorn 版作者与版本行
2. 「下载 → 模组」可正常打开并可实际下载
3. 标题栏 PCL 标志右侧有 ReBorn 徽标
4. 百宝箱页可见「今日人品」「自定义下载」「新年回声洞」三张卡片
5. 启动一个受影响的 MC 版本，`libraries\org\lwjgl\lwjgl-freetype\` 下出现 `*-mojang-2.15.0` 文件

> **注意：** exe 运行时需要同目录的 `MeloongCore.dll`、`MeloongCore.Wpf.dll`、`PCLCS.dll`、`Microsoft.Win32.Registry.dll` 与 `exe.config`，编译后都在 `bin` 目录。

## 项目结构

| 路径 | 说明 |
| :-- | :-- |
| `MeloongCore/` | 核心库（Shared 跨平台部分 + Wpf 界面部分，git submodule） |
| `PCLCS/` | CurseForge / MC 百科数据与启动辅助库 |
| `PCLCS/Resource/WikiEntries.txt` | MC 百科内置数据库 |
| `Plain Craft Launcher 2/` | 主工程（VB.NET + WPF） |
| `Plain Craft Launcher 2/Directory.Build.targets` | 跨平台 WPF 构建支持（勿删） |
| `Plain Craft Launcher 2/Modules/` | 业务逻辑（下载、Mod、语言、更新、回声洞等） |
| `Plain Craft Launcher 2/Pages/` | 各页面 |
| `Plain Craft Launcher 2/Resources/Lang/` | 内置语言文件 |
| `Plain Craft Launcher 2/Images/Heads/` | 关于页头像资源 |
| `net48ref/` | .NET Framework 4.8 引用程序集（随源码包附带） |
| `docs/` | 项目主页（静态站点） |
| `patches/` | 官方历史版本补丁（供参考） |
| `build.bat` / `build.sh` | 一键构建脚本 |
| `构建说明.txt` | 逐条改动清单与手动构建命令 |
| `UpdateLog.txt` | 更新日志 |

## 参与贡献

欢迎 Issue 与 Pull Request。提交前请阅读 [CONTRIBUTING.md](CONTRIBUTING.md)，要点如下：

1. **先搜后提**：Issue 请先搜索是否已有同类问题，并按模板填写（Bug / Minecraft 崩溃 / 下载或登录异常 / 优化建议 / 功能建议 / 构建问题）。
2. **一个 PR 只做一件事**：避免把格式化、重构与功能改动混在同一个 PR 里。
3. **必须能构建通过**：提交前在本地跑一遍 `build.bat` / `build.sh`，CI 也会在 Windows 上编译 Debug 与 Release。
4. **不要提交构建产物与密钥**：`bin/`、`obj/`、日志、个人 API Key 一律不要入库。
5. **尊重上游**：`MeloongCore` 是上游 submodule，除确有需要不要修改；面向官方的功能建议请提给[官方仓库](https://github.com/Meloong-Git/PCL)。

发现安全问题请按 [SECURITY.md](SECURITY.md) 私下报告，不要直接开公开 Issue。

## 路线图

已完成：

- 恢复 MC 下载
- Mod 前置自动补全
- AI 日志分析（公共 / 自定义密钥）
- GitHub + Gitee 双源更新
- Minecraft2Shell 漏洞缓解

计划中：

- 多语言翻译校对与语言包分发
- 前置补全支持 Mod 间的特殊版本绑定

## 常见问题

#### ReBorn 是官方版本吗？

不是。ReBorn 是社区修改版，与龙腾猫跃无关。官方版本请前往 [meloong.com/pcl](https://meloong.com/pcl)。

#### 为什么官方版没有下载功能？

官方出于合规考量移除了下载入口。ReBorn 恢复了该功能，但不对使用行为负责，请自行确认并遵守所在地法律法规。

#### 启动器会收集我的数据吗？

不会上传游戏日志或账号信息。AI 日志分析只在你主动点击「分析日志」时，把日志发送到你配置（或内置）的接口。

#### 提示缺少 .NET Framework 4.8 怎么办？

Win10 1903 及以上已内置；更低版本系统首次运行会引导安装，也可手动下载 [.NET Framework 4.8](https://dotnet.microsoft.com/zh-cn/download/dotnet-framework/net48)。

#### Minecraft2Shell 是什么？我受影响吗？

见下方[专门说明](#关于-minecraft2shellcve-2026-10701)。简而言之：ReBorn 会在解析支持库时自动替换为 Mojang 的修复版原生库。

## 关于 Minecraft2Shell（CVE-2026-10701）

服务器可通过资源包中的 TrueType 字体 hinting 触发 FreeType 越界写入，从而在客户端执行任意代码。受影响的是所有平台上的 MC Java 版（1.20.5 起的一系列版本），修复版依赖为 `lwjgl-freetype 3.4.x-mojang-2.15.0`。

ReBorn 按上游修复方案（[PCL issue #9608](https://github.com/Meloong-Git/PCL/issues/9608)）在支持库解析阶段做了三件事：

1. 受影响条目（`org.lwjgl:lwjgl-freetype` 的 `3.4.1` / `3.4.3` 及其 `natives-windows`）替换为 Mojang 重新构建的 `*-mojang-2.15.0`，并同步官方提供的文件大小与 SHA1；
2. 替换后下载地址指向 `libraries.minecraft.net` 上的修复文件；
3. 「尽量忽略文件检查」设置不再跳过这些修复文件——否则旧的原生库会一直留在本地，补丁等于没打。

> 该缓解针对的是已安装实例的启动链路，不能修复 Mojang 自己尚未更新版本的客户端本体。

## 更新日志

见 [UpdateLog.txt](UpdateLog.txt) 与 [Releases](https://github.com/Cherry5033MC/PCL-ReBorn/releases)。

## 致谢

- **龙腾猫跃** —— Plain Craft Launcher 原作者，以及所有 PCL 社区贡献者
- **HerobrineXia** —— PCL 协力开发者
- [bangbang93](https://bmclapi.bangbang93.com) —— BMCLAPI 镜像源
- [MC 百科](https://www.mcmod.cn) —— Mod 中文名翻译数据
- **Mojang** —— FreeType 修复版原生库
- 其他鸣谢见启动器内「关于」页

## 许可证

本仓库遵循 PCL 原版许可（[《PCL 分发有限许可》](LICENCE)）。PCL 允许在遵守条款的前提下进行非商用二次分发；二次分发时请保留署名并注明修改内容。

![Star History Chart](https://api.star-history.com/svg?repos=Cherry5033MC/PCL-ReBorn&type=Date)

如果 ReBorn 帮到了你，欢迎点个 Star ⭐

# 参与贡献

感谢你愿意为 PCL2 ReBorn 出力。本文说明提 Issue 与提 PR 的基本约定。

## 报告问题

1. **先搜索**：[已有 Issue](https://github.com/Cherry5033MC/PCL-ReBorn/issues?q=is%3Aissue) 里可能已经有人遇到同样的问题。
2. **选对模板**：仓库提供了几类模板，请按实际情况选择——
   - Bug 报告（启动器问题）
   - Minecraft 崩溃
   - 下载或登录时卡住或失败
   - 综合 Bug 反馈
   - 优化建议 / 功能建议
   - 构建问题（源码编译失败）
3. **附上证据**：PCL 导出的错误报告，或启动器目录下的 `Log1.txt` ~ `Log5.txt`（`Log1.txt` 为最新）。
4. **只提 ReBorn 的问题**：官方 PCL2 本身的 bug 或功能建议请提到[官方仓库](https://github.com/Meloong-Git/PCL)。

## 提交代码

1. Fork 并克隆：`git clone --recurse-submodules https://github.com/你的用户名/PCL-ReBorn.git`
2. 进入目录并从 main 拉出特性分支：`cd PCL-ReBorn`，然后 `git checkout -b feat/your-feature`
3. 修改、构建、自测：`./build.sh`（Windows 用 `build.bat`）
4. 提交（信息写清「做了什么 + 为什么」）：`git commit -m "feat: 支持从 Modrinth 导入整合包"`
5. 推送并发起 PR：`git push origin feat/your-feature`

### 约定

| 项目 | 要求 |
| :-- | :-- |
| 分支 | 从 `main` 拉出，命名建议 `feat/xxx`、`fix/xxx`、`docs/xxx` |
| 粒度 | **一个 PR 只做一件事**，不要把格式化、重构与功能改动混在一起 |
| 构建 | 本地必须 `build.bat` / `build.sh` 通过；CI 会在 Windows 上编译 Debug 与 Release |
| 警告 | 允许存在 `MSB3884`、`BC42305` 两条既有警告，**不要新增**其他警告 |
| 产物 | `bin/`、`obj/`、日志、缓存一律不要提交 |
| 密钥 | 不要提交任何 API Key、OAuth Client ID 等敏感信息（`ModSecret.vb` 已改为从环境变量读取） |
| 界面文本 | 新增文本请走语言文件（`Plain Craft Launcher 2/Resources/Lang/lang/*.json`），不要硬编码中文 |
| 上游库 | `MeloongCore` 是上游 submodule，非必要不修改 |

### 提交信息

采用 Conventional Commits 风格，便于自动生成更新日志：

| 前缀 | 含义 |
| :-- | :-- |
| `feat` | 新功能 |
| `fix` | 修复问题 |
| `docs` | 文档 |
| `refactor` | 重构（不改变行为） |
| `perf` | 性能优化 |
| `build` | 构建脚本 / 依赖 |
| `chore` | 杂项 |

## 开发环境

- Windows 10/11 + [.NET SDK 9](https://dotnet.microsoft.com/zh-cn/download/dotnet/9.0)，或 Linux / macOS 同等 SDK
- 推荐 Visual Studio 2022（.NET Framework 4.8 Targeting Pack）或 Rider
- 详细构建步骤见 [README 的「从源码构建」](README.md#从源码构建)

## 行为准则

- 对事不对人，技术分歧用数据和复现步骤说话。
- 不接受任何绕过授权、破解正版账号、传播盗版资源的改动。
- 维护者有权关闭不符合上述约定的 Issue 与 PR。

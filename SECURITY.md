# 安全策略

## 支持范围

仅最新 Release 版本接受安全修复。旧版本请先升级再验证问题是否仍然存在。

## 报告漏洞

**请不要为安全漏洞开公开 Issue。**

请通过以下任一方式私下联系维护者：

- GitHub 私密漏洞报告：[Security → Report a vulnerability](https://github.com/Cherry5033MC/PCL-ReBorn/security/advisories/new)
- 或发邮件至仓库维护者邮箱（见 GitHub 个人主页）

请在报告中尽量包含：

1. 受影响的版本号（关于页可见，形如 `2.99.0.0-reborn.x.x.x.x(N.x)`）
2. 复现步骤或最小复现工程
3. 影响评估（能做什么、需要什么前提）
4. 若已知，附上修复建议

我们会在 7 天内确认收到，并在修复发布后于 Release 说明中致谢（除非你希望匿名）。

## 已知的上游漏洞

### Minecraft2Shell（CVE-2026-10701）

服务器可通过资源包中的 TrueType 字体 hinting 触发 FreeType 越界写入，进而在客户端执行任意代码。受影响的是所有平台上的 Minecraft Java 版（1.20.5 起的一系列版本）。

ReBorn 已按上游修复方案（[PCL issue #9608](https://github.com/Meloong-Git/PCL/issues/9608)）缓解：

- 解析支持库时，把 `org.lwjgl:lwjgl-freetype` 的 `3.4.1` / `3.4.3`（含 `natives-windows`）替换为 Mojang 重新构建的 `*-mojang-2.15.0`，并校验官方提供的 SHA1；
- 「尽量忽略文件检查」不再跳过这些修复文件，避免旧原生库残留导致补丁失效。

该缓解只覆盖 ReBorn 的下载与启动链路；若 Mojang 尚未更新某个客户端版本本身，上游风险依然存在。

## 不在范围内

- 需要用户先关闭杀毒软件、授予管理员权限或安装来路不明插件才能触发的问题
- 由第三方镜像站、整合包作者提供的文件本身存在的问题（请向对应提供方反馈）
- 已在上游 PCL2 修复、但本仓库尚未同步的问题（可提 Issue 催促，不算安全报告）

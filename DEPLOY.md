# 安装、部署与维护

## 一、普通用户安装

1. 在 [Releases](https://github.com/ethanking118/NaiwaPDF/releases) 中下载 `NaiwaPDF-Setup-2.0.1-win-x64.exe`。只需这一个文件。建议使用 Windows 10/11 x64 和 .NET Framework 4.8，关闭旧版后运行。
2. 可选校验：在下载目录打开 PowerShell，执行下方命令，与同一版本的 `SHA256SUMS.txt` 对照。校验不一致时停止安装。
3. 点击「开始安装」。建议保留下载模型与字体的选项。取消勾选后，首次处理 PDF 仍可能需要联网下载资源。
4. 安装完成后点击「启动软件」，或从桌面、开始菜单打开「奶蛙文献翻译」。无需管理员权限。此程序没有数字签名，请仅从可信发布页下载。

```powershell
Get-FileHash -Algorithm SHA256 -LiteralPath .\NaiwaPDF-Setup-2.0.1-win-x64.exe
```

安装器解包客户端，从 PyPI 下载 Windows x64 的 uv 0.10.8 并核对 SHA-256，通过 uv 安装 Python 3.12.13 与锁定依赖，再验证引擎。模型和字体由 BabelDOC 下载。需能访问 PyPI、GitHub 及上游资源站点。安装器不依赖本机已有的 Python，也不需要 Git 或 VS Code。

## 二、配置翻译服务

翻译任务自动识别原文语言。选择目标语言后，点击页数可指定范围，例如 1,3,8-15。自定义语言代码在「设置 → 翻译偏好」填写，例如 is、ga、es-MX。复杂文字排版暂不支持阿拉伯语、希伯来语、波斯语、印地语、泰语等。中英文词库仅用于英语与简体中文互译。

**API 模式**　打开「设置 → 翻译服务 → 兼容 API」。填写服务商给出的 API 根地址（需支持 /chat/completions），例如 `https://api.openai.com/v1`，不要追加 `/chat/completions`。模型名称按服务商控制台填写。远端需 HTTPS，回环地址支持 HTTP。保存后测试连接。付费接口会消耗余额。

**Codex 模式**　自行安装并登录 [Codex CLI](https://developers.openai.com/codex/cli/)，在终端运行 `codex login status` 确认使用 ChatGPT 登录。程序用本机 CLI 的非交互模式，默认指定 `gpt-6-luna`，也可选择自动使用 CLI 默认模型。版本、模型权限或额度不符合时可手动切换 API。不会自动切换付费服务。

## 三、目录、更新和卸载

将下列路径粘贴到 Windows 文件资源管理器地址栏。环境变量会按当前账号展开。

| 路径 | 用途 |
| --- | --- |
| `%LOCALAPPDATA%\Programs\NaiwaPDF` | 在线安装的客户端、独立运行时与依赖 |
| `%LOCALAPPDATA%\BabelDOC\settings.txt` | 接口地址、模型、开关及 Windows 当前账户加密的密钥 |
| `%LOCALAPPDATA%\BabelDOC\economics.sqlite3` | 本地术语，关闭应用后备份 |
| `%USERPROFILE%\.cache\babeldoc` | 上游模型、字体等共享资源 |
| `%TEMP%\BabelDOC-tasks` | 临时任务，正常完成、失败或取消后清理 |

默认译文目录位于原件旁的「奶蛙文献翻译_译文」。手动安装更新时，退出旧版并备份术语库，运行新版安装器。程序会复用同一账户的既有设置和词库。

**自动更新**　在「设置 → 常规」中开关，或从「关于」手动检查。客户端匿名访问本仓库 GitHub Releases 的 latest 接口，不发送翻译密钥。私有仓库、草稿和预发布版本不提供自动更新。仅处理高于当前版本的 v主版本.次版本.修订号。发布者需上传匹配版本的 Windows x64 EXE，GitHub 资产必须提供 SHA-256 digest。程序校验文件大小、摘要和程序集版本后，在正常退出时更新。校验用于检查完整性，安装包未签名。

安装版保留一份升级前的文件在安装目录 .previous- 开头的目录中。源代码开发目录默认没有 .naiwa-install 安装标记，请使用 Git 更新源码。检查更新失败不影响翻译。

**手动卸载**　退出软件，仅删除上述 NaiwaPDF 安装目录及桌面、开始菜单中的对应快捷方式。开始菜单快捷方式位于 `%APPDATA%\Microsoft\Windows\Start Menu\Programs`。此版本未注册系统卸载项。个人设置和术语库单独保留。如要清理，先确认其他版本不再使用并做好备份。共享缓存可能由其他工具使用。

## 四、源码部署

需要 PowerShell、.NET Framework 4.8 的 C# 编译器和 [uv](https://docs.astral.sh/uv/)。将源码放入独立目录，从仓库根目录执行。编译脚本使用系统 Framework64 编译器。

```powershell
uv venv .venv --python 3.12.13
uv pip install --python .\.venv\Scripts\python.exe --only-binary :all: -r requirements.lock
uv pip check --python .\.venv\Scripts\python.exe
.\.venv\Scripts\babeldoc.exe --warmup
.\build.ps1 -SkipShortcut
.\奶蛙文献翻译.exe
```

去掉 `-SkipShortcut` 会创建或更新两个同名快捷方式。源码运行依赖同目录的 .venv、Python 源文件、图标及配置，不能只复制主程序。

## 五、构建单文件在线安装包

在独立的源码副本中执行 `.\release.ps1`。脚本编译客户端，将明确列出的文件作为资源嵌入安装器，在 `dist` 生成 EXE 和 SHA256SUMS.txt。无需先创建本机虚拟环境。发布前可将 `project-url.txt` 的内容替换为完整 GitHub 仓库网址并重新构建，设置页底部会显示链接。

```powershell
.\release.ps1
Get-ChildItem .\dist
```

发布新版本时同步检查 Setup.cs、NaiwaPDF.cs、NaiwaPDF.manifest、release.ps1、文档及版本号。测试安装器可用 `--verify` 参数，安装到临时目录、不创建快捷方式；该测试会联网并保留测试目录供检查。

## 六、常见问题

- **下载超时**：确认网络能访问依赖源，关闭旧版后点「重试」。若只在下载模型时失败，可取消预下载后重试，网络恢复后再处理 PDF。
- **DLL 加载失败**：检查系统架构和 Windows 更新，按缺失组件安装微软官方 [Visual C++ x64 运行库](https://learn.microsoft.com/cpp/windows/latest-supported-vc-redist)。
- **401、403、404 或 429**：分别检查账号权限、密钥、接口地址、模型名、额度或限流。不要将完整授权头或密钥贴到 Issues。
- **缺页或排版不理想**：先用可选中文字的 PDF 测试少量页面，查看运行日志和检查清单。

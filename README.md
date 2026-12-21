# 奶蛙PDF文献翻译 · NaiwaPDF

**简体中文** | [English](README.en.md)

**NaiwaPDF — PDF Translator for Academic Papers**

奶蛙PDF文献翻译是一款基于 BabelDOC 的本地学术文献翻译工具，支持多语言 PDF 翻译、双语对照、本地学术词库及多种 AI 翻译服务。

**v2.0.2**　当前仅提供 Windows x64 安装包。macOS 版处于规划阶段。

把一篇可复制文字的 PDF 拖进窗口，选定页码，即可生成纯译文或原文与译文并排的对照版。软件基于 [BabelDOC](https://github.com/funstory-ai/BabelDOC) 解析、排版和生成 PDF，翻译服务由你选择。

## 下载 Windows 版

**[下载安装包 · Windows x64](https://github.com/ethanking118/NaiwaPDF/releases/download/v2.0.2/NaiwaPDF-Setup-2.0.2-win-x64.exe)**　·　[版本说明与校验文件](https://github.com/ethanking118/NaiwaPDF/releases/tag/v2.0.2)　·　[AGPL-3.0](LICENSE)

在本仓库首页打开 **Releases → 最新版本 → Assets**，点击 **`NaiwaPDF-Setup-2.0.2-win-x64.exe`**。这是唯一需要下载的安装文件。GitHub 自动生成的 Source code 压缩包供开发者使用。

适用于 Windows 10 / 11 x64、.NET Framework 4.8。安装时需要联网，建议预留 3 GB 空间。安装器会自动准备独立的 Python 环境和翻译组件，无需自行安装开发工具。程序未签名，下载后可对照同一 Release 的 SHA256SUMS.txt 核验文件。详见 [安装与部署](DEPLOY.md)。

![奶蛙文献翻译的 PDF 拖放区、翻译选项与运行日志](preview.png?v=2.0.2)

奶蛙会在进度条上方东张西望或摆手，翻译时跟着进度奔跑，完成后捧腹大笑。

## 设置

点击右上角 **设置 → 常规 → 界面语言**，可选跟随系统、简体中文或 English。切换后立即生效，不影响 PDF 翻译方向。默认目标语言和输出模式在「翻译偏好」中设置。

「学术词库」可分别启用本地匹配、自动收录，也可导入和导出 CSV。「数据与隐私」可管理临时文件、密钥及词库。

启动时默认检查 GitHub 正式版。发现更高版本后自动下载并校验，退出时安装。可在「常规」关闭自动检查，或在「关于」手动检查。

## 语言与页码

原文语言自动识别。可从 63 个目标语言及地区预设中选择，包含台湾和香港繁中、日语、韩语、法语、俄语、葡萄牙语、越南语等。复杂文字排版暂不支持阿拉伯语、希伯来语、波斯语、印地语、泰语等。模型与字体对各语言的支持程度可能不同。

![翻译偏好](pref.png?v=2.0.2)

## 用一页论文试译

1. 打开「设置 → 翻译服务」，选择下方一种方式，保存后测试连接。测试也会发送一次简短请求。
2. 切回「翻译任务」，拖入一个 PDF，或点击虚线区域选择文件。
3. 点击「翻译页数」输入 `1` 并应用，选择「仅双语」，开始翻译。页码按 PDF 文件顺序计算，包含封面。
4. 打开结果目录，检查术语、公式、表格和数字。默认显示全部页数，例如 26 of 26。点击页数可应用范围，例如 `1,3,8-15`，或恢复全部页面。

| 翻译方式 | 需要准备 | 用量 |
| --- | --- | --- |
| Codex | 本机安装可用的 Codex CLI，通过 ChatGPT 登录，账号可使用程序指定的模型 | 消耗对应账号额度。安装器不附送订阅 |
| 兼容 API | 选择兼容 API，填写支持 Chat Completions 的服务商提供的 Base URL、模型名和自己的 API Key | 按服务商规则计费，日志显示接口返回的用量 |

## 学术词库与 CSV

词条按源语言和目标语言配对保存。进入「学术词库」可选择语言组合、编辑词条、保存模板并导入或导出 CSV。自动收录会增加模型请求，仅在能识别语言组合时记录新词。已有译法优先。

[下载学术词库模板 CSV](https://github.com/ethanking118/NaiwaPDF/releases/download/v2.0.2/glossary-template.csv)

CSV 使用 UTF-8 编码，首行保留四列标题。每行填写源语言代码、目标语言代码、原词、译词。用逗号分隔，术语本身包含逗号时用双引号包住整项。旧的 `en,zh` 两列表仍可导入。

```csv
source_lang,target_lang,source_term,target_term
en,zh,difference-in-differences,双重差分法
en,ja,instrumental variable,操作変数
fr,en,coût marginal,marginal cost
en,zh,"mean, median and mode","均值、中位数和众数"
```

**翻译检查**　英译中时，软件会检查较长的独立英文段落。发现疑似漏译会在结果目录附上检查清单。参考文献可能被标记，短句和图片里的文字也可能漏检。扫描件建议先做 OCR，多栏、脚注和公式请人工复核。

## 隐私与反馈

- 版面处理在本机进行。翻译时，待译文本、上下文和命中的术语可能发送给所选服务。请先确认你有权处理相关文档。
- 软件不附带密钥、账号、论文或个人术语库。密钥由 Windows 当前用户加密保存，术语库为本地 SQLite 文件。存储位置和清理方法见 [部署说明](DEPLOY.md)。
- 反馈问题时请提供 Windows 版本、软件版本和脱敏后的报错。请勿公开密钥、配置文件、术语数据库、含个人路径的日志或未授权的论文。

## 开发与致谢

[从源码运行及构建安装包](DEPLOY.md) · [第三方组件及许可](NOTICE.md)

感谢 [funstory-ai/BabelDOC](https://github.com/funstory-ai/BabelDOC) 及其贡献者提供 PDF 翻译引擎。本项目是独立的桌面封装。

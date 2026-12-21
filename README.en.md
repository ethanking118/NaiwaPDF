# NaiwaPDF · PDF Translator for Academic Papers

[简体中文](README.md) | **English**

NaiwaPDF (奶蛙PDF文献翻译) translates academic PDFs between English and Chinese. It uses [BabelDOC](https://github.com/funstory-ai/BabelDOC) locally to process the layout and generate translated or side-by-side PDFs. You choose the translation service.

## Download v2.0.0

**[Download for Windows x64](https://github.com/ethanking118/NaiwaPDF/releases/download/v2.0.0/NaiwaPDF-Setup-2.0.0-win-x64.exe)** · [Release notes and checksums](https://github.com/ethanking118/NaiwaPDF/releases/tag/v2.0.0) · [AGPL-3.0](LICENSE)

Choose **Settings → General → Interface language** to switch between English, Simplified Chinese and the system default. This does not affect translation direction. A macOS version is planned.

Use Windows 10 or 11 x64 with .NET Framework 4.8 and about 3 GB of free space. Download just the EXE. The installer is unsigned. Compare its SHA-256 hash with SHA256SUMS.txt before running it. Select Install to install Python and dependencies over the internet.

![Language and automatic update settings](settings.en.png)

The mascot looks around or waves while idle, runs along the progress bar during translation, and laughs when the PDF is ready.

## Settings

Set the default direction and output format under Preferences. In Glossary, matching and automatic extraction are independent. Import or export terms as UTF-8 CSV with en and zh headers. Data and privacy controls temporary files, credentials and glossary data.

By default, the app checks GitHub for stable releases at startup. Newer versions download automatically, are verified and install on exit. Disable this in General or check manually in About.

## Try one page

1. In Settings → Services, choose a service, save and test. Testing sends a short request.
2. In Translation, drop a PDF with selectable text into the dashed area. Choose the language direction.
3. Enter 1 for the page range and select Bilingual only for side-by-side output. Page numbers include the cover.
4. Check terminology, numbers, equations and tables. Leave the range empty for the whole document or enter a range such as 1,3-5.

| Service | Setup | Usage |
| --- | --- | --- |
| Compatible API | Choose Compatible API. Enter a Chat Completions compatible base URL, model and key. Omit /chat/completions from the URL. | Provider rates apply. |
| Codex | Install Codex CLI separately and sign in with an eligible ChatGPT account. | Uses your account quota. No subscription is included. |

## Glossary and quality checks

Search and edit bilingual terms in Glossary. The glossary starts empty. Automatic extraction makes additional model requests and adds new entries without overwriting existing translations. Saved terms are matched even when extraction is off.

For English-to-Chinese jobs, check the output folder for a report of untranslated passages. References may be flagged. Short passages and text inside images may be missed. Run OCR on scans first and review columns, footnotes and formulas manually.

## Privacy and development

Remote services may receive text, context and matching terms. Only translate documents you have permission to share. Keys are encrypted for the current Windows user. The glossary is stored locally in SQLite. Remove credentials, private paths and paper content before filing issues.

[Setup, build and uninstall instructions in Chinese](DEPLOY.md) · [Third-party notices](NOTICE.md)

Thanks to [BabelDOC](https://github.com/funstory-ai/BabelDOC) and its contributors. NaiwaPDF is an independent desktop application.

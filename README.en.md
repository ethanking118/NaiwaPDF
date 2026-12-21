# NaiwaPDF · PDF Translator for Academic Papers

[简体中文](README.md) | **English**

NaiwaPDF (奶蛙PDF文献翻译) translates academic PDFs across multiple languages. It uses [BabelDOC](https://github.com/funstory-ai/BabelDOC) locally to process the layout and generate translated or side-by-side PDFs. You choose the translation service.

## Download v2.0.2

**[Download for Windows x64](https://github.com/ethanking118/NaiwaPDF/releases/download/v2.0.2/NaiwaPDF-Setup-2.0.2-win-x64.exe)** · [Release notes and checksums](https://github.com/ethanking118/NaiwaPDF/releases/tag/v2.0.2) · [AGPL-3.0](LICENSE)

Choose **Settings → General → Interface language** to switch between English, Simplified Chinese and the system default. This does not affect translation direction. A macOS version is planned.

Use Windows 10 or 11 x64 with .NET Framework 4.8 and about 3 GB of free space. Download just the EXE. The installer is unsigned. Compare its SHA-256 hash with SHA256SUMS.txt before running it. Select Install to install Python and dependencies over the internet.

![Language and automatic update settings](settings.en.png?v=2.0.2)

The mascot looks around or waves while idle, runs along the progress bar during translation, and laughs when the PDF is ready.

## Settings

Set the default target language and output format under Preferences. In Glossary, matching and automatic extraction are independent. Import and export terms by language pair using UTF-8 CSV. Data and privacy controls temporary files, credentials and glossary data.

By default, the app checks GitHub for stable releases at startup. Newer versions download automatically, are verified and install on exit. Disable this in General or check manually in About.

## Languages and pages

The source language is detected automatically. Choose from 63 target language and region presets, including Traditional Chinese for Taiwan and Hong Kong, Japanese, Korean, French, Russian, Portuguese and Vietnamese. Complex scripts including Arabic, Hebrew, Persian, Hindi and Thai are currently unsupported. Model and font support varies by language.

![Translation workspace](preview.en.png?v=2.0.2)

## Try one page

1. In Settings → Services, choose a service, save and test. Testing sends a short request.
2. In Translation, drop a PDF with selectable text into the dashed area. Choose the target language.
3. Click the page count, enter 1 and apply and select Bilingual only for side-by-side output. Page numbers include the cover.
4. Check terminology, numbers, equations and tables. The default shows all pages, such as 26 of 26. Click the count to apply a range such as 1,3,8-15 or restore all pages.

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


## Glossary CSV

Use Glossary to select a language pair, edit terms or save a sample template. Existing terms take priority. Automatic extraction makes extra model requests and adds terms only when the language pair can be identified.

[Download the glossary CSV template](https://github.com/ethanking118/NaiwaPDF/releases/download/v2.0.2/glossary-template.csv)

Save your CSV as UTF-8. Keep the four column names on the first line. Each row lists the source language code, target language code, original term and translated term. Enclose any field containing a comma in double quotes. Legacy files with the `en,zh` header can still be imported.

```csv
source_lang,target_lang,source_term,target_term
en,zh,difference-in-differences,双重差分法
en,ja,instrumental variable,操作変数
fr,en,coût marginal,marginal cost
en,zh,"mean, median and mode","均值、中位数和众数"
```

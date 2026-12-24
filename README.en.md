<p align="center"><img src="docs/images/title.png" width="100%" alt="RingLex · 戒语"></p>

<p align="center">
  <a href="https://github.com/Miggua1024/RingLex/releases/tag/v1.2"><img alt="Release 1.2" src="https://img.shields.io/badge/release-1.2-dcb573?style=flat-square&amp;labelColor=232823"></a>
  <a href="https://github.com/Miggua1024/RingLex/actions/workflows/build.yml"><img alt="Windows build" src="https://github.com/Miggua1024/RingLex/actions/workflows/build.yml/badge.svg?branch=main"></a>
  <a href="https://github.com/Miggua1024/RingLex/releases/download/v1.2/RingLex-1.2-win64.zip"><img alt="Windows 11 x64" src="https://img.shields.io/badge/Windows_11-x64-86b8a6?style=flat-square&amp;labelColor=232823"></a>
  <a href="LICENSE"><img alt="Code license MIT" src="https://img.shields.io/badge/license-MIT-dcb573?style=flat-square&amp;labelColor=232823"></a>
</p>

<h3 align="center">RingLex · An English–Chinese dictionary and translator for Windows</h3>
<p align="center">Select text in a web page or PDF, or capture a passage from an image or scanned document.</p>

<p align="center">
  <a href="https://github.com/Miggua1024/RingLex/releases/download/v1.2/RingLex-1.2-win64.zip"><b>Download 1.2 for Windows ↓</b></a> ·
  <a href="docs/使用说明.md">Guide (中文)</a> ·
  <a href="https://github.com/Miggua1024/RingLex/issues/new/choose">Report an issue</a> ·
  <a href="README.md">简体中文</a>
</p>

<p align="center">
  <img src="docs/images/home.png" width="48%" alt="Translation window with a valley landscape">&ensp;<img src="docs/images/study.png" width="48%" alt="Saved words in the candlelit study">
  <br>
  <sub>RingLex 1.2　✦　Translation and saved words</sub>
</p>

<p align="center"><img width="246" src="docs/images/evenstar.svg" alt=""></p>

## Start reading

Extract the entire ZIP and open **RingLex.exe**. The interface is in Simplified Chinese. Closing the window leaves RingLex in the system tray. Hold <kbd>Alt</kbd> while selecting text to look it up.

| Action | Default shortcut | How to use it |
| :--- | :---: | :--- |
| Look up text | <kbd>Alt</kbd>&nbsp;+&nbsp;<kbd>Q</kbd> | Select a word, phrase or sentence. RingLex checks the local dictionary first and sends sentences to your translation provider. |
| Capture text | <kbd>Alt</kbd>&nbsp;+&nbsp;<kbd>W</kbd> | Draw a rectangle around the text and release to run OCR. For a two-column page, capture one column at a time. |
| Open the editor | <kbd>Alt</kbd>&nbsp;+&nbsp;<kbd>E</kbd> | Paste a passage and press <kbd>Enter</kbd>. By default, RingLex joins lines that break in the middle of a PDF paragraph. |

<img align="right" width="82" src="docs/images/pendant.png" alt="Floating gold ring">

Click the gold ring in the upper right to fold the window away. Drag the rim to move the ring and click it to reopen the window. Clicks through the center reach the document underneath.

The mountain icon switches between the valley, the candlelit study and Mordor at dusk. Use the pin to keep the window above your document.

<details>
<summary>View the dictionary and Mordor at dusk</summary>

<p align="center">
  <img src="docs/images/word.png" width="48%" alt="Dictionary entry for hypothesis">&ensp;<img src="docs/images/mordor.png" width="48%" alt="Translation window at dusk in Mordor">
</p>

</details>

## Dictionary and saved entries

Select *hypotheses* to see the singular form *hypothesis*, its British and American pronunciations, part of speech and Chinese definitions. Click a speaker to listen, press <kbd>Space</kbd> to replay or choose **慢速** to slow it down.

Version 1.2 can look up a phrase from a single word. In the editor, select *card* in *credit card* and click **选词释义** to see 信用卡. Press <kbd>Ctrl</kbd>&nbsp;+&nbsp;<kbd>L</kbd> to return to the passage.

To group definitions by pronunciation, [request a Merriam-Webster Learner’s Dictionary key](https://dictionaryapi.com/register/index) and save it under **偏好设置 → 韦氏密钥**. Compare *a world record* with *record a song*. The stress falls on the first syllable of the noun and the second syllable of the verb. Click each speaker to hear the difference.

<details>
<summary>Compare the pronunciations of <i>record</i> and <i>read</i></summary>

<p align="center">
  <img src="docs/images/record.png" width="48%" alt="Noun and verb pronunciations of record">&ensp;<img src="docs/images/read.png" width="48%" alt="Present and past pronunciations of read">
</p>

</details>

Press <kbd>Ctrl</kbd>&nbsp;+&nbsp;<kbd>D</kbd> to save a word, phrase or translated sentence to **生词本**. Search by the original text, definition or translation. For example, searching for 信用卡 will find your saved entry for *credit card*.

## Translation and privacy

RingLex detects English and Chinese automatically. In version 1.2, click a language above the editor to set the direction manually. The same direction applies to selected text and screen captures.

**Windows OCR runs locally.** Online translation sends the text to your provider. Online dictionary and audio requests send a headword or recording ID. MyMemory is the default translation service, with an optional Google fallback.

For private documents, choose **偏好设置 → 离线模式**. You can still use the local dictionary, OCR, cached recordings and Windows speech. Windows encrypts your keys and saved entries under your account.

<details>
<summary>View translation providers and API settings</summary>

Click the provider name below the editor to change services or enter a key. See the [setup guide in Chinese](docs/使用说明.md#翻译源) for proxy settings and usage limits.

<p align="center">
  <img src="docs/images/preferences.png" width="48%" alt="Translation preferences and shortcuts">&ensp;<img src="docs/images/niutrans.png" width="48%" alt="NiuTrans settings">
</p>

</details>

## Build from source

RingLex uses C#, WinForms and .NET Framework 4.8, with Windows OCR for text recognition. On Windows 11 x64, run these commands in PowerShell.

```powershell
git clone https://github.com/Miggua1024/RingLex.git
cd RingLex
.\package.ps1
```

The portable ZIP and its SHA-256 checksum appear in `dist`.

<p align="center">
  <a href="src/BuildNotes.md">Build and test</a> ·
  <a href="CONTRIBUTING.md">Contribute</a> ·
  <a href="CHANGELOG.md">Changelog</a> ·
  <a href="https://github.com/Miggua1024/RingLex/releases/tag/v1.2">Verify download</a>
</p>

<p align="center"><img width="246" src="docs/images/evenstar.svg" alt=""></p>

<p align="center">
  <b>RingLex · 戒语</b><br>
  <sub><a href="LICENSE">MIT license</a>　✦　<a href="src/Dictionary-License.txt">ECDICT</a>　✦　<a href="NOTICE.md">Artwork and credits</a></sub>
</p>

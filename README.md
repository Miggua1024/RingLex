<p align="center"><img src="docs/images/title.png" width="100%" alt="RingLex · 戒语"></p>

<p align="center">
  <a href="https://github.com/Miggua1024/RingLex/releases/tag/v1.2"><img alt="Release 1.2" src="https://img.shields.io/badge/release-1.2-dcb573?style=flat-square&amp;labelColor=232823"></a>
  <a href="https://github.com/Miggua1024/RingLex/actions/workflows/build.yml"><img alt="Windows build" src="https://github.com/Miggua1024/RingLex/actions/workflows/build.yml/badge.svg?branch=main"></a>
  <a href="https://github.com/Miggua1024/RingLex/releases/download/v1.2/RingLex-1.2-win64.zip"><img alt="Windows 11 x64" src="https://img.shields.io/badge/Windows_11-x64-86b8a6?style=flat-square&amp;labelColor=232823"></a>
  <a href="LICENSE"><img alt="Code license MIT" src="https://img.shields.io/badge/license-MIT-dcb573?style=flat-square&amp;labelColor=232823"></a>
</p>

<h3 align="center">戒语　·　Windows 英汉词典与翻译工具</h3>
<p align="center">阅读网页或 PDF 时，选中文字即可查词。遇到无法选中的文字，也可以直接截图翻译。</p>

<p align="center">
  <a href="https://github.com/Miggua1024/RingLex/releases/download/v1.2/RingLex-1.2-win64.zip"><b>下载 1.2 便携版 ↓</b></a>　·　
  <a href="docs/使用说明.md">使用手册</a>　·　
  <a href="https://github.com/Miggua1024/RingLex/issues/new/choose">反馈问题</a>　·　
  <a href="README.en.md">English</a>
</p>

<p align="center">
  <img src="docs/images/home.png" width="48%" alt="幽谷 · 划词与截图翻译">&ensp;<img src="docs/images/study.png" width="48%" alt="烛光书房 · 生词本">
  <br>
  <sub>RingLex 1.2　✦　幽谷与烛光书房</sub>
</p>

<p align="center"><img width="246" src="docs/images/evenstar.svg" alt=""></p>

## 初入幽谷

将便携包完整解压到任意文件夹，双击 **RingLex.exe** 即可使用。关闭窗口后，戒语仍在系统托盘中运行，按住 <kbd>Alt</kbd> 拖选文字就能查词。

| 操作 | 默认快捷键 | 使用方法 |
| :--- | :---: | :--- |
| 划词翻译 | <kbd>Alt</kbd>&nbsp;+&nbsp;<kbd>Q</kbd> | 选中单词、短语或整句。单词优先查询本地词典，整句由所选服务翻译。 |
| 截图翻译 | <kbd>Alt</kbd>&nbsp;+&nbsp;<kbd>W</kbd> | 框选图片或扫描页上的文字，松开鼠标即可识别。双栏文档建议逐栏框选。 |
| 快速输入 | <kbd>Alt</kbd>&nbsp;+&nbsp;<kbd>E</kbd> | 粘贴原文后按 <kbd>Enter</kbd> 翻译。戒语默认合并从 PDF 复制段落时产生的多余换行。 |

<img align="right" width="82" src="docs/images/pendant.png" alt="悬浮金戒">

点击窗口右上角的金戒，词卡会收成一枚悬浮戒指。拖动戒身将它移到页边，单击即可展开词卡。鼠标仍能透过戒心点击下方的文档。

点击标题栏上的远山，可在幽谷、烛光书房和魔多暮色之间切换。需要对照原文时，点击图钉将窗口置顶。

<details>
<summary>查看英汉词卡与魔多暮色</summary>

<p align="center">
  <img src="docs/images/word.png" width="48%" alt="英汉词卡 · hypothesis">&ensp;<img src="docs/images/mordor.png" width="48%" alt="魔多暮色 · 翻译窗口">
</p>

</details>

## 词卡与生词本

选中 *hypotheses*，词卡会显示它的单数形式 *hypothesis*，并列出英美音标、词性和中文释义。点击扬声器试听，按 <kbd>空格</kbd> 重播。想听清每个音节，可以点击「慢速」。

1.2 版支持在原文中查短语。在输入框里选中 *credit card* 中的 *card*，点击「选词释义」，就能查到「信用卡」。按 <kbd>Ctrl</kbd>&nbsp;+&nbsp;<kbd>L</kbd> 可回到原文，继续查询其他词。

[配置韦氏学习词典](docs/使用说明.md#韦氏词典)后，同一个词的不同读音会在词卡上分组显示。在 *a world record*（世界纪录）中，*record* 作名词，重音落在第一个音节。换成 *record a song*（录制歌曲），它作动词，重音移到第二个音节。点击各组的扬声器即可对照试听。

<details>
<summary>对照 <i>record</i> 和 <i>read</i> 的不同读音</summary>

<p align="center">
  <img src="docs/images/record.png" width="48%" alt="record · 名词与动词的重音">&ensp;<img src="docs/images/read.png" width="48%" alt="read · 原形与过去式的读音">
</p>

</details>

按 <kbd>Ctrl</kbd>&nbsp;+&nbsp;<kbd>D</kbd> 可将当前词条或整句译文加入生词本。生词本支持按原文、释义或译文搜索。收藏 *credit card* 之后，输入「信用卡」也能找到这条记录。

## 翻译与隐私

戒语默认自动识别中英文。需要固定翻译方向时，可在 1.2 版输入框上方点击语言名称，手动选择英译中或中译英。之后的划词和截图翻译也会沿用这个方向。

**截图识别在本机完成。** 在线翻译会将原文发送给所选服务，在线查词和发音则会发送所查单词或录音标识。默认翻译服务为 MyMemory，备用的 Google 网页翻译可在偏好设置中关闭。

处理未公开的文稿时，可在「偏好设置」中选择「离线模式」。此时仍可查词、识别截图、播放缓存录音和使用系统语音。密钥和生词本由当前 Windows 账户加密保存。

<details>
<summary>查看翻译源与密钥设置</summary>

点击输入框下方的翻译源名称，选择服务并填写所需信息。各服务的配置、代理与用量说明见[使用手册](docs/使用说明.md#翻译源)。

<p align="center">
  <img src="docs/images/preferences.png" width="48%" alt="偏好设置 · 翻译源与快捷键">&ensp;<img src="docs/images/niutrans.png" width="48%" alt="偏好设置 · 小牛翻译">
</p>

</details>

## 从源码构建

戒语采用 C# 和 WinForms 开发，运行于 .NET Framework 4.8，调用 Windows OCR 识别文字。在 Windows 11 x64 上，可用 PowerShell 直接构建便携包。

```powershell
git clone https://github.com/Miggua1024/RingLex.git
cd RingLex
.\package.ps1
```

构建完成后，`dist` 目录中会生成便携包和对应的 SHA-256 校验文件。

<p align="center">
  <a href="src/BuildNotes.md">构建与测试</a>　·　
  <a href="CONTRIBUTING.md">参与开发</a>　·　
  <a href="CHANGELOG.md">更新记录</a>　·　
  <a href="https://github.com/Miggua1024/RingLex/releases/tag/v1.2">校验下载</a>
</p>

<p align="center"><img width="246" src="docs/images/evenstar.svg" alt=""></p>

<p align="center">
  <b>RingLex · 戒语</b><br>
  <sub>代码采用 <a href="LICENSE">MIT</a> 许可　✦　词典源自 <a href="src/Dictionary-License.txt">ECDICT</a>　✦　<a href="NOTICE.md">美术与署名</a></sub>
</p>

# 戒语 · RingLex 1.2

RingLex 的自有程序代码和构建脚本遵循随附的 MIT 许可，版权归 Mi-gua 所有。

## 词典

随附的 words.bin 来自 [ECDICT](https://github.com/skywind3000/ECDICT) 的子集，并补充了学术术语。原作者为 Linwei。分发时请保留 Dictionary-License.txt 中的原始版权和 MIT 许可。源码仓库中的文件位于 src 目录。

## 中译英索引

reverse.bin 收录英语维基词典贡献者提供的中文翻译，来源为 Jake Anto 的 [Wiktionary Structured](https://huggingface.co/datasets/jake-anto/wiktionary/tree/4952b37aa5e8259eccd4b06a60c45a4d316efcaa/translations/part%3Den) 英语词条翻译表（2026-07-06，Wiktextract）。RingLex 筛选中文翻译，反向索引、排序并压缩。该索引按 [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) 分发。各词条作者见[英语维基词典](https://en.wiktionary.org/)对应页面的历史记录。

## 音标与发音

sounds.bin 保存常用英美音标与可选录音的文件名，variants.bin 收录其他音标。英语维基词典数据来自上述同一版本，按 CC BY-SA 4.0 分发。部分美音来自 ipa-dict。来源、修改说明及相关许可详见 Sound-Licenses.txt。Wikimedia Commons 在线录音遵循各文件的许可。

## Merriam-Webster

韦氏词典功能使用 [Merriam-Webster’s Learner’s Dictionary](https://dictionaryapi.com/products/api-learners-dictionary)。Merriam-Webster 标识归 Merriam-Webster Inc. 所有。应用使用[官方品牌指南](https://dictionaryapi.com/info/branding-guidelines)提供的[深色背景标识](https://dictionaryapi.com/images/info/branding-guidelines/MWLogo_DarkBG_120x120_2x.png)。标识与在线返回的释义、发音不适用本项目的 MIT 许可。应用不随包分发韦氏词条、录音或 API 密钥。使用接口请遵守[服务条款](https://dictionaryapi.com/info/terms-of-service)。

## 美术与字体

金戒、风景与仓库题图使用 OpenAI 内置图像生成工具制作。题字由 Windows 的 Gabriola 字体渲染。程序不分发字体文件。美术图像、图标和题字不在上述代码许可的授权范围内。

本项目为独立阅读工具，与原著、电影及相关权利人无隶属或授权关系。第三方名称与服务归各自权利人所有。

[美术制作记录](https://github.com/Miggua1024/RingLex/blob/main/docs/Artwork.md)

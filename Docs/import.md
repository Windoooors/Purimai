---
description: Purimai 谱面与主题皮肤导入指南：详细介绍如何导入 .adx 与 .zip 格式舞萌谱面、.puriskin 主题皮肤、迁移转换 MajdataPlay 皮肤以及压缩包批量导入。
---

# 谱面和主题的导入
Purimai 支持单独和批量地导入谱面和主题
## 谱面导入
1. 从各大谱面托管网站（例如 [Majdata.Net](https://majdata.net/)）下载得到 .adx 或 .zip 文件
2. 在文件管理器中找到该文件，用 Purimai 打开它
::: tip
谱面文件的文件结构应当如下：
```
曲目名称.zip
├── bg.jpg
├── pv.mp4 (可选) 
├── maidata.txt
└── track.mp3
```
即压缩包内文件结构应当扁平，不可再套一层文件夹
:::
## 主题导入
::: info
Purimai `2.0.0` 采用直带式 `.puriskin` 主题格式（支持静态贴图 `textures/`、120Hz 预渲染特效序列 `effects/*.pseq` 与音效 `sfx/`），详细制作规范请参考 [主题皮肤规范](./puriskin.md)。
:::
### 导入主题
1. 下载 `.puriskin` 格式的主题文件到设备
2. 在文件管理器中找到该文件，选择用 Purimai 打开即可自动导入
::: tip
`.puriskin`（ZIP 归档）的目录结构如下：
```text
my_skin.puriskin
├── metadata.json
├── textures/
│   ├── tap.png
│   └── ...
├── effects/
│   ├── tap_burst_perfect.pseq
│   └── ...
└── sfx/
    ├── perfect_sound.wav
    └── ...
```
:::

## 批量导入
你可以将 .adx 和 .purimai 文件放进同一个 zip 压缩包中，
例如:
```
batched_package.zip
├── 皮肤1.puriskin
├── 皮肤2.puriskin
├── 谱面1.zip
└── 谱面2.adx
```
然后在文件管理器中选择用 Purimai 打开这个压缩包来批量导入它们


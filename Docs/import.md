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
自 Purimai `v0.4.3` 起，音符动画效果不再使用 Animation，转而采用预渲染的方式实现，主题文件布局因此有较大变动。所以，Purimai 不再兼容 v2（`LoaderVersion: "2.0.0"`）之前的主题。如果您是主题创作者，请参考[主题规范](./puriskin.md)迁移您的主题。Purimai 交流群中已经发布辉、紫皮肤的 v2 版本，请自行获取安装。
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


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
Purimai 的群聊当中分享有各类主题，您也可以根据下面的教程导入适用于 MajdataPlay 的主题
:::
### 导入一般的主题
1. 下载 .puriskin 格式的主题文件到设备
2. 在文件管理器中找到该文件，用 Purimai 打开它
### 导入适合于 MajdataPlay 的主题
1. 从 Purimai 群聊中下载 "Ported Theme Template.zip"
2. 解压该压缩包，得到 Ported Theme Template 文件夹
3. 处理 MajdataPlay 主题
    - 下载并解压缩需要的 MajdataPlay 主题
    - 将解压得到的文件放入 Ported Theme Template 文件夹
    ::: tip
    此时 Ported Theme Template 文件夹中的结构应当为：
    ```
    Ported Theme Template
    ├── GameSkins
    │   └── judge_circle_glow.png
    ├── HoldSkins
    │   ├── hold_break_on.png
    │   ├── ...
    ├── JudgeTextSkins
    │   ├── fast.png
    │   ├── judge_text_break_0.png
    │   ├── ...
    ├── metadata.json
    ├── now_loading.png
    ├── outline.png
    ├── SlideOKSkins
    │   ├── just_curv_l_fast_gd.png
    │   ├── ...
    ├── SlideSkins
    │   ├── slide_break.png
    │   ├── ...
    ├── StarSkins
    │   ├── star_break_double.png
    │   ├── ...
    ├── SubBackgourd.png
    ├── TapSkins
    │   ├── tap_break.png
    │   ├── ...
    ├── TouchHoldSkins
    │   ├── touchhold_0.png
    │   ├── ...
    ├── TouchSkins
    │   ├── touch_border_2_each.png
    │   ├── ...
    └── WifiSkins
        ├── wifi_0.png
        ├── ...
    ```
    :::
4. 修改 metadata.json 中的各项属性（可选）
5. 用 zip 压缩 Ported Theme Template，并将文件后缀名改为 .puriskin
    ::: tip
    此时主题文件的结构应当为
    ```
    Ported Theme Template.puriskin
    ├── GameSkins
    │   └── judge_circle_glow.png
    ├── ...
    ```
    :::
6. 像一般主题一样导入 Purimai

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


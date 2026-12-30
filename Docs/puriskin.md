---
description: Purimai 主题皮肤包（.puriskin v2）目录结构、metadata.json 字段规范以及 .pseq 预渲染序列帧二进制容器格式文档。
---

# 主题皮肤规范（`.puriskin` v2 & `.pseq`）

Purimai `LoaderVersion: "2.0.0"` 采用**直带式皮肤包**架构：
- **静态音符与界面贴图**（Tap / Hold / Touch / Star / Slide 箭头与 Slide 判定字 / 判定圈 / Each 连线）使用 `.png`，在启动或切换主题时按 `SkinKeys` 常量表动态创建 `Sprite`。
- **局内高频特效动画**（Tap 爆开、Touch 爆开、判定文字、Fast/Late、A 区涟漪、Tap/Touch Hold 涟漪、Touch 烟花）全部采用**预渲染 `.pseq`（Purimai Sequence）二进制容器**，运行时直接上传为 GPU 硬件压缩的 `Texture2DArray`，零 CPU 解码、零 GC、零 `Animator` 开销。

---

## 一、皮肤包目录结构

`.puriskin` 本质是一个扁平根目录（或单层主题目录）的 `.zip` 归档文件。缺省的任意贴图、特效或音效会自动回退至内置 `default_skin`。

```text
my_skin.puriskin (ZIP)
├── metadata.json
├── textures/                              # 静态贴图目录（133 项，可按需覆盖）
│   ├── tap.png
│   ├── tap_break.png
│   ├── hold.png
│   ├── touch_clove.png
│   ├── star.png
│   ├── slide_arrow.png
│   ├── judge_circle.png
│   ├── judge_slide_perfect_circle_0.png
│   └── ...
├── effects/                               # 预渲染序列帧目录（30 项 .pseq，可按需覆盖）
│   ├── tap_burst_perfect.pseq
│   ├── tap_burst_great.pseq
│   ├── tap_burst_good.pseq
│   ├── tap_burst_break_perfect.pseq
│   ├── tap_burst_break_great.pseq
│   ├── tap_burst_break_good.pseq
│   ├── touch_burst_perfect.pseq
│   ├── touch_burst_great.pseq
│   ├── touch_burst_good.pseq
│   ├── judge_text_perfect.pseq
│   ├── judge_text_great.pseq
│   ├── judge_text_good.pseq
│   ├── judge_text_miss.pseq
│   ├── judge_text_break_2600.pseq
│   ├── judge_text_break_2550.pseq
│   ├── judge_text_break_2500.pseq
│   ├── judge_text_break_2000.pseq
│   ├── judge_text_break_1500.pseq
│   ├── judge_text_break_1250.pseq
│   ├── judge_text_break_1000.pseq
│   ├── offset_fast.pseq
│   ├── offset_late.pseq
│   ├── area_a_ripple.pseq
│   ├── tap_hold_ripple_perfect.pseq
│   ├── tap_hold_ripple_great.pseq
│   ├── tap_hold_ripple_good.pseq
│   ├── touch_hold_ripple_perfect.pseq
│   ├── touch_hold_ripple_great.pseq
│   ├── touch_hold_ripple_good.pseq
│   └── fireworks.pseq
└── sfx/                                   # 音效目录（14 项 .wav，可按需覆盖）
    ├── cue_sound.wav
    ├── perfect_sound.wav
    └── ...
```

---

## 二、`metadata.json` 规范

```json
{
  "LoaderVersion": "2.0.0",
  "Version": "1.0.0",
  "Author": "AuthorName",
  "DisplayNameEn": "Custom Theme",
  "DisplayNameZh": "自定义主题",
  "DescriptionEn": "120Hz pre-rendered custom skin",
  "DescriptionZh": "120Hz 预渲染自定义主题",
  "HasJudgeCircleColor": true,
  "HoldColorRelatedHoldEffect": false,
  "Textures": [
    {
      "Key": "hold",
      "Path": "textures/hold.png",
      "PixelsPerUnit": 100.0,
      "Pivot": [0.5, 0.5],
      "Border": [0, 70, 0, 70]
    }
  ],
  "Effects": [
    {
      "Key": "tap_burst_perfect",
      "Path": "effects/tap_burst_perfect.pseq",
      "Fps": 120.0,
      "WorldSize": [3.6, 3.6],
      "Pivot": [0.5, 0.5],
      "Loop": false
    }
  ],
  "SfxData": [
    {
      "Key": "perfect",
      "Path": "sfx/perfect_sound.wav"
    }
  ]
}
```

### 字段说明

- **模块划分（对应主题面板 8 个模块开关）**：
  - `0 (Tap)`：`tap*` 静态贴图 + `tap_burst_*` 特效序列
  - `1 (Hold)`：`hold*` 静态贴图 + `tap_hold_ripple_*` 特效序列
  - `2 (Touch)`：`touch*` 静态贴图 + `touch_burst_*` 特效序列
  - `3 (TouchHold)`：`touch_hold*` 静态贴图 + `touch_hold_ripple_*` 特效序列
  - `4 (Star)`：`star*` 静态贴图
  - `5 (Slide)`：`slide*` 箭头贴图
  - `6 (JudgeAndMisc)`：`judge_text_*`、`offset_*`、`area_a_ripple`、`fireworks` 特效序列 + `judge_slide_*`、`judge_circle*`、`each_line_*` 静态贴图
  - `7 (Sfx)`：全部局内音效
- **可变分辨率自适应**：
  - **静态贴图（`Textures`）**：若未显式填写 `PixelsPerUnit` 与 `Border`，系统会按贴图实际像素宽度与默认基准宽度的比例自动缩放 `PPU` 和九宫格 `Border`，保证高/低分辨率贴图在局内物理大小完全一致。
  - **预渲染序列（`Effects`）**：渲染面片的世界尺寸始终由 `WorldSize`（单位：Unity 世界单位，横屏全屏高度固定为 `11.0` 单位）决定，与 `.pseq` 内部像素宽高解耦；`Fps` 支持自定义帧率（如 `30`、`60`、`120`）。

---

## 三、默认预渲染特效基准规格（iPad Pro 11" @ 120Hz）

以 iPad Pro 11 寸横屏短边 `1668 px`（`1668 / 11.0 ≈ 151.64 px/unit`）为 1:1 像素基准：

| Key | 模块 | 默认帧数 (@120Hz) | 默认像素尺寸 | 默认压缩格式 | 默认 `WorldSize` | `Loop` |
| :--- | :--- | ---: | :--- | :--- | :--- | :--- |
| `tap_burst_perfect` / `great` / `good` | Tap | 44 | `548 × 548` | `ASTC_6x6` | `[3.6, 3.6]` | `false` |
| `tap_burst_break_perfect` / `great` / `good` | Tap | 44 | `548 × 548` | `ASTC_6x6` | `[3.6, 3.6]` | `false` |
| `touch_burst_perfect` / `great` / `good` | Touch | 44 | `548 × 548` | `ASTC_6x6` | `[3.6, 3.6]` | `false` |
| `judge_text_perfect` / `great` / `good` / `miss` | JudgeAndMisc | 32 | `476 × 228` | `ASTC_4x4` | `[3.125, 1.5]` | `false` |
| `judge_text_break_2600` ~ `1000` (7 项) | JudgeAndMisc | 32 | `476 × 228` | `ASTC_4x4` | `[3.125, 1.5]` | `false` |
| `offset_fast` / `offset_late` | JudgeAndMisc | 32 | `428 × 208` | `ASTC_4x4` | `[2.8225, 1.3548]` | `false` |
| `area_a_ripple` | JudgeAndMisc | 20 | `488 × 488` | `ASTC_6x6` | `[3.2, 3.2]` | `false` |
| `tap_hold_ripple_perfect` / `great` / `good` | Hold | 56 | `468 × 468` | `ASTC_6x6` | `[3.072, 3.072]` | `true` |
| `touch_hold_ripple_perfect` / `great` / `good` | TouchHold | 56 | `468 × 468` | `ASTC_6x6` | `[3.072, 3.072]` | `true` |
| `fireworks` | JudgeAndMisc | 136 | `1080 × 1080` | `ASTC_6x6` | `[11.892, 11.892]` | `false` |

---

## 四、`.pseq` 二进制容器格式规范

`.pseq` 由 **32 字节固定小端序（Little-Endian）文件头** + **连续帧切片负载（Payload）** 组成。

### 1. 32 字节文件头布局

| 偏移 (Byte) | 长度 | 类型 | 字段名 | 说明 |
| ---: | ---: | :--- | :--- | :--- |
| `0` | `4` | `byte[4]` | `Magic` | 固定 ASCII `"PSEQ"` (`0x50 0x53 0x45 0x51`) |
| `4` | `2` | `uint16` | `Version` | 格式版本号，当前固定为 `1` |
| `6` | `1` | `uint8` | `PixelFormat` | `1` = `RGBA32`<br>`2` = `ASTC_4x4` (8 bpp)<br>`3` = `ASTC_6x6` (3.56 bpp)<br>`4` = `ASTC_8x8` (2 bpp) |
| `7` | `1` | `uint8` | `Compression` | `0` = `None`（裸切片字节流）<br>`1` = `Deflate`（RFC 1951 raw deflate 压缩流） |
| `8` | `2` | `uint16` | `Width` | 单帧像素宽度（`> 0`） |
| `10` | `2` | `uint16` | `Height` | 单帧像素高度（`> 0`） |
| `12` | `2` | `uint16` | `FrameCount` | 总帧数 / `Texture2DArray` 层数（`> 0`） |
| `14` | `2` | `uint16` | `Flags` | Bit 0 (`0x0001`)：`sRGB` 色彩空间<br>Bit 1 (`0x0002`)：`PremultipliedAlpha`（预乘 Alpha，推荐开启以彻底消除半透明黑边并同时支持发光叠加） |
| `16` | `4` | `uint32` | `BytesPerFrame` | 单帧解压后的精确字节数（见下方公式） |
| `20` | `4` | `uint32` | `PayloadSize` | 紧随文件头之后的负载字节长度 |
| `24` | `8` | `byte[8]` | `Reserved` | 预留扩展字节，全部填 `0` |

### 2. 单帧字节数计算公式

- `RGBA32 (1)`：`Width * Height * 4`
- `ASTC_4x4 (2)`：`ceil(Width / 4) * ceil(Height / 4) * 16`
- `ASTC_6x6 (3)`：`ceil(Width / 6) * ceil(Height / 6) * 16`
- `ASTC_8x8 (4)`：`ceil(Width / 8) * ceil(Height / 8) * 16`

### 3. 帧切片排列与行序

- 解压后的原始字节流总长度严格等于 `FrameCount * BytesPerFrame`，按 `frame = 0, 1, ..., FrameCount - 1` 紧密排列，无帧间填充字节。
- 图像行序遵循 Unity / OpenGL / ASTC 标准：**左下角为第一个纹素/ASTC 块（`uv = (0, 0)` 在底部，`uv = (1, 1)` 在顶部）**（使用 `astcenc` 命令行从顶部起算的常规 PNG 编码时，请加 `-yflip` 参数以对齐 Unity 纹理坐标）。

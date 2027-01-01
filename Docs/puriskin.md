---
description: Purimai 主题包格式文档。
---

# 主题文件

## 皮肤包结构

`.puriskin` 本质上是 `.zip` 压缩文件。未提供的贴图、特效或音效会自动会退到内置的 `default_skin`。

目录示例如下：

```text
my_skin.puriskin (ZIP)
├── metadata.json
├── textures/
│   ├── tap.png
│   ├── tap_break.png
│   ├── hold.png
│   ├── hold_glowing.png
│   ├── touch_clove.png
│   ├── star.png
│   ├── slide_arrow.png
│   ├── judge_circle.png
│   ├── judge_slide_perfect_circle_0.png
│   ├── judge_slide_perfect_circle_0_glowing.png
│   └── ...
├── effects/
│   ├── burst_perfect.pseq
│   ├── burst_great.pseq
│   ├── burst_good.pseq
│   ├── burst_break_perfect.pseq
│   ├── burst_break_great.pseq
│   ├── burst_break_good.pseq
│   ├── hold_ripple_perfect.pseq
│   ├── hold_ripple_great.pseq
│   ├── hold_ripple_good.pseq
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
│   └── fireworks.pseq
└── sfx/
    ├── cue_sound.wav
    ├── perfect_sound.wav
    └── ...
```

---

## metadata 的说明

```json
{
  "LoaderVersion": "2.0.0",
  "Version": "2.0.0",
  "Author": "AuthorName",
  "DisplayNameEn": "Custom Theme",
  "DisplayNameZh": "自定义主题",
  "DescriptionEn": "Custom theme",
  "DescriptionZh": "自定义主题",
  "HasJudgeCircleColor": true,
  "HoldColorRelatedHoldEffect": false,
  "HoldGlowIntensity": [0.0, 1.0],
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
      "Path": "effects/burst_perfect.pseq",
      "Fps": 120.0,
      "WorldSize": [3.6, 3.6],
      "Pivot": [0.5, 0.5],
      "Loop": false
    },
    {
      "Key": "ex_tap_burst_perfect",
      "Path": "effects/ex_tap_gold_burst.pseq",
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

::: tip
- `HasJudgeCircleColor`：判定圈高亮是否随所选难度染色。
- `HoldColorRelatedHoldEffect`：按住 Hold 时的涟漪颜色是否按 Each/普通区分。
- `HoldGlowIntensity`：按住 Hold 期间，`NoteEffectPhasingManager` 会让 `_Intensity` 在该区间内线性往复闪烁，区间为 `[最小值, 最大值]`；未按住时固定为 `0`。
- Slide 判定文字都配有对应的 `*_glowing` 闪烁贴图。
:::

### 特效键

| 键 | 约定路径 | 默认 `WorldSize` | 是否循环播放 |
| :--- | :--- | :--- | :--- |
| `tap_burst_perfect` / `great` / `good`<br>`ex_tap_burst_perfect` / `great` / `good` | `effects/burst_perfect.pseq` 等 (3 项) | `[3.6, 3.6]` | `false` |
| `hold_burst_perfect` / `great` / `good` | `effects/burst_perfect.pseq` 等 (3 项) | `[3.6, 3.6]` | `false` |
| `tap_hold_ripple_perfect` / `great` / `good` | `effects/hold_ripple_perfect.pseq` 等 (3 项) | `[3.072, 3.072]` | `true` |
| `touch_burst_perfect` / `great` / `good` | `effects/burst_perfect.pseq` 等 (3 项) | `[3.6, 3.6]` | `false` |
| `touch_hold_burst_perfect` / `great` / `good` | `effects/burst_perfect.pseq` 等 (3 项) | `[3.6, 3.6]` | `false` |
| `touch_hold_ripple_perfect` / `great` / `good` | `effects/hold_ripple_perfect.pseq` 等 (3 项) | `[3.072, 3.072]` | `true` |
| `break_burst_perfect` / `great` / `good` *(覆盖所有 Break 音符)* | `effects/burst_break_perfect.pseq` 等 (3 项) | `[3.6, 3.6]` | `false` |
| `judge_text_perfect` / `great` / `good` / `miss`<br>`judge_text_break_2600` ~ `1000` (7 项) | `effects/judge_text_*.pseq` (11 项) | `[3.125, 1.5]` | `false` |
| `offset_fast` / `offset_late` | `effects/offset_fast.pseq` / `offset_late.pseq` | `[2.8225, 1.3548]` | `false` |
| `area_a_ripple` | `effects/area_a_ripple.pseq` | `[3.2, 3.2]` | `false` |
| `fireworks` | `effects/fireworks.pseq` | `[11.892, 11.892]` | `false` |

::: tip
**路径解析优先级**：
- 如果该主题的 `metadata.json` 在 `Effects` 中指定了 `Path` 且文件存在，就加载该 `Path`（多个键可指向同一个 `.pseq`）；
- 否则按约定路径 `effects/<key>.pseq` 查找。只需把文件放在 `effects/ex_tap_burst_perfect.pseq` 这样的位置，无需在 `metadata.json` 中填写路径；
- 两者都不存在时，回退至内置 `default_skin` 对应的 `.pseq`。
:::

### 音效 Key

建议使用标准 PCM `.wav` 格式以获得最大兼容性。

| 键 | 约定路径 | 触发时机 |
| :--- | :--- | :--- |
| `cue` | `sfx/cue_sound.wav` | 正解音（Answer / Guide 提示音） |
| `preparatory_beat` | `sfx/preparatory_beat_sound.wav` | 预备拍提示音 |
| `perfect` | `sfx/perfect_sound.wav` | 普通 Tap / Hold 的 Perfect / Critical Perfect |
| `great` | `sfx/great_sound.wav` | 普通 Tap / Hold 的 Great |
| `good` | `sfx/good_sound.wav` | 普通 Tap / Hold 的 Good |
| `ex` | `sfx/ex_sound.wav` | Ex 保护音符击中音效 |
| `break_perfect` | `sfx/break_perfect_sound.wav` | Break Tap / Hold 的 Perfect（Critical Perfect 时与 `break_extra` 叠加播放） |
| `break_great` | `sfx/break_great_sound.wav` | Break Tap / Hold 的 Great / Good |
| `break_extra` | `sfx/break_extra_sound.wav` | Break Critical Perfect 附加欢呼/赞赏音 & Break Slide 完成判定音 |
| `slide` | `sfx/slide_sound.wav` | 普通 Slide 划动音效 |
| `break_slide_launch` | `sfx/break_slide_launch_sound.wav` | Break Slide 启动音效 |
| `slided_break` | `sfx/break_slide_slide_sound.wav` | Break Slide 划完音效 |
| `touch` | `sfx/touch.wav` | Touch / TouchHold 击中音效 |
| `touch_hold` | `sfx/touch_hold.wav` | TouchHold 按住期间的循环音效 |
| `touch_fireworks` | `sfx/touch_fireworks.wav` | 带烟花的 Touch / TouchHold 击中音效 |

## `.pseq` 文件二进制容器格式规范

`.pseq` 由32 字节小端序文件头和连续的帧序列组成。

### 32 字节文件头布局

| 偏移 (Byte) | 长度 | 类型 | 字段名 | 说明 |
| ---: | ---: | :--- | :--- | :--- |
| `0` | `4` | `byte[4]` | `Magic` | 固定 ASCII `"PSEQ"` (`0x50 0x53 0x45 0x51`) |
| `4` | `2` | `uint16` | `Version` | 格式版本号，当前固定为 `1` |
| `6` | `1` | `uint8` | `PixelFormat` | `1` = `RGBA32`<br>`2` = `ASTC_4x4` (8 bpp)<br>`3` = `ASTC_6x6` (3.56 bpp)<br>`4` = `ASTC_8x8` (2 bpp) |
| `7` | `1` | `uint8` | `Compression` | `0` = `None`（裸切片字节流）<br>`1` = `Deflate`（RFC 1951 raw deflate 压缩流） |
| `8` | `2` | `uint16` | `Width` | 单帧像素宽度（`> 0`） |
| `10` | `2` | `uint16` | `Height` | 单帧像素高度（`> 0`） |
| `12` | `2` | `uint16` | `FrameCount` | 总帧数 / `Texture2DArray` 层数（`> 0`） |
| `14` | `2` | `uint16` | `Flags` | Bit 0 (`0x0001`)：`sRGB` 色彩空间<br>Bit 1 (`0x0002`)：`PremultipliedAlpha`（预乘 Alpha，消除半透明黑边并同时支持发光叠加） |
| `16` | `4` | `uint32` | `BytesPerFrame` | 单帧解压后的精确字节数 |
| `20` | `4` | `uint32` | `PayloadSize` | 紧随文件头之后的负载字节长度 |
| `24` | `8` | `byte[8]` | `Reserved` | 预留扩展字节，全部填 `0` |

### 单帧字节数计算公式

- `RGBA32 (1)`：`Width * Height * 4`
- `ASTC_4x4 (2)`：`ceil(Width / 4) * ceil(Height / 4) * 16`
- `ASTC_6x6 (3)`：`ceil(Width / 6) * ceil(Height / 6) * 16`
- `ASTC_8x8 (4)`：`ceil(Width / 8) * ceil(Height / 8) * 16`

### 帧切片排列与行序

- 解压后的原始字节流总长度严格等于 `FrameCount * BytesPerFrame`，按 `frame = 0, 1, ..., FrameCount - 1` 紧密排列，无帧间填充字节。
- 图像行序遵循 Unity / OpenGL / ASTC 标准：左下角是第一个纹素或 ASTC 块（`uv = (0, 0)` 在底部，`uv = (1, 1)` 在顶部）。若使用 `astcenc` 命令行对从顶部起算的常规 PNG 进行编码，请加 `-yflip` 参数，以对齐 Unity 纹理坐标。
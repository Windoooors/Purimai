---
description: Purimai 主题皮肤包（.puriskin v2）目录结构、metadata.json 字段规范、多逻辑 Key 复用 .pseq 机制以及 .pseq 二进制容器格式文档。
---

# 主题皮肤规范（`.puriskin` v2 & `.pseq`）

Purimai `LoaderVersion: "2.0.0"` 采用**直带式皮肤包**架构：
- **静态音符与界面贴图**（Tap / Hold / Touch / Star / Slide 箭头与 Slide 判定字 / 判定圈 / Each 连线）使用 `.png`，在启动或切换主题时按 `SkinKeys` 常量表动态创建 `Sprite`。
- **局内高频特效动画**（Tap / ExTap / Hold / Touch / TouchHold 爆开、Break 专用爆开、判定文字、Fast/Late、A 区涟漪、Tap/Touch Hold 涟漪、Touch 烟花）采用**预渲染 `.pseq`（Purimai Sequence）二进制容器**，运行时直接上传为 GPU 硬件压缩的 `Texture2DArray`，零 CPU 解码、零 GC、零 `Animator` 开销。
- **物理文件复用与显存自动去重**：多个逻辑 `Key`（例如 `tap_burst_perfect`、`ex_tap_burst_perfect`、`hold_burst_perfect`、`touch_burst_perfect`、`touch_hold_burst_perfect`）可以在 `metadata.json` 中指向同一个 `.pseq` 文件（如 `"Path": "effects/burst_perfect.pseq"`）。`SkinRepository` 会按文件路径自动做引用计数与 `Texture2DArray` 复用，**不重复占用磁盘与 GPU 显存**；当自定义皮肤作者想为某类音符（如 `ExTap` 或 `Hold`）单独定制爆开时，只需将其指向独立 `.pseq`（或在 `effects/` 下放置同名 `<key>.pseq`）即可。

---

## 一、皮肤包目录结构

`.puriskin` 本质是一个扁平根目录（或单层主题目录）的 `.zip` 归档文件。缺省的任意贴图、特效或音效会自动回退至内置 `default_skin`。

以下是默认皮肤（复用物理 `.pseq` 时共 **24 个 `.pseq` 文件**，映射全部 **39 个特效逻辑 Key**）的目录示例：

```text
my_skin.puriskin (ZIP)
├── metadata.json
├── textures/                              # 静态贴图目录（181 项，含 48 张 judge_slide_*_glowing.png，可按需覆盖）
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
├── effects/                               # 预渲染序列帧目录（支持多 Key 复用或按 Key 独立放置）
│   ├── burst_perfect.pseq                 # 默认被 tap / ex_tap / hold / touch / touch_hold 共用
│   ├── burst_great.pseq
│   ├── burst_good.pseq
│   ├── burst_break_perfect.pseq           # Break 专用爆开（覆盖 tap / ex_tap / hold 的 Break 判定）
│   ├── burst_break_great.pseq
│   ├── burst_break_good.pseq
│   ├── hold_ripple_perfect.pseq           # 默认被 tap_hold_ripple_* 与 touch_hold_ripple_* 共用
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
└── sfx/                                   # 音效目录（14 项 .wav，可按需覆盖）
    ├── cue_sound.wav
    ├── perfect_sound.wav
    └── ...
```

---

## 二、`metadata.json` 规范与特效逻辑 Key 一览

```json
{
  "LoaderVersion": "2.0.0",
  "Version": "2.0.0",
  "Author": "AuthorName",
  "DisplayNameEn": "Custom Theme",
  "DisplayNameZh": "自定义主题",
  "DescriptionEn": "120Hz pre-rendered custom skin",
  "DescriptionZh": "120Hz 预渲染自定义主题",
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

> **主题全局开关说明**：
> - `HasJudgeCircleColor`（模块 `6: Misc`，默认 `true`）：判定圈高亮是否随背景视频/封面自动染色。
> - `HoldColorRelatedHoldEffect`（模块 `1: Hold`，默认 `false`）：按住 Hold 时的涟漪颜色是按 Each/普通区分（`true`）还是按头部判定等级区分（`false`）。
> - `HoldGlowIntensity`（模块 `1: Hold`，默认 `[0.0, 1.0]`）：按住 Hold 期间 `NoteEffectPhasingManager` 线性往复闪烁的 `_Intensity` 强度区间 `[最小值, 最大值]`（未按住时固定为 `0`）。
> - Slide 判定文字（`judge_slide_*`，共 48 项）均配备对应的 `*_glowing` 闪烁贴图（`judge_slide_<type>_glowing`，共 48 项，归属模块 `6: Misc`），使用 `GlowWithTextures` 材质在 `SlideJudgeDisplay.anim` 中以 `[0, 1]` 线性曲线闪烁（默认皮肤将原无贴图 `Glow` 着色器 `Intensity = 0.5` 效果预渲染至 `*_glowing.png`）。

### 全部 39 个特效逻辑 Key 与所属模块

> **Break 覆盖规则**：只要音符带有 `Break` 属性（无论是 Break Tap、Break ExTap 还是 Break Hold），其爆开效果**一律使用 `break_burst_*` 专用动画**，覆盖普通 Tap / ExTap / Hold 的爆开设置。

| 模块开关 | 逻辑 Key 列表 | 默认皮肤复用的 `.pseq` 路径 | 默认 `WorldSize` | `Loop` |
| :--- | :--- | :--- | :--- | :--- |
| **`6 (Misc)`** | `tap_burst_perfect` / `great` / `good`<br>`ex_tap_burst_perfect` / `great` / `good` | `effects/burst_perfect.pseq` 等 (3 项) | `[3.6, 3.6]` | `false` |
| **`6 (Misc)`** | `hold_burst_perfect` / `great` / `good` | `effects/burst_perfect.pseq` 等 (3 项) | `[3.6, 3.6]` | `false` |
| **`6 (Misc)`** | `tap_hold_ripple_perfect` / `great` / `good` | `effects/hold_ripple_perfect.pseq` 等 (3 项) | `[3.072, 3.072]` | `true` |
| **`6 (Misc)`** | `touch_burst_perfect` / `great` / `good` | `effects/burst_perfect.pseq` 等 (3 项) | `[3.6, 3.6]` | `false` |
| **`6 (Misc)`** | `touch_hold_burst_perfect` / `great` / `good` | `effects/burst_perfect.pseq` 等 (3 项) | `[3.6, 3.6]` | `false` |
| **`6 (Misc)`** | `touch_hold_ripple_perfect` / `great` / `good` | `effects/hold_ripple_perfect.pseq` 等 (3 项) | `[3.072, 3.072]` | `true` |
| **`6 (Misc)`** | `break_burst_perfect` / `great` / `good` *(覆盖所有 Break 音符)* | `effects/burst_break_perfect.pseq` 等 (3 项) | `[3.6, 3.6]` | `false` |
| **`6 (Misc)`** | `judge_text_perfect` / `great` / `good` / `miss`<br>`judge_text_break_2600` ~ `1000` (7 项) | `effects/judge_text_*.pseq` (11 项) | `[3.125, 1.5]` | `false` |
| **`6 (Misc)`** | `offset_fast` / `offset_late` | `effects/offset_fast.pseq` / `offset_late.pseq` | `[2.8225, 1.3548]` | `false` |
| **`6 (Misc)`** | `area_a_ripple` | `effects/area_a_ripple.pseq` | `[3.2, 3.2]` | `false` |
| **`6 (Misc)`** | `fireworks` | `effects/fireworks.pseq` | `[11.892, 11.892]` | `false` |

> **路径解析优先级**：
> 1. 若该主题 `metadata.json` 的 `Effects` 中指定了 `Path` 且文件存在，则加载该 `Path`（支持多个 Key 指向同一 `.pseq`）；
> 2. 否则自动查找约定路径 `effects/<key>.pseq`（方便作者直接放入 `effects/ex_tap_burst_perfect.pseq` 免写路径）；
> 3. 若均不存在，自动回退至内置 `default_skin` 对应的共享 `.pseq`。

### 全部 15 个音效逻辑 Key（模块 `7: Sfx`）

音效建议使用标准 PCM `.wav` 格式（兼容 Android / iOS 的 BASS 与 OpenHarmony 解码器）。支持**约定目录免配置**或 **`metadata.json` 显式映射**两种方式，未提供的项自动回退至内置 `default_skin`：

| 逻辑 `Key` | 默认约定路径（免写 `SfxData` 即可识别） | 触发时机说明 |
| :--- | :--- | :--- |
| `cue` | `sfx/cue_sound.wav` | 正解音（Answer / Guide 提示音） |
| `preparatory_beat` | `sfx/preparatory_beat_sound.wav` | 开局预备拍提示音 |
| `perfect` | `sfx/perfect_sound.wav` | 普通 Tap / Hold 的 Perfect / Critical Perfect |
| `great` | `sfx/great_sound.wav` | 普通 Tap / Hold 的 Great |
| `good` | `sfx/good_sound.wav` | 普通 Tap / Hold 的 Good |
| `ex` | `sfx/ex_sound.wav` | Ex 保护音符命中音效 |
| `break_perfect` | `sfx/break_perfect_sound.wav` | Break Tap / Hold 的 Perfect（Critical Perfect 时与 `break_extra` 叠加） |
| `break_great` | `sfx/break_great_sound.wav` | Break Tap / Hold 的 Great / Good |
| `break_extra` | `sfx/break_extra_sound.wav` | Break Critical Perfect 附加欢呼/赞赏音 & Break Slide 完成判定音 |
| `slide` | `sfx/slide_sound.wav` | 普通 Slide 划动音效 |
| `break_slide_launch` | `sfx/break_slide_launch_sound.wav` | Break Slide 启动音效 |
| `slided_break` | `sfx/break_slide_slide_sound.wav` | Break Slide 划完音效 |
| `touch` | `sfx/touch.wav` | Touch / TouchHold 命中音效 |
| `touch_hold` | `sfx/touch_hold.wav` | TouchHold 按住期间的循环音效 |
| `touch_fireworks` | `sfx/touch_fireworks.wav` | 带烟花的 Touch / TouchHold 命中音效 |

---

## 三、默认皮肤 24 个物理 `.pseq` 基准规格（iPad Pro 11" @ 120Hz）

以 iPad Pro 11 寸横屏短边 `1668 px`（`1668 / 11.0 ≈ 151.64 px/unit`）为 1:1 像素基准：

| 物理文件 | 数量 | 帧数 (@120Hz) | 像素尺寸 | 压缩格式 | 总显存 (VRAM) |
| :--- | ---: | ---: | :--- | :--- | ---: |
| `burst_perfect` / `great` / `good.pseq` | 3 | 44 | `548 × 548` | `ASTC_6x6` | `17.04 MB` |
| `burst_break_perfect` / `great` / `good.pseq` | 3 | 44 | `548 × 548` | `ASTC_6x6` | `17.04 MB` |
| `hold_ripple_perfect` / `great` / `good.pseq` | 3 | 56 | `468 × 468` | `ASTC_6x6` | `15.60 MB` |
| `judge_text_*.pseq` (Normal/Miss 4 + Break 7) | 11 | 32 | `476 × 228` | `ASTC_4x4` | `36.41 MB` |
| `offset_fast` / `offset_late.pseq` | 2 | 32 | `428 × 208` | `ASTC_4x4` | `5.44 MB` |
| `area_a_ripple.pseq` | 1 | 20 | `488 × 488` | `ASTC_6x6` | `2.05 MB` |
| `fireworks.pseq` | 1 | 136 | `540 × 540` | `ASTC_6x6` | `16.81 MB` |
| **合计（去重后）** | **24** | — | — | — | **`110.42 MB`** |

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
| `14` | `2` | `uint16` | `Flags` | Bit 0 (`0x0001`)：`sRGB` 色彩空间<br>Bit 1 (`0x0002`)：`PremultipliedAlpha`（预乘 Alpha，消除半透明黑边并同时支持发光叠加） |
| `16` | `4` | `uint32` | `BytesPerFrame` | 单帧解压后的精确字节数 |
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

# 共用参数定义

> 状态：v0 参数表（2026-12）。数值待 MVP 实测后填写；`mapping-spec.md` / `lookup-format.md` 中的示例值不是硬性要求。

## 符号与单位

| 符号 | 含义 | 单位 | v0 取值 |
| --- | --- | --- | --- |
| `Nθ` | 每转切片数 | count | TBD（示例 240） |
| `Nz` | 轴向每周期切片数 | count | TBD |
| `Ncol` | 每切片列数 | count | 1（MVP） |
| `Nled` | 每列 LED 数 | count | TBD（示例 64） |
| `panelWidthMm` | 面板宽度 | mm | 100（Panel 默认） |
| `panelHeightMm` | 面板高度 | mm | 100（Panel 默认） |
| `axisOffsetMm` | 转轴相对面板中心的偏移 | mm | 0（中心轴）；±W/2（边缘轴） |
| `voxelResolution` | 体素网格分辨率 | count | 64（Panel 默认） |
| `R` | 圆柱半径 | mm | TBD |
| `H` | 圆柱高度 | mm | TBD |
| `f_period` | 周期频率（旋转 = 转速，轴向 = 往复频率） | Hz | TBD（目标 60–90） |
| `Δt` | 单切片时间预算 | µs | `1e6 / (f_period * Nslice)` |
| `zero_offset` | 零位偏移 | slices | 0 |
| `direction` | 物理转向 | +1 / -1 | +1 |
| `bits` | 每通道量化位宽 | bit | 8 |
| `channels` | 通道数 | 1 / 3 | 1（MVP） |
| `τ_eye` | 人眼时间积分尺度（用于闪烁评估，不作空间模糊核） | s | ~1/60 |
| `γ` | gamma 曲线 | — | TBD |

> `Nslice` 是索引轴上的切片数：旋转分支取 `Nθ`，轴向分支取 `Nz`。

## 约束

- 整卷刷新率 `f_period` ≥ 60 Hz（目标 90 Hz 以上）。
- 单切片预算 `Δt = 1e6 / (f_period * Nslice)` µs，必须覆盖定位、采样、灯控的总耗时。
- 查表大小 = `header + Nslice * Ncol * Nled * channels * bytes_per_sample`，需适配目标单片机的 RAM / Flash。
- `axisOffsetMm` 必须在 `[-panelWidthMm/2, +panelWidthMm/2]` 内；`0` 为中心轴，边界为边缘轴。
- Panel 模式下 `Ncol` / `Nled` 默认 16 × 16，但必须由参数控制，不写死。
- `τ_eye` 只用于闪烁 / 时间积分评估；图像重建的累积窗口是一个完整周期，空间模糊由单切片曝光 `Δt_slice` 决定。
- 数值定稿后，`mapping-spec.md`、`lookup-format.md` 与本表必须同步更新。

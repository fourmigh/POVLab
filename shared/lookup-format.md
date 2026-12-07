# 查表数据格式（v0）

> 状态：v0 草案（2026-12）。单帧、未压缩、8 bit/通道。
> 索引语义见 `mapping-spec.md`；本文只定义字节布局与校验规则。

## 1. 文件组成

```text
[ header: 32 bytes ][ payload: payload_size bytes ]
```

- 多字节字段一律 **little-endian**。
- 文件扩展名 `.bin`；可选同名 `.json` sidecar 供工具链使用，固件不依赖它。

## 2. 头部（32 字节）

| 偏移 | 类型 | 字段 | 说明 |
| --- | --- | --- | --- |
| 0 | `char[4]` | `magic` | `POVL` |
| 4 | `uint16` | `version` | v0 = 1 |
| 6 | `uint16` | `header_size` | 32 |
| 8 | `uint8` | `axis` | 0 = θ，1 = z |
| 9 | `uint8` | `channels` | 1 = 单色，3 = RGB |
| 10 | `uint8` | `bits_per_channel` | v0 只支持 8；16 预留 |
| 11 | `uint8` | `layout` | 0 = slice-major；其他值预留 |
| 12 | `uint16` | `n_slice` | 每周期切片数，≥ 1 |
| 14 | `uint16` | `n_col` | 列数，≥ 1 |
| 16 | `uint16` | `n_led` | 每列发光单元数，≥ 1 |
| 18 | `int16` | `zero_offset` | 有符号，单位为切片 |
| 20 | `int8` | `direction` | +1 / -1，仅为元数据 |
| 21 | `uint8` | `flags` | bit0 = CRC32 存在 |
| 22 | `uint16` | `reserved` | 0 |
| 24 | `uint32` | `payload_size` | 负载字节数 |
| 28 | `uint32` | `crc32` | 无 CRC 时为 0 |

Python 打包示例（仅示意）：

```python
fmt = '<4sHHBBBBHHHhbBHII'   # 32 bytes
```

## 3. 负载布局

- `bytes_per_sample = bits_per_channel / 8`（v0 为 1）。
- 每个单元存 `channels` 个样本：单色 1 个；RGB 依次为 `R, G, B`。
- 采样值范围 `0 .. 2^bits_per_channel - 1`，**不做缩放**；固件自行映射到 PWM。
- `layout = 0`（slice-major）的遍历顺序：

```text
for k in 0 .. n_slice - 1:          # 播放顺序
  for c in 0 .. n_col - 1:
    for j in 0 .. n_led - 1:
      for ch in 0 .. channels - 1:
        sample
```

- 单列 MVP 时 `n_col = 1`，退化为“每个切片按 LED 顺序存一行”。
- `layout = 1`（led-major）预留给后续按灯组织的数据；v0 固件可只支持 0。
- 若 `bits_per_channel = 16`，样本为 `uint16` little-endian（v0 不实现）。

## 4. 尺寸

```text
payload_size = n_slice * n_col * n_led * channels * bytes_per_sample
file_size    = header_size + payload_size
```

示例：

| 参数 | 单色 8-bit | RGB 8-bit | RGB 16-bit |
| --- | --- | --- | --- |
| 240 × 1 × 64 | 15,360 B | 46,080 B | 92,160 B |
| 文件总大小（+32 B 头） | 15,392 B | 46,112 B | 92,192 B |

> 具体 `n_slice / n_col / n_led` 以 `params.md` 为准；上表只是尺寸换算示例。

## 5. 命名约定

```text
pov_<axis>_<nslice>x<ncol>x<nled>_<channels>_<bits>b_v<version>.bin
```

示例：

```text
pov_theta_240x1x64_rgb_8b_v1.bin
```

- `axis`：`theta` 或 `z`。
- `channels`：`mono` 或 `rgb`。
- 版本号与头部 `version` 一致。

## 6. 零位与方向

- `zero_offset` 以切片为单位，语义与 `mapping-spec.md` 一致：
  - θ：`θ(k) = (k + zero_offset) * 2π/n_slice`
  - z：`z(k) = -H/2 + (k + zero_offset) * H/n_slice`
- 表内数据已经按含偏移的位置采样；固件从 `k = 0` 顺序播放，不需要再算偏移。
- `direction` 记录生成该表时使用的物理转向；**播放顺序始终是 `k` 递增**，固件不因 `direction = -1` 反转播放。

## 7. 校验

- `magic == "POVL"`。
- `version`、`header_size` 受支持。
- `n_slice / n_col / n_led ≥ 1`。
- `channels ∈ {1, 3}`；v0 要求 `bits_per_channel == 8`。
- `payload_size` 与按第 4 节公式计算的值一致。
- 若 `flags` bit0 置位，校验 `crc32`（CRC-32/ISO-HDLC，等价于 zlib `crc32`，覆盖 payload）。
- 样本值不超过 `2^bits_per_channel - 1`。
- 导出 / 解析往返：同一输入两次导出的字节一致；全 0 与全最大值边界可解析。

## 8. 内存与流式播放

- 单个切片块大小：`n_col * n_led * channels * bytes_per_sample`。
- slice-major 允许固件从 Flash / SD 顺序流式读取，不必整表装入 RAM。
- v0 不做压缩、差分、动画帧、逐灯校准、gamma LUT；这些留到后续版本。

## 9. 版本与兼容

- 不兼容的布局变更 → `version` 加 1，固件拒绝未知版本。
- 新增字段优先通过增大 `header_size` 并保持旧字段偏移不变；是否升版本由变更是否破坏旧解析决定。
- v0 的 `layout = 1`、`bits_per_channel = 16` 均为预留，不要在 v0 固件中依赖。

## 变更记录

- v0（2026-12）：首个草案，32 字节头、slice-major、8-bit、可选 CRC32。

# rotational/sim — 团结引擎模拟工程

> 状态：MVP 代码已实现（2026-12）；本机已安装团结引擎 1.11.2 并完成批处理验证，待视觉确认。

## 目标版本

- **团结引擎 1.11.2**
- 编辑器版本：`2022.3.62t19`（基于 Unity 2022.3 LTS）
- Changeset：`b9304aec7924`

## 两种模式

- **Strip**：单列 LED 旋转 → 圆柱面图像（第一版 MVP）。
- **Panel**：2D LED 面板旋转 → 3D 体积（当前默认，对应视频里的立方体）。
  - `Columns` / `Rows` 默认 16 × 16，可在控制面板里调，不是写死的。
  - `Panel width` / `Panel height` / `Axis offset`：`0` 为中心轴，`±W/2` 为边缘轴。
  - `Content`：立方体线框 / 3D 文字。
  - 累积结果用体素点云显示，旋转面板显示当前切片。

## 打开方式

1. 安装 **团结引擎 1.11.2**（团结 Hub 或官方安装包）。
2. 打开团结 Hub → **Add project from disk**；或直接运行 `Tuanjie.exe` 选择本目录。
3. 选择本目录（`rotational/sim/`，包含 `Assets/`、`Packages/`、`ProjectSettings/` 的那一层）。
4. 首次打开时，Tuanjie 会自动生成 `Packages/manifest.json`、其余 `ProjectSettings/*.asset`、`Library/` 等。
5. 主场景为 `Assets/scenes/Main.scene`（Tuanjie 的 Scene 扩展名是 `.scene`）。

## 当前内容

```text
rotational/sim/
├── Assets/
│   ├── scripts/
│   │   ├── mapping/
│   │   ├── accumulation/
│   │   ├── params/
│   │   └── export/
│   ├── shaders/
│   ├── scenes/
│   │   └── Main.scene
│   └── textures/
├── Packages/              # 待 Tuanjie 生成 manifest.json
└── ProjectSettings/
    └── ProjectVersion.txt # 已固定为 2022.3.62t19
```

## 已实现（v0）

- `Assets/scripts/params/SimParams.cs` — 参数定义
- `Assets/scripts/i18n/Localization.cs` — 外部 JSON 多语言
- `Assets/StreamingAssets/i18n/en-US.json` / `zh-CN.json` — 语言文件
- `Assets/Resources/Fonts/NotoSansSC-Regular.otf` — 中文界面字体（OFL）
- `Assets/scripts/mapping/CylindricalMapper.cs` — 单列/圆柱面映射
- `Assets/scripts/mapping/PanelGeometry.cs` — 面板几何 / 中心轴 / 边缘轴
- `Assets/scripts/mapping/PanelMapper.cs` — 2D 面板 → 3D 体素映射
- `Assets/scripts/content/VoxelVolume.cs` — 体素网格
- `Assets/scripts/content/VoxelContent.cs` — 内置立方体 / 文字
- `Assets/scripts/accumulation/POVSimulation.cs` — 圆柱/面板与体素点云
- `Assets/scripts/accumulation/TestPatternGenerator.cs` — 测试图案（文字 / 条纹 / 棋盘）
- `Assets/scripts/export/LookupExporter.cs` — v0 二进制导出
- `Assets/shaders/POVVertexColor.shader` — LED 点阵面板
- `Assets/shaders/POVVertexColorSlice.shader` — 按扫描进度显示体素
- `Assets/scripts/tests/Editor/POVValidation.cs` — 批处理校验
- `Assets/scripts/tests/Editor/POVSceneSetup.cs` — 场景装配菜单
- `tools/verify_lookup.py` — 二进制格式校验

## 验证

```powershell
$env:POV_EXPORT_PATH = "F:\Temp\opencode\pov_validation.bin"
& "F:\Tuanjie\2022.3.62t19\Editor\Tuanjie.exe" -batchmode -nographics -quit `
  -projectPath "F:\Github\POVLab\rotational\sim" `
  -executeMethod POVLab.Editor.POVValidation.Run `
  -logFile "F:\Temp\opencode\tuanjie-validation.log"

python tools/verify_lookup.py $env:POV_EXPORT_PATH --dump
```

## 可视化 MVP

默认是 **Panel** 模式（3D 体积）；切换到 **Strip** 可看圆柱面版本。

1. 用团结引擎打开 `Assets/scenes/Main.scene`，按 **Play**。
2. 选中 `POV Simulation` 物体，在 Inspector 中可调，或直接用运行时控制面板。
3. 预期效果（Panel）：
   - 旋转的 2D LED 面板显示立方体切片；
   - 累积结果是一个 3D 立方体线框点云；
   - 左上角面板显示参数、RPM、单片时间、查表大小。
4. 切到 Strip：
   - 圆柱面显示 `POVLAB`；
   - 一列 LED 按预览速度旋转。

> 运行时对象（面板、体素点云、材质、纹理）由 `POVSimulation` 生成，不会写进场景文件。

## Windows 独立程序（方案 A）

构建一次后，双击 `Builds/Windows/POVLab.exe` 即可调参数，不需要打开 Tuanjie。

- 菜单：`POVLab/Build Windows Player`
- 或批处理：

```powershell
& "F:\Tuanjie\2022.3.62t19\Editor\Tuanjie.exe" -batchmode -nographics -quit `
  -projectPath "F:\Github\POVLab\rotational\sim" `
  -executeMethod POVLab.Editor.POVBuild.BuildWindows `
  -logFile "F:\Temp\opencode\povbuild.log"
```

输出：`Builds/Windows/POVLab.exe`（`Builds/` 已在 `.gitignore` 中忽略）。

运行后的控制面板可以调：

- `Mode`：Strip / Panel
- `Columns` / `Rows`（默认 16 × 16）
- `Panel width` / `Panel height` / `Axis offset`（Center / Left edge / Right edge）
- `Content`：Cube / Text
- `Voxel resolution` / `Cube half size`
- `Theta slices` / `Zero offset` / `Direction`
- `Refresh` / `RGB output`
- `Preview speed` / `Pause preview` / `Angle`
- `POV accumulation`：
  - `Live accumulation`（跟随角度）
  - `Static progress`（手动 0–100%）
  - `LED threshold` / `Point size`
  - `Clear accumulation`
- `Show accumulated volume` / `Show live panel`
- `Export lookup .bin`
- `Esc`：弹出确认框（Hide panel / Quit now / Cancel），5 秒倒计时后自动退出
- `Hide`：隐藏控制面板；左上角 `Controls` 可重新打开

导出路径在 `Application.persistentDataPath`，Windows 下类似：

```text
%USERPROFILE%\AppData\LocalLow\DefaultCompany\sim\
```

> 构建需要 Tuanjie 编辑器 + 有效 License；构建出的 exe 运行时不需要编辑器。

## 多语言（i18n）

界面文字不在代码里，全部来自：

```text
Assets/StreamingAssets/i18n/en-US.json
Assets/StreamingAssets/i18n/zh-CN.json
```

构建后对应：

```text
Builds/Windows/POVLab_Data/StreamingAssets/i18n/*.json
```

- 控制面板顶部 `Language` 自动扫描 `*.json`，显示 `languageName`；
- 选择后立即生效，`PlayerPrefs` 记住上次选择；
- 缺 key 时回退到 `en-US`，再回退到 key 本身；
- 新增语言：复制 `en-US.json`，翻译 `value`，保存为 `ja-JP.json` 等，点 `Reload` 即可，不需要改代码；
- 构建后也可以直接编辑 `POVLab_Data/StreamingAssets/i18n/*.json`，点 `Reload`。

中文字体：

```text
Assets/Resources/Fonts/NotoSansSC-Regular.otf
Assets/Resources/Fonts/OFL.txt
```

优先加载内置 Noto Sans SC；失败时回退到系统字体（Microsoft YaHei / SimHei 等）。

## POV 累积

Panel 模式现在按真实时序生成累积结果：

1. 对每个角度 `k`，面板列 `c`、行 `j` 采样体素；
2. 亮的 LED 在对应世界位置 `(r, φ, z)` 留下一个体素点；
3. 转完 `Nθ` 个切片后，这些点就是人眼积分出的 3D 图像；
4. `POV/VertexColorSlice` 用 `_Progress` 只显示已经扫过的切片。

- `Live accumulation`：进度跟随当前角度，转一圈逐步“长出”立方体；
- `Static progress`：手动拖 0–100% 查看任意累积阶段；
- `Clear accumulation`：角度归零并暂停，方便重新观察。

> 物理 `60 rev/s` 无法在 60fps 屏幕上直接观看，所以模拟页用慢速预览 + 累积进度来演示视觉暂留。

## 说明

- `ProjectVersion.txt` 已固定为 `2022.3.62t19`；若安装的是其他 `2022.3.62tX`，Hub 会提示版本不一致，可选择用已安装版本打开。
- **不要**把 `Assets/`、`Packages/`、`ProjectSettings/` 改成小写；它们在大小写敏感系统上会被 Unity/Tuanjie 识别失败。
- 团结引擎的场景扩展名是 `.scene`（Unity 是 `.unity`）；迁回 Unity 时需要改名并同步 `.meta`。
- 团结引擎基于 Unity 2022.3 LTS，Unity 6 专属 API / 功能不可用；本工程 MVP 不依赖这些。
- 映射 / 查表 / 参数约定以 `shared/` 下的 v0 文档为准。

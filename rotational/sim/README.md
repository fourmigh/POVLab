# rotational/sim — 团结引擎模拟工程

> 状态：MVP 代码已实现（2026-12）；本机已安装团结引擎 1.11.2 并完成批处理验证，待视觉确认。

## 目标版本

- **团结引擎 1.11.2**
- 编辑器版本：`2022.3.62t19`（基于 Unity 2022.3 LTS）
- Changeset：`b9304aec7924`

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
- `Assets/scripts/mapping/CylindricalMapper.cs` — 柱面映射 / 查找表生成
- `Assets/scripts/accumulation/POVSimulation.cs` — 圆柱累积显示 + 旋转 LED 列
- `Assets/scripts/accumulation/TestPatternGenerator.cs` — 测试图案（文字 / 条纹 / 棋盘）
- `Assets/scripts/export/LookupExporter.cs` — v0 二进制导出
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

1. 用团结引擎打开 `Assets/scenes/Main.scene`，按 **Play**。
2. 选中 `POV Simulation` 物体，在 Inspector 中可调：
   - `sim.nTheta` / `sim.nLed` / `sim.radiusMm` / `sim.heightMm`
   - `sim.periodHz` / `sim.eyeIntegrationSeconds`
   - `pattern`：`Text`（POVLAB）/ `VerticalStripe` / `Checkerboard`
   - `showAccumulated` / `showLiveColumn` / `rotate` / `angleDegrees`
3. 右键组件 → **Rebuild** 可重建运行时对象。
4. 预期效果：
   - 圆柱面显示累积后的 “POVLAB” 图案；
   - 一列 LED 按 `periodHz` 旋转，颜色取当前切片；
   - 左上角显示角度与切片索引。

> 运行时对象（圆柱、LED、材质、纹理）由 `POVSimulation` 生成，不会写进场景文件。
> 场景装配可用菜单 `POVLab/Setup MVP Scene` 重新生成。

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

- `Theta slices` / `LEDs` / `Radius` / `Height`
- `Zero offset` / `Direction`
- `LED size` / `RGB output` / `Pattern`
- `Rebuild`
- `Preview speed` / `Pause preview` / `Angle`
- `Show accumulated cylinder` / `Show live LED column`
- `Export lookup .bin`

导出路径在 `Application.persistentDataPath`，Windows 下类似：

```text
%USERPROFILE%\AppData\LocalLow\DefaultCompany\sim\
```

> 构建需要 Tuanjie 编辑器 + 有效 License；构建出的 exe 运行时不需要编辑器。

## 说明

- `ProjectVersion.txt` 已固定为 `2022.3.62t19`；若安装的是其他 `2022.3.62tX`，Hub 会提示版本不一致，可选择用已安装版本打开。
- **不要**把 `Assets/`、`Packages/`、`ProjectSettings/` 改成小写；它们在大小写敏感系统上会被 Unity/Tuanjie 识别失败。
- 团结引擎的场景扩展名是 `.scene`（Unity 是 `.unity`）；迁回 Unity 时需要改名并同步 `.meta`。
- 团结引擎基于 Unity 2022.3 LTS，Unity 6 专属 API / 功能不可用；本工程 MVP 不依赖这些。
- 映射 / 查表 / 参数约定以 `shared/` 下的 v0 文档为准。

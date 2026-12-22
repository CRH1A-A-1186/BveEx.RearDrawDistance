# BveEX / BVE / openBVE 调研记录

作者 / Authors：[**CRH1A-A-1186**](https://github.com/CRH1A-A-1186)、[**DeepSeek**](https://github.com/deepseek-ai)（AI 协作）

本文记录 `BveEx.RearDrawDistance` 的设计依据。检索与核对时间：2026-12-22。实际运行时以 BVE6 6.0.7554.619、BveEx 2.1.51225.1 为准。

## 1. 需求对应关系

目标：延长 BVE 加载/绘制**后方景物**的距离，达到类似 openBVE `Options.ObjectVisibility = 1` 的效果。

关键结论：

- openBVE 的 `Options.ObjectVisibility` 是对象回收模式，不是米数。`1` 对应 `ObjectDisposalMode.Accurate`。
- BVE 没有同名语句。BVE 控制后方景物的现有设置是 `Mackoy.Bvets.Preferences.BackDrawDistance`，默认 50 m。
- BveEX 的 BveTypes 已经把它和负责计算前后绘制距离的 `DrawDistanceManager`、负责 25 m block 的 `StructureDrawer` 暴露出来。
- 因此不需要改 BVE 二进制或写 Harmony；在场景运行时设置 `BveHacker.Preferences.BackDrawDistance` 即可让 BVE 自己刷新。

## 2. openBVE 语义

### 2.1 解析

OpenBVE 源码（`source/Plugins/Route.CsvRw/Namespaces/NonTrack/Options.cs`）中，`Options.ObjectVisibility` 解析出 0..3 的整数后写入 `Plugin.CurrentOptions.ObjectDisposalMode`；预处理文件 `CsvRwRouteParser.PreprocessOptions.cs` 也有同样的路径。

`source/OpenBveApi/Routes/ObjectDisposalMode.cs`：

```csharp
public enum ObjectDisposalMode
{
    Legacy = 0,     // 离开对象命令所在 block 时就消失（BVE2/4 动画技巧）
    Accurate = 1,   // 最远顶点被摄像机越过后才消失
    QuadTree = 2,   // 基于摄像机位置的四叉树可见性
    Mechanik = 99,
}
```

### 2.2 渲染

`source/LibRender2/BaseRenderer.cs`：

- `CreateStaticObject` 在 `Accurate` 模式下遍历对象顶点，得到 `startingDistance` / `endingDistance`；按 block 对齐后记录。
- 可见性更新以 `StartingDistance <= p + ForwardViewingDistance` 且 `EndingDistance >= p - BackwardViewingDistance` 为条件。
- `UpdateViewingDistances` 用背景距离、FOV 等计算前后视距；后方可见性仍受摄像机视锥/视距影响，并非无限。

结论：`ObjectVisibility = 1` 是“按对象实际最远顶点越过才回收”的准确模式。BVE 没有同样的“按顶点”回收；BVE 按 25 m block 和前后距离加载。BVE 侧最接近的等价操作是把后方距离从默认 50 m 扩展到当前绘制距离，使后方 block 不会被 50 m 提前裁掉。

## 3. BVE 内部机制

以下符号以 BVE6 6.0.7554.619 的 BveTypes profile 为准；BVE 本体经混淆，BveTypes 的 `WrapTypes/6.0.7554.619.xml` 给出映射：

| BveTypes 包装类 | 原始类型 |
| --- | --- |
| `Preferences`（`Mackoy.Bvets.Preferences`） | 位于 `Mackoy.XmlInterfaces.dll` |
| `DrawDistanceManager` | `et` |
| `StructureDrawer` | `ey` |
| `ObjectDrawer` | `cz` |
| `Scenario` | `er` |

### 3.1 Preferences

`Mackoy.XmlInterfaces.dll` 中的 `Mackoy.Bvets.Preferences`：

- 字段 `drawDistBack`，有公开属性 `int BackDrawDistance { get; set; }`。
- setter 仅在值变化时写入字段，并触发实例事件 `DrawDistanceChanged`。
- `SaveToXml()` 通过 `XmlSerializer` 序列化公开属性；所以若在退出时仍保持扩展值，XML 会被写大。这是本插件必须恢复原值的原因。
- BVE 在 `MainForm.Dispose` 中调用 `Preferences.SaveToXml()`；BveEX 扩展/输入设备先于它析构。实测 `ScenarioClosed` 与 `Dispose` 两种恢复点都能让最终 XML 保持 50。

### 3.2 DrawDistanceManager

原始类 `et` 的关键字段（来自 BveTypes 映射和 IL 分析）：

- `e` → `FacingDirection`：0 正前，1 中间，2 正后
- `f` → `FrontDrawDistance`
- `g` → `BackDrawDistance`
- `h` → `DrawDistance`（由地图 `DrawDistance.Change` 和玩家设置计算出的有效前方距离）

`UpdateEachDirectionDrawDistance` 的行为：

1. 摄像机朝向测得的 `M33 >= 0.5`：`facing=0`，`FrontDrawDistance = DrawDistance`，`BackDrawDistance = Preferences.BackDrawDistance`。
2. `M33 <= -0.5`：`facing=2`，`FrontDrawDistance = Preferences.BackDrawDistance`，`BackDrawDistance = DrawDistance`。
3. 其它：`facing=1`，`FrontDrawDistance = BackDrawDistance = (DrawDistance + Preferences.BackDrawDistance) / 2`。

`DrawDistanceManager` 订阅摄像机和 `Preferences.DrawDistanceChanged`；地图 `DrawDistance.Change` 对象会更新 `h` 并重新计算。因此插件只要写 `Preferences.BackDrawDistance` 就会触发整条更新链。

> 注：`UpdateEachDirectionDrawDistance` 只在朝向变化（或通过 `DrawDistanceChanged` 重新计算）时触发。`Preferences.BackDrawDistance` 的 setter 正好会触发该事件。

### 3.3 StructureDrawer 与 block 范围

BveTypes 的 `StructureDrawer` 暴露：

- `MinDrawBlockIndex`
- `MaxDrawBlockIndexPlus1`
- `Blocks`（每 25 m 一个 block）

`ey` 的加载范围计算（以当前 block 索引 `i`、前方距离 `front`、后方距离 `back` 表示）：

- 前方：`ceil(front / 25) + 1` 个 block
- 后方：`ceil(back / 25)` 个 block
- `MinDrawBlockIndex = max(i - ceil(back / 25), 0)`
- `MaxDrawBlockIndexPlus1 = min(i + ceil(front / 25) + 1, blocks.Length)`

以 `DrawDistance=2000` 为例：

- 基准 `back=50`：后方 `ceil(50 / 25)=2` 个 block；前方 `ceil(2000 / 25)+1=81` 个 block。
- 跟随 `back=2000`：后方 80 个 block；前方 81 个 block。
- 固定 `back=800`：后方 32 个 block；前方 81 个 block。

`StructureDrawer` 的 `MinDrawBlockIndex` / `MaxDrawBlockIndexPlus1` 是 BVE 绘制景物时真正使用的范围。插件验证读取这两个值，而不是只看偏好本身。

## 4. BveEX API 与插件形态

核对来源：

- BveEX 官方 Wiki Quickstart：<https://bveex.okaoka-depot.com/wiki/quickstart>
- BveEx 发行包中的 `BveEx.PluginHost.xml`、`BveTypes.xml`，以及核对时克隆的 BveEX 源码（commit `5174523b30dfa0f5d03b746d3b79c3109ea68157`，2025-12-25）
- `BveEx/BveHacker/BveHacker.cs`：`Preferences => MainForm.Preferences`
- `Libs/BveTypes/ClassWrappers/Public/Scenario.cs`：`Scenario.ObjectDrawer`
- `Libs/BveTypes/ClassWrappers/Public/ObjectDrawer.cs`：`DrawDistanceManager`、`StructureDrawer`
- `Libs/BveTypes/ClassWrappers/Public/DrawDistanceManager.cs`
- `Libs/BveTypes/ClassWrappers/Public/StructureDrawer.cs`
- `BveEx.CoreExtensions/TrainDrawPatch/TrainDrawPatch.cs` 也直接用 `target.DrawDistanceManager.FrontDrawDistance/BackDrawDistance` 做它列车裁剪，证明这些值就是视图裁剪所用值。

### 4.1 为什么是“扩展（Extension）”

- 地图插件需要放到每个场景的 Map 里；车辆插件需要挂到每辆车。
- 扩展放在 BveEX `Extensions` 目录后全局加载，自动适配所有场景/车辆，正符合“玩家级显示距离选项”的用途。
- 用 `[Plugin(PluginType.Extension)]` + `AssemblyPluginBase` + `IExtension`。
- 加 `[Togglable]` + `ITogglableExtension`，在 BveEX 的版本信息/插件列表里可开关；状态持久化到 `LoadedExtensions.xml`。

### 4.2 生命周期

1. 构造时读取 INI、捕获 `BveHacker.Preferences.BackDrawDistance`（原始值，测试中为 50）。
2. `Tick` 中：
   - 若没有场景或扩展禁用：如有必要恢复原值。
   - 若场景已创建：计算目标：
     - `Distance=0` → `ceil(DrawDistanceManager.DrawDistance)`（最低为原始值）
     - `Distance>0` → 固定值（最低为原始值，上限 100000）
   - 写入 `Preferences.BackDrawDistance`；setter 触发 BVE 自己的更新链。
3. `ScenarioClosed` 时恢复原值（如果本插件改过）。
4. `Dispose` 时再次保证恢复并取消订阅。
5. `IsEnabled` 被 BveEX 切换为 false 时立即恢复；重新启用后在下一个 Tick 再应用。

这样设计的外部效果：

- 不修改 `BveTs6.Preferences.xml` 持久值；
- 关闭场景/返回选择窗口/退出后 BVE 行为恢复；
- 插件异常不会把异常抛给 BVE：`Tick` 外层有 try/catch，错误只写日志；
- 在切换 `DrawDistance`（玩家设置或地图 `DrawDistance.Change`）时，默认模式会跟随；
- 不劫持 BVE 方法，不依赖未公开的 Harmony 补丁或 IL 修改。

### 4.3 游戏内设置界面

v1.1.0 起，扩展通过 BveEX 官方 CoreExtensions 提供的 `IContextMenuHacker` 在 BVE 右键菜单中加入设置入口，不再要求用户手工编辑 INI。

- 菜单项通过 `Extensions.GetExtension<IContextMenuHacker>().AddClickableMenuItem(...)` 加入 `ContextMenuItemType.CoreAndExtensions` 分组。
- 扩展加载顺序不保证 CoreExtensions 已经就绪，因此菜单注册放在 `IExtensionSet.AllExtensionsLoaded` 事件之后执行；若 CoreExtensions 不可用，会记录日志而不会让 BVE 崩溃。
- 点击菜单项打开 WinForms 模态窗口，可设置“启用本扩展”“跟随前方 DrawDistance”或“固定距离（25–100000 m）”；窗口显示当前 `DrawDistance` / `BackDrawDistance`。
- 点击“确定”后：
  1. 新值写入 `Settings` 并调用 `Settings.Save`，只更新 `Enabled` / `Distance` / `Diagnostic` 三行，保留 INI 里的注释和其它键；
  2. 通过扩展的启用状态切换立即恢复或应用；
  3. 场景运行中的实际偏好更新仍走原有的 `Preferences.BackDrawDistance` 路径，下一 Tick 生效，并重新写日志。
- 设置窗口和右键菜单文字跟随 BVE 的 `Preferences.Language`，支持简体中文、日本語、English（其它语言回退英文）；字体分别使用 Microsoft YaHei UI、Yu Gothic UI、Segoe UI。
- 即使右键菜单入口不可用，INI 配置文件仍是有效的后备方式；`Diagnostic` 也仍只在 INI 中设置。

## 5. 验证摘要

验证版本：BVE6 6.0.7554.619，BveEx 2.1.51225.1，BveEx.PluginHost 2.0.50204.1。`DrawDistance=2000`、原始 `BackDrawDistance=50`。

- 禁用插件：`BackDrawDistance=50`，后方 2 个 25 m block。
- 默认 `Distance=0`：设置为 2000 m，后方 80 个 block，比基准多 78 个（1950 m）。
- 固定 `Distance=800`：设置为 800 m，后方 32 个 block，比基准多 30 个（750 m）。
- 场景关闭、BveEX 扩展列表禁用及正常退出后，`BackDrawDistance` 均恢复为 50；禁用时后方范围回到基准。
- v1.1.0 的游戏内菜单：中文 BVE 下出现“后方景物距离设置...”入口；通过该入口打开设置窗口，选择固定 800 m 并确认后，日志依次记录 `Saved settings`、`In-game settings applied`、`Applied BackDrawDistance: 2000 -> 800 m`，加载 block 范围变为 `[715, 828)`；退出后恢复 50。中文、日文、英文三种窗口的布局与选项切换也已单独检查。

验证依据是 BVE 运行时的 `DrawDistanceManager` 与 `StructureDrawer` 状态（实际用于决定绘制范围），不是像素级截图比较。没有单独验证回看/侧看时 `FacingDirection` 为 1/2 的运行时分支；这两个分支使用 BVE 自身的朝向换算，插件只提供偏好值，`DrawDistanceManager.cs` 文档与 IL 已核对。

**未覆盖**：BVE5 未验证。BVE5 是 32 位进程，需要 BveEX 的 BVE5 支持，且同一个 `Extensions` 目录内的扩展必须兼容 32 位环境；仅 x64 的扩展可能在 BVE5 加载阶段直接失败。本插件为 AnyCPU、使用 BveTypes 5.8/6.0 共有的 API，但请在干净的 BVE5 + BveEX 环境中验证。

## 6. 参考链接

- BveEX Wiki クイックスタート：<https://bveex.okaoka-depot.com/wiki/quickstart>
- BveEX BVE5 支持说明：<https://bveex.okaoka-depot.com/download/bve5support/>
- BveEX 仓库：<https://github.com/automatic9045/BveEX>
  - 本次核对 commit：`5174523b30dfa0f5d03b746d3b79c3109ea68157`
  - `Libs/BveTypes/ClassWrappers/Public/DrawDistanceManager.cs`
  - `Libs/BveTypes/ClassWrappers/Public/StructureDrawer.cs`
  - `Libs/BveTypes/ClassWrappers/Public/ObjectDrawer.cs`
  - `Extensions/BveEx.CoreExtensions/TrainDrawPatch/TrainDrawPatch.cs`
- BveExCsTemplate（扩展/插件工程模板）：<https://github.com/stop-pattern/BveExCsTemplate>
- openBVE 路线格式速查（`Options.ObjectVisibility`）：<https://openbve-project.net/documentation_hugo/zh_cn/routes/rw_quick.html>
- OpenBVE 源码：<https://github.com/leezer3/OpenBVE>（本次核对 commit `9455637f2692028d27f6015ac4ed7d453dd80547`，2026-12-21）
  - `source/OpenBveApi/Routes/ObjectDisposalMode.cs`
  - `source/LibRender2/BaseRenderer.cs`
  - `source/Plugins/Route.CsvRw/CsvRwRouteParser.PreprocessOptions.cs`
- BveTs6 的 `BackDrawDistance` 说明（Like A Lake 开发日志 #17）：<https://bvets.like-a-lake.com/dn-17/>

# BveEx.RearDrawDistance

**Authors / 作者 / 著者:** [CRH1A-A-1186](https://github.com/CRH1A-A-1186) · [DeepSeek](https://github.com/deepseek-ai) (AI collaboration)

[简体中文](#zh) · [日本語](#ja) · [English](#en)

BveEX extension that extends the distance to load and draw scenery (structures) behind the train, approximating openBVE's `Options.ObjectVisibility = 1`.

---

<a id="zh"></a>
## 简体中文

**作者：** [CRH1A-A-1186](https://github.com/CRH1A-A-1186)、[DeepSeek](https://github.com/deepseek-ai)（AI 协作）

一个 BveEX 扩展插件：**延长 BVE 在列车后方加载、绘制景物（ストラクチャー）的距离**，效果接近 openBVE 的 `Options.ObjectVisibility = 1`。插件只使用 BveEX / BveTypes 公开 API，不改 BVE、BveEX、场景、车辆或地图文件，也没有 Harmony 补丁。

### 验证摘要（BVE6）

验证版本：BVE Trainsim 6 `6.0.7554.619`、BveEX `2.1.51225.1`（BveEx.PluginHost `2.0.50204.1`）。以下为前方 `DrawDistance=2000`、原始 `BackDrawDistance=50` 时的结果；BVE 按 25 m 分块，后方可加载块数为 `ceil(后方距离 / 25)`。

| 用例 | 后方距离 | 前 / 后绘制距离 | 向后的 25 m block 数 |
| --- | ---: | ---: | ---: |
| 禁用插件（基准） | 50 m | 2000 / 50 m | 2 |
| 默认：跟随 DrawDistance | 2000 m | 2000 / 2000 m | 80 |
| 固定 800 m | 800 m | 2000 / 800 m | 32 |

默认模式把后方可加载块数从 2 个增加到 80 个，相当于多覆盖 **1950 m 的后方景物**。验证读取的是 BVE 运行时用于确定绘制范围的 `DrawDistanceManager` / `StructureDrawer` 状态，不是像素级截图对比。

正常退出后，`BackDrawDistance` 恢复为 `50`；通过 BveEX 扩展列表禁用插件时，加载范围回到基准。

### 原理

- openBVE 的 `Options.ObjectVisibility = 1` 对应 `ObjectDisposalMode.Accurate`：静态对象要等最远顶点被摄像机越过后才消失，而不是按固定的后方距离提前卸载；它仍受摄像机视距约束。
- BVE 的对应设置是 `Preferences.BackDrawDistance`（默认 50 m）。向前看时，`DrawDistanceManager` 令 `FrontDrawDistance = DrawDistance`、`BackDrawDistance = Preferences.BackDrawDistance`；向后看时两者角色互换。`StructureDrawer` 再按 25 m 一个 block 计算加载范围。
- 插件在场景运行时通过 `BveHacker.Preferences` 写入该设置；BVE 的 setter 会触发自己的 `DrawDistanceChanged` 更新链，因此无需直接改内部字段或打补丁。
- 关闭场景、禁用扩展或退出时恢复原值，不会把扩展值持久化到 `BveTs6.Preferences.xml`。

更详细的源码和 API 调研见 [docs/RESEARCH.md](docs/RESEARCH.md)。

### 安装

1. 安装 BVE6 与 BveEX 2.x。
2. 关闭 BVE。
3. 将 [dist/BveEx.RearDrawDistance.dll](dist/BveEx.RearDrawDistance.dll) 和 [dist/BveEx.RearDrawDistance.ini](dist/BveEx.RearDrawDistance.ini) 复制到 BveEX 安装目录下的 `Extensions` 文件夹（即 `BveEx.dll` 所在目录旁的 `Extensions`；以实际安装位置为准）。
4. 启动 BVE 并载入任意场景。BveEX 会自动发现该扩展，无需修改场景或车辆。
5. 生效时同目录日志 `BveEx.RearDrawDistance.log` 会出现 `Applied BackDrawDistance: ...`。

发布包可从 [Releases](https://github.com/CRH1A-A-1186/BveEx.RearDrawDistance/releases) 下载，或使用仓库内的 [release/BveEx.RearDrawDistance-v1.1.0.zip](release/BveEx.RearDrawDistance-v1.1.0.zip)。

### 在 BVE 内调整

不需要手动改 INI：在 BVE 中打开右键菜单，选择 **“后方景物距离设置...”**，即可在窗口里调整：

- 启用/停用本扩展。
- 选择 **跟随前方绘制距离（推荐）**，或选择 **固定距离** 并输入 25–100000 m。
- 点击 **确定** 后立即生效，并自动保存到 `BveEx.RearDrawDistance.ini`，下次启动继续使用。

窗口和菜单文字跟随 BVE 的 Language 设置（简体中文 / 日本語 / English；其他语言使用英文）。如果右键菜单里没有看到这一项，请确认 BveEX 的 `BveEx.CoreExtensions` 扩展处于启用状态；此时仍可编辑 INI 作为后备方式。

### 配置

编辑同目录的 `BveEx.RearDrawDistance.ini`，重启 BVE 生效：

```ini
Enabled=true
Distance=0
Diagnostic=false
```

| 键 | 默认 | 说明 |
| --- | --- | --- |
| `Enabled` | `true` | `false` 时保持 BVE 原有行为。 |
| `Distance` | `0` | `0`：跟随当前 `DrawDistance`（推荐，最接近“后方与前方同样可见”，也跟随地图的 `DrawDistance.Change` 和玩家设置）。`N > 0`：固定后方 N 米；可大于前方距离，上限 100000。 |
| `Diagnostic` | `false` | `true` 时把前后绘制距离、朝向和实际加载的 block 范围写入日志；只在状态变化时记录。 |

- **推荐先用默认 `Distance=0`**：前方能画多远，后方就加载多远；降低游戏内描画距离时后方也会收窄。
- 只解决“长条景物通过车头后很快消失”：`Distance=600`～`800` 通常够用。
- 想回看更远：可设更大的固定值（如 `3000`）；每 25 m 约 1 个 block，距离越长，内存与帧时间开销越大。
- 不建议设到上限 100000；那会把沿途大量 block 纳入加载范围。
- 目标值不会小于原始 `BackDrawDistance`；地图若利用“通过后立即消失”做动画/遮挡，插件可能改变这类表现。

在 BVE 的“BveEX 版本信息・插件列表”中也可以临时启用/禁用本扩展。卸载时关闭 BVE，删除 `BveEx.RearDrawDistance.dll` 与 `BveEx.RearDrawDistance.ini` 即可；`LoadedExtensions.xml` 中残留的条目会被忽略。

### 构建

要求：可构建 `net48` 的 .NET SDK，以及 BVE6、BveEX 2.x（用于引用 `BveEx.PluginHost.dll`、`BveTypes.dll`、`Mackoy.XmlInterfaces.dll`）。

```powershell
.\build.ps1
.\build.ps1 -BveExDir '<BveEX directory>' -Bve6Dir '<BVE6 directory>'
.\build.ps1 -Install
```

`-Install` 会把 DLL 安装到 BveEX 的 `Extensions` 目录，并保留已有 INI（加 `-ResetIni` 则覆盖为默认值）。源码在 [src](src/)：`ExtensionMain.cs`、`Settings.cs`、`BveEx.RearDrawDistance.csproj`。

### 兼容性与注意事项

- **BVE6**：已实测（见上）。
- **BVE5**：v1.1.0 未实测。BVE5 是 32 位进程，需要 BveEX 的 BVE5 支持，并要求同一个 `Extensions` 目录中的扩展均能用于 32 位环境；仅 x64 的扩展可能导致 BVE5 在加载阶段失败。本插件为 AnyCPU、只使用 BveTypes 5.8/6.0 共有的 API，但请在干净的 BVE5 + BveEX 环境中自行验证。
- 插件是全局扩展，启用后对所有场景生效；不需要为每条线路单独配置。
- 更长的后方距离会增加加载块数、内存占用和帧时间，请按机器性能选择 `Distance`。
- 仅适用于安装了 BveEX 的 BVE5/6；不影响 openBVE，也不支持没有 BveEX 的 BVE。

### 更多文档

- [docs/RESEARCH.md](docs/RESEARCH.md)：BveEX SDK / BVE / openBVE 调研、源码依据、验证记录
- [LICENSE](LICENSE)：MIT

参考：[BveEX Wiki Quickstart](https://bveex.okaoka-depot.com/wiki/quickstart)、[BveEX GitHub](https://github.com/automatic9045/BveEX)、[openBVE `ObjectDisposalMode`](https://github.com/leezer3/OpenBVE/blob/master/source/OpenBveApi/Routes/ObjectDisposalMode.cs)、[openBVE 路线格式速查](https://openbve-project.net/documentation_hugo/zh_cn/routes/rw_quick.html)。

---

<a id="ja"></a>
## 日本語

**著者：** [CRH1A-A-1186](https://github.com/CRH1A-A-1186)、[DeepSeek](https://github.com/deepseek-ai)（AI 協力）

BVE の列車後方にある景物（ストラクチャー）を読み込み・描画する距離を延長する BveEX 拡張プラグインです。openBVE の `Options.ObjectVisibility = 1` に近い挙動を目指します。BveEX / BveTypes の公開 API のみを使用し、BVE 本体・BveEX・シナリオ・車両・マップは変更しません。Harmony パッチもありません。

### 検証概要（BVE6）

検証バージョン：BVE Trainsim 6 `6.0.7554.619`、BveEX `2.1.51225.1`（BveEx.PluginHost `2.0.50204.1`）。前方 `DrawDistance=2000`、元の `BackDrawDistance=50` の条件での結果です。BVE は 25 m 単位でブロックを扱い、後方の読み込みブロック数は `ceil(後方距離 / 25)` です。

| ケース | 後方距離 | 前 / 後の描画距離 | 後方の 25 m ブロック数 |
| --- | ---: | ---: | ---: |
| プラグイン無効（基準） | 50 m | 2000 / 50 m | 2 |
| 既定：DrawDistance に追従 | 2000 m | 2000 / 2000 m | 80 |
| 固定 800 m | 800 m | 2000 / 800 m | 32 |

既定モードでは、後方の読み込みブロック数が 2 から 80 に増え、**1950 m 分** 後方の景物をより広くカバーします。検証は BVE の実行時に描画範囲を決める `DrawDistanceManager` / `StructureDrawer` の状態を読み取ったもので、ピクセル単位のスクリーンショット比較ではありません。

通常終了後、`BackDrawDistance` は `50` に戻ります。BveEX の拡張一覧からプラグインを無効にした場合も、読み込み範囲は基準に戻ります。

### 仕組み

- openBVE の `Options.ObjectVisibility = 1` は `ObjectDisposalMode.Accurate` に対応します。静的なオブジェクトは、最も遠い頂点がカメラを越えてから消える方式で、固定の後方距離で先に破棄されません。ただしカメラの視距の制限は残ります。
- BVE 側の対応設定は `Preferences.BackDrawDistance`（既定 50 m）です。前方を向いているとき、`DrawDistanceManager` は `FrontDrawDistance = DrawDistance`、`BackDrawDistance = Preferences.BackDrawDistance` とし、後方を向くと両者の役割が入れ替わります。`StructureDrawer` はこれを 25 m 単位のブロック範囲に変換します。
- プラグインは走行中に `BveHacker.Preferences` からこの設定を書き込みます。BVE の setter が `DrawDistanceChanged` を発火し、`DrawDistanceManager` とブロック範囲が更新されるため、内部フィールドの直接書き換えやパッチは不要です。
- シナリオ終了・無効化・BVE 終了時に元の値へ戻し、`BveTs6.Preferences.xml` に拡張後の値を永続化しません。

詳しいソース・API 調査は [docs/RESEARCH.md](docs/RESEARCH.md) を参照してください。

### インストール

1. BVE6 と BveEX 2.x をインストールします。
2. BVE を終了します。
3. [dist/BveEx.RearDrawDistance.dll](dist/BveEx.RearDrawDistance.dll) と [dist/BveEx.RearDrawDistance.ini](dist/BveEx.RearDrawDistance.ini) を、BveEX インストール先の `Extensions` フォルダ（`BveEx.dll` と同じ階層にある `Extensions`。実際の配置先に合わせてください）へコピーします。
4. BVE を起動し、任意のシナリオを読み込みます。BveEX が拡張機能を自動的に認識するため、シナリオや車両の変更は不要です。
5. 有効になると、同じフォルダの `BveEx.RearDrawDistance.log` に `Applied BackDrawDistance: ...` が記録されます。

配布パッケージは [Releases](https://github.com/CRH1A-A-1186/BveEx.RearDrawDistance/releases)、またはリポジトリ内の [release/BveEx.RearDrawDistance-v1.1.0.zip](release/BveEx.RearDrawDistance-v1.1.0.zip) から入手できます。

### BVE 内での調整

INI を手で編集する必要はありません。BVE の右クリックメニューから **「後方景物距離の設定...」** を選ぶと、ウィンドウ内で次の設定を変更できます。

- この拡張機能の有効 / 無効。
- **前方の描画距離に追従（推奨）**、または **固定距離**（25～100000 m）を選択。
- **OK** を押すとすぐに反映され、`BveEx.RearDrawDistance.ini` に自動保存されます。次回起動時も引き継がれます。

メニューとウィンドウの言語は BVE の Language 設定に従います（简体中文 / 日本語 / English、その他は英語）。右クリックメニューに項目が見つからない場合は、BveEX の `BveEx.CoreExtensions` 拡張が有効か確認してください。その場合でも INI 編集は引き続き使えます。

### 設定

同じフォルダの `BveEx.RearDrawDistance.ini` を編集し、BVE を再起動します。

```ini
Enabled=true
Distance=0
Diagnostic=false
```

| キー | 既定値 | 説明 |
| --- | --- | --- |
| `Enabled` | `true` | `false` の場合は BVE 本来の動作のままにします。 |
| `Distance` | `0` | `0`：現在の `DrawDistance` に追従（推奨。前方と同じだけ後方も見えるようになり、マップの `DrawDistance.Change` やゲーム内設定にも追従）。`N > 0`：後方 N m に固定。前方より大きく設定可能で、上限は 100000。 |
| `Diagnostic` | `false` | `true` で前後の描画距離・向き・実際に読み込まれたブロック範囲をログへ記録。状態が変わったときだけ出力します。 |

- **まずは既定の `Distance=0` を推奨**：前方の描画距離に合わせて後方も読み込みます。ゲーム内の描画距離を下げれば後方も縮みます。
- 長い構造物が車頭を過ぎた直後に消える問題だけを抑えたい場合は、`Distance=600`～`800` 程度で十分なことが多いです。
- 後方を遠くまで見たい場合は、`3000` などの固定値も選べます。25 m ごとに約 1 ブロックを読み込むため、距離を伸ばすほどメモリとフレーム時間の負担が増えます。
- 上限の `100000` は非推奨です。路線に沿う多数のブロックが読み込み対象になります。
- 目標値は元の `BackDrawDistance` より小さくしません。マップが「通過後にすぐ消す」挙動を演出に使っている場合、見え方が変わる可能性があります。

BVE の「BveEX バージョン情報・プラグイン一覧」からも一時的に有効/無効を切り替えられます。アンインストールは BVE 終了後に `BveEx.RearDrawDistance.dll` と `BveEx.RearDrawDistance.ini` を削除します。`LoadedExtensions.xml` に残った項目は無視されます。

### ビルド

必要なもの：`net48` をビルドできる .NET SDK、BVE6、BveEX 2.x（`BveEx.PluginHost.dll`、`BveTypes.dll`、`Mackoy.XmlInterfaces.dll` の参照用）。

```powershell
.\build.ps1
.\build.ps1 -BveExDir '<BveEX directory>' -Bve6Dir '<BVE6 directory>'
.\build.ps1 -Install
```

`-Install` は BveEX の `Extensions` フォルダへ DLL をインストールし、既存の INI を保持します（`-ResetIni` で既定値に上書き）。ソースは [src](src/) にあります：`ExtensionMain.cs`、`Settings.cs`、`BveEx.RearDrawDistance.csproj`。

### 互換性と注意事項

- **BVE6**：検証済み（上記）。
- **BVE5**：v1.1.0 では未検証です。BVE5 は 32 ビットプロセスであり、BveEX の BVE5 対応と、同じ `Extensions` フォルダ内の拡張機能が 32 ビット環境で動くことが必要です。x64 専用の拡張機能が混在すると、BVE5 が拡張機能を読み込む前に失敗することがあります。本プラグインは AnyCPU で、BveTypes 5.8/6.0 に共通する API のみを使っていますが、クリーンな BVE5 + BveEX 環境で確認してください。
- プラグインは拡張機能（Extension）であり、有効な間はすべてのシナリオに適用されます。路線ごとの設定は不要です。
- 後方距離を伸ばすと読み込みブロック数・メモリ・フレーム時間が増えるため、マシン性能に合わせて `Distance` を選んでください。
- BveEX を導入した BVE5/6 向けです。openBVE には影響せず、BveEX のない BVE では動作しません。

### ドキュメント

- [docs/RESEARCH.md](docs/RESEARCH.md)：BveEX SDK / BVE / openBVE の調査、ソース根拠、検証記録
- [LICENSE](LICENSE)：MIT

参考：[BveEX Wiki クイックスタート](https://bveex.okaoka-depot.com/wiki/quickstart)、[BveEX GitHub](https://github.com/automatic9045/BveEX)、[openBVE `ObjectDisposalMode`](https://github.com/leezer3/OpenBVE/blob/master/source/OpenBveApi/Routes/ObjectDisposalMode.cs)、[openBVE 路線フォーマット早見表](https://openbve-project.net/documentation_hugo/zh_cn/routes/rw_quick.html)。

---

<a id="en"></a>
## English

**Authors:** [CRH1A-A-1186](https://github.com/CRH1A-A-1186), [DeepSeek](https://github.com/deepseek-ai) (AI collaboration)

A BveEX extension plugin that extends the distance at which BVE loads and draws scenery (structures) behind the train, approximating openBVE's `Options.ObjectVisibility = 1`. It uses only public BveEX / BveTypes APIs, does not modify BVE, BveEX, scenarios, vehicles or maps, and uses no Harmony patches.

### Verification summary (BVE6)

Verified versions: BVE Trainsim 6 `6.0.7554.619`, BveEX `2.1.51225.1` (BveEx.PluginHost `2.0.50204.1`). Results below use forward `DrawDistance=2000` and the original `BackDrawDistance=50`. BVE uses 25 m blocks; the number of rear blocks loaded is `ceil(rear distance / 25)`.

| Case | Rear distance | Front / rear draw distance | Rear 25 m blocks |
| --- | ---: | ---: | ---: |
| Extension disabled (baseline) | 50 m | 2000 / 50 m | 2 |
| Default: follow DrawDistance | 2000 m | 2000 / 2000 m | 80 |
| Fixed 800 m | 800 m | 2000 / 800 m | 32 |

The default mode increases the number of rear blocks from 2 to 80, covering **1950 m more rear scenery**. Verification read the runtime `DrawDistanceManager` / `StructureDrawer` state BVE uses to determine the draw range; it was not a pixel-level screenshot comparison.

After a normal exit, `BackDrawDistance` is restored to `50`. When the extension is disabled through the BveEX extension list, the block range returns to the baseline.

### How it works

- openBVE's `Options.ObjectVisibility = 1` maps to `ObjectDisposalMode.Accurate`: a static object is removed only after its furthest vertex has passed the camera, rather than being culled at a fixed rear distance. It is still limited by the camera viewing distance.
- BVE's corresponding setting is `Preferences.BackDrawDistance` (default 50 m). When facing forward, `DrawDistanceManager` uses `FrontDrawDistance = DrawDistance` and `BackDrawDistance = Preferences.BackDrawDistance`; when facing backward, the roles swap. `StructureDrawer` turns these distances into a range of 25 m blocks.
- While a scenario is running, the plugin writes this setting through `BveHacker.Preferences`. The setter raises BVE's own `DrawDistanceChanged` chain, so no private fields or patches are needed.
- The original value is restored when the scenario closes, the extension is disabled, or the process exits, so the extended value is not persisted to `BveTs6.Preferences.xml`.

See [docs/RESEARCH.md](docs/RESEARCH.md) for the detailed source and API research.

### Installation

1. Install BVE6 and BveEX 2.x.
2. Close BVE.
3. Copy [dist/BveEx.RearDrawDistance.dll](dist/BveEx.RearDrawDistance.dll) and [dist/BveEx.RearDrawDistance.ini](dist/BveEx.RearDrawDistance.ini) into the `Extensions` folder of your BveEX installation (the `Extensions` folder next to `BveEx.dll`; adjust to your actual installation).
4. Start BVE and load any scenario. BveEX discovers the extension automatically; no scenario or vehicle changes are required.
5. When active, `Applied BackDrawDistance: ...` appears in `BveEx.RearDrawDistance.log` in the same folder.

Release packages are available under [Releases](https://github.com/CRH1A-A-1186/BveEx.RearDrawDistance/releases) or as [release/BveEx.RearDrawDistance-v1.1.0.zip](release/BveEx.RearDrawDistance-v1.1.0.zip) in this repository.

### Adjusting inside BVE

You do not need to edit the INI by hand. Open BVE's right-click menu and choose **“Rear Scenery Distance Settings...”** to adjust the extension from a window:

- Enable or disable this extension.
- Choose **Follow the forward draw distance (recommended)**, or **Fixed distance** with a value from 25 to 100000 m.
- Click **OK** to apply immediately. The values are saved to `BveEx.RearDrawDistance.ini` automatically and restored on the next launch.

The menu and window follow BVE's Language setting (简体中文 / 日本語 / English; other languages fall back to English). If the item does not appear, make sure BveEX's `BveEx.CoreExtensions` extension is enabled; editing the INI still works as a fallback.

### Configuration

Edit `BveEx.RearDrawDistance.ini` in the same folder and restart BVE:

```ini
Enabled=true
Distance=0
Diagnostic=false
```

| Key | Default | Description |
| --- | --- | --- |
| `Enabled` | `true` | When `false`, BVE keeps its original behaviour. |
| `Distance` | `0` | `0`: follow the current `DrawDistance` (recommended; rear becomes as visible as front, and it follows the map's `DrawDistance.Change` and in-game settings). `N > 0`: fixed rear distance in metres; may exceed the front distance, capped at 100000. |
| `Diagnostic` | `false` | When `true`, logs the front/rear draw distances, facing direction and actually loaded block range; only on state changes. |

- **Try the default `Distance=0` first**: load behind the train as far as the front draw distance. If the in-game draw distance decreases, the rear range narrows too.
- If you only want to stop long structures from vanishing just after passing the cab, `Distance=600`–`800` is often enough.
- To see farther back, use a larger fixed value (e.g. `3000`). Each 25 m adds about one block; longer distances cost more memory and frame time.
- Avoid the 100000 upper limit; it can bring a large part of the route into the loaded range.
- The target never goes below the original `BackDrawDistance`. Routes that intentionally rely on "vanish once passed" animation/occlusion may look different with the plugin enabled.

The extension can also be enabled/disabled temporarily from BVE's BveEX version/extension list. To uninstall, close BVE and delete `BveEx.RearDrawDistance.dll` and `BveEx.RearDrawDistance.ini`; a leftover entry in `LoadedExtensions.xml` is ignored.

### Building

Requirements: a .NET SDK able to build `net48`, BVE6, and BveEX 2.x (for `BveEx.PluginHost.dll`, `BveTypes.dll`, and `Mackoy.XmlInterfaces.dll` references).

```powershell
.\build.ps1
.\build.ps1 -BveExDir '<BveEX directory>' -Bve6Dir '<BVE6 directory>'
.\build.ps1 -Install
```

`-Install` installs the DLL into BveEX's `Extensions` folder and keeps an existing INI (use `-ResetIni` to overwrite it with defaults). Source files are in [src](src/): `ExtensionMain.cs`, `Settings.cs`, and `BveEx.RearDrawDistance.csproj`.

### Compatibility and notes

- **BVE6**: verified (see above).
- **BVE5**: not verified for v1.1.0. BVE5 is a 32-bit process and requires BveEX's BVE5 support as well as extensions in the same `Extensions` folder that work in a 32-bit environment; x64-only extensions can make BVE5 fail during startup. This plugin is AnyCPU and uses only APIs common to BveTypes 5.8/6.0, but please validate it in a clean BVE5 + BveEX setup.
- The plugin is a global extension and applies to every scenario while enabled; no per-route configuration is needed.
- Extending the rear range increases loaded blocks, memory use and frame time; choose `Distance` according to your machine.
- For BVE5/6 with BveEX. It does not affect openBVE and does not work on BVE without BveEX.

### Documentation

- [docs/RESEARCH.md](docs/RESEARCH.md): BveEX SDK / BVE / openBVE research, source references, verification records
- [LICENSE](LICENSE): MIT

References: [BveEX Wiki Quickstart](https://bveex.okaoka-depot.com/wiki/quickstart), [BveEX on GitHub](https://github.com/automatic9045/BveEX), [openBVE `ObjectDisposalMode`](https://github.com/leezer3/OpenBVE/blob/master/source/OpenBveApi/Routes/ObjectDisposalMode.cs), [openBVE route format quick reference](https://openbve-project.net/documentation_hugo/zh_cn/routes/rw_quick.html).

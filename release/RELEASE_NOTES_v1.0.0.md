# BveEx.RearDrawDistance v1.0.0

**Authors / 作者 / 著者:** [CRH1A-A-1186](https://github.com/CRH1A-A-1186) · [DeepSeek](https://github.com/deepseek-ai) (AI collaboration)

[简体中文](#zh) · [日本語](#ja) · [English](#en)

---

<a id="zh"></a>
## 简体中文

一个 BveEX 扩展插件：延长 BVE 在列车后方加载、绘制景物（ストラクチャー）的距离，效果接近 openBVE 的 `Options.ObjectVisibility = 1`。

### 功能

- 扩展（Extension）形式，放入 BveEX 的 `Extensions` 目录即可全局生效，无需修改场景、车辆或地图。
- 默认 `Distance=0`：跟随当前 `DrawDistance`，把后方距离提升到与前方相同；也可设固定距离。
- 只改运行时偏好，关闭场景 / 禁用 / 退出时恢复原始 `BackDrawDistance`，不会把扩展值写入 `BveTs6.Preferences.xml`。
- 支持 BveEX 扩展列表开关、INI 的 `Enabled`、可选诊断日志。
- 仅使用 BveEX / BveTypes 公开 API，无 Harmony 补丁，无 BVE 本体修改。

### 安装

1. 关闭 BVE。
2. 将 `BveEx.RearDrawDistance.dll` 和 `BveEx.RearDrawDistance.ini` 复制到 BveEX 的 `Extensions` 目录（`BveEx.dll` 旁的 `Extensions`，以实际安装位置为准）。
3. 启动 BVE；日志写入同目录的 `BveEx.RearDrawDistance.log`。

### 验证摘要（BVE6）

验证版本：BVE6 `6.0.7554.619`、BveEX `2.1.51225.1`；前方 `DrawDistance=2000`，原始 `BackDrawDistance=50`。

| 用例 | 后方距离 | 前 / 后绘制距离 | 向后的 25 m block 数 |
| --- | ---: | ---: | ---: |
| 禁用（基准） | 50 m | 2000 / 50 m | 2 |
| 默认跟随 `DrawDistance` | 2000 m | 2000 / 2000 m | 80 |
| 固定 `Distance=800` | 800 m | 2000 / 800 m | 32 |

默认模式把后方可加载块数从 2 个增加到 80 个，相当于多覆盖 1950 m 后方景物。正常退出后 `BackDrawDistance` 恢复为 50。完整说明与调研见仓库的 `README.md`、`docs/RESEARCH.md`。

### 兼容性与限制

- BVE6：已实测。
- BVE5：v1.0.0 未实测。BVE5 是 32 位进程，需要 BveEX 的 BVE5 支持，且同一 `Extensions` 目录中的扩展均需兼容 32 位环境。本插件为 AnyCPU，使用 BveTypes 5.8/6.0 共有的 API，请在干净的 BVE5 + BveEX 环境中验证。
- 更长的后方距离会增加加载块数、内存与帧时间；建议先用默认 `Distance=0` 或 600～800 m。

---

<a id="ja"></a>
## 日本語

BVE の列車後方にある景物（ストラクチャー）を読み込み・描画する距離を延長する BveEX 拡張プラグインです。openBVE の `Options.ObjectVisibility = 1` に近い挙動を目指します。

### 機能

- 拡張機能（Extension）として BveEX の `Extensions` フォルダに置くだけで、すべてのシナリオに適用されます。シナリオ・車両・マップの変更は不要です。
- 既定の `Distance=0` は現在の `DrawDistance` に追従し、後方距離を前方と同じにします。固定距離も指定可能です。
- 実行時のみ設定を変更し、シナリオ終了・無効化・終了時に元の `BackDrawDistance` へ戻します。`BveTs6.Preferences.xml` に拡張後の値を書き込みません。
- BveEX の拡張一覧、INI の `Enabled`、任意の診断ログに対応。
- BveEX / BveTypes の公開 API のみを使用。Harmony パッチや BVE 本体の改造はありません。

### インストール

1. BVE を終了します。
2. `BveEx.RearDrawDistance.dll` と `BveEx.RearDrawDistance.ini` を BveEX の `Extensions` フォルダ（`BveEx.dll` と同じ階層にある `Extensions`。実際の配置先に合わせてください）へコピーします。
3. BVE を起動します。ログは同じフォルダの `BveEx.RearDrawDistance.log` に出力されます。

### 検証概要（BVE6）

検証バージョン：BVE6 `6.0.7554.619`、BveEX `2.1.51225.1`。前方 `DrawDistance=2000`、元の `BackDrawDistance=50`。

| ケース | 後方距離 | 前 / 後の描画距離 | 後方の 25 m ブロック数 |
| --- | ---: | ---: | ---: |
| 無効（基準） | 50 m | 2000 / 50 m | 2 |
| 既定：`DrawDistance` に追従 | 2000 m | 2000 / 2000 m | 80 |
| 固定 `Distance=800` | 800 m | 2000 / 800 m | 32 |

既定モードでは後方の読み込みブロック数が 2 から 80 に増え、1950 m 分多くの後方景物をカバーします。通常終了後、`BackDrawDistance` は 50 に戻ります。詳細はリポジトリの `README.md`、`docs/RESEARCH.md` を参照してください。

### 互換性と制限

- BVE6：検証済み。
- BVE5：v1.0.0 では未検証。BVE5 は 32 ビットプロセスであり、BveEX の BVE5 対応と、同じ `Extensions` フォルダ内の拡張機能が 32 ビット環境で動くことが必要です。本プラグインは AnyCPU で BveTypes 5.8/6.0 共通の API を使いますが、クリーンな BVE5 + BveEX 環境で確認してください。
- 後方距離を延ばすと読み込みブロック数・メモリ・フレーム時間が増えます。まずは既定の `Distance=0` か 600～800 m 程度を推奨します。

---

<a id="en"></a>
## English

A BveEX extension plugin that extends the distance at which BVE loads and draws scenery (structures) behind the train, approximating openBVE's `Options.ObjectVisibility = 1`.

### Features

- An Extension: install it in BveEX's `Extensions` folder and it applies to every scenario. No scenario, vehicle or map changes.
- Default `Distance=0` follows the current `DrawDistance`, making the rear range equal to the front range. A fixed distance is also available.
- Modifies the preference at runtime only and restores the original `BackDrawDistance` when the scenario closes, the extension is disabled, or the process exits. The extended value is not written to `BveTs6.Preferences.xml`.
- Works with BveEX's extension list, the INI `Enabled` key, and an optional diagnostic log.
- Uses only public BveEX / BveTypes APIs; no Harmony patches or BVE binary changes.

### Installation

1. Close BVE.
2. Copy `BveEx.RearDrawDistance.dll` and `BveEx.RearDrawDistance.ini` into BveEX's `Extensions` folder (the `Extensions` folder next to `BveEx.dll`; adjust to your installation).
3. Start BVE. The log is written to `BveEx.RearDrawDistance.log` in the same folder.

### Verification summary (BVE6)

Verified versions: BVE6 `6.0.7554.619`, BveEX `2.1.51225.1`, with forward `DrawDistance=2000` and the original `BackDrawDistance=50`.

| Case | Rear distance | Front / rear draw distance | Rear 25 m blocks |
| --- | ---: | ---: | ---: |
| Disabled (baseline) | 50 m | 2000 / 50 m | 2 |
| Default: follow `DrawDistance` | 2000 m | 2000 / 2000 m | 80 |
| Fixed `Distance=800` | 800 m | 2000 / 800 m | 32 |

The default mode raises the rear block count from 2 to 80, covering 1950 m more rear scenery. On normal exit, `BackDrawDistance` is restored to 50. See `README.md` and `docs/RESEARCH.md` in the repository for details.

### Compatibility and limitations

- BVE6: verified.
- BVE5: not verified for v1.0.0. BVE5 is a 32-bit process and requires BveEX's BVE5 support, and every extension in the same `Extensions` folder must work in a 32-bit environment. This plugin is AnyCPU and uses APIs common to BveTypes 5.8/6.0, but validate it in a clean BVE5 + BveEX setup.
- A longer rear range increases loaded blocks, memory use and frame time. Start with the default `Distance=0` or a value around 600–800 m.

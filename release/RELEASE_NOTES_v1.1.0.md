# BveEx.RearDrawDistance v1.1.0

**Authors / 作者 / 著者:** [CRH1A-A-1186](https://github.com/CRH1A-A-1186) · [DeepSeek](https://github.com/deepseek-ai) (AI collaboration)

[简体中文](#zh) · [日本語](#ja) · [English](#en)

---

<a id="zh"></a>
## 简体中文

### 新增：在 BVE 内直接调整

不必再手动编辑 INI。在 BVE 的右键菜单中选择 **“后方景物距离设置...”**，可在窗口中：

- 启用或停用本扩展；
- 选择“跟随前方绘制距离（推荐）”或“固定距离（25–100000 m）”；
- 点击“确定”立即生效，并自动保存到 `BveEx.RearDrawDistance.ini`。

窗口和菜单文字跟随 BVE 的 Language 设置（简体中文 / 日本語 / English；其他语言使用英文）。如果右键菜单中找不到该入口，请确认 BveEX 的 `BveEx.CoreExtensions` 已启用；此时仍可以编辑 INI 作为后备方式。

### 功能

- 延长 BVE 在列车后方加载、绘制景物（ストラクチャー）的距离，效果接近 openBVE 的 `Options.ObjectVisibility = 1`。
- 默认 `Distance=0` 跟随当前前方 `DrawDistance`；也可设固定距离。
- 只改运行时偏好；关闭场景、禁用或退出时恢复原始 `BackDrawDistance`，不会写入 `BveTs6.Preferences.xml`。
- 支持 BveEX 扩展列表开关、INI 配置和右键菜单设置。
- 仅使用 BveEX / BveTypes / CoreExtensions 公开 API；无 Harmony 补丁，无 BVE 本体修改。

### 安装

1. 关闭 BVE。
2. 将 `BveEx.RearDrawDistance.dll` 和 `BveEx.RearDrawDistance.ini` 复制到 BveEX 的 `Extensions` 目录（`BveEx.dll` 旁的 `Extensions`，以实际安装位置为准）。
3. 启动 BVE，右键打开设置窗口即可调整。

### 验证摘要

- BVE6 `6.0.7554.619`、BveEX `2.1.51225.1`：前方 `DrawDistance=2000`、原始 `BackDrawDistance=50` 时，默认模式将后方可加载块数从 2 个增加到 80 个（多覆盖 1950 m 后方景物）。
- 正常退出后 `BackDrawDistance` 恢复为 50；从右键菜单设置 `Distance=800` 后为 800 m / 32 个后方 block。
- 右键菜单项注册、中文/日文/英文设置窗口布局与 INI 保存逻辑已验证。

### 兼容性与限制

- BVE6：已实测。
- BVE5：v1.1.0 未实测。BVE5 是 32 位进程，需要 BveEX 的 BVE5 支持，且同一 `Extensions` 目录中的扩展均需兼容 32 位环境。
- 更长的后方距离会增加加载块数、内存与帧时间；建议先用默认 `Distance=0` 或 600–800 m。

---

<a id="ja"></a>
## 日本語

### 新機能：BVE 内で直接設定

INI を手で編集する必要はありません。BVE の右クリックメニューから **「後方景物距離の設定...」** を選ぶと、ウィンドウ内で次を変更できます。

- この拡張機能の有効 / 無効。
- 「前方の描画距離に追従（推奨）」または「固定距離（25～100000 m）」。
- 「OK」で即時反映し、`BveEx.RearDrawDistance.ini` に自動保存。

メニューとウィンドウの言語は BVE の Language 設定に従います（简体中文 / 日本語 / English、その他は英語）。右クリックメニューに項目がない場合は BveEX の `BveEx.CoreExtensions` が有効か確認してください。INI 編集も引き続き使えます。

### 機能

- 列車後方の景物（ストラクチャー）を読み込み・描画する距離を延長し、openBVE の `Options.ObjectVisibility = 1` に近い挙動を実現。
- 既定の `Distance=0` は前方 `DrawDistance` に追従。固定距離も指定可能。
- 実行時のみ設定を変更し、シナリオ終了・無効化・終了時に元の `BackDrawDistance` に復元。`BveTs6.Preferences.xml` には書き込みません。
- BveEX の拡張一覧、INI、右クリックメニューから設定可能。
- BveEX / BveTypes / CoreExtensions の公開 API のみを使用。Harmony パッチや BVE 本体の改造はありません。

### インストール

1. BVE を終了します。
2. `BveEx.RearDrawDistance.dll` と `BveEx.RearDrawDistance.ini` を BveEX の `Extensions` フォルダ（`BveEx.dll` と同じ階層の `Extensions`。実際の配置先に合わせてください）へコピーします。
3. BVE を起動し、右クリックメニューから設定を開きます。

### 検証概要

- BVE6 `6.0.7554.619`、BveEX `2.1.51225.1`：前方 `DrawDistance=2000`、元の `BackDrawDistance=50` で、既定モードは後方ブロック数を 2 から 80 に増加（後方 1950 m 分を追加）。
- 通常終了後、`BackDrawDistance` は 50 に復元。右クリックメニューから `Distance=800` を設定すると 800 m / 後方 32 ブロック。
- 右クリックメニュー登録、中国語・日本語・英語の設定ウィンドウ、INI 保存ロジックを検証済み。

### 互換性と制限

- BVE6：検証済み。
- BVE5：v1.1.0 では未検証。32 ビットプロセスであり、BveEX の BVE5 対応と 32 ビット互換の拡張環境が必要です。
- 後方距離を延ばすと読み込みブロック数・メモリ・フレーム時間が増えます。まずは既定の `Distance=0` か 600～800 m を推奨します。

---

<a id="en"></a>
## English

### New: configure directly inside BVE

No more manual INI editing. Choose **“Rear Scenery Distance Settings...”** from BVE's right-click menu to:

- enable or disable this extension;
- select “Follow the forward draw distance (recommended)” or “Fixed distance” (25–100000 m);
- click **OK** to apply immediately. The values are saved to `BveEx.RearDrawDistance.ini` automatically.

The menu and window follow BVE's Language setting (简体中文 / 日本語 / English; other languages fall back to English). If the item is missing, make sure BveEX's `BveEx.CoreExtensions` is enabled; editing the INI still works as a fallback.

### Features

- Extends the distance at which BVE loads and draws scenery (structures) behind the train, approximating openBVE's `Options.ObjectVisibility = 1`.
- Default `Distance=0` follows the forward `DrawDistance`; a fixed distance is also available.
- Changes the preference at runtime only and restores the original `BackDrawDistance` on scenario close, disable or exit; the extended value is not written to `BveTs6.Preferences.xml`.
- Can be configured from BveEX's extension list, the INI, or the in-game right-click menu.
- Uses only public BveEX / BveTypes / CoreExtensions APIs; no Harmony patches or BVE binary changes.

### Installation

1. Close BVE.
2. Copy `BveEx.RearDrawDistance.dll` and `BveEx.RearDrawDistance.ini` into BveEX's `Extensions` folder (the `Extensions` folder next to `BveEx.dll`; adjust to your installation).
3. Start BVE and open the settings from the right-click menu.

### Verification summary

- BVE6 `6.0.7554.619`, BveEX `2.1.51225.1`: with forward `DrawDistance=2000` and original `BackDrawDistance=50`, the default mode raises the rear block count from 2 to 80 (1950 m more rear scenery).
- On normal exit, `BackDrawDistance` is restored to 50. Setting `Distance=800` from the right-click menu gives 800 m / 32 rear blocks.
- Right-click menu registration, Chinese/Japanese/English dialog layouts and INI saving were verified.

### Compatibility and limitations

- BVE6: verified.
- BVE5: not verified for v1.1.0. BVE5 is a 32-bit process and requires BveEX's BVE5 support and a 32-bit-compatible extension environment.
- A longer rear range increases loaded blocks, memory use and frame time. Start with the default `Distance=0` or a value around 600–800 m.

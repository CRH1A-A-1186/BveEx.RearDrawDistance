using System;

namespace BveEx.RearDrawDistance
{
    /// <summary>
    /// Small localisation table for the in-game context menu and settings dialog.
    /// The language follows BVE's own Language preference; unsupported languages fall back to English.
    /// </summary>
    internal sealed class UiStrings
    {
        public string MenuSettings { get; private set; }
        public string FontFamily { get; private set; }
        public string DialogTitle { get; private set; }
        public string EnabledCheck { get; private set; }
        public string Follow { get; private set; }
        public string Fixed { get; private set; }
        public string Meters { get; private set; }
        public string CurrentFormat { get; private set; }
        public string CurrentUnavailable { get; private set; }
        public string Hint { get; private set; }
        public string Ok { get; private set; }
        public string Cancel { get; private set; }
        public string SaveFailedFormat { get; private set; }
        public string OpenFailedFormat { get; private set; }

        public static UiStrings ForBveLanguage(string language)
        {
            string lang = (language ?? string.Empty).Trim().ToLowerInvariant();

            if (lang.StartsWith("ja", StringComparison.Ordinal) || lang.Contains("japanese") || lang.Contains("日本語"))
            {
                return Japanese();
            }

            if (lang.StartsWith("zh", StringComparison.Ordinal) || lang.Contains("chinese") || lang.Contains("中文") || lang.Contains("汉语") || lang.Contains("漢語"))
            {
                return Chinese();
            }

            return English();
        }

        private static UiStrings Chinese()
        {
            return new UiStrings
            {
                MenuSettings = "后方景物距离设置...",
                FontFamily = "Microsoft YaHei UI",
                DialogTitle = "后方景物距离",
                EnabledCheck = "启用本扩展",
                Follow = "跟随前方绘制距离（推荐）",
                Fixed = "固定距离：",
                Meters = "m",
                CurrentFormat = "当前：前方 DrawDistance = {0} m，后方 BackDrawDistance = {1} m",
                CurrentUnavailable = "当前未载入场景；设置会在下一个场景生效。",
                Hint = "修改会立即生效并保存到 INI。目标距离不会小于 BVE 原始的 BackDrawDistance。",
                Ok = "确定",
                Cancel = "取消",
                SaveFailedFormat = "设置已在本次运行中应用，但写入 INI 失败：\n{0}",
                OpenFailedFormat = "无法打开设置窗口：\n{0}",
            };
        }

        private static UiStrings Japanese()
        {
            return new UiStrings
            {
                MenuSettings = "後方景物距離の設定...",
                FontFamily = "Yu Gothic UI",
                DialogTitle = "後方景物距離",
                EnabledCheck = "この拡張機能を有効にする",
                Follow = "前方の描画距離に追従（推奨）",
                Fixed = "固定距離：",
                Meters = "m",
                CurrentFormat = "現在：前方 DrawDistance = {0} m、後方 BackDrawDistance = {1} m",
                CurrentUnavailable = "現在、シナリオは読み込まれていません。設定は次のシナリオから反映されます。",
                Hint = "変更はすぐに反映され、INI に保存されます。目標距離は BVE 本来の BackDrawDistance より小さくなりません。",
                Ok = "OK",
                Cancel = "キャンセル",
                SaveFailedFormat = "設定は今回の起動に適用されましたが、INI への書き込みに失敗しました:\n{0}",
                OpenFailedFormat = "設定ウィンドウを開けませんでした:\n{0}",
            };
        }

        private static UiStrings English()
        {
            return new UiStrings
            {
                MenuSettings = "Rear Scenery Distance Settings...",
                FontFamily = "Segoe UI",
                DialogTitle = "Rear Scenery Distance",
                EnabledCheck = "Enable this extension",
                Follow = "Follow the forward draw distance (recommended)",
                Fixed = "Fixed distance:",
                Meters = "m",
                CurrentFormat = "Current: forward DrawDistance = {0} m, rear BackDrawDistance = {1} m",
                CurrentUnavailable = "No scenario is currently loaded. Settings will apply to the next scenario.",
                Hint = "Changes apply immediately and are saved to the INI. The target is never smaller than BVE's original BackDrawDistance.",
                Ok = "OK",
                Cancel = "Cancel",
                SaveFailedFormat = "Settings were applied for this session, but saving the INI failed:\n{0}",
                OpenFailedFormat = "Could not open the settings window:\n{0}",
            };
        }
    }
}

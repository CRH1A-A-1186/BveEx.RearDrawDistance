using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows.Forms;

using BveEx.Extensions.ContextMenuHacker;
using BveEx.PluginHost;
using BveEx.PluginHost.Plugins;
using BveEx.PluginHost.Plugins.Extensions;
using BveTypes.ClassWrappers;
using Mackoy.Bvets;

namespace BveEx.RearDrawDistance
{
    /// <summary>
    /// BveEX extension that extends the range in which BVE keeps scenery behind the train
    /// loaded/drawn, by driving BVE's own <see cref="Preferences.BackDrawDistance"/> setting.
    ///
    /// BVE computes the structure block range from DrawDistanceManager.FrontDrawDistance and
    /// DrawDistanceManager.BackDrawDistance. When the camera faces forward, the latter is
    /// taken from Preferences.BackDrawDistance (50 m by default). Setting it to the current
    /// front draw distance makes the rear range as long as the forward range, which is the
    /// closest BVE equivalent of openBVE's Options.ObjectVisibility = 1 ("track based").
    ///
    /// The preference is only changed while a scenario is running and the extension is
    /// enabled. It is restored on scenario close, on disable, and on Dispose, so the user's
    /// BveTs6.Preferences.xml is not permanently modified.
    /// </summary>
    [Plugin(PluginType.Extension)]
    [Togglable]
    public sealed class ExtensionMain : AssemblyPluginBase, IExtension, ITogglableExtension
    {
        private const string PluginVersion = "1.1.0";

        private readonly string _assemblyDirectory;
        private readonly string _settingsPath;
        private readonly string _logPath;
        private readonly Settings _settings;
        private readonly object _logSync = new object();
        private readonly HashSet<string> _loggedErrors = new HashSet<string>(StringComparer.Ordinal);

        private ToolStripMenuItem _settingsMenuItem;
        private bool _menuAttachFailedLogged;
        private string _menuLanguageApplied;
        private bool _isEnabled = true;
        private bool _hasOriginal;
        private int _originalBackDrawDistance;
        private bool _applied;
        private bool _disposed;
        private bool _scenarioSummaryLogged;
        private string _lastDiagnosticKey = string.Empty;

        public ExtensionMain(PluginBuilder builder)
            : base(builder)
        {
            _assemblyDirectory = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)
                ?? AppDomain.CurrentDomain.BaseDirectory;
            _settingsPath = Path.Combine(_assemblyDirectory, "BveEx.RearDrawDistance.ini");
            _logPath = Path.Combine(_assemblyDirectory, "BveEx.RearDrawDistance.log");

            RotateLogIfNeeded();
            Log("=== BveEx.RearDrawDistance " + PluginVersion + " ===");
            Log("Process: " + (Environment.Is64BitProcess ? "64-bit" : "32-bit") + ", directory: " + _assemblyDirectory);

            try
            {
                if (App.IsInitialized)
                {
                    Log("BVE " + App.Instance.BveVersion + ", BveEX " + App.Instance.BveExVersion);
                }
            }
            catch (Exception ex)
            {
                Log("Could not read BVE/BveEX version: " + ex.Message);
            }

            _settings = Settings.Load(_settingsPath);
            Log("Settings: Enabled=" + _settings.Enabled + ", Distance=" + _settings.Distance
                + ( _settings.Distance == 0 ? " (follow DrawDistance)" : " m (fixed)" )
                + ", Diagnostic=" + _settings.Diagnostic);
            foreach (string warning in _settings.Warnings)
            {
                Log("Settings warning: " + warning);
            }

            try
            {
                EnsureOriginalCaptured();
                BveHacker.ScenarioClosed += OnScenarioClosed;

                // Extensions are not available until every extension has been constructed;
                // wait for BveEX's "all loaded" notification before asking CoreExtensions
                // for the context-menu service.
                Extensions.AllExtensionsLoaded += OnAllExtensionsLoaded;
            }
            catch (Exception ex)
            {
                Log("Initialization warning: " + ex.Message);
            }
        }

        /// <inheritdoc />
        public bool IsEnabled
        {
            get { return _isEnabled; }
            set
            {
                if (_isEnabled == value)
                {
                    return;
                }

                _isEnabled = value;
                Log("Extension enabled state changed: " + (value ? "enabled" : "disabled") + ".");

                if (!value && !_disposed)
                {
                    try
                    {
                        RestoreIfNeeded("extension disabled");
                    }
                    catch (Exception ex)
                    {
                        LogThrottledError("restore on disable", ex);
                    }
                }
            }
        }

        /// <inheritdoc />
        public override void Tick(TimeSpan elapsed)
        {
            if (_disposed)
            {
                return;
            }

            try
            {
                UpdateMenuLanguage();
                TickCore();
            }
            catch (Exception ex)
            {
                LogThrottledError("tick", ex);
            }
        }

        private void OnAllExtensionsLoaded(object sender, EventArgs e)
        {
            TryAddSettingsMenuItem();
        }

        private void TryAddSettingsMenuItem()
        {
            if (_disposed || _settingsMenuItem != null)
            {
                return;
            }

            try
            {
                IContextMenuHacker contextMenuHacker = Extensions.GetExtension<IContextMenuHacker>();
                UiStrings strings = UiStrings.ForBveLanguage(GetBveLanguage());
                _settingsMenuItem = contextMenuHacker.AddClickableMenuItem(
                    strings.MenuSettings,
                    OnSettingsMenuItemClick,
                    ContextMenuItemType.CoreAndExtensions);
                _menuLanguageApplied = GetBveLanguage();
                Log("Added BVE context-menu item: " + strings.MenuSettings);
            }
            catch (Exception ex)
            {
                if (!_menuAttachFailedLogged)
                {
                    _menuAttachFailedLogged = true;
                    Log("Could not add the BVE context-menu item (BveEx.CoreExtensions may be missing): " + ex.Message);
                }
            }
        }

        private string GetBveLanguage()
        {
            try
            {
                Preferences preferences = BveHacker.Preferences;
                return preferences == null ? string.Empty : preferences.Language;
            }
            catch
            {
                return string.Empty;
            }
        }

        /// <summary>
        /// Keeps the context-menu caption in sync with BVE's current language setting.
        /// The dialog itself reads the language again whenever it is opened.
        /// </summary>
        private void UpdateMenuLanguage()
        {
            ToolStripMenuItem item = _settingsMenuItem;
            if (item == null || item.IsDisposed)
            {
                return;
            }

            string language = GetBveLanguage();
            if (string.Equals(language, _menuLanguageApplied, StringComparison.Ordinal))
            {
                return;
            }

            _menuLanguageApplied = language;
            string text = UiStrings.ForBveLanguage(language).MenuSettings;
            if (item.Text != text)
            {
                item.Text = text;
            }
        }

        private void OnSettingsMenuItemClick(object sender, EventArgs e)
        {
            if (_disposed)
            {
                return;
            }

            try
            {
                OpenSettingsDialog();
            }
            catch (Exception ex)
            {
                LogThrottledError("open settings dialog", ex);
                UiStrings strings = UiStrings.ForBveLanguage(GetBveLanguage());
                TryShowError(string.Format(CultureInfo.InvariantCulture, strings.OpenFailedFormat, ex.Message));
            }
        }

        private void OpenSettingsDialog()
        {
            UiStrings strings = UiStrings.ForBveLanguage(GetBveLanguage());

            bool haveScenarioData = false;
            double forwardDistance = 0;
            double backwardDistance = 0;

            try
            {
                if (BveHacker.IsScenarioCreated && BveHacker.Scenario != null)
                {
                    ObjectDrawer objectDrawer = BveHacker.Scenario.ObjectDrawer;
                    if (objectDrawer != null)
                    {
                        DrawDistanceManager manager = objectDrawer.DrawDistanceManager;
                        if (manager != null)
                        {
                            forwardDistance = manager.DrawDistance;
                            backwardDistance = manager.BackDrawDistance;
                            haveScenarioData = true;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Log("Could not read current draw distances for the settings dialog: " + ex.Message);
            }

            string currentStatus;
            if (haveScenarioData)
            {
                currentStatus = string.Format(
                    CultureInfo.InvariantCulture,
                    strings.CurrentFormat,
                    forwardDistance.ToString("0.#", CultureInfo.InvariantCulture),
                    backwardDistance.ToString("0.#", CultureInfo.InvariantCulture));
            }
            else
            {
                currentStatus = strings.CurrentUnavailable;
            }

            int initialFixedDistance;
            if (_settings.Distance > 0)
            {
                initialFixedDistance = _settings.Distance;
            }
            else if (haveScenarioData && forwardDistance > 0)
            {
                initialFixedDistance = (int)Math.Min(Settings.MaxDistance, Math.Max(25, Math.Ceiling(forwardDistance)));
            }
            else
            {
                initialFixedDistance = 800;
            }

            using (SettingsDialog dialog = new SettingsDialog(
                strings,
                _isEnabled && _settings.Enabled,
                _settings.Distance,
                currentStatus,
                initialFixedDistance))
            {
                Form owner = null;
                try
                {
                    owner = BveHacker.MainFormSource;
                }
                catch
                {
                    // Fall back to an ownerless modal dialog if BVE's main form is unavailable.
                }

                DialogResult result = owner == null ? dialog.ShowDialog() : dialog.ShowDialog(owner);
                if (result != DialogResult.OK)
                {
                    return;
                }

                ApplyDialogSettings(strings, dialog.ResultEnabled, dialog.ResultDistance);
            }
        }

        private void ApplyDialogSettings(UiStrings strings, bool enabled, int distance)
        {
            bool newEnabled = enabled;
            int newDistance = distance;
            if (newDistance < 0)
            {
                newDistance = 0;
            }
            else if (newDistance > Settings.MaxDistance)
            {
                newDistance = Settings.MaxDistance;
            }
            else if (newDistance > 0 && newDistance < 25)
            {
                newDistance = 25;
            }

            _settings.Enabled = newEnabled;
            _settings.Distance = newDistance;

            Exception saveError = null;
            try
            {
                _settings.Save(_settingsPath);
                Log("Saved settings: Enabled=" + newEnabled + ", Distance=" + newDistance
                    + (newDistance == 0 ? " (follow DrawDistance)" : " m (fixed)") + ".");
            }
            catch (Exception ex)
            {
                saveError = ex;
                Log("Could not save settings to INI: " + ex);
            }

            // Go through the public toggle so an immediate restore happens when disabling.
            if (_isEnabled != newEnabled)
            {
                IsEnabled = newEnabled;
            }
            else if (!newEnabled)
            {
                RestoreIfNeeded("disabled in settings dialog");
            }

            _scenarioSummaryLogged = false;
            _lastDiagnosticKey = string.Empty;

            Log("In-game settings applied: Enabled=" + newEnabled + ", Distance=" + newDistance + ".");

            if (saveError != null)
            {
                TryShowError(string.Format(CultureInfo.InvariantCulture, strings.SaveFailedFormat, saveError.Message));
            }
        }

        private void TryShowError(string message)
        {
            try
            {
                Form owner = BveHacker.MainFormSource;
                if (owner == null)
                {
                    MessageBox.Show(message, "BveEx.RearDrawDistance", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                else
                {
                    MessageBox.Show(owner, message, "BveEx.RearDrawDistance", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch
            {
                // Never let an error report crash BVE.
            }
        }

        private void TickCore()
        {
            if (!_hasOriginal && !EnsureOriginalCaptured())
            {
                return;
            }

            Preferences preferences = BveHacker.Preferences;
            if (preferences == null)
            {
                return;
            }

            bool enabled = _isEnabled && _settings.Enabled;

            Scenario scenario = null;
            try
            {
                if (BveHacker.IsScenarioCreated)
                {
                    scenario = BveHacker.Scenario;
                }
            }
            catch (InvalidOperationException)
            {
                // The scenario is still loading or being replaced. Keep the previous state
                // and try again on the next tick.
                return;
            }

            if (!enabled || scenario == null)
            {
                RestoreIfNeeded(!enabled ? "extension is disabled" : "no scenario is running");

                // Diagnostic logging is also available while the extension is disabled, so the
                // unmodified BVE state can be compared with the extended state in the same log.
                if (_settings.Diagnostic && scenario != null)
                {
                    LogDiagnosticIfChanged(scenario, _originalBackDrawDistance);
                }

                return;
            }

            int desired = ComputeDesiredBackDrawDistance(scenario);
            if (preferences.BackDrawDistance != desired)
            {
                int oldValue = preferences.BackDrawDistance;
                preferences.BackDrawDistance = desired;
                _applied = true;
                _lastDiagnosticKey = string.Empty;

                Log(string.Format(
                    CultureInfo.InvariantCulture,
                    "Applied BackDrawDistance: {0} -> {1} m ({2}).",
                    oldValue,
                    desired,
                    _settings.Distance == 0 ? "following current DrawDistance" : "fixed Distance setting"));
            }

            if (!_scenarioSummaryLogged)
            {
                _scenarioSummaryLogged = true;
                LogDrawDistanceSummary("Scenario active", scenario, preferences, desired);
            }

            if (_settings.Diagnostic)
            {
                LogDiagnosticIfChanged(scenario, desired);
            }
        }

        /// <summary>
        /// Computes the desired rear draw distance. 0 in the INI means "follow the currently
        /// effective front draw distance"; a positive value is a fixed distance. The result
        /// is never allowed to become shorter than the user's original BackDrawDistance.
        /// </summary>
        private int ComputeDesiredBackDrawDistance(Scenario scenario)
        {
            int desired;
            if (_settings.Distance > 0)
            {
                desired = _settings.Distance;
            }
            else
            {
                double currentDrawDistance = 0;
                try
                {
                    ObjectDrawer objectDrawer = scenario.ObjectDrawer;
                    if (objectDrawer != null)
                    {
                        DrawDistanceManager drawDistanceManager = objectDrawer.DrawDistanceManager;
                        if (drawDistanceManager != null)
                        {
                            currentDrawDistance = drawDistanceManager.DrawDistance;
                        }
                    }
                }
                catch
                {
                    // Fall through to the original value below.
                }

                if (double.IsNaN(currentDrawDistance) || double.IsInfinity(currentDrawDistance) || currentDrawDistance <= 0)
                {
                    desired = _originalBackDrawDistance;
                }
                else
                {
                    desired = (int)Math.Ceiling(currentDrawDistance);
                }
            }

            if (desired < _originalBackDrawDistance)
            {
                desired = _originalBackDrawDistance;
            }

            if (desired > Settings.MaxDistance)
            {
                desired = Settings.MaxDistance;
            }

            return desired;
        }

        private bool EnsureOriginalCaptured()
        {
            if (_hasOriginal)
            {
                return true;
            }

            Preferences preferences = BveHacker.Preferences;
            if (preferences == null)
            {
                return false;
            }

            _originalBackDrawDistance = preferences.BackDrawDistance;
            _hasOriginal = true;
            Log("Captured original BackDrawDistance: " + _originalBackDrawDistance + " m.");
            return true;
        }

        private void OnScenarioClosed(EventArgs e)
        {
            if (_disposed)
            {
                return;
            }

            try
            {
                RestoreIfNeeded("scenario closed");
            }
            catch (Exception ex)
            {
                LogThrottledError("restore on scenario close", ex);
            }
        }

        private void RestoreIfNeeded(string reason)
        {
            bool wasApplied = _applied;
            Preferences preferences = null;

            try
            {
                preferences = BveHacker.Preferences;
            }
            catch (Exception ex)
            {
                LogThrottledError("read preferences on restore", ex);
            }

            if (preferences != null && _hasOriginal && _applied)
            {
                int oldValue = preferences.BackDrawDistance;
                if (oldValue != _originalBackDrawDistance)
                {
                    preferences.BackDrawDistance = _originalBackDrawDistance;
                    Log("Restored BackDrawDistance: " + oldValue + " -> " + _originalBackDrawDistance
                        + " m (" + reason + ").");
                }
            }
            else if (_applied)
            {
                Log("Restored BackDrawDistance state tracked as applied (" + reason + "); preferences were unavailable.");
            }

            _applied = false;
            _scenarioSummaryLogged = false;
            if (wasApplied)
            {
                // Log one fresh diagnostic sample after a real state change. Do not clear the
                // key on every tick while the extension is simply disabled, or diagnostic mode
                // would log the unchanged baseline state on every frame.
                _lastDiagnosticKey = string.Empty;
            }
        }

        private void LogDrawDistanceSummary(string prefix, Scenario scenario, Preferences preferences, int desired)
        {
            try
            {
                ObjectDrawer objectDrawer = scenario.ObjectDrawer;
                if (objectDrawer == null)
                {
                    Log(prefix + ": DrawDistance=" + desired + " m, preference=" + preferences.BackDrawDistance + " m; ObjectDrawer is not available.");
                    return;
                }

                DrawDistanceManager manager = objectDrawer.DrawDistanceManager;
                if (manager == null)
                {
                    Log(prefix + ": DrawDistance=" + desired + " m, preference=" + preferences.BackDrawDistance + " m; DrawDistanceManager is not available.");
                    return;
                }

                Log(string.Format(
                    CultureInfo.InvariantCulture,
                    "{0}: preferredBack={1} m, front={2} m, back={3} m, facing={4}, DrawDistance={5} m, location={6:0.0} m.",
                    prefix,
                    preferences.BackDrawDistance,
                    manager.FrontDrawDistance,
                    manager.BackDrawDistance,
                    manager.FacingDirection,
                    manager.DrawDistance,
                    GetLocation(scenario)));
            }
            catch (Exception ex)
            {
                LogThrottledError("summary", ex);
            }
        }

        private void LogDiagnosticIfChanged(Scenario scenario, int desired)
        {
            try
            {
                ObjectDrawer objectDrawer = scenario.ObjectDrawer;
                if (objectDrawer == null)
                {
                    return;
                }

                DrawDistanceManager manager = objectDrawer.DrawDistanceManager;
                StructureDrawer drawer = objectDrawer.StructureDrawer;
                if (manager == null || drawer == null)
                {
                    return;
                }

                int minBlock = drawer.MinDrawBlockIndex;
                int maxBlockPlusOne = drawer.MaxDrawBlockIndexPlus1;
                double drawDistance = manager.DrawDistance;
                double location = GetLocation(scenario);

                string key = string.Format(
                    CultureInfo.InvariantCulture,
                    "{0}|{1}|{2}|{3}|{4}|{5}|{6}|{7}|{8}",
                    _settings.Distance,
                    desired,
                    manager.FrontDrawDistance,
                    manager.BackDrawDistance,
                    manager.FacingDirection,
                    minBlock,
                    maxBlockPlusOne,
                    drawDistance,
                    BveHacker.Preferences.BackDrawDistance);

                if (key == _lastDiagnosticKey)
                {
                    return;
                }

                _lastDiagnosticKey = key;
                Log(string.Format(
                    CultureInfo.InvariantCulture,
                    "DIAG desiredBack={0} m, pref={1} m, DrawDistance={2} m, front={3} m, back={4} m, facing={5}, loadedBlocks=[{6}, {7}) (25 m each), location={8:0.0} m.",
                    desired,
                    BveHacker.Preferences.BackDrawDistance,
                    drawDistance,
                    manager.FrontDrawDistance,
                    manager.BackDrawDistance,
                    manager.FacingDirection,
                    minBlock,
                    maxBlockPlusOne,
                    location));
            }
            catch (Exception ex)
            {
                LogThrottledError("diagnostics", ex);
            }
        }

        private static double GetLocation(Scenario scenario)
        {
            try
            {
                VehicleLocation location = scenario.VehicleLocation;
                return location == null ? 0 : location.Location;
            }
            catch
            {
                return 0;
            }
        }

        public override void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;

            try
            {
                BveHacker.ScenarioClosed -= OnScenarioClosed;
                Extensions.AllExtensionsLoaded -= OnAllExtensionsLoaded;
            }
            catch
            {
                // Ignore: the host may already be tearing down.
            }

            try
            {
                if (_settingsMenuItem != null)
                {
                    _settingsMenuItem.Dispose();
                    _settingsMenuItem = null;
                }
            }
            catch
            {
                // Ignore: BveEX's CoreExtensions may already have cleared its menu items.
            }

            try
            {
                RestoreIfNeeded("extension disposed");
            }
            catch (Exception ex)
            {
                LogThrottledError("restore on dispose", ex);
            }

            Log("Extension disposed.");
        }

        private void RotateLogIfNeeded()
        {
            try
            {
                FileInfo info = new FileInfo(_logPath);
                if (!info.Exists || info.Length < 512 * 1024)
                {
                    return;
                }

                string oldPath = _logPath + ".old";
                if (File.Exists(oldPath))
                {
                    File.Delete(oldPath);
                }

                File.Move(_logPath, oldPath);
            }
            catch
            {
                // Logging must never prevent the plugin from loading.
            }
        }

        private void Log(string message)
        {
            try
            {
                lock (_logSync)
                {
                    File.AppendAllText(
                        _logPath,
                        "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture) + "] " + message + Environment.NewLine,
                        new UTF8Encoding(false));
                }
            }
            catch
            {
                // Logging must never affect the simulation.
            }
        }

        private void LogThrottledError(string context, Exception ex)
        {
            string key = context + "|" + ex.GetType().FullName + "|" + ex.Message;
            if (!_loggedErrors.Add(key))
            {
                return;
            }

            Log("ERROR [" + context + "]: " + ex);
        }
    }
}

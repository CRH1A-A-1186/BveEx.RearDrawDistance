using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace BveEx.RearDrawDistance
{
    /// <summary>
    /// Settings loaded from BveEx.RearDrawDistance.ini.
    /// The parser is deliberately tiny: flat key=value lines, full-line comments only.
    /// </summary>
    internal sealed class Settings
    {
        internal const int MaxDistance = 100000;

        public bool Enabled { get; set; } = true;

        /// <summary>
        /// 0 means "follow the current front draw distance".
        /// A positive value means a fixed rear draw distance in metres.
        /// </summary>
        public int Distance { get; set; } = 0;

        /// <summary>
        /// When enabled, the extension writes the current block range and draw distances
        /// to its log whenever they change. Useful for verifying the effect.
        /// </summary>
        public bool Diagnostic { get; set; } = false;

        public List<string> Warnings { get; } = new List<string>();

        public static Settings Load(string path)
        {
            Settings result = new Settings();
            if (!File.Exists(path))
            {
                result.Warnings.Add("Settings file was not found; defaults will be used: " + path);
                return result;
            }

            string[] lines;
            try
            {
                lines = File.ReadAllLines(path, Encoding.UTF8);
            }
            catch (Exception ex)
            {
                result.Warnings.Add("Could not read settings file (" + ex.Message + "); defaults will be used.");
                return result;
            }

            for (int i = 0; i < lines.Length; i++)
            {
                string line = i == 0 ? lines[i].TrimStart('\uFEFF') : lines[i];
                line = line.Trim();
                if (line.Length == 0 || line.StartsWith(";", StringComparison.Ordinal) || line.StartsWith("#", StringComparison.Ordinal))
                {
                    continue;
                }

                if (line.StartsWith("[", StringComparison.Ordinal) && line.EndsWith("]", StringComparison.Ordinal))
                {
                    continue;
                }

                int equals = line.IndexOf('=');
                if (equals <= 0)
                {
                    result.Warnings.Add("Ignored malformed line " + (i + 1) + " in settings file.");
                    continue;
                }

                string key = line.Substring(0, equals).Trim();
                string value = line.Substring(equals + 1).Trim();
                bool parsed;

                switch (key.ToLowerInvariant())
                {
                    case "enabled":
                        if (TryParseBool(value, out parsed))
                        {
                            result.Enabled = parsed;
                        }
                        else
                        {
                            result.Warnings.Add("Invalid Enabled value '" + value + "' at line " + (i + 1) + "; using true.");
                        }
                        break;

                    case "distance":
                        int distance;
                        if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out distance))
                        {
                            if (distance < 0)
                            {
                                result.Warnings.Add("Distance cannot be negative; 0 (follow DrawDistance) will be used.");
                                distance = 0;
                            }
                            else if (distance > MaxDistance)
                            {
                                result.Warnings.Add("Distance was capped to " + MaxDistance + " m.");
                                distance = MaxDistance;
                            }

                            result.Distance = distance;
                        }
                        else
                        {
                            result.Warnings.Add("Invalid Distance value '" + value + "' at line " + (i + 1) + "; using 0 (follow DrawDistance).");
                        }
                        break;

                    case "diagnostic":
                        if (TryParseBool(value, out parsed))
                        {
                            result.Diagnostic = parsed;
                        }
                        else
                        {
                            result.Warnings.Add("Invalid Diagnostic value '" + value + "' at line " + (i + 1) + "; using false.");
                        }
                        break;

                    default:
                        result.Warnings.Add("Ignored unknown setting '" + key + "' at line " + (i + 1) + ".");
                        break;
                }
            }

            return result;
        }

        /// <summary>
        /// Writes Enabled/Distance/Diagnostic back to the INI, keeping comments and unknown keys.
        /// Missing keys are appended. Existing inline comments on these three lines are replaced
        /// together with the value.
        /// </summary>
        public void Save(string path)
        {
            List<string> lines = new List<string>();
            if (File.Exists(path))
            {
                lines.AddRange(File.ReadAllLines(path, Encoding.UTF8));
            }

            bool enabledWritten = false;
            bool distanceWritten = false;
            bool diagnosticWritten = false;

            for (int i = 0; i < lines.Count; i++)
            {
                string line = i == 0 ? lines[i].TrimStart('\uFEFF') : lines[i];
                string trimmed = line.Trim();
                if (trimmed.Length == 0 || trimmed.StartsWith(";", StringComparison.Ordinal) || trimmed.StartsWith("#", StringComparison.Ordinal)
                    || (trimmed.StartsWith("[", StringComparison.Ordinal) && trimmed.EndsWith("]", StringComparison.Ordinal)))
                {
                    lines[i] = line;
                    continue;
                }

                int equals = trimmed.IndexOf('=');
                if (equals <= 0)
                {
                    lines[i] = line;
                    continue;
                }

                string key = trimmed.Substring(0, equals).Trim().ToLowerInvariant();
                switch (key)
                {
                    case "enabled":
                        lines[i] = "Enabled=" + (Enabled ? "true" : "false");
                        enabledWritten = true;
                        break;

                    case "distance":
                        lines[i] = "Distance=" + Distance.ToString(CultureInfo.InvariantCulture);
                        distanceWritten = true;
                        break;

                    case "diagnostic":
                        lines[i] = "Diagnostic=" + (Diagnostic ? "true" : "false");
                        diagnosticWritten = true;
                        break;

                    default:
                        lines[i] = line;
                        break;
                }
            }

            if (!enabledWritten) lines.Add("Enabled=" + (Enabled ? "true" : "false"));
            if (!distanceWritten) lines.Add("Distance=" + Distance.ToString(CultureInfo.InvariantCulture));
            if (!diagnosticWritten) lines.Add("Diagnostic=" + (Diagnostic ? "true" : "false"));

            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllLines(path, lines.ToArray(), new UTF8Encoding(false));
        }

        private static bool TryParseBool(string value, out bool result)
        {
            switch (value.Trim().ToLowerInvariant())
            {
                case "1":
                case "true":
                case "yes":
                case "on":
                    result = true;
                    return true;

                case "0":
                case "false":
                case "no":
                case "off":
                    result = false;
                    return true;

                default:
                    result = false;
                    return false;
            }
        }
    }
}

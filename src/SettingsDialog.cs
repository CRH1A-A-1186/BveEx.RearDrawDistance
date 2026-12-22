using System;
using System.Drawing;
using System.Windows.Forms;

namespace BveEx.RearDrawDistance
{
    /// <summary>
    /// Modal settings window opened from BVE's right-click menu.
    /// It only collects values; ExtensionMain persists and applies them.
    /// </summary>
    internal sealed class SettingsDialog : Form
    {
        private readonly CheckBox _enabledCheckBox;
        private readonly RadioButton _followRadio;
        private readonly RadioButton _fixedRadio;
        private readonly NumericUpDown _distanceBox;

        public bool ResultEnabled
        {
            get { return _enabledCheckBox.Checked; }
        }

        public int ResultDistance
        {
            get { return _followRadio.Checked ? 0 : (int)_distanceBox.Value; }
        }

        public SettingsDialog(UiStrings strings, bool enabled, int configuredDistance, string currentStatus, int initialFixedDistance)
        {
            if (strings == null) throw new ArgumentNullException(nameof(strings));

            SuspendLayout();

            Text = strings.DialogTitle;
            try
            {
                Font = new Font(strings.FontFamily, 9F);
            }
            catch
            {
                // Keep the system default font if the preferred family is not installed.
            }
            AutoScaleMode = AutoScaleMode.Font;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowIcon = false;
            ShowInTaskbar = false;
            TopMost = true;
            Padding = new Padding(14, 12, 14, 12);

            TableLayoutPanel root = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                Dock = DockStyle.Fill,
                MinimumSize = new Size(470, 0),
                RowCount = 6,
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            for (int i = 0; i < 6; i++)
            {
                root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            }

            Label currentLabel = new Label
            {
                AutoSize = true,
                MaximumSize = new Size(470, 0),
                Text = currentStatus ?? string.Empty,
                Margin = new Padding(0, 0, 0, 10),
            };
            root.Controls.Add(currentLabel, 0, 0);

            _enabledCheckBox = new CheckBox
            {
                AutoSize = true,
                Checked = enabled,
                Text = strings.EnabledCheck,
                Margin = new Padding(0, 0, 0, 10),
            };
            root.Controls.Add(_enabledCheckBox, 0, 1);

            _followRadio = new RadioButton
            {
                AutoSize = true,
                Text = strings.Follow,
                Margin = new Padding(0, 0, 0, 4),
            };
            root.Controls.Add(_followRadio, 0, 2);

            FlowLayoutPanel fixedPanel = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                Margin = new Padding(0, 0, 0, 10),
                WrapContents = false,
            };

            _fixedRadio = new RadioButton
            {
                AutoSize = true,
                Text = strings.Fixed,
                Margin = new Padding(0, 0, 0, 0),
            };
            _distanceBox = new NumericUpDown
            {
                Minimum = 25,
                Maximum = Settings.MaxDistance,
                Increment = 25,
                ThousandsSeparator = true,
                TextAlign = HorizontalAlignment.Right,
                Width = 96,
                Margin = new Padding(3, 0, 3, 0),
            };

            int initialValue = initialFixedDistance;
            if (initialValue < (int)_distanceBox.Minimum) initialValue = (int)_distanceBox.Minimum;
            if (initialValue > (int)_distanceBox.Maximum) initialValue = (int)_distanceBox.Maximum;
            _distanceBox.Value = initialValue;

            Label metersLabel = new Label
            {
                AutoSize = true,
                Text = strings.Meters,
                Margin = new Padding(0, 4, 0, 0),
            };

            fixedPanel.Controls.Add(_fixedRadio);
            fixedPanel.Controls.Add(_distanceBox);
            fixedPanel.Controls.Add(metersLabel);
            root.Controls.Add(fixedPanel, 0, 3);

            Label hintLabel = new Label
            {
                AutoSize = true,
                MaximumSize = new Size(470, 0),
                Text = strings.Hint,
                Margin = new Padding(0, 0, 0, 10),
            };
            root.Controls.Add(hintLabel, 0, 4);

            FlowLayoutPanel buttonPanel = new FlowLayoutPanel
            {
                Anchor = AnchorStyles.Right,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.RightToLeft,
                Margin = new Padding(0),
                WrapContents = false,
            };

            Button cancelButton = new Button
            {
                AutoSize = true,
                DialogResult = DialogResult.Cancel,
                MinimumSize = new Size(78, 0),
                Text = strings.Cancel,
                Margin = new Padding(0),
            };
            Button okButton = new Button
            {
                AutoSize = true,
                DialogResult = DialogResult.OK,
                MinimumSize = new Size(78, 0),
                Text = strings.Ok,
                Margin = new Padding(0, 0, 8, 0),
            };

            buttonPanel.Controls.Add(cancelButton);
            buttonPanel.Controls.Add(okButton);
            root.Controls.Add(buttonPanel, 0, 5);

            Controls.Add(root);
            AcceptButton = okButton;
            CancelButton = cancelButton;

            _followRadio.Checked = configuredDistance <= 0;
            _fixedRadio.Checked = !_followRadio.Checked;

            _followRadio.CheckedChanged += FollowRadioCheckedChanged;
            _fixedRadio.CheckedChanged += FixedRadioCheckedChanged;
            UpdateDistanceEnabled();

            ResumeLayout(true);
        }

        private void FollowRadioCheckedChanged(object sender, EventArgs e)
        {
            if (_followRadio.Checked && _fixedRadio.Checked)
            {
                _fixedRadio.Checked = false;
            }

            UpdateDistanceEnabled();
        }

        private void FixedRadioCheckedChanged(object sender, EventArgs e)
        {
            if (_fixedRadio.Checked && _followRadio.Checked)
            {
                _followRadio.Checked = false;
            }

            UpdateDistanceEnabled();
        }

        private void UpdateDistanceEnabled()
        {
            _distanceBox.Enabled = _fixedRadio.Checked;
        }
    }
}

using System;
using System.Drawing;
using System.Windows.Forms;

namespace MouseClicker
{
    internal sealed class MainForm : Form
    {
        private const int ToggleHotkeyId = 1;
        private const int PickHotkeyId = 2;

        private enum CaptureTarget
        {
            None,
            Toggle,
            Pick,
            Key
        }

        private sealed class HotkeyCombo
        {
            public uint Modifiers { get; }
            public uint Key { get; }
            public string Display { get; }

            public HotkeyCombo(uint modifiers, uint key)
            {
                Modifiers = modifiers;
                Key = key;
                Display = Format(modifiers, key);
            }

            public bool SameAs(HotkeyCombo other)
            {
                return other != null && Modifiers == other.Modifiers && Key == other.Key;
            }

            private static string Format(uint modifiers, uint key)
            {
                string result = "";

                if ((modifiers & NativeMethods.MOD_CONTROL) != 0)
                {
                    result += "Ctrl + ";
                }
                if ((modifiers & NativeMethods.MOD_ALT) != 0)
                {
                    result += "Alt + ";
                }
                if ((modifiers & NativeMethods.MOD_SHIFT) != 0)
                {
                    result += "Shift + ";
                }

                if (key >= (uint)Keys.D0 && key <= (uint)Keys.D9)
                {
                    return result + (char)('0' + (key - (uint)Keys.D0));
                }

                return result + ((Keys)key);
            }
        }

        private readonly Timer _timer = new Timer();
        private int _clickCount;

        private HotkeyCombo _toggleHotkey = new HotkeyCombo(0, (uint)Keys.F6);
        private HotkeyCombo _pickHotkey = new HotkeyCombo(0, (uint)Keys.F7);
        private HotkeyCombo _keyCombo;
        private bool _toggleRegistered;
        private bool _pickRegistered;
        private bool _hotkeyFailed;
        private CaptureTarget _captureTarget = CaptureTarget.None;

        private readonly NumericUpDown _numInterval = new NumericUpDown();
        private readonly Label _lblRate = new Label();
        private readonly ComboBox _cboButton = new ComboBox();
        private readonly CheckBox _chkFixed = new CheckBox();
        private readonly NumericUpDown _numX = new NumericUpDown();
        private readonly NumericUpDown _numY = new NumericUpDown();
        private readonly Button _btnPick = new Button();
        private readonly Button _btnToggle = new Button();
        private readonly Button _btnToggleHotkey = new Button();
        private readonly Button _btnClearToggleHotkey = new Button();
        private readonly Button _btnPickHotkey = new Button();
        private readonly Button _btnClearPickHotkey = new Button();
        private readonly Button _btnKey = new Button();
        private readonly Button _btnClearKey = new Button();
        private readonly Label _lblHotkeyHint = new Label();
        private readonly Label _lblStatus = new Label();
        private readonly Label _lblCount = new Label();
        private readonly CheckBox _chkTopMost = new CheckBox();

        public MainForm()
        {
            Text = "鼠标连点器";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            KeyPreview = true;
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(400, 500);

            InitControls();
            BuildLayout();

            _timer.Tick += Timer_Tick;
            Load += MainForm_Load;
            FormClosing += MainForm_FormClosing;
            KeyDown += MainForm_KeyDown;
            Deactivate += MainForm_Deactivate;

            RefreshHotkeyButtons();
        }

        private void InitControls()
        {
            _numInterval.Minimum = 10;
            _numInterval.Maximum = 60000;
            _numInterval.Increment = 10;
            _numInterval.Value = 100;
            _numInterval.Width = 100;
            _numInterval.ValueChanged += (_, __) => UpdateRate();

            _lblRate.AutoSize = true;
            _lblRate.ForeColor = Color.FromArgb(100, 100, 100);

            _cboButton.DropDownStyle = ComboBoxStyle.DropDownList;
            _cboButton.Items.AddRange(new object[] { "鼠标左键", "鼠标右键", "鼠标中键", "不点击鼠标" });
            _cboButton.SelectedIndex = 0;
            _cboButton.Width = 130;
            _cboButton.SelectedIndexChanged += (_, __) => RefreshStatus();

            _chkFixed.Text = "勾选后每次先移动到下面的坐标";
            _chkFixed.AutoSize = true;

            _numX.Minimum = 0;
            _numX.Maximum = 3840;
            _numX.Width = 80;
            _numY.Minimum = 0;
            _numY.Maximum = 2160;
            _numY.Width = 80;

            _btnPick.Text = "拾取当前位置";
            _btnPick.AutoSize = true;
            _btnPick.Click += (_, __) => PickCurrentPosition();

            _btnToggle.Text = "开始";
            _btnToggle.Height = 42;
            _btnToggle.Dock = DockStyle.Top;
            _btnToggle.Click += (_, __) => Toggle();

            SetupHotkeyButton(_btnToggleHotkey, CaptureTarget.Toggle);
            SetupHotkeyButton(_btnPickHotkey, CaptureTarget.Pick);
            SetupHotkeyButton(_btnKey, CaptureTarget.Key);
            SetupClearButton(_btnClearToggleHotkey, CaptureTarget.Toggle);
            SetupClearButton(_btnClearPickHotkey, CaptureTarget.Pick);
            SetupClearButton(_btnClearKey, CaptureTarget.Key);

            _lblHotkeyHint.Text = "点按钮后按组合键设定，Esc 取消；点「清除」只留按钮。";
            _lblHotkeyHint.AutoSize = true;
            _lblHotkeyHint.ForeColor = Color.FromArgb(100, 100, 100);

            _lblStatus.Text = "已停止";
            _lblStatus.AutoSize = true;
            _lblCount.Text = "0";
            _lblCount.AutoSize = true;

            _chkTopMost.Text = "窗口始终置顶";
            _chkTopMost.AutoSize = true;
            _chkTopMost.CheckedChanged += (_, __) => TopMost = _chkTopMost.Checked;

            UpdateRate();
        }

        private void SetupHotkeyButton(Button button, CaptureTarget target)
        {
            button.AutoSize = true;
            button.MinimumSize = new Size(140, 23);
            button.Click += (_, __) =>
            {
                _captureTarget = target;
                RefreshHotkeyButtons();
            };
        }

        private void SetupClearButton(Button button, CaptureTarget target)
        {
            button.Text = "清除";
            button.AutoSize = true;
            button.Click += (_, __) =>
            {
                if (_captureTarget == target)
                {
                    _captureTarget = CaptureTarget.None;
                }

                if (target == CaptureTarget.Toggle)
                {
                    _toggleHotkey = null;
                }
                else if (target == CaptureTarget.Pick)
                {
                    _pickHotkey = null;
                }
                else
                {
                    _keyCombo = null;
                }

                RefreshHotkeyButtons();
                RegisterHotkeys();
            };
        }

        private void BuildLayout()
        {
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 14,
                Padding = new Padding(14, 10, 14, 10)
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 108));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 0; i < root.RowCount; i++)
            {
                root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            }
            Controls.Add(root);

            int r = 0;

            AddRow(root, LabelOf("点击间隔（毫秒）"), _numInterval, r++);
            AddRow(root, new Label(), _lblRate, r++);
            AddRow(root, LabelOf("鼠标按键"), _cboButton, r++);
            AddRow(root, LabelOf("键盘按键"), HotkeyPanel(_btnKey, _btnClearKey), r++);
            AddRow(root, LabelOf("点击位置"), _chkFixed, r++);

            var coords = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.LeftToRight,
                AutoSize = true,
                WrapContents = false,
                Margin = new Padding(2, 4, 2, 2)
            };
            coords.Controls.Add(new Label { Text = "X:", AutoSize = true, Padding = new Padding(0, 7, 3, 0) });
            coords.Controls.Add(_numX);
            coords.Controls.Add(new Label { Text = "Y:", AutoSize = true, Padding = new Padding(8, 7, 3, 0) });
            coords.Controls.Add(_numY);
            AddRow(root, LabelOf("固定坐标"), coords, r++);

            AddRow(root, new Label(), _btnPick, r++);

            _btnToggle.Margin = new Padding(2, 8, 2, 8);
            root.SetColumnSpan(_btnToggle, 2);
            root.Controls.Add(_btnToggle, 0, r++);

            AddRow(root, LabelOf("开始 / 停止"), HotkeyPanel(_btnToggleHotkey, _btnClearToggleHotkey), r++);
            AddRow(root, LabelOf("拾取位置"), HotkeyPanel(_btnPickHotkey, _btnClearPickHotkey), r++);

            _lblHotkeyHint.Margin = new Padding(2, 2, 2, 8);
            root.SetColumnSpan(_lblHotkeyHint, 2);
            root.Controls.Add(_lblHotkeyHint, 0, r++);

            AddRow(root, LabelOf("状态"), _lblStatus, r++);
            AddRow(root, LabelOf("已执行"), _lblCount, r++);
            AddRow(root, LabelOf("窗口置顶"), _chkTopMost, r++);
        }

        private static Label LabelOf(string text)
        {
            return new Label { Text = text, AutoSize = true };
        }

        private static FlowLayoutPanel HotkeyPanel(params Button[] buttons)
        {
            var panel = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.LeftToRight,
                AutoSize = true,
                WrapContents = false
            };

            foreach (Button button in buttons)
            {
                button.Margin = new Padding(0, 0, 5, 0);
                panel.Controls.Add(button);
            }

            return panel;
        }

        private static void AddRow(TableLayoutPanel root, Control label, Control control, int row)
        {
            label.Margin = new Padding(2, 8, 2, 2);
            control.Margin = new Padding(2, 6, 2, 2);
            root.Controls.Add(label, 0, row);
            root.Controls.Add(control, 1, row);
        }

        private void UpdateRate()
        {
            double rate = 1000.0 / (double)_numInterval.Value;
            _lblRate.Text = "约 " + rate.ToString("0.##") + " 次/秒";
            _timer.Interval = (int)_numInterval.Value;
        }

        private void RefreshHotkeyButtons()
        {
            _btnToggleHotkey.Text = _captureTarget == CaptureTarget.Toggle
                ? "请按组合键…（Esc 取消）"
                : HotkeyText(_toggleHotkey);

            _btnPickHotkey.Text = _captureTarget == CaptureTarget.Pick
                ? "请按组合键…（Esc 取消）"
                : HotkeyText(_pickHotkey);

            _btnKey.Text = _captureTarget == CaptureTarget.Key
                ? "请按组合键…（Esc 取消）"
                : HotkeyText(_keyCombo);
        }

        private static string HotkeyText(HotkeyCombo combo)
        {
            return combo == null ? "未设置（点击设定）" : combo.Display + "（点击修改）";
        }

        private void MainForm_Load(object sender, EventArgs e)
        {
            RegisterHotkeys();
        }

        private void MainForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (_captureTarget == CaptureTarget.None)
            {
                return;
            }

            e.SuppressKeyPress = true;
            e.Handled = true;

            if (e.KeyCode == Keys.Escape)
            {
                _captureTarget = CaptureTarget.None;
                RefreshHotkeyButtons();
                return;
            }

            if (IsModifierKey(e.KeyCode))
            {
                return;
            }

            uint modifiers = 0;
            if ((e.Modifiers & Keys.Control) != 0)
            {
                modifiers |= NativeMethods.MOD_CONTROL;
            }
            if ((e.Modifiers & Keys.Alt) != 0)
            {
                modifiers |= NativeMethods.MOD_ALT;
            }
            if ((e.Modifiers & Keys.Shift) != 0)
            {
                modifiers |= NativeMethods.MOD_SHIFT;
            }

            var combo = new HotkeyCombo(modifiers, (uint)e.KeyCode);

            if (_captureTarget == CaptureTarget.Toggle)
            {
                if (combo.SameAs(_pickHotkey))
                {
                    _pickHotkey = null;
                }
                if (combo.SameAs(_keyCombo))
                {
                    _keyCombo = null;
                }
                _toggleHotkey = combo;
            }
            else if (_captureTarget == CaptureTarget.Pick)
            {
                if (combo.SameAs(_toggleHotkey))
                {
                    _toggleHotkey = null;
                }
                if (combo.SameAs(_keyCombo))
                {
                    _keyCombo = null;
                }
                _pickHotkey = combo;
            }
            else
            {
                if (combo.SameAs(_toggleHotkey))
                {
                    _toggleHotkey = null;
                }
                if (combo.SameAs(_pickHotkey))
                {
                    _pickHotkey = null;
                }
                _keyCombo = combo;
            }

            _captureTarget = CaptureTarget.None;
            RefreshHotkeyButtons();
            RegisterHotkeys();
        }

        private static bool IsModifierKey(Keys key)
        {
            return key == Keys.ControlKey || key == Keys.LControlKey || key == Keys.RControlKey
                || key == Keys.Menu || key == Keys.LMenu || key == Keys.RMenu
                || key == Keys.ShiftKey || key == Keys.LShiftKey || key == Keys.RShiftKey;
        }

        private void MainForm_Deactivate(object sender, EventArgs e)
        {
            if (_captureTarget != CaptureTarget.None)
            {
                _captureTarget = CaptureTarget.None;
                RefreshHotkeyButtons();
            }
        }

        private void RegisterHotkeys()
        {
            UnregisterHotkeys();

            bool failed = false;

            if (_toggleHotkey != null)
            {
                _toggleRegistered = NativeMethods.RegisterHotKey(
                    Handle, ToggleHotkeyId, _toggleHotkey.Modifiers, _toggleHotkey.Key);
                failed |= !_toggleRegistered;
            }

            if (_pickHotkey != null)
            {
                _pickRegistered = NativeMethods.RegisterHotKey(
                    Handle, PickHotkeyId, _pickHotkey.Modifiers, _pickHotkey.Key);
                failed |= !_pickRegistered;
            }

            _hotkeyFailed = failed;
            RefreshStatus();
        }

        private void RefreshStatus()
        {
            if (_hotkeyFailed)
            {
                _lblStatus.Text = "快捷键被占用，请点按钮重设";
            }
            else if (_timer.Enabled)
            {
                _lblStatus.Text = "运行中（" + CurrentModeText() + "）";
            }
            else
            {
                _lblStatus.Text = "已停止";
            }
        }

        private string CurrentModeText()
        {
            bool mouse = _cboButton.SelectedIndex != 3;
            bool keyboard = _keyCombo != null;

            if (mouse && keyboard)
            {
                return "鼠标 + 键盘";
            }
            if (keyboard)
            {
                return "键盘连按";
            }
            return "鼠标连点";
        }

        private void UnregisterHotkeys()
        {
            if (_toggleRegistered)
            {
                NativeMethods.UnregisterHotKey(Handle, ToggleHotkeyId);
                _toggleRegistered = false;
            }
            if (_pickRegistered)
            {
                NativeMethods.UnregisterHotKey(Handle, PickHotkeyId);
                _pickRegistered = false;
            }
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            Stop();
            UnregisterHotkeys();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_HOTKEY)
            {
                int id = m.WParam.ToInt32();

                if (id == ToggleHotkeyId)
                {
                    Toggle();
                    return;
                }
                if (id == PickHotkeyId)
                {
                    PickCurrentPosition();
                    return;
                }
            }

            base.WndProc(ref m);
        }

        private void Toggle()
        {
            if (_timer.Enabled)
            {
                Stop();
            }
            else
            {
                Start();
            }
        }

        private void Start()
        {
            if (_timer.Enabled)
            {
                return;
            }

            if (_cboButton.SelectedIndex == 3 && _keyCombo == null)
            {
                _lblStatus.Text = "请设置鼠标按键或键盘按键";
                return;
            }

            _timer.Interval = (int)_numInterval.Value;
            _timer.Start();
            _btnToggle.Text = "停止";
            _btnToggle.BackColor = Color.FromArgb(205, 70, 70);
            _btnToggle.ForeColor = Color.White;
            RefreshStatus();
        }

        private void Stop()
        {
            _timer.Stop();
            _btnToggle.Text = "开始";
            _btnToggle.BackColor = SystemColors.Control;
            _btnToggle.ForeColor = SystemColors.ControlText;
            RefreshStatus();
        }

        private void PickCurrentPosition()
        {
            Point p = Cursor.Position;
            _numX.Value = Math.Min(_numX.Maximum, Math.Max(_numX.Minimum, p.X));
            _numY.Value = Math.Min(_numY.Maximum, Math.Max(_numY.Minimum, p.Y));
            _chkFixed.Checked = true;

            if (!_timer.Enabled)
            {
                _lblStatus.Text = "已拾取当前位置";
            }
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            if (_cboButton.SelectedIndex != 3)
            {
                if (_chkFixed.Checked)
                {
                    NativeMethods.SetCursorPos((int)_numX.Value, (int)_numY.Value);
                }

                NativeMethods.Click(_cboButton.SelectedIndex);
            }

            if (_keyCombo != null)
            {
                NativeMethods.PressKey(_keyCombo.Modifiers, _keyCombo.Key);
            }

            _clickCount++;
            _lblCount.Text = _clickCount.ToString();
        }
    }
}

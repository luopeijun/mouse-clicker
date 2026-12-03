using System;
using System.Drawing;
using System.Windows.Forms;

namespace MouseClicker
{
    internal sealed class MainForm : Form
    {
        private const int HotkeyId = 1;

        private readonly Timer _timer = new Timer();
        private int _clickCount;
        private bool _hotkeyRegistered;

        private readonly NumericUpDown _numInterval = new NumericUpDown();
        private readonly Label _lblRate = new Label();
        private readonly ComboBox _cboButton = new ComboBox();
        private readonly CheckBox _chkFixed = new CheckBox();
        private readonly NumericUpDown _numX = new NumericUpDown();
        private readonly NumericUpDown _numY = new NumericUpDown();
        private readonly Button _btnPick = new Button();
        private readonly Button _btnToggle = new Button();
        private readonly ComboBox _cboHotkey = new ComboBox();
        private readonly Label _lblStatus = new Label();
        private readonly Label _lblCount = new Label();
        private readonly CheckBox _chkTopMost = new CheckBox();

        public MainForm()
        {
            Text = "鼠标连点器";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            ClientSize = new Size(360, 400);

            InitControls();
            BuildLayout();

            _timer.Tick += Timer_Tick;
            Load += MainForm_Load;
            FormClosing += MainForm_FormClosing;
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
            _cboButton.Items.AddRange(new object[] { "鼠标左键", "鼠标右键", "鼠标中键" });
            _cboButton.SelectedIndex = 0;
            _cboButton.Width = 130;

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
            _btnPick.Click += (_, __) =>
            {
                Point p = Cursor.Position;
                _numX.Value = Math.Min(_numX.Maximum, Math.Max(_numX.Minimum, p.X));
                _numY.Value = Math.Min(_numY.Maximum, Math.Max(_numY.Minimum, p.Y));
                _chkFixed.Checked = true;
            };

            _btnToggle.Text = "开始";
            _btnToggle.Height = 42;
            _btnToggle.Dock = DockStyle.Top;
            _btnToggle.Click += (_, __) => Toggle();

            _cboHotkey.DropDownStyle = ComboBoxStyle.DropDownList;
            _cboHotkey.Items.AddRange(new object[] { "F6", "F7", "F8", "Ctrl + F9", "Ctrl + Alt + S", "无（只用按钮）" });
            _cboHotkey.SelectedIndex = 0;
            _cboHotkey.Width = 160;

            _lblStatus.Text = "已停止";
            _lblStatus.AutoSize = true;
            _lblCount.Text = "0";
            _lblCount.AutoSize = true;

            _chkTopMost.Text = "窗口始终置顶";
            _chkTopMost.AutoSize = true;
            _chkTopMost.CheckedChanged += (_, __) => TopMost = _chkTopMost.Checked;

            UpdateRate();
        }

        private void BuildLayout()
        {
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 11,
                Padding = new Padding(14, 10, 14, 10)
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96));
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

            AddRow(root, LabelOf("快捷键"), _cboHotkey, r++);
            AddRow(root, LabelOf("状态"), _lblStatus, r++);
            AddRow(root, LabelOf("已点击"), _lblCount, r++);
            AddRow(root, LabelOf("窗口置顶"), _chkTopMost, r++);
        }

        private static Label LabelOf(string text)
        {
            return new Label { Text = text, AutoSize = true };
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

        private void MainForm_Load(object sender, EventArgs e)
        {
            _cboHotkey.SelectedIndexChanged += CboHotkey_SelectedIndexChanged;
            RegisterHotkey();
        }

        private void CboHotkey_SelectedIndexChanged(object sender, EventArgs e)
        {
            RegisterHotkey();
        }

        private void RegisterHotkey()
        {
            if (_hotkeyRegistered)
            {
                NativeMethods.UnregisterHotKey(Handle, HotkeyId);
                _hotkeyRegistered = false;
            }

            uint modifiers;
            uint key;

            switch (_cboHotkey.SelectedIndex)
            {
                case 0:
                    modifiers = 0;
                    key = (uint)Keys.F6;
                    break;
                case 1:
                    modifiers = 0;
                    key = (uint)Keys.F7;
                    break;
                case 2:
                    modifiers = 0;
                    key = (uint)Keys.F8;
                    break;
                case 3:
                    modifiers = NativeMethods.MOD_CONTROL;
                    key = (uint)Keys.F9;
                    break;
                case 4:
                    modifiers = NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT;
                    key = (uint)Keys.S;
                    break;
                default:
                    return;
            }

            if (NativeMethods.RegisterHotKey(Handle, HotkeyId, modifiers, key))
            {
                _hotkeyRegistered = true;
                if (!_timer.Enabled)
                {
                    _lblStatus.Text = "已停止";
                }
            }
            else
            {
                _lblStatus.Text = "快捷键被占用，请用按钮";
            }
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            Stop();

            if (_hotkeyRegistered)
            {
                NativeMethods.UnregisterHotKey(Handle, HotkeyId);
                _hotkeyRegistered = false;
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_HOTKEY && m.WParam.ToInt32() == HotkeyId)
            {
                Toggle();
                return;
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

            _timer.Interval = (int)_numInterval.Value;
            _timer.Start();
            _btnToggle.Text = "停止";
            _btnToggle.BackColor = Color.FromArgb(205, 70, 70);
            _btnToggle.ForeColor = Color.White;
            _lblStatus.Text = "运行中";
        }

        private void Stop()
        {
            _timer.Stop();
            _btnToggle.Text = "开始";
            _btnToggle.BackColor = SystemColors.Control;
            _btnToggle.ForeColor = SystemColors.ControlText;
            _lblStatus.Text = "已停止";
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            if (_chkFixed.Checked)
            {
                NativeMethods.SetCursorPos((int)_numX.Value, (int)_numY.Value);
            }

            NativeMethods.Click(_cboButton.SelectedIndex);
            _clickCount++;
            _lblCount.Text = _clickCount.ToString();
        }
    }
}

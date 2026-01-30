using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

namespace ControlPropertyEditor
{
    public partial class MainForm : Form
    {
        // 当前选中的控件
        private Control _selectedControl;
        // 存储属性编辑控件的字典（属性名 -> 编辑控件）
        private Dictionary<string, Control> _propertyEditors = new Dictionary<string, Control>();
        // 通用对话框
        private FontDialog _fontDialog;
        private ColorDialog _colorDialog;

        public MainForm()
        {
            InitializeComponent();
            InitializeCustomControls();
        }

        // 初始化所有控件
        private void InitializeCustomControls()
        {
            // ========== 1. 初始化展示区域 ==========
            Panel displayPanel = new Panel
            {
                Name = "displayPanel",
                Size = new Size(600, 200),
                Location = new Point(20, 20),
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.White
            };
            // 给Panel添加点击事件，用于选择内部控件
            displayPanel.MouseClick += DisplayPanel_MouseClick;
            this.Controls.Add(displayPanel);

            // 向Panel中添加多个测试控件（Label、Button、TextBox）
            Label lblMainTitle = new Label
            {
                Name = "lblMainTitle",
                Text = "测试标题",
                Font = new Font("微软雅黑", 28, FontStyle.Bold),
                ForeColor = Color.FromArgb(0, 90, 180),
                AutoSize = true,
                Location = new Point(40, 30)
            };
            displayPanel.Controls.Add(lblMainTitle);

            Button btnTest = new Button
            {
                Name = "btnTest",
                Text = "测试按钮",
                Size = new Size(120, 40),
                Location = new Point(40, 100),
                BackColor = Color.LightBlue
            };
            displayPanel.Controls.Add(btnTest);

            TextBox txtTest = new TextBox
            {
                Name = "txtTest",
                Text = "测试文本框",
                Size = new Size(200, 30),
                Location = new Point(200, 100)
            };
            displayPanel.Controls.Add(txtTest);

            // ========== 2. 初始化控件选择区域 ==========
            int editY = 240;
            Label lblSelectTip = new Label
            {
                Text = "当前选中控件：无",
                Size = new Size(300, 25),
                Location = new Point(20, editY),
                ForeColor = Color.Red
            };
            lblSelectTip.Name = "lblSelectTip";
            this.Controls.Add(lblSelectTip);

            // ========== 3. 初始化通用对话框 ==========
            _fontDialog = new FontDialog { ShowColor = false };
            _colorDialog = new ColorDialog { FullOpen = true };

            // ========== 4. 初始化属性编辑区域（动态生成） ==========
            editY += 30;
            // 定义要编辑的通用属性列表（覆盖大部分控件的核心属性）
            string[] editableProperties = new[]
            {
                "Text", "Font", "ForeColor", "BackColor", "AutoSize",
                "Width", "Height", "Left", "Top", "Visible", "Enabled"
            };

            foreach (string propName in editableProperties)
            {
                // 属性标签
                Label lblProp = new Label
                {
                    Text = $"{propName}：",
                    Size = new Size(100, 25),
                    Location = new Point(20, editY),
                    TextAlign = ContentAlignment.MiddleRight,
                    Name = $"lbl{propName}"
                };
                this.Controls.Add(lblProp);

                // 根据属性类型创建对应的编辑控件
                Control editorControl = CreatePropertyEditorControl(propName);
                editorControl.Location = new Point(130, editY);
                editorControl.Name = $"editor{propName}";
                editorControl.Enabled = false; // 初始禁用（未选中控件时）
                this.Controls.Add(editorControl);

                // 将编辑控件加入字典
                _propertyEditors.Add(propName, editorControl);

                editY += 30;
            }

            // 设置窗体属性
            this.Text = "通用控件属性编辑器";
            this.Size = new Size(700, 650);
            this.StartPosition = FormStartPosition.CenterScreen;
        }

        // 根据属性名创建对应的编辑控件
        private Control CreatePropertyEditorControl(string propName)
        {
            switch (propName)
            {
                case "Text": // 文本属性 → 文本框
                    TextBox txt = new TextBox { Size = new Size(200, 25) };
                    txt.TextChanged += (s, e) => UpdateControlProperty(propName, txt.Text);
                    return txt;

                case "Font": // 字体 → 按钮+字体对话框
                    Button btnFont = new Button { Text = "选择字体", Size = new Size(100, 25) };
                    btnFont.Click += (s, e) =>
                    {
                        if (_selectedControl == null) return;
                        _fontDialog.Font = (Font)_selectedControl.GetType().GetProperty(propName).GetValue(_selectedControl);
                        if (_fontDialog.ShowDialog() == DialogResult.OK)
                        {
                            UpdateControlProperty(propName, _fontDialog.Font);
                        }
                    };
                    return btnFont;

                case "ForeColor": // 前景色 → 按钮+颜色对话框
                case "BackColor": // 背景色 → 按钮+颜色对话框
                    Button btnColor = new Button { Text = "选择颜色", Size = new Size(100, 25) };
                    btnColor.Click += (s, e) =>
                    {
                        if (_selectedControl == null) return;
                        _colorDialog.Color = (Color)_selectedControl.GetType().GetProperty(propName).GetValue(_selectedControl);
                        if (_colorDialog.ShowDialog() == DialogResult.OK)
                        {
                            UpdateControlProperty(propName, _colorDialog.Color);
                        }
                    };
                    return btnColor;

                case "AutoSize": // 布尔值 → 复选框
                case "Visible":
                case "Enabled":
                    CheckBox chk = new CheckBox { Text = "启用", Size = new Size(100, 25) };
                    chk.CheckedChanged += (s, e) => UpdateControlProperty(propName, chk.Checked);
                    return chk;

                case "Width": // 数值 → 数值框
                case "Height":
                case "Left":
                case "Top":
                    NumericUpDown nud = new NumericUpDown
                    {
                        Size = new Size(100, 25),
                        Minimum = 0,
                        Maximum = 1000 // 限制最大值，避免控件超出范围
                    };
                    nud.ValueChanged += (s, e) => UpdateControlProperty(propName, (int)nud.Value);
                    return nud;

                default: // 未知属性 → 禁用的文本框
                    TextBox txtDefault = new TextBox { Size = new Size(200, 25), Enabled = false };
                    return txtDefault;
            }
        }

        // 点击Panel时选择内部控件
        private void DisplayPanel_MouseClick(object sender, MouseEventArgs e)
        {
            Panel panel = sender as Panel;
            if (panel == null) return;

            // 获取点击位置的控件
            _selectedControl = panel.GetChildAtPoint(e.Location);

            // 更新选中提示
            Label lblSelectTip = this.Controls["lblSelectTip"] as Label;
            if (_selectedControl != null)
            {
                lblSelectTip.Text = $"当前选中控件：{_selectedControl.Name} ({_selectedControl.GetType().Name})";
                // 加载选中控件的属性到编辑区域
                LoadControlProperties();
                // 启用所有编辑控件
                SetEditorsEnabled(true);
            }
            else
            {
                lblSelectTip.Text = "当前选中控件：无";
                // 清空编辑区域
                ClearPropertyEditors();
                // 禁用所有编辑控件
                SetEditorsEnabled(false);
            }
        }

        // 加载选中控件的属性到编辑控件
        private void LoadControlProperties()
        {
            if (_selectedControl == null) return;

            foreach (var kvp in _propertyEditors)
            {
                string propName = kvp.Key;
                Control editor = kvp.Value;
                PropertyInfo prop = _selectedControl.GetType().GetProperty(propName);

                if (prop == null || !prop.CanRead || !prop.CanWrite)
                {
                    editor.Enabled = false; // 控件无此属性则禁用编辑
                    continue;
                }

                object propValue = prop.GetValue(_selectedControl);
                editor.Enabled = true;

                // 根据编辑控件类型赋值
                switch (editor)
                {
                    case TextBox txt:
                        txt.Text = propValue?.ToString() ?? "";
                        break;
                    case CheckBox chk:
                        chk.Checked = (bool)propValue;
                        break;
                    case NumericUpDown nud:
                        nud.Value = Convert.ToDecimal(propValue);
                        break;
                    case Button btn: // 字体/颜色按钮无需赋值，点击时读取当前值
                        break;
                }
            }
        }

        // 更新控件属性（编辑控件值变化时调用）
        private void UpdateControlProperty(string propName, object value)
        {
            if (_selectedControl == null) return;

            try
            {
                PropertyInfo prop = _selectedControl.GetType().GetProperty(propName);
                if (prop != null && prop.CanWrite)
                {
                    // 类型转换（适配不同属性的类型）
                    object convertedValue = Convert.ChangeType(value, prop.PropertyType);
                    prop.SetValue(_selectedControl, convertedValue);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"修改属性失败：{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // 清空所有属性编辑控件的值
        private void ClearPropertyEditors()
        {
            foreach (var editor in _propertyEditors.Values)
            {
                switch (editor)
                {
                    case TextBox txt: txt.Text = ""; break;
                    case CheckBox chk: chk.Checked = false; break;
                    case NumericUpDown nud: nud.Value = 0; break;
                }
            }
        }

        // 设置所有编辑控件的启用状态
        private void SetEditorsEnabled(bool enabled)
        {
            foreach (var editor in _propertyEditors.Values)
            {
                editor.Enabled = enabled;
            }
        }
    }
}
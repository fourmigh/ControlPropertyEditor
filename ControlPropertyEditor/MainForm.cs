using System.Reflection;

namespace ControlPropertyEditor
{
    public partial class MainForm : Form
    {
        // 当前选中的控件
        private Control _selectedControl;
        // 存储属性编辑控件映射：属性名 -> 编辑控件
        private Dictionary<string, Control> _propertyEditors = new Dictionary<string, Control>();
        // 通用对话框
        private FontDialog _fontDialog;
        private ColorDialog _colorDialog;

        public MainForm()
        {
            InitializeComponent();
            InitializeCustomControls();
        }

        // 初始化自定义控件
        private void InitializeCustomControls()
        {
            // ========== 窗体基础设置 ==========
            this.WindowState = FormWindowState.Maximized; // 最大化显示
            this.Text = "通用控件属性编辑器（支持锚点适配）";

            // ========== 1. 初始化显示面板 ==========
            Panel displayPanel = new Panel
            {
                Name = "displayPanel",
                Size = new Size(800, 300),
                Location = new Point(20, 20),
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.White
            };
            this.Controls.Add(displayPanel);

            // 向Panel中添加测试控件：Label、Button、TextBox
            Label lblMainTitle = new Label
            {
                Name = "lblMainTitle",
                Text = "属性编辑",
                Font = new Font("微软雅黑", 28, FontStyle.Bold),
                ForeColor = Color.FromArgb(0, 90, 180),
                AutoSize = true,
                Location = new Point(40, 30)
            };
            lblMainTitle.Click += Control_Click;
            displayPanel.Controls.Add(lblMainTitle);

            Button btnTest = new Button
            {
                Name = "btnTest",
                Text = "测试按钮",
                Size = new Size(120, 40),
                Location = new Point(40, 100),
                BackColor = Color.LightBlue
            };
            btnTest.Click += Control_Click;
            displayPanel.Controls.Add(btnTest);

            TextBox txtTest = new TextBox
            {
                Name = "txtTest",
                Text = "测试文本框",
                Size = new Size(200, 30),
                Location = new Point(200, 100)
            };
            txtTest.Click += Control_Click;
            displayPanel.Controls.Add(txtTest);

            // ========== 2. 初始化控件选择提示 ==========
            int editY = 340; // 编辑区Y坐标
            Label lblSelectTip = new Label
            {
                Text = "当前选中控件：无",
                Size = new Size(400, 25),
                Location = new Point(20, editY),
                ForeColor = Color.Red,
                Font = new Font("微软雅黑", 10, FontStyle.Bold)
            };
            lblSelectTip.Name = "lblSelectTip";
            this.Controls.Add(lblSelectTip);

            // ========== 新增：锚点预设选择区域 ==========
            int anchorPanelY = editY + 20;
            // 锚点预设标签
            Label lblAnchorPreset = new Label
            {
                Text = "锚点预设：",
                Size = new Size(100, 25),
                Location = new Point(20, anchorPanelY),
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("微软雅黑", 9)
            };
            this.Controls.Add(lblAnchorPreset);

            // 锚点预设下拉框（绑定AnchorHelper的AnchorPoint枚举）
            ComboBox cboAnchorPreset = new ComboBox
            {
                Name = "cboAnchorPreset",
                Size = new Size(180, 25),
                Location = new Point(130, anchorPanelY),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Enabled = false
            };
            // 加载AnchorHelper中的锚点预设枚举
            foreach (var anchorPoint in Enum.GetValues(typeof(AnchorHelper.AnchorPoint)))
            {
                cboAnchorPreset.Items.Add(anchorPoint);
            }
            // 选择事件：应用锚点预设
            cboAnchorPreset.SelectedIndexChanged += (s, e) =>
            {
                if (_selectedControl != null && cboAnchorPreset.SelectedItem != null)
                {
                    var anchorPoint = (AnchorHelper.AnchorPoint)cboAnchorPreset.SelectedItem;
                    // 使用AnchorHelper设置锚点
                    AnchorHelper.SetControlAnchorPoint(_selectedControl,
                        _selectedControl.Parent ?? this, // 优先取父容器，无则取主窗体
                        anchorPoint, 20);
                    // 同步更新原有Anchor下拉框的值
                    LoadControlProperties();
                }
            };
            this.Controls.Add(cboAnchorPreset);

            // 自动适配按钮（绑定父容器大小变化事件）
            Button btnBindAutoAdapt = new Button
            {
                Name = "btnBindAutoAdapt",
                Text = "绑定自动适配",
                Size = new Size(100, 25),
                Location = new Point(320, anchorPanelY),
                Enabled = false
            };
            btnBindAutoAdapt.Click += (s, e) =>
            {
                if (_selectedControl != null && cboAnchorPreset.SelectedItem != null)
                {
                    var anchorPoint = (AnchorHelper.AnchorPoint)cboAnchorPreset.SelectedItem;
                    Control parent = _selectedControl.Parent ?? this;
                    // 使用AnchorHelper的扩展方法绑定自动适配
                    _selectedControl.BindAutoAdapt(parent, anchorPoint, 20);
                    MessageBox.Show($"已为 {_selectedControl.Name} 绑定自动适配！父容器大小变化时会自动调整位置",
                        "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            };
            this.Controls.Add(btnBindAutoAdapt);
            editY = anchorPanelY + 40; // 更新编辑区Y坐标

            // ========== 3. 初始化通用对话框 ==========
            _fontDialog = new FontDialog { ShowColor = false };
            _colorDialog = new ColorDialog { FullOpen = true };

            // ========== 4. 初始化属性编辑控件（动态生成） ==========
            editY += 30;
            // 可编辑属性列表（基础属性+布局属性）
            string[] editableProperties = new[]
            {
                // 基础属性
                "Text", "Font", "ForeColor", "BackColor", "AutoSize",
                "Width", "Height", "Left", "Top", "Visible", "Enabled",
                // 布局属性
                "Dock", "Anchor", "Margin", "Padding"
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
                    Name = $"lbl{propName}",
                    Font = new Font("微软雅黑", 9)
                };
                this.Controls.Add(lblProp);

                // 根据属性名创建对应的编辑控件
                Control editorControl = CreatePropertyEditorControl(propName);
                editorControl.Location = new Point(130, editY);
                editorControl.Name = $"editor{propName}";
                editorControl.Enabled = false; // 初始禁用，未选择控件时
                this.Controls.Add(editorControl);

                // 将编辑控件加入映射表
                _propertyEditors.Add(propName, editorControl);

                editY += 35; // 增加间距，防止控件重叠
            }
        }

        // 根据属性名创建对应的编辑控件
        private Control CreatePropertyEditorControl(string propName)
        {
            switch (propName)
            {
                case "Text": // 文本内容 → 文本框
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

                case "Width": // 数值 → 数值输入框
                case "Height":
                case "Left":
                case "Top":
                    NumericUpDown nud = new NumericUpDown
                    {
                        Size = new Size(100, 25),
                        Minimum = 0,
                        Maximum = 2000,
                        DecimalPlaces = 0
                    };
                    nud.ValueChanged += (s, e) => UpdateControlProperty(propName, (int)nud.Value);
                    return nud;

                case "Dock": // 布局-Dock → 下拉框
                    ComboBox cboDock = new ComboBox
                    {
                        Size = new Size(150, 25),
                        DropDownStyle = ComboBoxStyle.DropDownList
                    };
                    cboDock.Items.AddRange(Enum.GetNames(typeof(DockStyle)));
                    cboDock.SelectedIndexChanged += (s, e) =>
                    {
                        if (cboDock.SelectedIndex >= 0)
                        {
                            DockStyle dockStyle = (DockStyle)Enum.Parse(typeof(DockStyle), cboDock.SelectedItem.ToString());
                            UpdateControlProperty(propName, dockStyle);
                        }
                    };
                    return cboDock;

                case "Anchor": // 布局-Anchor → 下拉框
                    ComboBox cboAnchor = new ComboBox
                    {
                        Size = new Size(150, 25),
                        DropDownStyle = ComboBoxStyle.DropDownList
                    };
                    // 预设Anchor选项（使用AnchorHelper保证解析/格式化逻辑一致）
                    cboAnchor.Items.AddRange(new[] {
                        "None", "Top", "Bottom", "Left", "Right",
                        "Top, Left", "Top, Right", "Bottom, Left", "Bottom, Right",
                        "Top, Left, Right", "Bottom, Left, Right",
                        "Top, Bottom, Left", "Top, Bottom, Right",
                        "Top, Bottom, Left, Right"
                    });
                    cboAnchor.SelectedIndexChanged += (s, e) =>
                    {
                        if (cboAnchor.SelectedIndex >= 0)
                        {
                            // 使用AnchorHelper解析
                            AnchorStyles anchorStyle = AnchorHelper.ParseAnchorStyle(cboAnchor.SelectedItem.ToString());
                            UpdateControlProperty(propName, anchorStyle);
                        }
                    };
                    return cboAnchor;

                case "Margin": // 布局-Margin → 文本框（格式：左,上,右,下）
                case "Padding": // 布局-Padding → 文本框（格式：左,上,右,下）
                    TextBox txtMarginPadding = new TextBox { Size = new Size(200, 25), PlaceholderText = "格式：左,上,右,下（例如5,5,5,5）" };
                    txtMarginPadding.Leave += (s, e) =>
                    {
                        try
                        {
                            string[] values = txtMarginPadding.Text.Split(',');
                            if (values.Length == 4)
                            {
                                int left = int.Parse(values[0].Trim());
                                int top = int.Parse(values[1].Trim());
                                int right = int.Parse(values[2].Trim());
                                int bottom = int.Parse(values[3].Trim());
                                Padding padding = new Padding(left, top, right, bottom);
                                UpdateControlProperty(propName, padding);
                            }
                            else
                            {
                                MessageBox.Show("格式错误！请输入：左,上,右,下（英文逗号分隔）", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            }
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show($"解析失败：{ex.Message}", "提示", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    };
                    return txtMarginPadding;

                default: // 未知属性 → 禁用的文本框
                    TextBox txtDefault = new TextBox { Size = new Size(200, 25), Enabled = false };
                    return txtDefault;
            }
        }

        // 控件点击事件：识别选中的控件
        private void Control_Click(object sender, EventArgs e)
        {
            _selectedControl = sender as Control;

            // 显示选择提示
            Label lblSelectTip = this.Controls["lblSelectTip"] as Label;
            if (_selectedControl != null)
            {
                lblSelectTip.Text = $"当前选中控件：{_selectedControl.Name} ({_selectedControl.GetType().Name})";
                LoadControlProperties(); // 加载选中控件的属性
                SetEditorsEnabled(true); // 启用编辑控件

                // 启用锚点预设控件
                this.Controls["cboAnchorPreset"].Enabled = true;
                this.Controls["btnBindAutoAdapt"].Enabled = true;
            }
            else
            {
                lblSelectTip.Text = "当前选中控件：无";
                ClearPropertyEditors(); // 清空编辑控件
                SetEditorsEnabled(false); // 禁用编辑控件

                // 禁用锚点预设控件
                this.Controls["cboAnchorPreset"].Enabled = false;
                this.Controls["btnBindAutoAdapt"].Enabled = false;
                // 清空锚点预设选择
                (this.Controls["cboAnchorPreset"] as ComboBox).SelectedIndex = -1;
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
                    editor.Enabled = false;
                    continue;
                }

                object propValue = prop.GetValue(_selectedControl);
                editor.Enabled = true;

                // 根据编辑控件类型赋值
                switch (editor)
                {
                    case TextBox txt:
                        if (propName == "Margin" || propName == "Padding")
                        {
                            Padding padding = (Padding)propValue;
                            txt.Text = $"{padding.Left},{padding.Top},{padding.Right},{padding.Bottom}";
                        }
                        else
                        {
                            txt.Text = propValue?.ToString() ?? "";
                        }
                        break;
                    case CheckBox chk:
                        chk.Checked = (bool)propValue;
                        break;
                    case NumericUpDown nud:
                        nud.Value = Convert.ToDecimal(propValue);
                        break;
                    case ComboBox cbo:
                        if (propName == "Dock")
                        {
                            cbo.SelectedItem = propValue.ToString();
                        }
                        else if (propName == "Anchor")
                        {
                            // 使用AnchorHelper格式化显示
                            AnchorStyles anchor = (AnchorStyles)propValue;
                            cbo.SelectedItem = AnchorHelper.FormatAnchorStyle(anchor);
                        }
                        break;
                    case Button btn: // 字体/颜色按钮无需赋值
                        break;
                }
            }
        }

        // 更新控件属性：编辑控件值变化时触发
        private void UpdateControlProperty(string propName, object value)
        {
            if (_selectedControl == null) return;

            try
            {
                PropertyInfo prop = _selectedControl.GetType().GetProperty(propName);
                if (prop != null && prop.CanWrite)
                {
                    object convertedValue = Convert.ChangeType(value, prop.PropertyType);
                    prop.SetValue(_selectedControl, convertedValue);
                    // 同步刷新编辑控件显示（防止赋值后显示不一致）
                    LoadControlProperties();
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
                    case ComboBox cbo: cbo.SelectedIndex = -1; break;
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
            // 控制锚点预设控件
            if (this.Controls["cboAnchorPreset"] != null)
                this.Controls["cboAnchorPreset"].Enabled = enabled;
            if (this.Controls["btnBindAutoAdapt"] != null)
                this.Controls["btnBindAutoAdapt"].Enabled = enabled;
        }
    }
}
namespace ControlPropertyEditor
{
    /// <summary>
    /// 控件锚点对齐工具类（封装所有组合锚点逻辑）
    /// </summary>
    public static class AnchorHelper
    {
        /// <summary>
        /// 锚点组合枚举（覆盖所有核心两两组合）
        /// </summary>
        public enum AnchorPoint
        {
            /// <summary>左上角</summary>
            TopLeft,
            /// <summary>右上角</summary>
            TopRight,
            /// <summary>左下角</summary>
            BottomLeft,
            /// <summary>右下角</summary>
            BottomRight,
            /// <summary>水平中心+顶部</summary>
            CenterX_Top,
            /// <summary>水平中心+底部</summary>
            CenterX_Bottom,
            /// <summary>垂直中心+左侧</summary>
            CenterY_Left,
            /// <summary>垂直中心+右侧</summary>
            CenterY_Right,
            /// <summary>正中心（水平+垂直）</summary>
            CenterX_CenterY
        }

        /// <summary>
        /// 根据锚点组合设置控件的对齐位置
        /// </summary>
        /// <param name="ctrl">目标控件</param>
        /// <param name="parent">父容器（对齐参考）</param>
        /// <param name="anchorPoint">锚点组合类型</param>
        /// <param name="margin">控件与父容器边缘的边距（默认20像素）</param>
        /// <exception cref="ArgumentNullException">控件/父容器为null时抛出</exception>
        public static void SetControlAnchorPoint(Control ctrl, Control parent, AnchorPoint anchorPoint, int margin = 20)
        {
            // 空值校验（提升健壮性）
            if (ctrl == null)
                throw new ArgumentNullException(nameof(ctrl), "目标控件不能为null");
            if (parent == null)
                throw new ArgumentNullException(nameof(parent), "父容器不能为null");

            int x = 0, y = 0;
            // 根据锚点组合计算X/Y坐标，并设置Anchor属性
            switch (anchorPoint)
            {
                case AnchorPoint.TopLeft:
                    x = margin;
                    y = margin;
                    ctrl.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                    break;
                case AnchorPoint.TopRight:
                    x = parent.Width - margin - ctrl.Width;
                    y = margin;
                    ctrl.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                    break;
                case AnchorPoint.BottomLeft:
                    x = margin;
                    y = parent.Height - margin - ctrl.Height;
                    ctrl.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
                    break;
                case AnchorPoint.BottomRight:
                    x = parent.Width - margin - ctrl.Width;
                    y = parent.Height - margin - ctrl.Height;
                    ctrl.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
                    break;
                case AnchorPoint.CenterX_Top:
                    x = parent.Width / 2 - ctrl.Width / 2;
                    y = margin;
                    ctrl.Anchor = AnchorStyles.Top;
                    break;
                case AnchorPoint.CenterX_Bottom:
                    x = parent.Width / 2 - ctrl.Width / 2;
                    y = parent.Height - margin - ctrl.Height;
                    ctrl.Anchor = AnchorStyles.Bottom;
                    break;
                case AnchorPoint.CenterY_Left:
                    x = margin;
                    y = parent.Height / 2 - ctrl.Height / 2;
                    ctrl.Anchor = AnchorStyles.Left;
                    break;
                case AnchorPoint.CenterY_Right:
                    x = parent.Width - margin - ctrl.Width;
                    y = parent.Height / 2 - ctrl.Height / 2;
                    ctrl.Anchor = AnchorStyles.Right;
                    break;
                case AnchorPoint.CenterX_CenterY:
                    x = parent.Width / 2 - ctrl.Width / 2;
                    y = parent.Height / 2 - ctrl.Height / 2;
                    ctrl.Anchor = AnchorStyles.None;
                    break;
            }

            // 应用最终坐标（确保坐标在父容器范围内，避免负数）
            ctrl.Location = new Point(
                Math.Max(0, x),
                Math.Max(0, y)
            );
        }

        /// <summary>
        /// 绑定父容器大小变化事件，让控件自动适配锚点位置
        /// </summary>
        /// <param name="ctrl">目标控件</param>
        /// <param name="parent">父容器</param>
        /// <param name="anchorPoint">锚点组合类型</param>
        /// <param name="margin">边距</param>
        public static void BindAutoAdapt(this Control ctrl, Control parent, AnchorPoint anchorPoint, int margin = 20)
        {
            // 扩展方法：给Control类新增自动适配方法
            parent.SizeChanged += (s, e) =>
            {
                SetControlAnchorPoint(ctrl, parent, anchorPoint, margin);
            };
        }

        /// <summary>
        /// 解析字符串为AnchorStyles枚举（适配MainForm的下拉框文本）
        /// </summary>
        /// <param name="anchorText">锚点文本（如"Top, Left"）</param>
        /// <returns>解析后的AnchorStyles</returns>
        public static AnchorStyles ParseAnchorStyle(string anchorText)
        {
            if (string.IsNullOrWhiteSpace(anchorText)) return AnchorStyles.None;

            AnchorStyles result = AnchorStyles.None;
            string[] parts = anchorText.Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (string part in parts)
            {
                if (Enum.TryParse<AnchorStyles>(part, out var style))
                {
                    result |= style;
                }
            }
            return result;
        }

        /// <summary>
        /// 将AnchorStyles格式化为友好字符串（适配MainForm的下拉框显示）
        /// </summary>
        /// <param name="anchor">锚点枚举</param>
        /// <returns>格式化后的字符串</returns>
        public static string FormatAnchorStyle(AnchorStyles anchor)
        {
            if (anchor == AnchorStyles.None) return "None";

            List<string> parts = new List<string>();
            if ((anchor & AnchorStyles.Top) != 0) parts.Add("Top");
            if ((anchor & AnchorStyles.Bottom) != 0) parts.Add("Bottom");
            if ((anchor & AnchorStyles.Left) != 0) parts.Add("Left");
            if ((anchor & AnchorStyles.Right) != 0) parts.Add("Right");

            return string.Join(", ", parts);
        }
    }
}
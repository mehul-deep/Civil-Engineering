using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Reflection;
using System.Windows.Forms;

namespace WaterTankTool_WFA
{
    public enum InputFormCategory
    {
        Model,
        Material,
        Wind,
        Seismic,
        Snow,
        Gravity,
        Foundation,
        Results
    }

    /// <summary>
    /// Universal Modern Engineering Input Form Theme & Micro-Animation Engine.
    /// Applies a branded executive header banner (with animated shimmer accent & live tank-mode pill),
    /// smooth dialog entrance fade-in, elevated card-style GroupBoxes, animated focus-glow input fields,
    /// smooth hover-animated rounded buttons, and modern DataGridView styling — strictly presentation-only
    /// with ZERO changes to engineering calculations, control names, bindings, or database logic.
    /// </summary>
    public static class ModernInputFormTheme
    {
        private const int HeaderHeight = 58;
        private const string AppliedTagKey = "__ModernInputThemeApplied__";

        private static readonly Color CanvasBg = Color.FromArgb(241, 245, 249);
        private static readonly Color CardBg = Color.White;
        private static readonly Color CardBorder = Color.FromArgb(203, 213, 225);
        private static readonly Color TextPrimary = Color.FromArgb(15, 23, 42);
        private static readonly Color TextLabel = Color.FromArgb(51, 65, 85);
        private static readonly Color TextMuted = Color.FromArgb(100, 116, 139);
        private static readonly Color ReadOnlyBg = Color.FromArgb(241, 245, 249);
        private static readonly Color ReadOnlyFg = Color.FromArgb(71, 85, 105);
        private static readonly Color AccentBlue = Color.FromArgb(2, 132, 199);
        private static readonly Color AccentBlueHover = Color.FromArgb(3, 105, 161);
        private static readonly Color AccentBluePress = Color.FromArgb(7, 89, 133);
        private static readonly Color HoverSoftBlue = Color.FromArgb(125, 211, 252);
        private static readonly Color DangerRed = Color.FromArgb(220, 38, 38);
        private static readonly Color DangerRedBg = Color.FromArgb(254, 242, 242);
        private static readonly Color DangerRedBorder = Color.FromArgb(252, 165, 165);

        private static readonly HashSet<IntPtr> StyledHandles = new HashSet<IntPtr>();

        /// <summary>
        /// Attaches the modern input form theme safely so it runs AFTER existing Load handlers
        /// (ensuring dynamically constructed Multi-Leg / Single-Leg controls are already created).
        /// </summary>
        public static void Attach(
            Form form,
            string title,
            string subtitle,
            InputFormCategory category = InputFormCategory.Model,
            bool addHeader = true)
        {
            if (form == null) return;

            if (form.IsHandleCreated)
            {
                ApplyNow(form, title, subtitle, category, addHeader);
            }
            else
            {
                form.Load += (s, e) => ApplyNow(form, title, subtitle, category, addHeader);
            }
        }

        /// <summary>
        /// Applies the modern theme immediately. Safe to call at the end of Form_Load or constructor.
        /// </summary>
        public static void ApplyNow(
            Form form,
            string title,
            string subtitle,
            InputFormCategory category = InputFormCategory.Model,
            bool addHeader = true)
        {
            if (form == null || form.IsDisposed) return;
            if (Equals(form.Tag, AppliedTagKey)) return;
            form.Tag = AppliedTagKey;

            Color accent = GetCategoryAccent(category);

            form.SuspendLayout();
            try
            {
                EnableDoubleBuffering(form);
                form.BackColor = CanvasBg;
                form.ForeColor = TextPrimary;

                // 1. Insert Executive Header Banner cleanly without breaking Dock/Anchor layouts
                HeaderBannerPanel? header = null;
                if (addHeader)
                {
                    header = InsertHeaderBanner(form, title, subtitle, category, accent);
                }

                // 2. Style all controls recursively & wire focus/hover micro-animations
                var animHost = new FormAnimationHost(form, accent, header);
                StyleControlsRecursive(form, animHost, accent, header);

                // 2b. Safety guard: guarantee no Label ever overlaps a neighbor input box on any DPI
                PreventLabelInputOverlapRecursive(form, header);

                // 3. Re-center neatly on screen/parent if dialog grew taller for the header
                if (addHeader && form.StartPosition == FormStartPosition.CenterScreen)
                {
                    var wa = Screen.GetWorkingArea(form);
                    int x = Math.Max(wa.Left + 10, wa.Left + (wa.Width - form.Width) / 2);
                    int y = Math.Max(wa.Top + 10, wa.Top + (wa.Height - form.Height) / 2);
                    form.Location = new Point(x, y);
                }

                // 4. Smooth entrance fade-in + header shimmer when shown
                animHost.AttachEntranceAnimation();
            }
            finally
            {
                form.ResumeLayout(true);
            }
        }

        private static HeaderBannerPanel InsertHeaderBanner(
            Form form,
            string title,
            string subtitle,
            InputFormCategory category,
            Color accent)
        {
            // Snapshot original anchors of non-docked top-level controls so resizing doesn't double-shift them
            var savedAnchors = new List<(Control Ctrl, AnchorStyles Anchor)>();
            foreach (Control c in form.Controls)
            {
                if (c.Dock == DockStyle.None)
                {
                    savedAnchors.Add((c, c.Anchor));
                    c.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                }
            }

            // Expand form height by HeaderHeight (respecting MaximumSize and screen working area)
            var wa = Screen.GetWorkingArea(form);
            int targetClientH = form.ClientSize.Height + HeaderHeight;
            int maxAllowedClientH = Math.Max(300, wa.Height - (form.Height - form.ClientSize.Height) - 36);

            if (form.MaximumSize.Height > 0 && form.MaximumSize.Height < form.Height + HeaderHeight)
            {
                form.MaximumSize = new Size(form.MaximumSize.Width, form.MaximumSize.Height + HeaderHeight);
            }

            if (targetClientH > maxAllowedClientH)
            {
                form.ClientSize = new Size(form.ClientSize.Width, maxAllowedClientH);
                form.AutoScroll = true;
            }
            else
            {
                form.ClientSize = new Size(form.ClientSize.Width, targetClientH);
            }

            // Shift all non-docked top-level controls down below the banner
            foreach (var item in savedAnchors)
            {
                item.Ctrl.Top += HeaderHeight;
                item.Ctrl.Anchor = item.Anchor;
            }

            // Add docked banner at top; SendToBack ensures any DockStyle.Fill control docks BELOW it
            var header = new HeaderBannerPanel(title, subtitle, category, accent)
            {
                Dock = DockStyle.Top,
                Height = HeaderHeight
            };
            form.Controls.Add(header);
            header.SendToBack();

            // If no DockStyle.Fill controls exist, keep header visually above shifted controls on scroll
            bool hasDockedFill = false;
            foreach (Control c in form.Controls)
            {
                if (c != header && c.Dock == DockStyle.Fill)
                {
                    hasDockedFill = true;
                    break;
                }
            }
            if (!hasDockedFill)
            {
                header.BringToFront();
            }

            return header;
        }

        private static void StyleControlsRecursive(
            Control parent,
            FormAnimationHost animHost,
            Color accent,
            Control? skipControl)
        {
            if (parent == skipControl) return;

            // Ensure parent paints animated focus/hover rings cleanly for its child inputs
            if (parent is Form || parent is GroupBox || parent is Panel || parent is TabPage)
            {
                EnableDoubleBuffering(parent);
                animHost.RegisterContainerForFocusRings(parent);
            }

            foreach (Control ctrl in parent.Controls)
            {
                if (ctrl == skipControl) continue;

                switch (ctrl)
                {
                    case GroupBox gb:
                        StyleGroupBox(gb, accent);
                        StyleControlsRecursive(gb, animHost, accent, skipControl);
                        break;

                    case Panel pnl:
                        if (pnl.BackColor == SystemColors.Control || pnl.BackColor == Color.Transparent)
                        {
                            pnl.BackColor = parent is GroupBox ? CardBg : CanvasBg;
                        }
                        StyleControlsRecursive(pnl, animHost, accent, skipControl);
                        break;

                    case TabControl tc:
                        tc.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Regular);
                        foreach (TabPage tp in tc.TabPages)
                        {
                            tp.BackColor = Color.White;
                            StyleControlsRecursive(tp, animHost, accent, skipControl);
                        }
                        break;

                    case TextBox tb:
                        StyleTextBox(tb, animHost);
                        break;

                    case MaskedTextBox mtb:
                        StyleMaskedTextBox(mtb, animHost);
                        break;

                    case ComboBox cb:
                        StyleComboBox(cb, animHost);
                        break;

                    case NumericUpDown nud:
                        StyleNumericUpDown(nud, animHost);
                        break;

                    case RichTextBox rtb:
                        StyleRichTextBox(rtb, animHost);
                        break;

                    case Button btn:
                        StyleButton(btn, animHost, accent);
                        break;

                    case DataGridView dgv:
                        StyleDataGridView(dgv);
                        break;

                    case Label lbl:
                        StyleLabel(lbl);
                        break;

                    case CheckBox chk:
                        chk.Font = new Font("Segoe UI", 9F, chk.Font.Style);
                        chk.ForeColor = TextPrimary;
                        chk.BackColor = Color.Transparent;
                        break;

                    case RadioButton rb:
                        rb.Font = new Font("Segoe UI Semibold", 9.25F, FontStyle.Regular);
                        rb.ForeColor = rb.Enabled ? TextPrimary : TextMuted;
                        rb.BackColor = Color.Transparent;
                        break;

                    case PictureBox pb:
                        StylePictureBox(pb, animHost);
                        break;

                    default:
                        if (ctrl.HasChildren)
                        {
                            StyleControlsRecursive(ctrl, animHost, accent, skipControl);
                        }
                        break;
                }
            }
        }

        private static void StyleGroupBox(GroupBox gb, Color accent)
        {
            EnableDoubleBuffering(gb);
            gb.BackColor = CardBg;
            // IMPORTANT: Do NOT change gb.Font to Bold! GroupBox.Font cascades to every child Label,
            // making them bold and 30-50px wider so they collide with adjacent TextBoxes.
            // Our custom Paint draws the GroupBox header title in its own crisp bold hdrFont.

            gb.Paint += (s, e) =>
            {
                if (s is not GroupBox box) return;
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

                Color outerBg = box.Parent?.BackColor ?? CanvasBg;
                if (outerBg == Color.Transparent) outerBg = CanvasBg;

                int topY = 8;
                Rectangle cardRect = new Rectangle(1, topY, box.Width - 3, box.Height - topY - 2);

                // Cleanly mask ONLY the default Win32 GroupBox outer gray border strip (NEVER fills interior,
                // so custom GroupBox.Paint drawings like AnchorBoltParameters's red db bracket stay intact!)
                using (var outerBrush = new SolidBrush(outerBg))
                {
                    g.FillRectangle(outerBrush, 0, 0, box.Width, topY + 2);
                    g.FillRectangle(outerBrush, 0, box.Height - 3, box.Width, 4);
                    g.FillRectangle(outerBrush, 0, 0, 2, box.Height);
                    g.FillRectangle(outerBrush, box.Width - 3, 0, 4, box.Height);
                }

                // Cover old top border line cleanly with a thin 5px strip so controls near Y=16..22 are never clipped
                using (var whiteTop = new SolidBrush(CardBg))
                {
                    g.FillRectangle(whiteTop, 2, topY + 1, box.Width - 5, 5);
                }

                // Draw crisp rounded card border
                using (var path = CreateRoundedRect(cardRect, 8))
                using (var borderPen = new Pen(CardBorder, 1.2f))
                {
                    g.DrawPath(borderPen, path);
                }

                // Draw crisp header title pill with category accent indicator
                string headerText = box.Text?.Trim() ?? "";
                if (!string.IsNullOrEmpty(headerText))
                {
                    using var hdrFont = new Font("Segoe UI Semibold", 8.75F, FontStyle.Bold);
                    SizeF txtSz = g.MeasureString(headerText, hdrFont);
                    RectangleF pillRect = new RectangleF(12, 0, txtSz.Width + 18, 17);

                    using (var pillBg = new SolidBrush(CardBg))
                        g.FillRectangle(pillBg, pillRect);

                    // Small rounded accent bar on left of title
                    using (var accentBrush = new SolidBrush(accent))
                    using (var accentPath = CreateRoundedRect(new Rectangle(14, 3, 4, 11), 2))
                        g.FillPath(accentBrush, accentPath);

                    using (var txtBrush = new SolidBrush(Color.FromArgb(15, 41, 66)))
                        g.DrawString(headerText, hdrFont, txtBrush, 21, 1);
                }
            };
        }

        private static void StyleTextBox(TextBox tb, FormAnimationHost animHost)
        {
            tb.Font = new Font("Segoe UI", 8.75F, FontStyle.Regular);
            tb.BorderStyle = BorderStyle.FixedSingle;

            void ApplyReadOnlyVisual()
            {
                if (tb.ReadOnly || !tb.Enabled)
                {
                    tb.BackColor = ReadOnlyBg;
                    tb.ForeColor = ReadOnlyFg;
                }
                else
                {
                    tb.BackColor = Color.White;
                    tb.ForeColor = TextPrimary;
                }
            }

            ApplyReadOnlyVisual();
            tb.ReadOnlyChanged += (_, _) => ApplyReadOnlyVisual();
            tb.EnabledChanged += (_, _) => ApplyReadOnlyVisual();

            animHost.RegisterInputControl(tb);
        }

        private static void StyleMaskedTextBox(MaskedTextBox mtb, FormAnimationHost animHost)
        {
            mtb.Font = new Font("Segoe UI", 8.75F, FontStyle.Regular);
            mtb.BorderStyle = BorderStyle.FixedSingle;
            mtb.BackColor = mtb.ReadOnly || !mtb.Enabled ? ReadOnlyBg : Color.White;
            mtb.ForeColor = mtb.ReadOnly || !mtb.Enabled ? ReadOnlyFg : TextPrimary;
            animHost.RegisterInputControl(mtb);
        }

        private static void StyleComboBox(ComboBox cb, FormAnimationHost animHost)
        {
            cb.Font = new Font("Segoe UI", 8.75F, FontStyle.Regular);
            cb.FlatStyle = FlatStyle.Flat;
            cb.BackColor = cb.Enabled ? Color.White : ReadOnlyBg;
            cb.ForeColor = cb.Enabled ? TextPrimary : ReadOnlyFg;
            animHost.RegisterInputControl(cb);
        }

        private static void StyleNumericUpDown(NumericUpDown nud, FormAnimationHost animHost)
        {
            nud.Font = new Font("Segoe UI", 8.75F, FontStyle.Regular);
            nud.BorderStyle = BorderStyle.FixedSingle;
            nud.BackColor = nud.ReadOnly || !nud.Enabled ? ReadOnlyBg : Color.White;
            nud.ForeColor = nud.ReadOnly || !nud.Enabled ? ReadOnlyFg : TextPrimary;
            animHost.RegisterInputControl(nud);
        }

        private static void PreventLabelInputOverlapRecursive(Control container, Control? skipControl)
        {
            if (container == skipControl) return;

            var labels = new List<Label>();
            var inputs = new List<Control>();

            foreach (Control c in container.Controls)
            {
                if (c == skipControl || !c.Visible) continue;
                if (c is Label lbl && lbl.AutoSize)
                    labels.Add(lbl);
                else if (c is TextBox || c is MaskedTextBox || c is ComboBox || c is NumericUpDown || c is Button)
                    inputs.Add(c);

                if (c.HasChildren && c is not NumericUpDown)
                    PreventLabelInputOverlapRecursive(c, skipControl);
            }

            foreach (var lbl in labels)
            {
                // Find the closest control immediately to the right of this label on the same row
                int nearestRightObstacle = int.MaxValue;
                foreach (var inp in inputs)
                {
                    bool sameRow = Math.Abs((lbl.Top + lbl.Height / 2) - (inp.Top + inp.Height / 2)) <= 12;
                    if (sameRow && inp.Left > lbl.Left && inp.Left < nearestRightObstacle)
                    {
                        nearestRightObstacle = inp.Left;
                    }
                }

                if (nearestRightObstacle < int.MaxValue)
                {
                    int maxRight = nearestRightObstacle - 5;
                    if (lbl.Right > maxRight && maxRight > lbl.Left + 24)
                    {
                        // Gently reduce font size in 0.5pt steps (down to 7.75pt) if needed to prevent overlap
                        float sz = lbl.Font.Size;
                        while (lbl.Right > maxRight && sz > 7.75F)
                        {
                            sz -= 0.5F;
                            lbl.Font = new Font(lbl.Font.FontFamily, sz, lbl.Font.Style);
                        }
                        // If still wider (e.g. very long text on high DPI), constrain width cleanly with ellipsis
                        if (lbl.Right > maxRight)
                        {
                            lbl.AutoSize = false;
                            lbl.Width = Math.Max(24, maxRight - lbl.Left);
                            lbl.Height = Math.Max(lbl.Height, 18);
                            lbl.AutoEllipsis = true;
                        }
                    }
                }
            }
        }

        private static void StyleRichTextBox(RichTextBox rtb, FormAnimationHost animHost)
        {
            rtb.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            rtb.BorderStyle = BorderStyle.None;
            rtb.BackColor = Color.FromArgb(239, 246, 255);
            rtb.ForeColor = Color.FromArgb(30, 58, 95);
            animHost.RegisterNoteBox(rtb);
        }

        private static void StylePictureBox(PictureBox pb, FormAnimationHost animHost)
        {
            if (pb.BackColor == SystemColors.Control)
            {
                pb.BackColor = Color.White;
            }
            animHost.RegisterFramedVisual(pb);
        }

        private static void StyleLabel(Label lbl)
        {
            // Preserve intentional semantic colors (Red dimension labels, Blue info notes, Green PASS text, etc.)
            bool isDefaultColor =
                lbl.ForeColor == SystemColors.ControlText ||
                lbl.ForeColor == Color.Black ||
                lbl.ForeColor == Color.Empty ||
                lbl.ForeColor == SystemColors.WindowText;

            if (isDefaultColor)
            {
                lbl.ForeColor = TextLabel;
            }

            // Preserve intentional bold/large/small diagram fonts while upgrading default Microsoft Sans Serif
            string family = lbl.Font.FontFamily.Name;
            if (family.Equals("Microsoft Sans Serif", StringComparison.OrdinalIgnoreCase) ||
                family.Equals("Arial", StringComparison.OrdinalIgnoreCase))
            {
                float sz = Math.Max(7.5F, lbl.Font.Size);
                lbl.Font = new Font("Segoe UI", sz, lbl.Font.Style);
            }

            if (lbl.BackColor == SystemColors.Control)
            {
                lbl.BackColor = Color.Transparent;
            }
        }

        private static void StyleDataGridView(DataGridView dgv)
        {
            EnableDoubleBuffering(dgv);
            dgv.BackgroundColor = Color.White;
            dgv.BorderStyle = BorderStyle.None;
            dgv.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            dgv.GridColor = Color.FromArgb(226, 232, 240);
            dgv.EnableHeadersVisualStyles = false;
            dgv.RowHeadersVisible = false;
            dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgv.RowTemplate.Height = Math.Max(28, dgv.RowTemplate.Height);

            dgv.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            dgv.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgv.ColumnHeadersHeight = Math.Max(34, dgv.ColumnHeadersHeight);
            dgv.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.FromArgb(22, 43, 68),
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold),
                Alignment = DataGridViewContentAlignment.MiddleLeft,
                Padding = new Padding(8, 0, 8, 0),
                SelectionBackColor = Color.FromArgb(22, 43, 68),
                SelectionForeColor = Color.White
            };

            dgv.DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.White,
                ForeColor = TextPrimary,
                Font = new Font("Segoe UI", 9F, FontStyle.Regular),
                SelectionBackColor = Color.FromArgb(224, 242, 254),
                SelectionForeColor = Color.FromArgb(12, 74, 110),
                Padding = new Padding(8, 3, 8, 3)
            };

            dgv.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.FromArgb(248, 250, 252),
                ForeColor = TextPrimary,
                SelectionBackColor = Color.FromArgb(224, 242, 254),
                SelectionForeColor = Color.FromArgb(12, 74, 110)
            };
        }

        private enum ButtonKind { Primary, Secondary, Danger, InfoBadge, ImageTile }

        private static void StyleButton(Button btn, FormAnimationHost animHost, Color categoryAccent)
        {
            // Keep image-tile buttons (like OutputModal) intact with sleek animated card border hover!
            if (btn.BackgroundImage != null || btn.Image != null)
            {
                btn.FlatStyle = FlatStyle.Flat;
                btn.FlatAppearance.BorderSize = 0;
                btn.Cursor = Cursors.Hand;
                animHost.RegisterAnimatedButton(btn, ButtonKind.ImageTile, categoryAccent);
                return;
            }

            string text = (btn.Text ?? "").Trim();
            string lower = text.ToLowerInvariant();

            ButtonKind kind;
            if ((btn.Width <= 32 && btn.Height <= 32) && (text == "?" || text == "i" || btn.Name.Contains("info", StringComparison.OrdinalIgnoreCase)))
            {
                kind = ButtonKind.InfoBadge;
            }
            else if (lower.Contains("delete") || lower.Contains("remove"))
            {
                kind = ButtonKind.Danger;
            }
            else if (lower == "ok" || lower.Contains("save") || lower.Contains("accept") ||
                     lower.Contains("calculate") || lower.Contains("compute") || lower.Contains("apply") ||
                     lower.Contains("submit") || lower.Contains("add") || lower.Contains("create") ||
                     lower.Contains("next") || lower.Contains("update") || lower.Contains("proceed") ||
                     lower.Contains("done") || lower.Contains("finish") || lower.Contains("confirm"))
            {
                kind = ButtonKind.Primary;
            }
            else
            {
                kind = ButtonKind.Secondary;
            }

            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.UseVisualStyleBackColor = false;
            btn.Cursor = Cursors.Hand;

            if (kind != ButtonKind.InfoBadge)
            {
                btn.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
            }
            else
            {
                btn.Font = new Font("Segoe UI", 8.25F, FontStyle.Bold);
            }

            animHost.RegisterAnimatedButton(btn, kind, categoryAccent);
        }

        private static Color GetCategoryAccent(InputFormCategory category) => category switch
        {
            InputFormCategory.Model => Color.FromArgb(14, 165, 233),      // Sky
            InputFormCategory.Material => Color.FromArgb(99, 102, 241),   // Indigo
            InputFormCategory.Wind => Color.FromArgb(6, 182, 212),        // Cyan
            InputFormCategory.Seismic => Color.FromArgb(249, 115, 22),    // Orange
            InputFormCategory.Snow => Color.FromArgb(56, 189, 248),       // Ice Blue
            InputFormCategory.Gravity => Color.FromArgb(20, 184, 166),    // Teal
            InputFormCategory.Foundation => Color.FromArgb(2, 132, 199),  // Cobalt
            InputFormCategory.Results => Color.FromArgb(16, 185, 129),    // Emerald
            _ => AccentBlue
        };

        internal static GraphicsPath CreateRoundedRect(Rectangle bounds, int radius)
        {
            int d = Math.Max(2, radius * 2);
            var path = new GraphicsPath();
            if (bounds.Width < d) d = Math.Max(2, bounds.Width);
            if (bounds.Height < d) d = Math.Max(2, bounds.Height);
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        internal static Color LerpColor(Color a, Color b, float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return Color.FromArgb(
                (int)(a.A + (b.A - a.A) * t),
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        internal static void EnableDoubleBuffering(Control ctrl)
        {
            try
            {
                typeof(Control).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic)
                    ?.SetValue(ctrl, true, null);
            }
            catch { }
        }

        // =========================================================================
        // EXECUTIVE HEADER BANNER WITH VECTOR CATEGORY ICON & ANIMATED SHIMMER BAR
        // =========================================================================
        private sealed class HeaderBannerPanel : Panel
        {
            private readonly string _title;
            private readonly string _subtitle;
            private readonly InputFormCategory _category;
            private readonly Color _accent;
            public float ShimmerProgress { get; set; } = 0f;

            public HeaderBannerPanel(string title, string subtitle, InputFormCategory category, Color accent)
            {
                _title = title;
                _subtitle = subtitle;
                _category = category;
                _accent = accent;
                DoubleBuffered = true;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

                Rectangle r = ClientRectangle;
                if (r.Width <= 0 || r.Height <= 0) return;

                // Dark navy executive gradient backdrop
                using (var bg = new LinearGradientBrush(r, Color.FromArgb(11, 30, 54), Color.FromArgb(19, 49, 84), LinearGradientMode.Horizontal))
                    g.FillRectangle(bg, r);

                // Subtle architectural diagonal accent lines on right
                using (var gridPen = new Pen(Color.FromArgb(20, 148, 198, 255), 1f))
                {
                    for (int x = r.Width - 180; x < r.Width + 60; x += 22)
                        g.DrawLine(gridPen, x, 0, x - 34, r.Height);
                }

                // Vector Category Icon Badge (36x36)
                Rectangle iconBox = new Rectangle(14, 10, 36, 36);
                using (var iconPath = CreateRoundedRect(iconBox, 9))
                using (var iconBg = new SolidBrush(Color.FromArgb(42, _accent)))
                using (var iconBorder = new Pen(Color.FromArgb(135, _accent), 1.2f))
                {
                    g.FillPath(iconBg, iconPath);
                    g.DrawPath(iconBorder, iconPath);
                }
                DrawCategoryGlyph(g, iconBox, _category, _accent);

                // Title + Subtitle
                int textX = 60;
                int modePillReserved = r.Width > 360 ? 156 : 10;
                RectangleF titleRect = new RectangleF(textX, 9, Math.Max(80, r.Width - textX - modePillReserved), 22);
                RectangleF subRect = new RectangleF(textX, 31, Math.Max(80, r.Width - textX - modePillReserved), 18);

                using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                using (var tFont = new Font("Segoe UI Semibold", 11.25F, FontStyle.Bold))
                using (var sFont = new Font("Segoe UI", 8.25F, FontStyle.Regular))
                using (var tBrush = new SolidBrush(Color.White))
                using (var sBrush = new SolidBrush(Color.FromArgb(168, 194, 222)))
                {
                    g.DrawString(_title, tFont, tBrush, titleRect, sf);
                    g.DrawString(_subtitle, sFont, sBrush, subRect, sf);
                }

                // Live Tank Mode Pill Badge on right
                if (r.Width > 360)
                {
                    bool isMulti = AppState.CurrentTankType == TankType.MultiColumn;
                    int legs = AppState.NoOfColumns > 1 ? AppState.NoOfColumns : 4;
                    string pillText = isMulti ? $"MULTI-LEG ({legs} LEGS)" : "SINGLE-LEG";
                    Color pillDot = isMulti ? Color.FromArgb(52, 211, 153) : Color.FromArgb(56, 189, 248);
                    Color pillBgColor = isMulti ? Color.FromArgb(20, 62, 62) : Color.FromArgb(18, 56, 92);

                    using var pFont = new Font("Segoe UI Semibold", 7.75F, FontStyle.Bold);
                    SizeF psz = g.MeasureString(pillText, pFont);
                    int pw = (int)Math.Ceiling(psz.Width) + 26;
                    Rectangle pillRect = new Rectangle(r.Width - pw - 14, 16, pw, 24);

                    using (var pp = CreateRoundedRect(pillRect, 12))
                    using (var pb = new SolidBrush(pillBgColor))
                    using (var pPen = new Pen(Color.FromArgb(120, pillDot), 1.1f))
                    {
                        g.FillPath(pb, pp);
                        g.DrawPath(pPen, pp);
                    }
                    using (var dotB = new SolidBrush(pillDot))
                        g.FillEllipse(dotB, pillRect.X + 9, pillRect.Y + 8, 7, 7);
                    using (var txtB = new SolidBrush(Color.FromArgb(226, 240, 255)))
                        g.DrawString(pillText, pFont, txtB, pillRect.X + 20, pillRect.Y + 4);
                }

                // Bottom 3px Animated Accent Shimmer Strip
                Rectangle barRect = new Rectangle(0, r.Height - 3, r.Width, 3);
                using (var baseBar = new SolidBrush(Color.FromArgb(24, 52, 86)))
                    g.FillRectangle(baseBar, barRect);

                float fillW = Math.Max(4f, r.Width * Math.Clamp(ShimmerProgress, 0.02f, 1f));
                using (var activeBar = new LinearGradientBrush(
                    new RectangleF(0, r.Height - 3, Math.Max(8f, fillW), 3),
                    _accent, Color.FromArgb(125, 211, 252), LinearGradientMode.Horizontal))
                {
                    g.FillRectangle(activeBar, 0, r.Height - 3, fillW, 3);
                }

                // Traveling bright highlight sheen during entrance animation
                if (ShimmerProgress > 0.05f && ShimmerProgress < 0.99f)
                {
                    float glowX = fillW - 36f;
                    using var glow = new SolidBrush(Color.FromArgb(180, 255, 255, 255));
                    g.FillRectangle(glow, Math.Max(0, glowX), r.Height - 3, 28f, 3f);
                }
            }

            private static void DrawCategoryGlyph(Graphics g, Rectangle b, InputFormCategory cat, Color accent)
            {
                Color c = Color.FromArgb(235, 248, 255);
                using var pen = new Pen(c, 1.75f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                float cx = b.X + b.Width / 2f;
                float cy = b.Y + b.Height / 2f;

                switch (cat)
                {
                    case InputFormCategory.Wind:
                        g.DrawArc(pen, cx - 9, cy - 8, 14, 7, 200, 190);
                        g.DrawLine(pen, cx - 9, cy, cx + 8, cy);
                        g.DrawArc(pen, cx - 7, cy + 2, 13, 6, 170, -180);
                        break;

                    case InputFormCategory.Seismic:
                        g.DrawLines(pen, new[]
                        {
                            new PointF(cx - 10, cy + 1),
                            new PointF(cx - 6, cy + 1),
                            new PointF(cx - 3, cy - 7),
                            new PointF(cx + 1, cy + 8),
                            new PointF(cx + 5, cy - 4),
                            new PointF(cx + 8, cy + 1),
                            new PointF(cx + 10, cy + 1)
                        });
                        break;

                    case InputFormCategory.Snow:
                        g.DrawLine(pen, cx, cy - 8, cx, cy + 8);
                        g.DrawLine(pen, cx - 8, cy, cx + 8, cy);
                        g.DrawLine(pen, cx - 6, cy - 6, cx + 6, cy + 6);
                        g.DrawLine(pen, cx - 6, cy + 6, cx + 6, cy - 6);
                        break;

                    case InputFormCategory.Gravity:
                        g.DrawLine(pen, cx, cy - 8, cx, cy + 6);
                        g.DrawLine(pen, cx - 5, cy + 1, cx, cy + 7);
                        g.DrawLine(pen, cx + 5, cy + 1, cx, cy + 7);
                        g.DrawLine(pen, cx - 8, cy + 9, cx + 8, cy + 9);
                        break;

                    case InputFormCategory.Material:
                        // Steel I-beam section
                        g.DrawLine(pen, cx - 7, cy - 7, cx + 7, cy - 7);
                        g.DrawLine(pen, cx, cy - 7, cx, cy + 7);
                        g.DrawLine(pen, cx - 7, cy + 7, cx + 7, cy + 7);
                        break;

                    case InputFormCategory.Foundation:
                        // Inverted-T pedestal & footing
                        g.DrawRectangle(pen, cx - 3.5f, cy - 8, 7, 9);
                        g.DrawRectangle(pen, cx - 9, cy + 1, 18, 6);
                        break;

                    case InputFormCategory.Results:
                        // Bar chart bars
                        g.DrawLine(pen, cx - 7, cy + 7, cx - 7, cy + 1);
                        g.DrawLine(pen, cx - 1, cy + 7, cx - 1, cy - 7);
                        g.DrawLine(pen, cx + 5, cy + 7, cx + 5, cy - 3);
                        g.DrawLine(pen, cx - 10, cy + 8, cx + 10, cy + 8);
                        break;

                    default: // Model / Tank silhouette
                        g.DrawEllipse(pen, cx - 8, cy - 8, 16, 8);
                        g.DrawLine(pen, cx - 3, cy, cx - 5, cy + 8);
                        g.DrawLine(pen, cx + 3, cy, cx + 5, cy + 8);
                        g.DrawLine(pen, cx - 8, cy + 8, cx + 8, cy + 8);
                        break;
                }
            }
        }

        // =========================================================================
        // ZERO-IDLE-CPU MICRO-ANIMATION ENGINE (ENTRANCE, FOCUS RING, BUTTON HOVER)
        // =========================================================================
        private sealed class FormAnimationHost
        {
            private readonly Form _form;
            private readonly Color _accent;
            private readonly HeaderBannerPanel? _header;
            private readonly System.Windows.Forms.Timer _timer;

            private float _entranceT = 0f;
            private bool _entranceActive = false;

            private Control? _focusedInput;
            private Control? _hoveredInput;
            private float _focusRingT = 0f;

            private readonly List<RichTextBox> _noteBoxes = new List<RichTextBox>();
            private readonly List<PictureBox> _framedPics = new List<PictureBox>();
            private readonly Dictionary<Button, ButtonAnimState> _buttons = new Dictionary<Button, ButtonAnimState>();

            private sealed class ButtonAnimState
            {
                public ButtonKind Kind;
                public Color Accent;
                public bool Hovered;
                public bool Pressed;
                public float HoverT;
            }

            public FormAnimationHost(Form form, Color accent, HeaderBannerPanel? header)
            {
                _form = form;
                _accent = accent;
                _header = header;

                _timer = new System.Windows.Forms.Timer { Interval = 16 };
                _timer.Tick += OnTick;
                _form.FormClosed += (_, _) =>
                {
                    _timer.Stop();
                    _timer.Dispose();
                };
            }

            public void AttachEntranceAnimation()
            {
                // Prepare clean fade-in & header shimmer on Shown
                if (!_form.Visible)
                {
                    _form.Opacity = 0.0;
                    _form.Shown += (_, _) =>
                    {
                        _entranceT = 0f;
                        _entranceActive = true;
                        StartTimer();
                    };
                }
                else
                {
                    if (_header != null) _header.ShimmerProgress = 1f;
                }
            }

            public void RegisterContainerForFocusRings(Control container)
            {
                container.Paint += (s, e) =>
                {
                    if (s is not Control parent) return;
                    var g = e.Graphics;
                    g.SmoothingMode = SmoothingMode.AntiAlias;

                    // Draw styled note-box frames
                    foreach (var rtb in _noteBoxes)
                    {
                        if (rtb.Parent == parent && rtb.Visible)
                        {
                            Rectangle frame = new Rectangle(rtb.Left - 4, rtb.Top - 3, rtb.Width + 7, rtb.Height + 6);
                            using var bg = new SolidBrush(rtb.BackColor);
                            using var pen = new Pen(Color.FromArgb(191, 219, 254), 1.1f);
                            using var path = CreateRoundedRect(frame, 6);
                            g.FillPath(bg, path);
                            g.DrawPath(pen, path);
                            using var bar = new SolidBrush(_accent);
                            g.FillRectangle(bar, frame.Left + 1, frame.Top + 3, 3, frame.Height - 6);
                        }
                    }

                    // Draw crisp PictureBox card frames (with vibrant sky-blue glow when selected via Fixed3D)
                    foreach (var pb in _framedPics)
                    {
                        if (pb.Parent == parent && pb.Visible)
                        {
                            bool isSelected = pb.BorderStyle == BorderStyle.Fixed3D;
                            Rectangle frame = new Rectangle(pb.Left - 3, pb.Top - 3, pb.Width + 5, pb.Height + 5);
                            using var pen = new Pen(isSelected ? _accent : Color.FromArgb(214, 224, 236), isSelected ? 2.4f : 1.1f);
                            g.DrawRectangle(pen, frame);
                        }
                    }

                    // Draw subtle hover border around hovered input
                    if (_hoveredInput != null && _hoveredInput != _focusedInput &&
                        _hoveredInput.Parent == parent && _hoveredInput.Visible && _hoveredInput.Enabled)
                    {
                        Rectangle hr = new Rectangle(_hoveredInput.Left - 2, _hoveredInput.Top - 2, _hoveredInput.Width + 3, _hoveredInput.Height + 3);
                        using var hp = new Pen(HoverSoftBlue, 1.4f);
                        g.DrawRectangle(hp, hr);
                    }

                    // Draw crisp animated Maguire Sky-Blue focus ring + expanding bottom underline on focused input!
                    if (_focusedInput != null && _focusedInput.Parent == parent && _focusedInput.Visible && _focusedInput.Enabled)
                    {
                        float ease = 1f - (float)Math.Pow(1f - _focusRingT, 3);
                        int alpha = (int)(220 * ease);
                        Rectangle fr = new Rectangle(_focusedInput.Left - 2, _focusedInput.Top - 2, _focusedInput.Width + 3, _focusedInput.Height + 3);
                        using (var fp = new Pen(Color.FromArgb(alpha, _accent), 1.6f))
                            g.DrawRectangle(fp, fr);

                        // Expanding glowing underline from center outward
                        float halfW = ((_focusedInput.Width + 4) / 2f) * ease;
                        float midX = _focusedInput.Left + _focusedInput.Width / 2f;
                        float botY = _focusedInput.Bottom + 1.5f;
                        using (var up = new Pen(_accent, 2.4f))
                            g.DrawLine(up, midX - halfW, botY, midX + halfW, botY);
                    }
                };
            }

            public void RegisterInputControl(Control ctrl)
            {
                ctrl.Enter += (_, _) =>
                {
                    if (ctrl is TextBox tb && tb.ReadOnly) return;
                    var prev = _focusedInput;
                    _focusedInput = ctrl;
                    _focusRingT = 0.08f;
                    InvalidateAround(prev);
                    InvalidateAround(ctrl);
                    StartTimer();
                };
                ctrl.Leave += (_, _) =>
                {
                    if (_focusedInput == ctrl)
                    {
                        _focusedInput = null;
                        InvalidateAround(ctrl);
                    }
                };
                ctrl.MouseEnter += (_, _) =>
                {
                    if (ctrl is TextBox tb && tb.ReadOnly) return;
                    var prev = _hoveredInput;
                    _hoveredInput = ctrl;
                    InvalidateAround(prev);
                    InvalidateAround(ctrl);
                };
                ctrl.MouseLeave += (_, _) =>
                {
                    if (_hoveredInput == ctrl)
                    {
                        _hoveredInput = null;
                        InvalidateAround(ctrl);
                    }
                };
            }

            public void RegisterNoteBox(RichTextBox rtb) => _noteBoxes.Add(rtb);
            public void RegisterFramedVisual(PictureBox pb)
            {
                _framedPics.Add(pb);
                pb.Click += (_, _) => pb.Parent?.Invalidate();
            }

            public void RegisterAnimatedButton(Button btn, ButtonKind kind, Color accent)
            {
                var st = new ButtonAnimState { Kind = kind, Accent = accent };
                _buttons[btn] = st;

                btn.MouseEnter += (_, _) => { st.Hovered = true; StartTimer(); };
                btn.MouseLeave += (_, _) => { st.Hovered = false; st.Pressed = false; StartTimer(); };
                btn.MouseDown += (_, _) => { st.Pressed = true; btn.Invalidate(); };
                btn.MouseUp += (_, _) => { st.Pressed = false; btn.Invalidate(); };

                btn.Paint += (s, e) =>
                {
                    if (s is not Button b) return;
                    var g = e.Graphics;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                    Rectangle r = new Rectangle(0, 0, b.Width - 1, b.Height - 1);

                    if (st.Kind == ButtonKind.ImageTile)
                    {
                        // Preserve BackgroundImage / Image completely, just add sleek rounded frame + hover glow!
                        Color borderColor = st.Hovered
                            ? LerpColor(CardBorder, st.Accent, st.HoverT)
                            : CardBorder;
                        float penW = st.Hovered ? (1.4f + 1.2f * st.HoverT) : 1.2f;
                        if (st.HoverT > 0.02f)
                        {
                            using var glow = new SolidBrush(Color.FromArgb((int)(28 * st.HoverT), st.Accent));
                            g.FillRectangle(glow, b.ClientRectangle);
                        }
                        using var pen = new Pen(borderColor, penW);
                        g.DrawRectangle(pen, 1, 1, b.Width - 3, b.Height - 3);
                        return;
                    }

                    // Clear button background with parent color so rounded corners look razor sharp
                    Color parentBg = b.Parent?.BackColor ?? CanvasBg;
                    if (parentBg == Color.Transparent) parentBg = CanvasBg;
                    g.Clear(parentBg);

                    if (st.Kind == ButtonKind.InfoBadge)
                    {
                        int sz = Math.Min(b.Width, b.Height) - 2;
                        Rectangle circle = new Rectangle((b.Width - sz) / 2, (b.Height - sz) / 2, sz, sz);
                        Color fill = LerpColor(Color.FromArgb(224, 242, 254), AccentBlue, st.HoverT);
                        Color fg = LerpColor(AccentBlue, Color.White, st.HoverT);
                        using (var fb = new SolidBrush(fill)) g.FillEllipse(fb, circle);
                        using (var bp = new Pen(AccentBlue, 1.1f)) g.DrawEllipse(bp, circle);
                        using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                        using var tb = new SolidBrush(fg);
                        g.DrawString(string.IsNullOrEmpty(b.Text) ? "?" : b.Text, b.Font, tb, b.ClientRectangle, sf);
                        return;
                    }

                    Color fillCol, borderCol, textCol;
                    if (!b.Enabled)
                    {
                        fillCol = Color.FromArgb(226, 232, 240);
                        borderCol = Color.FromArgb(203, 213, 225);
                        textCol = Color.FromArgb(148, 163, 184);
                    }
                    else if (st.Kind == ButtonKind.Primary)
                    {
                        fillCol = st.Pressed ? AccentBluePress : LerpColor(AccentBlue, AccentBlueHover, st.HoverT);
                        borderCol = fillCol;
                        textCol = Color.White;
                    }
                    else if (st.Kind == ButtonKind.Danger)
                    {
                        fillCol = st.Pressed ? Color.FromArgb(185, 28, 28) : LerpColor(DangerRedBg, DangerRed, st.HoverT);
                        borderCol = LerpColor(DangerRedBorder, DangerRed, st.HoverT);
                        textCol = LerpColor(DangerRed, Color.White, st.HoverT);
                    }
                    else // Secondary
                    {
                        fillCol = st.Pressed
                            ? Color.FromArgb(219, 234, 254)
                            : LerpColor(Color.White, Color.FromArgb(239, 246, 255), st.HoverT);
                        borderCol = LerpColor(CardBorder, AccentBlue, st.HoverT);
                        textCol = LerpColor(TextPrimary, AccentBlueHover, st.HoverT);
                    }

                    using (var path = CreateRoundedRect(r, 6))
                    using (var fb = new SolidBrush(fillCol))
                    using (var bp = new Pen(borderCol, 1.2f))
                    {
                        g.FillPath(fb, path);
                        // Subtle top highlight sheen on Primary buttons
                        if (b.Enabled && st.Kind == ButtonKind.Primary && !st.Pressed)
                        {
                            using var sheen = new SolidBrush(Color.FromArgb(26, 255, 255, 255));
                            g.SetClip(path);
                            g.FillRectangle(sheen, 0, 0, b.Width, b.Height / 2);
                            g.ResetClip();
                        }
                        g.DrawPath(bp, path);
                    }

                    using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter })
                    using (var tb = new SolidBrush(textCol))
                    {
                        Rectangle textRect = new Rectangle(4, 0, b.Width - 8, b.Height);
                        g.DrawString(b.Text, b.Font, tb, textRect, sf);
                    }
                };
            }

            private void StartTimer()
            {
                if (!_form.IsDisposed && !_timer.Enabled)
                    _timer.Start();
            }

            private void OnTick(object? sender, EventArgs e)
            {
                if (_form.IsDisposed)
                {
                    _timer.Stop();
                    return;
                }

                bool anyActive = false;

                // 1. Smooth Dialog Entrance + Header Shimmer
                if (_entranceActive)
                {
                    _entranceT = Math.Min(1f, _entranceT + 0.085f);
                    float fadeEase = 1f - (float)Math.Pow(1f - Math.Min(1f, _entranceT * 1.65f), 3);
                    _form.Opacity = Math.Clamp(fadeEase, 0.05, 1.0);

                    if (_header != null)
                    {
                        float shimmerEase = 1f - (float)Math.Pow(1f - _entranceT, 3);
                        _header.ShimmerProgress = shimmerEase;
                        _header.Invalidate(new Rectangle(0, _header.Height - 4, _header.Width, 4));
                    }

                    if (_entranceT >= 1f)
                    {
                        _form.Opacity = 1.0;
                        _entranceActive = false;
                    }
                    else
                    {
                        anyActive = true;
                    }
                }

                // 2. Smooth Focus Ring Expansion
                if (_focusedInput != null && _focusRingT < 1f)
                {
                    _focusRingT = Math.Min(1f, _focusRingT + 0.14f);
                    InvalidateAround(_focusedInput);
                    if (_focusRingT < 1f) anyActive = true;
                }

                // 3. Smooth Button Hover Transitions
                foreach (var kv in _buttons)
                {
                    var btn = kv.Key;
                    var st = kv.Value;
                    if (btn.IsDisposed) continue;

                    float target = st.Hovered ? 1f : 0f;
                    if (Math.Abs(st.HoverT - target) > 0.01f)
                    {
                        st.HoverT += (target - st.HoverT) * 0.30f;
                        if (Math.Abs(st.HoverT - target) <= 0.02f) st.HoverT = target;
                        btn.Invalidate();
                        anyActive = true;
                    }
                }

                if (!anyActive)
                {
                    _timer.Stop();
                }
            }

            private static void InvalidateAround(Control? ctrl)
            {
                if (ctrl == null || ctrl.IsDisposed || ctrl.Parent == null || ctrl.Parent.IsDisposed) return;
                Rectangle dirty = new Rectangle(ctrl.Left - 6, ctrl.Top - 6, ctrl.Width + 12, ctrl.Height + 12);
                ctrl.Parent.Invalidate(dirty);
            }
        }
    }
}

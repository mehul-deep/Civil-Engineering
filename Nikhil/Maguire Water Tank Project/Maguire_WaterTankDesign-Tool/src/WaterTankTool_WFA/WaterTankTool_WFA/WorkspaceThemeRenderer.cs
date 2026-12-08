using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WaterTankTool_WFA
{
    /// <summary>
    /// Modern dark-navy MenuStrip renderer matching the Maguire engineering workspace theme.
    /// </summary>
    internal sealed class ModernMenuRenderer : ToolStripProfessionalRenderer
    {
        public ModernMenuRenderer() : base(new DarkMenuColorTable()) { }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            if (e.ToolStrip is MenuStrip)
            {
                e.TextColor = Color.White;
            }
            else
            {
                e.TextColor = e.Item.Selected ? Color.FromArgb(15, 42, 74) : Color.FromArgb(30, 41, 59);
            }
            base.OnRenderItemText(e);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            var rect = new Rectangle(2, 2, e.Item.Width - 4, e.Item.Height - 4);
            if (e.ToolStrip is MenuStrip)
            {
                if (e.Item.Selected || e.Item.Pressed)
                {
                    using var brush = new SolidBrush(Color.FromArgb(38, 76, 118));
                    e.Graphics.FillRectangle(brush, rect);
                }
            }
            else
            {
                if (e.Item.Selected)
                {
                    using var brush = new SolidBrush(Color.FromArgb(224, 238, 252));
                    e.Graphics.FillRectangle(brush, rect);
                }
            }
        }

        private sealed class DarkMenuColorTable : ProfessionalColorTable
        {
            public override Color MenuStripGradientBegin => Color.FromArgb(22, 43, 68);
            public override Color MenuStripGradientEnd => Color.FromArgb(22, 43, 68);
            public override Color ToolStripDropDownBackground => Color.White;
            public override Color ImageMarginGradientBegin => Color.FromArgb(244, 247, 251);
            public override Color ImageMarginGradientMiddle => Color.FromArgb(244, 247, 251);
            public override Color ImageMarginGradientEnd => Color.FromArgb(244, 247, 251);
            public override Color MenuBorder => Color.FromArgb(203, 213, 225);
            public override Color MenuItemBorder => Color.Transparent;
            public override Color MenuItemSelected => Color.FromArgb(38, 76, 118);
            public override Color MenuItemPressedGradientBegin => Color.FromArgb(38, 76, 118);
            public override Color MenuItemPressedGradientEnd => Color.FromArgb(38, 76, 118);
            public override Color SeparatorDark => Color.FromArgb(226, 232, 240);
            public override Color SeparatorLight => Color.White;
        }
    }

    /// <summary>
    /// Crisp light-slate ToolStrip / StatusStrip renderer with subtle blue hover states.
    /// </summary>
    internal sealed class ModernToolStripRenderer : ToolStripProfessionalRenderer
    {
        public ModernToolStripRenderer() : base(new LightToolStripColorTable()) { }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            using var pen = new Pen(Color.FromArgb(212, 222, 234), 1);
            e.Graphics.DrawLine(pen, 0, e.ToolStrip.Height - 1, e.ToolStrip.Width, e.ToolStrip.Height - 1);
        }

        protected override void OnRenderButtonBackground(ToolStripItemRenderEventArgs e)
        {
            if (e.Item.Selected || e.Item.Pressed)
            {
                var rect = new Rectangle(2, 2, e.Item.Width - 4, e.Item.Height - 4);
                Color fill = e.Item.Pressed
                    ? Color.FromArgb(196, 222, 248)
                    : Color.FromArgb(222, 236, 252);
                using var brush = new SolidBrush(fill);
                using var border = new Pen(Color.FromArgb(130, 175, 220), 1);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.FillRectangle(brush, rect);
                e.Graphics.DrawRectangle(border, rect);
            }
        }

        private sealed class LightToolStripColorTable : ProfessionalColorTable
        {
            public override Color ToolStripGradientBegin => Color.FromArgb(244, 247, 251);
            public override Color ToolStripGradientMiddle => Color.FromArgb(244, 247, 251);
            public override Color ToolStripGradientEnd => Color.FromArgb(240, 244, 249);
            public override Color StatusStripGradientBegin => Color.FromArgb(238, 243, 249);
            public override Color StatusStripGradientEnd => Color.FromArgb(238, 243, 249);
            public override Color SeparatorDark => Color.FromArgb(203, 213, 225);
            public override Color SeparatorLight => Color.White;
        }
    }
}

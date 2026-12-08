using System;
using System.Drawing;
using System.Windows.Forms;

namespace WaterTankTool_WFA.Foundation_Properties
{
    /// <summary>
    /// Shared visual UI builder for Single-Leg Results windows
    /// (Pinned Summary Header Banner + Tabbed 4-Column Engineering Tables).
    /// Strictly used for Single-Leg (TankType.SingleColumn) views only.
    /// </summary>
    internal static class SingleColumnResultsUiHelper
    {
        public enum StatusTone
        {
            Normal,
            Pass,
            Fail,
            Warn
        }

        public static readonly Color PassBg = Color.FromArgb(220, 252, 231);
        public static readonly Color PassFg = Color.FromArgb(22, 101, 52);
        public static readonly Color PassSoftBg = Color.FromArgb(236, 253, 245);
        public static readonly Color FailBg = Color.FromArgb(254, 226, 226);
        public static readonly Color FailFg = Color.FromArgb(153, 27, 27);
        public static readonly Color WarnBg = Color.FromArgb(254, 243, 199);
        public static readonly Color WarnFg = Color.FromArgb(146, 64, 14);
        private static readonly Color NavyHeaderBg = Color.FromArgb(22, 43, 68);
        private static readonly Color AccentSky = Color.FromArgb(2, 132, 199);
        private static readonly Color PassStripe = Color.FromArgb(22, 163, 74);
        private static readonly Color FailStripe = Color.FromArgb(220, 38, 38);
        private static readonly Color WarnStripe = Color.FromArgb(217, 119, 6);

        public static (Panel banner,
            Panel card1, Label val1, Label sub1,
            Panel card2, Label val2, Label sub2,
            Panel card3, Label val3, Label sub3,
            Panel card4, Label val4, Label sub4)
            CreateSummaryBanner(string title1, string title2, string title3, string title4)
        {
            Panel pnlBanner = new Panel
            {
                Dock = DockStyle.Top,
                Height = 82,
                BackColor = Color.FromArgb(241, 245, 249),
                Padding = new Padding(12, 10, 12, 10)
            };
            pnlBanner.Paint += (s, e) =>
            {
                using Pen pen = new Pen(Color.FromArgb(203, 213, 225), 1);
                e.Graphics.DrawLine(pen, 0, pnlBanner.Height - 1, pnlBanner.Width, pnlBanner.Height - 1);
            };

            TableLayoutPanel tblCards = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 1,
                BackColor = Color.Transparent
            };
            tblCards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 27F));
            tblCards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 24F));
            tblCards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 24F));
            tblCards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            tblCards.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var (c1, v1, s1) = CreateSummaryCard(title1);
            var (c2, v2, s2) = CreateSummaryCard(title2);
            var (c3, v3, s3) = CreateSummaryCard(title3);
            var (c4, v4, s4) = CreateSummaryCard(title4);

            tblCards.Controls.Add(c1, 0, 0);
            tblCards.Controls.Add(c2, 1, 0);
            tblCards.Controls.Add(c3, 2, 0);
            tblCards.Controls.Add(c4, 3, 0);
            pnlBanner.Controls.Add(tblCards);

            return (pnlBanner, c1, v1, s1, c2, v2, s2, c3, v3, s3, c4, v4, s4);
        }

        public static (Panel card, Label lblVal, Label lblSub) CreateSummaryCard(string title)
        {
            Panel card = new Panel
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(5, 0, 5, 0),
                BackColor = Color.White,
                BorderStyle = BorderStyle.None,
                Padding = new Padding(12, 6, 8, 5),
                Tag = AccentSky
            };
            card.Paint += (s, e) =>
            {
                if (s is not Panel p) return;
                Color stripe = p.Tag is Color c ? c : AccentSky;
                using var border = new Pen(Color.FromArgb(203, 213, 225), 1f);
                e.Graphics.DrawRectangle(border, 0, 0, p.Width - 1, p.Height - 1);
                using var accentBrush = new SolidBrush(stripe);
                e.Graphics.FillRectangle(accentBrush, 0, 0, 4, p.Height);
            };

            Label lblTitle = new Label
            {
                Text = title,
                Dock = DockStyle.Top,
                Height = 14,
                Font = new Font("Segoe UI Semibold", 7.25F, FontStyle.Bold),
                ForeColor = Color.FromArgb(71, 85, 105),
                BackColor = Color.Transparent
            };
            Label lblVal = new Label
            {
                Text = "—",
                Dock = DockStyle.Top,
                Height = 22,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 41, 66),
                BackColor = Color.Transparent
            };
            Label lblSub = new Label
            {
                Text = "",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 7.75F, FontStyle.Regular),
                ForeColor = Color.FromArgb(71, 85, 105),
                BackColor = Color.Transparent
            };

            card.Controls.Add(lblSub);
            card.Controls.Add(lblVal);
            card.Controls.Add(lblTitle);
            return (card, lblVal, lblSub);
        }

        public static void ApplyCardTone(Panel card, Label lblVal, StatusTone tone)
        {
            switch (tone)
            {
                case StatusTone.Pass:
                    card.BackColor = PassBg;
                    card.Tag = PassStripe;
                    lblVal.ForeColor = PassFg;
                    break;
                case StatusTone.Fail:
                    card.BackColor = FailBg;
                    card.Tag = FailStripe;
                    lblVal.ForeColor = FailFg;
                    break;
                case StatusTone.Warn:
                    card.BackColor = WarnBg;
                    card.Tag = WarnStripe;
                    lblVal.ForeColor = WarnFg;
                    break;
                default:
                    card.BackColor = Color.White;
                    card.Tag = AccentSky;
                    lblVal.ForeColor = Color.FromArgb(15, 41, 66);
                    break;
            }
            card.Invalidate();
        }

        public static TabControl CreateTabControl()
        {
            return new TabControl
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9F, FontStyle.Regular),
                Padding = new Point(12, 5)
            };
        }

        public static DataGridView CreateEngineeringGrid(
            string col1 = "Parameter",
            string col2 = "Symbol",
            string col3 = "Value",
            string col4 = "Unit / Status",
            int w1 = 44,
            int w2 = 18,
            int w3 = 20,
            int w4 = 18)
        {
            DataGridView dgv = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                GridColor = Color.FromArgb(226, 232, 240),
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                ColumnHeadersHeight = 34,
                RowTemplate = { Height = 28 },
                EnableHeadersVisualStyles = false,
                Font = new Font("Segoe UI", 9F, FontStyle.Regular)
            };
            dgv.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            dgv.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
            dgv.ColumnHeadersDefaultCellStyle.BackColor = NavyHeaderBg;
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgv.ColumnHeadersDefaultCellStyle.SelectionBackColor = NavyHeaderBg;
            dgv.ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.White;
            dgv.DefaultCellStyle.SelectionBackColor = Color.FromArgb(224, 242, 254);
            dgv.DefaultCellStyle.SelectionForeColor = Color.FromArgb(12, 74, 110);
            dgv.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);

            dgv.Columns.Add("c1", col1);
            dgv.Columns.Add("c2", col2);
            dgv.Columns.Add("c3", col3);
            dgv.Columns.Add("c4", col4);

            dgv.Columns[0].FillWeight = w1;
            dgv.Columns[1].FillWeight = w2;
            dgv.Columns[2].FillWeight = w3;
            dgv.Columns[3].FillWeight = w4;

            dgv.Columns[0].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
            dgv.Columns[1].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgv.Columns[2].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dgv.Columns[3].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

            dgv.Columns[0].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleLeft;
            dgv.Columns[1].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgv.Columns[2].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            dgv.Columns[3].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;

            dgv.Columns[0].DefaultCellStyle.Padding = new Padding(6, 0, 4, 0);
            dgv.Columns[2].DefaultCellStyle.Padding = new Padding(4, 0, 10, 0);

            foreach (DataGridViewColumn col in dgv.Columns)
            {
                col.SortMode = DataGridViewColumnSortMode.NotSortable;
            }

            return dgv;
        }

        public static DataGridView CreateBoltCoordinatesGrid()
        {
            DataGridView dgv = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                GridColor = Color.FromArgb(226, 232, 240),
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                ColumnHeadersHeight = 34,
                RowTemplate = { Height = 27 },
                EnableHeadersVisualStyles = false,
                Font = new Font("Segoe UI", 9F, FontStyle.Regular)
            };
            dgv.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            dgv.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
            dgv.ColumnHeadersDefaultCellStyle.BackColor = NavyHeaderBg;
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgv.ColumnHeadersDefaultCellStyle.SelectionBackColor = NavyHeaderBg;
            dgv.ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.White;
            dgv.DefaultCellStyle.SelectionBackColor = Color.FromArgb(224, 242, 254);
            dgv.DefaultCellStyle.SelectionForeColor = Color.FromArgb(12, 74, 110);
            dgv.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);

            dgv.Columns.Add("colBolt", "Bolt #");
            dgv.Columns.Add("colAngle", "Angle θ (°)");
            dgv.Columns.Add("colX", "X Coordinate (ft)");
            dgv.Columns.Add("colY", "Y Coordinate (ft)");
            dgv.Columns.Add("colLoc", "Quadrant / Location");

            dgv.Columns[0].FillWeight = 16;
            dgv.Columns[1].FillWeight = 20;
            dgv.Columns[2].FillWeight = 20;
            dgv.Columns[3].FillWeight = 20;
            dgv.Columns[4].FillWeight = 24;

            foreach (DataGridViewColumn col in dgv.Columns)
            {
                col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                col.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
                col.SortMode = DataGridViewColumnSortMode.NotSortable;
            }

            return dgv;
        }

        public static void AddGridSection(DataGridView dgv, string sectionTitle)
        {
            int idx = dgv.Rows.Add(sectionTitle, "", "", "");
            var row = dgv.Rows[idx];
            row.Height = 29;
            row.DefaultCellStyle.BackColor = Color.FromArgb(239, 246, 255);
            row.DefaultCellStyle.ForeColor = Color.FromArgb(15, 41, 66);
            row.DefaultCellStyle.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
            row.DefaultCellStyle.SelectionBackColor = Color.FromArgb(224, 242, 254);
            row.DefaultCellStyle.SelectionForeColor = Color.FromArgb(15, 41, 66);
        }

        public static void AddGridRow(DataGridView dgv, string param, string symbol, string value, string unitOrStatus, StatusTone tone = StatusTone.Normal)
        {
            int idx = dgv.Rows.Add(param, symbol, value, unitOrStatus);
            var row = dgv.Rows[idx];
            row.Cells[1].Style.ForeColor = Color.FromArgb(71, 85, 105);
            row.Cells[2].Style.Font = new Font("Segoe UI", 9F, FontStyle.Bold);

            if (tone == StatusTone.Pass)
            {
                row.Cells[3].Style.BackColor = PassBg;
                row.Cells[3].Style.ForeColor = PassFg;
                row.Cells[3].Style.Font = new Font("Segoe UI", 8.75F, FontStyle.Bold);
            }
            else if (tone == StatusTone.Fail)
            {
                row.Cells[3].Style.BackColor = FailBg;
                row.Cells[3].Style.ForeColor = FailFg;
                row.Cells[3].Style.Font = new Font("Segoe UI", 8.75F, FontStyle.Bold);
            }
            else if (tone == StatusTone.Warn)
            {
                row.Cells[3].Style.BackColor = WarnBg;
                row.Cells[3].Style.ForeColor = WarnFg;
                row.Cells[3].Style.Font = new Font("Segoe UI", 8.75F, FontStyle.Bold);
            }
            else
            {
                row.Cells[3].Style.ForeColor = Color.FromArgb(71, 85, 105);
            }
        }
    }
}

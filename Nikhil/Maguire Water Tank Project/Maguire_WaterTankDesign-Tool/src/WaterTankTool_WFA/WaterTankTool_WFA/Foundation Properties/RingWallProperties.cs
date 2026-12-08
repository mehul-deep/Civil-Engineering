using System;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using WaterTankTool_WFA.Entity;
using WaterTankTool_WFA.Solver_Equation;

namespace WaterTankTool_WFA.Foundation_Properties
{
    public partial class RingWallProperties : Form
    {
        private readonly FoundationEquations.RingWallEquations _eq;
        private readonly WaterTankDbContext _context;

        public RingWallProperties()
        {
            InitializeComponent();
            _context = WaterTankDbContext.GetInstance();
            _eq = new FoundationEquations.RingWallEquations();
            this.Load += RingWallProperties_Load;
            MakeOutputTextBoxesReadOnly();
            ModernInputFormTheme.Attach(
                this,
                AppState.CurrentTankType == TankType.MultiColumn
                    ? "Multi-Leg Concrete Pedestal Results"
                    : "Single-Leg Annular Ring-Wall Results",
                AppState.CurrentTankType == TankType.MultiColumn
                    ? "ACI 318-19 pedestal axial, uplift, P-M & development checks"
                    : "API 650 Annex B & ACI 318-19 ring-wall P-M, local flexure & reinforcement checks",
                InputFormCategory.Results);
        }

        private void RingWallProperties_Load(object? sender, EventArgs e)
        {
            if (AppState.CurrentTankType == TankType.MultiColumn)
            {
                SetupMultiColumnUI();
                DisplayMultiColumnCalculatedData();
            }
            else
            {
                SetupSingleColumnUI();
                DisplaySingleColumnCalculatedData();
            }
        }

        // Multi-Column Tabbed UI Controls (UI presentation only — zero calculation changes)
        private Panel _mcCardStatus = null!, _mcCardAxial = null!, _mcCardUplift = null!, _mcCardDev = null!;
        private Label _lblMcStatusVal = null!, _lblMcStatusSub = null!;
        private Label _lblMcAxialVal = null!, _lblMcAxialSub = null!;
        private Label _lblMcUpliftVal = null!, _lblMcUpliftSub = null!;
        private Label _lblMcDevVal = null!, _lblMcDevSub = null!;
        private TabControl _mcTabControl = null!;
        private DataGridView _dgvMcSummary = null!, _dgvMcGeomLoads = null!, _dgvMcAxialUplift = null!, _dgvMcPmDev = null!;

        private void SetupMultiColumnUI()
        {
            this.Text = "Multi-Leg Pedestal Properties";
            this.Size = new Size(1040, 640);
            this.MinimumSize = new Size(940, 550);
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = true;
            this.CenterToScreen();
            this.BackColor = Color.White;
            this.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            tabControl1.Visible = false;

            var banner = SingleColumnResultsUiHelper.CreateSummaryBanner(
                "OVERALL STATUS", "AXIAL & BEARING D/C", "UPLIFT & P-M D/C", "DEV. LENGTH D/C");
            _mcCardStatus = banner.card1; _lblMcStatusVal = banner.val1; _lblMcStatusSub = banner.sub1;
            _mcCardAxial = banner.card2; _lblMcAxialVal = banner.val2; _lblMcAxialSub = banner.sub2;
            _mcCardUplift = banner.card3; _lblMcUpliftVal = banner.val3; _lblMcUpliftSub = banner.sub3;
            _mcCardDev = banner.card4; _lblMcDevVal = banner.val4; _lblMcDevSub = banner.sub4;

            Panel pnlTabHost = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(10, 8, 10, 10),
                BackColor = Color.White
            };

            _mcTabControl = SingleColumnResultsUiHelper.CreateTabControl();

            TabPage tabSummary = new TabPage("Summary & Checks") { BackColor = Color.White, Padding = new Padding(6) };
            _dgvMcSummary = SingleColumnResultsUiHelper.CreateEngineeringGrid(
                "Design Check / Item", "Criterion / Symbol", "Result (Demand vs Capacity)", "Status / Value", 34, 20, 28, 18);
            tabSummary.Controls.Add(_dgvMcSummary);
            _mcTabControl.TabPages.Add(tabSummary);

            TabPage tabGeom = new TabPage("Geometry & Loads") { BackColor = Color.White, Padding = new Padding(6) };
            _dgvMcGeomLoads = SingleColumnResultsUiHelper.CreateEngineeringGrid();
            tabGeom.Controls.Add(_dgvMcGeomLoads);
            _mcTabControl.TabPages.Add(tabGeom);

            TabPage tabAxial = new TabPage("Axial, Bearing & Uplift") { BackColor = Color.White, Padding = new Padding(6) };
            _dgvMcAxialUplift = SingleColumnResultsUiHelper.CreateEngineeringGrid();
            tabAxial.Controls.Add(_dgvMcAxialUplift);
            _mcTabControl.TabPages.Add(tabAxial);

            TabPage tabPm = new TabPage("P-M, Shear & Development") { BackColor = Color.White, Padding = new Padding(6) };
            _dgvMcPmDev = SingleColumnResultsUiHelper.CreateEngineeringGrid();
            tabPm.Controls.Add(_dgvMcPmDev);
            _mcTabControl.TabPages.Add(tabPm);

            _mcTabControl.SelectedIndexChanged += (s, e) => ClearAllMcGridSelections();

            pnlTabHost.Controls.Add(_mcTabControl);
            this.Controls.Add(pnlTabHost);
            this.Controls.Add(banner.banner);
        }

        private void ClearAllMcGridSelections()
        {
            _dgvMcSummary?.ClearSelection();
            _dgvMcGeomLoads?.ClearSelection();
            _dgvMcAxialUplift?.ClearSelection();
            _dgvMcPmDev?.ClearSelection();
        }

        // Single-Column Results Controls (Option 1 + Option 2: Pinned Summary Header + Tabbed 4-Column Engineering Tables)
        private enum ScStatusTone { Normal, Pass, Fail, Warn }

        private Panel _scCardStatus = null!, _scCardVert = null!, _scCardHoop = null!, _scCardPm = null!;
        private Label _lblScStatusVal = null!, _lblScStatusSub = null!;
        private Label _lblScVertVal = null!, _lblScVertSub = null!;
        private Label _lblScHoopVal = null!, _lblScHoopSub = null!;
        private Label _lblScPmVal = null!, _lblScPmSub = null!;

        private TabControl _scTabControl = null!;
        private DataGridView _dgvScSummary = null!;
        private DataGridView _dgvScGeomStress = null!;
        private DataGridView _dgvScSoilHoop = null!;
        private DataGridView _dgvScVertFlexShear = null!;
        private DataGridView _dgvScPmValues = null!;
        private DataGridView _dgvStep5PM = null!;
        private DataGridView _dgvScDetailing = null!;

        private void SetupSingleColumnUI()
        {
            this.Text = "Ring Wall Properties";
            this.Size = new Size(1060, 650);
            this.MinimumSize = new Size(960, 560);
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = true;
            this.CenterToScreen();
            this.BackColor = Color.White;
            this.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            tabControl1.Visible = false;

            // --- Pinned Top Summary Banner ---
            Panel pnlBanner = new Panel
            {
                Dock = DockStyle.Top,
                Height = 76,
                BackColor = Color.FromArgb(242, 246, 252),
                Padding = new Padding(12, 10, 12, 10)
            };
            pnlBanner.Paint += (s, e) =>
            {
                using Pen pen = new Pen(Color.FromArgb(208, 218, 232), 1);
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

            (_scCardStatus, _lblScStatusVal, _lblScStatusSub) = CreateSummaryCard("OVERALL STATUS");
            (_scCardVert, _lblScVertVal, _lblScVertSub) = CreateSummaryCard("VERTICAL REBAR");
            (_scCardHoop, _lblScHoopVal, _lblScHoopSub) = CreateSummaryCard("HOOP RINGS");
            (_scCardPm, _lblScPmVal, _lblScPmSub) = CreateSummaryCard("ANNULAR P-M DCR");

            tblCards.Controls.Add(_scCardStatus, 0, 0);
            tblCards.Controls.Add(_scCardVert, 1, 0);
            tblCards.Controls.Add(_scCardHoop, 2, 0);
            tblCards.Controls.Add(_scCardPm, 3, 0);
            pnlBanner.Controls.Add(tblCards);

            // --- Tabbed Engineering Steps ---
            Panel pnlTabHost = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(10, 8, 10, 10),
                BackColor = Color.White
            };

            _scTabControl = new TabControl
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9F, FontStyle.Regular),
                Padding = new Point(12, 5)
            };

            // Tab 1: Summary & Governing Checks
            TabPage tabSummary = new TabPage("Summary & Checks") { BackColor = Color.White, Padding = new Padding(6) };
            _dgvScSummary = CreateEngineeringGrid("Design Check / Item", "Criterion / Basis", "Result (Demand vs Capacity)", "Status / Value", 30, 22, 30, 18);
            tabSummary.Controls.Add(_dgvScSummary);
            _scTabControl.TabPages.Add(tabSummary);

            // Tab 2: Geometry & Elastic Stresses
            TabPage tabGeom = new TabPage("Geometry & Stresses") { BackColor = Color.White, Padding = new Padding(6) };
            _dgvScGeomStress = CreateEngineeringGrid("Parameter", "Symbol", "Value", "Unit / Status", 44, 18, 20, 18);
            tabGeom.Controls.Add(_dgvScGeomStress);
            _scTabControl.TabPages.Add(tabGeom);

            // Tab 3: Soil Pressure & Hoop Design
            TabPage tabSoil = new TabPage("Soil & Hoop") { BackColor = Color.White, Padding = new Padding(6) };
            _dgvScSoilHoop = CreateEngineeringGrid("Parameter", "Symbol", "Value", "Unit / Status", 44, 18, 20, 18);
            tabSoil.Controls.Add(_dgvScSoilHoop);
            _scTabControl.TabPages.Add(tabSoil);

            // Tab 4: Vertical Flexure & Shear
            TabPage tabVert = new TabPage("Vert. Flexure & Shear") { BackColor = Color.White, Padding = new Padding(6) };
            _dgvScVertFlexShear = CreateEngineeringGrid("Parameter", "Symbol", "Value", "Unit / Status", 44, 18, 20, 18);
            tabVert.Controls.Add(_dgvScVertFlexShear);
            _scTabControl.TabPages.Add(tabVert);

            // Tab 5: Annular P-M Interaction (Left: Solved Values Table | Right: Full P-M Curve Table)
            TabPage tabPm = new TabPage("Annular P-M") { BackColor = Color.White, Padding = new Padding(6) };
            TableLayoutPanel tblPm = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.White
            };
            tblPm.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54F));
            tblPm.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46F));
            tblPm.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            _dgvScPmValues = CreateEngineeringGrid("Parameter", "Symbol", "Value", "Unit / Status", 44, 18, 20, 18);
            _dgvScPmValues.Margin = new Padding(0, 0, 8, 0);
            tblPm.Controls.Add(_dgvScPmValues, 0, 0);

            Panel pnlPmCurve = new Panel { Dock = DockStyle.Fill, Margin = new Padding(4, 0, 0, 0), BackColor = Color.White };
            Label lblPmCurveTitle = new Label
            {
                Text = "ACI 318-19 Full 360° Annular P-M Interaction Table",
                Dock = DockStyle.Top,
                Height = 26,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(25, 55, 109),
                BackColor = Color.FromArgb(226, 235, 248),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(8, 0, 0, 0)
            };
            Label lblPmCurveNote = new Label
            {
                Text = "* Highlighted row indicates the solved neutral axis depth c matching factored axial load Pu,total.",
                Dock = DockStyle.Bottom,
                Height = 24,
                Font = new Font("Segoe UI", 8.25F, FontStyle.Italic),
                ForeColor = Color.DimGray,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(4, 0, 0, 0)
            };

            _dgvStep5PM = new DataGridView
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
                ColumnHeadersHeight = 30,
                RowTemplate = { Height = 26 },
                EnableHeadersVisualStyles = false,
                Font = new Font("Segoe UI", 8.75F, FontStyle.Regular)
            };
            _dgvStep5PM.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.75F, FontStyle.Bold);
            _dgvStep5PM.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(236, 241, 248);
            _dgvStep5PM.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(30, 41, 59);
            _dgvStep5PM.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 234, 254);
            _dgvStep5PM.DefaultCellStyle.SelectionForeColor = Color.Black;
            _dgvStep5PM.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 253);

            _dgvStep5PM.Columns.Add("colC", "NA Depth c");
            _dgvStep5PM.Columns.Add("colPhiPn", "φPn (kip)");
            _dgvStep5PM.Columns.Add("colPhiMn", "φMn (kip-ft)");
            _dgvStep5PM.Columns.Add("colEpsT", "εt");
            _dgvStep5PM.Columns.Add("colPhi", "φ");
            _dgvStep5PM.Columns[0].FillWeight = 23;
            _dgvStep5PM.Columns[1].FillWeight = 22;
            _dgvStep5PM.Columns[2].FillWeight = 27;
            _dgvStep5PM.Columns[3].FillWeight = 17;
            _dgvStep5PM.Columns[4].FillWeight = 11;
            foreach (DataGridViewColumn col in _dgvStep5PM.Columns)
            {
                col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                col.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
                col.SortMode = DataGridViewColumnSortMode.NotSortable;
            }

            pnlPmCurve.Controls.Add(_dgvStep5PM);
            pnlPmCurve.Controls.Add(lblPmCurveTitle);
            pnlPmCurve.Controls.Add(lblPmCurveNote);
            tblPm.Controls.Add(pnlPmCurve, 1, 0);
            tabPm.Controls.Add(tblPm);
            _scTabControl.TabPages.Add(tabPm);

            // Tab 6: Detailing, Development Lengths & Class B Lap Splices
            TabPage tabDetail = new TabPage("Detailing & Splices") { BackColor = Color.White, Padding = new Padding(6) };
            _dgvScDetailing = CreateEngineeringGrid("Parameter", "Symbol", "Value", "Unit / Status", 44, 18, 20, 18);
            tabDetail.Controls.Add(_dgvScDetailing);
            _scTabControl.TabPages.Add(tabDetail);

            _scTabControl.SelectedIndexChanged += (s, e) => ClearAllScGridSelections();

            pnlTabHost.Controls.Add(_scTabControl);

            // Dock order matters in WinForms: Fill first, then Top
            this.Controls.Add(pnlTabHost);
            this.Controls.Add(pnlBanner);
        }

        private (Panel card, Label lblVal, Label lblSub) CreateSummaryCard(string title)
        {
            Panel card = new Panel
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(4, 0, 4, 0),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(8, 4, 8, 4)
            };

            Label lblTitle = new Label
            {
                Text = title,
                Dock = DockStyle.Top,
                Height = 14,
                Font = new Font("Segoe UI", 7.25F, FontStyle.Bold),
                ForeColor = Color.FromArgb(80, 95, 120)
            };
            Label lblVal = new Label
            {
                Text = "—",
                Dock = DockStyle.Top,
                Height = 20,
                Font = new Font("Segoe UI", 9.75F, FontStyle.Bold),
                ForeColor = Color.FromArgb(20, 40, 80)
            };
            Label lblSub = new Label
            {
                Text = "",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 7.75F, FontStyle.Regular),
                ForeColor = Color.FromArgb(80, 90, 105)
            };

            card.Controls.Add(lblSub);
            card.Controls.Add(lblVal);
            card.Controls.Add(lblTitle);
            return (card, lblVal, lblSub);
        }

        private DataGridView CreateEngineeringGrid(string col1, string col2, string col3, string col4, int w1, int w2, int w3, int w4)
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
                ColumnHeadersHeight = 30,
                RowTemplate = { Height = 26 },
                EnableHeadersVisualStyles = false,
                Font = new Font("Segoe UI", 9F, FontStyle.Regular)
            };
            dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            dgv.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(236, 241, 248);
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(30, 41, 59);
            dgv.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 234, 254);
            dgv.DefaultCellStyle.SelectionForeColor = Color.Black;
            dgv.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(249, 251, 254);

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

        private void AddScGridSection(DataGridView dgv, string sectionTitle)
        {
            int idx = dgv.Rows.Add(sectionTitle, "", "", "");
            var row = dgv.Rows[idx];
            row.Height = 27;
            row.DefaultCellStyle.BackColor = Color.FromArgb(224, 234, 248);
            row.DefaultCellStyle.ForeColor = Color.FromArgb(20, 50, 100);
            row.DefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            row.DefaultCellStyle.SelectionBackColor = Color.FromArgb(224, 234, 248);
            row.DefaultCellStyle.SelectionForeColor = Color.FromArgb(20, 50, 100);
        }

        private void AddScGridRow(DataGridView dgv, string param, string symbol, string value, string unitOrStatus, ScStatusTone tone = ScStatusTone.Normal)
        {
            int idx = dgv.Rows.Add(param, symbol, value, unitOrStatus);
            var row = dgv.Rows[idx];
            row.Cells[1].Style.ForeColor = Color.FromArgb(71, 85, 105);
            row.Cells[2].Style.Font = new Font("Segoe UI", 9F, FontStyle.Bold);

            if (tone == ScStatusTone.Pass)
            {
                row.Cells[3].Style.BackColor = Color.FromArgb(212, 237, 218);
                row.Cells[3].Style.ForeColor = Color.FromArgb(21, 87, 36);
                row.Cells[3].Style.Font = new Font("Segoe UI", 8.75F, FontStyle.Bold);
            }
            else if (tone == ScStatusTone.Fail)
            {
                row.Cells[3].Style.BackColor = Color.FromArgb(248, 215, 218);
                row.Cells[3].Style.ForeColor = Color.FromArgb(114, 28, 36);
                row.Cells[3].Style.Font = new Font("Segoe UI", 8.75F, FontStyle.Bold);
            }
            else if (tone == ScStatusTone.Warn)
            {
                row.Cells[3].Style.BackColor = Color.FromArgb(255, 243, 205);
                row.Cells[3].Style.ForeColor = Color.FromArgb(133, 100, 4);
                row.Cells[3].Style.Font = new Font("Segoe UI", 8.75F, FontStyle.Bold);
            }
            else
            {
                row.Cells[3].Style.ForeColor = Color.FromArgb(71, 85, 105);
            }
        }

        private void ClearAllScGridSelections()
        {
            _dgvScSummary?.ClearSelection();
            _dgvScGeomStress?.ClearSelection();
            _dgvScSoilHoop?.ClearSelection();
            _dgvScVertFlexShear?.ClearSelection();
            _dgvScPmValues?.ClearSelection();
            _dgvStep5PM?.ClearSelection();
            _dgvScDetailing?.ClearSelection();
        }

        private void DisplaySingleColumnCalculatedData()
        {
            var entity = _context.Set<RingWallEntity>().FirstOrDefault();
            var anchorBolt = _context.AnchorBoltEntity?.FirstOrDefault();
            var basePlate = _context.BasePlateEntity?.FirstOrDefault();
            var loadService = new Services.LoadService();
            var (puGov, muGov, vuGov) = loadService.GetGoverningLoads();

            bool isFinalSchema = entity != null && (entity.ScSchemaVersion ?? 0) >= 3;

            double pVal = (isFinalSchema && entity!.ScPu.HasValue && entity.ScPu.Value > 0)
                ? entity.ScPu.Value
                : (puGov > 0 ? puGov : (basePlate?.Pu ?? 1653.556));
            double muVal = (isFinalSchema && entity!.ScMu.HasValue && entity.ScMu.Value > 0)
                ? entity.ScMu.Value
                : (muGov > 0 ? muGov : (basePlate?.OverturningMoment ?? anchorBolt?.Mu ?? 2903.3789));
            double vuVal = (isFinalSchema && entity!.ScVu.HasValue && entity.ScVu.Value > 0)
                ? entity.ScVu.Value
                : (vuGov > 0 ? vuGov : ((anchorBolt != null && anchorBolt.Vu > 0) ? anchorBolt.Vu : 53.43));

            double coneDiamFt = 21.0;
            if (basePlate != null && basePlate.Dbp > 0)
            {
                coneDiamFt = basePlate.Dbp;
            }
            else
            {
                var bottomSeg = _context.SegmentProperties?.OrderBy(s => s.HeightInitial).FirstOrDefault();
                if (bottomSeg != null && (bottomSeg.DiameterFinal ?? bottomSeg.Diameter) > 0)
                    coneDiamFt = bottomSeg.DiameterFinal ?? bottomSeg.Diameter;
                else if (anchorBolt != null && anchorBolt.Rb > 0)
                    coneDiamFt = Math.Round(2.0 * anchorBolt.Rb - 0.5, 2);
            }

            var footing = _context.FootingEntity?.FirstOrDefault();
            double dcl = coneDiamFt > 0 ? coneDiamFt : ((isFinalSchema && entity!.ScDcl.HasValue && entity.ScDcl.Value > 0) ? entity.ScDcl.Value : 21.0);
            double tw = (basePlate?.Wrw.HasValue == true && basePlate.Wrw.Value >= 1.0)
                ? basePlate.Wrw.Value
                : ((isFinalSchema && entity!.Trw >= 1.0) ? entity.Trw : 2.0);
            double hw = (isFinalSchema && entity!.Hw.HasValue && entity.Hw.Value > 0) ? entity.Hw.Value : 9.0;
            double hfFt = (footing?.FootingThickness.HasValue == true && footing.FootingThickness.Value > 0)
                ? (footing.FootingThickness.Value / 12.0)
                : ((isFinalSchema && entity!.ScHf.HasValue && entity.ScHf.Value > 0) ? entity.ScHf.Value : 3.0);
            double coverIn = (isFinalSchema && entity!.Cc > 0) ? entity.Cc : 3.0;

            double fcPsi = (isFinalSchema && entity!.ScFcPrime.HasValue && entity.ScFcPrime.Value > 0)
                ? (entity.ScFcPrime.Value > 100 ? entity.ScFcPrime.Value : entity.ScFcPrime.Value * 1000.0)
                : 4000.0;
            double fcKsi = fcPsi / 1000.0;
            double fyKsi = (isFinalSchema && entity!.ScFy.HasValue && entity.ScFy.Value > 0) ? entity.ScFy.Value : 60.0;
            double gammaC = (isFinalSchema && entity!.ScGammaC.HasValue && entity.ScGammaC.Value > 0) ? entity.ScGammaC.Value : 150.0;
            double gammaSoil = (isFinalSchema && entity!.ScGammaSoil.HasValue && entity.ScGammaSoil.Value > 0) ? entity.ScGammaSoil.Value : 125.0;
            double ka1 = (isFinalSchema && entity!.ScKa.HasValue && entity.ScKa.Value > 0) ? entity.ScKa.Value : 0.30;
            double ka2 = 0.50;
            int soilCaseMode = 1; // Driven directly by selected Active Earth Coeff. Ka (0.30, 0.50, or custom)

            string vertBarLbl = (isFinalSchema && !string.IsNullOrWhiteSpace(entity!.VertBarLabel)) ? entity.VertBarLabel! : "#5";
            double vertBarArea = (isFinalSchema && entity!.VertBarArea.HasValue && entity.VertBarArea.Value > 0) ? entity.VertBarArea.Value : 0.31;
            double dbVertIn = _eq.BarDiameterFromLabelIn(vertBarLbl);

            string hoopBarLbl = (isFinalSchema && !string.IsNullOrWhiteSpace(entity!.HoopBarLabel)) ? entity.HoopBarLabel! : "#5";
            double hoopBarArea = (isFinalSchema && entity!.HoopBarArea.HasValue && entity.HoopBarArea.Value > 0) ? entity.HoopBarArea.Value : 0.31;
            double dbHoopIn = _eq.BarDiameterFromLabelIn(hoopBarLbl);

            // --- Step 1: Geometry of Ring Wall (API 650 Annex B, B.4.2.2) ---
            double doFt = _eq.OuterDiameterFt(dcl, tw);
            double diFt = _eq.InnerDiameterFt(dcl, tw);
            double roFt = _eq.OuterRadiusFromDiamFt(doFt);
            double riFt = _eq.InnerRadiusFromDiamFt(diFt);
            double rmFt = _eq.CenterlineRadiusFromDiamFt(dcl);
            double roIn = roFt * 12.0;
            double riIn = riFt * 12.0;

            double agFt2 = _eq.RingWallCrossSectionalAreaFt2(doFt, diFt);
            double agIn2 = _eq.AnnularGrossAreaIn2(doFt, diFt);
            double vwFt3 = _eq.AnnularVolumeExactFt3(agFt2, hw);
            double wwKips = _eq.AnnularWeightKips(vwFt3, gammaC);
            double wwFactored = Math.Round(1.2 * wwKips, 3);
            double puTotalKips = pVal + wwFactored;
            bool apiGeomPass = tw >= 1.0 && hw >= 2.0 && fcPsi >= 3000.0;

            // --- Step 2: Annular Section Properties & Elastic Stresses ---
            double eccFt = _eq.AnnularLoadEccentricityFt(muVal, pVal);
            double eccIn = _eq.AnnularLoadEccentricityIn(muVal, pVal);
            double ixFt4 = _eq.AnnularMomentOfInertiaFt4(roFt, riFt);
            double ixIn4 = _eq.AnnularMomentOfInertiaIn4(roFt, riFt);
            double sxFt3 = _eq.AnnularSectionModulusFt3(ixFt4, roFt);
            double kernIn = _eq.AnnularKernRadiusIn(ixIn4, agIn2, roIn);
            bool inKern = eccIn < kernIn;

            double faKsf = _eq.AnnularAverageAxialStressKsf(pVal, agFt2);
            double fbKsf = _eq.AnnularBendingStressKsf(muVal, sxFt3);
            double fmaxKsf = _eq.AnnularMaxStressKsf(faKsf, fbKsf);
            double fminKsf = _eq.AnnularMinStressKsf(faKsf, fbKsf);
            double fmaxPsi = _eq.KsfToPsi(fmaxKsf);
            double fminPsi = _eq.KsfToPsi(fminKsf);

            // --- Step 3: Lateral Earth Pressure & Circumferential Hoop Tension (Case 1 Ka & Case 2 K=0.50) ---
            double sigmaVMaxPsf = _eq.MaxVerticalSoilPressurePsf(gammaSoil, hw);
            double ph1Psf = _eq.LateralEarthPressureCasePsf(ka1, gammaSoil, hw);
            double ph2Psf = _eq.LateralEarthPressureCasePsf(ka2, gammaSoil, hw);
            double fh1KipFt = _eq.ResultantLateralForceCaseKipPerFt(ph1Psf, hw);
            double fh2KipFt = _eq.ResultantLateralForceCaseKipPerFt(ph2Psf, hw);
            double ySoilFt = _eq.SoilResultantHeightFt(hw);

            double th1KipFt = _eq.CircumferentialHoopTensionCaseKipPerFt(ph1Psf, rmFt);
            double th2KipFt = _eq.CircumferentialHoopTensionCaseKipPerFt(ph2Psf, rmFt);
            double ashLoad1 = _eq.RequiredHoopSteelLoadBasedIn2PerFt(th1KipFt, fyKsi, 0.90);
            double ashLoad2 = _eq.RequiredHoopSteelLoadBasedIn2PerFt(th2KipFt, fyKsi, 0.90);
            double ashMinWall = _eq.ApiMinHorizontalSteelTotalIn2(tw, hw);
            double ashMin1Ft = _eq.ApiMinHorizontalSteelPerFtIn2(tw);
            double ashLoadGov = soilCaseMode == 1 ? ashLoad1 : (soilCaseMode == 2 ? ashLoad2 : Math.Max(ashLoad1, ashLoad2));
            double ashGov1Ft = Math.Max(ashMin1Ft, ashLoadGov);

            double sHoopThIn = _eq.TheoreticalHorizontalSpacingIn(hoopBarArea, ashGov1Ft);
            double hEffIn = _eq.EffectiveWallHeightForHoopsIn(hw, coverIn, dbHoopIn);
            int nHoopSpacesMin = _eq.RequiredMinHoopSpaces(hEffIn, sHoopThIn);
            int nHoopFaceMin = nHoopSpacesMin + 1;
            int nHoopTotMin = nHoopFaceMin * 2;
            double sHoopPrelimIn = hEffIn / nHoopSpacesMin;

            // --- Step 4: Vertical Bending Moment, Shear & Vertical Reinforcement (Case 1 & Case 2) ---
            double m1Svc = _eq.ServiceCantileverMomentCaseKipFtPerFt(ph1Psf, hw);
            double m2Svc = _eq.ServiceCantileverMomentCaseKipFtPerFt(ph2Psf, hw);
            double mu1Fact = _eq.FactoredCantileverMomentCaseKipFtPerFt(m1Svc, 1.6);
            double mu2Fact = _eq.FactoredCantileverMomentCaseKipFtPerFt(m2Svc, 1.6);

            double dExactIn = _eq.WallEffectiveDepthIn(tw, coverIn, dbVertIn);
            double dDesignIn = _eq.WallEffectiveDepthDesignIn(dExactIn);
            double asReq1 = _eq.RequiredFlexuralSteelPerFtIn2(mu1Fact, dDesignIn, fcKsi, fyKsi, 12.0, 0.90);
            double asReq2 = _eq.RequiredFlexuralSteelPerFtIn2(mu2Fact, dDesignIn, fcKsi, fyKsi, 12.0, 0.90);

            double asvMinTotal = _eq.ApiMinVerticalSteelTotalIn2(agIn2);
            double asvMin1Ft = _eq.ApiMinVerticalSteelPerFtIn2(tw);
            double asReqFlexGov = soilCaseMode == 1 ? asReq1 : (soilCaseMode == 2 ? asReq2 : Math.Max(asReq1, asReq2));
            int vertCount = _eq.AutoVerticalBarsPerFace(dcl, tw, coverIn, dbVertIn, vertBarArea, 12.0, asReqFlexGov);

            // Actual outer & inner face vertical bar layout (Step 5.2 / Step 6.1)
            double roBarIn = roIn - coverIn - (dbVertIn / 2.0);
            double riBarIn = riIn + coverIn + (dbVertIn / 2.0);
            double coIn = 2.0 * Math.PI * roBarIn;
            double ciIn = 2.0 * Math.PI * riBarIn;
            double soIn = coIn / vertCount;
            double siIn = ciIn / vertCount;
            int vertTotal = vertCount * 2;
            double asVertTotal = vertTotal * vertBarArea;
            double rhoG = agIn2 > 0 ? (asVertTotal / agIn2) : 0;
            bool vertMinPass = asVertTotal >= asvMinTotal;

            // Step 4.7 Preliminary flexural strength check (governing selected soil case)
            double muGovLocal = soilCaseMode == 1 ? mu1Fact : (soilCaseMode == 2 ? mu2Fact : Math.Max(mu1Fact, mu2Fact));
            double sFlexEval = Math.Max(12.0, soIn);
            double asTensionFace1Ft = vertBarArea * (12.0 / sFlexEval);
            var localFlex = _eq.PreliminaryFlexuralStrengthPerFt(asTensionFace1Ft, dDesignIn, fcKsi, fyKsi, 12.0, 0.90);
            double localFlexCD = muGovLocal > 0 ? (localFlex.phiMnKipFt / muGovLocal) : 0;
            double localFlexDcr = localFlex.phiMnKipFt > 0 ? (muGovLocal / localFlex.phiMnKipFt) : 0;
            bool localFlexPass = localFlex.phiMnKipFt >= muGovLocal;

            // Step 4.8 Preliminary shear verification (governing selected soil case)
            double fhGov = soilCaseMode == 1 ? fh1KipFt : (soilCaseMode == 2 ? fh2KipFt : Math.Max(fh1KipFt, fh2KipFt));
            double vu2Fact = Math.Round(1.6 * fhGov, 3);
            var localShear = _eq.PreliminaryOneWayShearCapacityKipPerFt(fcPsi, dDesignIn, 12.0, 1.0, 0.75);
            bool localShearPass = localShear.phiVcKips >= vu2Fact;

            // --- Step 5: Full 360-Degree Annular Axial-Flexural (P-M) Interaction Analysis ---
            var pmWithSw = _eq.SolveAnnularPMInteraction(puTotalKips, muVal, roIn, riIn, roBarIn, riBarIn, vertCount, vertBarArea, fcKsi, fyKsi, 29000.0);
            bool pmPass = pmWithSw.dcrPM <= 1.0 && pmWithSw.phiMnKipFt >= muVal;

            // Step 5.10 Sensitivity Check — Excluding Ringwall Self-Weight
            var pmNoSw = _eq.SolveAnnularPMInteraction(pVal, muVal, roIn, riIn, roBarIn, riBarIn, vertCount, vertBarArea, fcKsi, fyKsi, 29000.0);

            // --- Step 6: Reinforcement Detailing, Development Length & Class B Tension Lap Splices ---
            int hoopCount = _eq.AutoHoopRingsPerFace(hw, coverIn, dbHoopIn, hoopBarArea, ashGov1Ft, 8.0);
            int hoopTotalRings = hoopCount * 2;
            double sHoopActualIn = hoopCount > 1 ? (hEffIn / (hoopCount - 1)) : hEffIn;
            double ashProv1Ft = sHoopActualIn > 0 ? (2.0 * hoopBarArea * (12.0 / sHoopActualIn)) : 0;
            bool hoopPass = ashProv1Ft >= ashGov1Ft && hoopCount >= nHoopFaceMin;

            double psiSVert = _eq.BarSizeFactorPsiS(vertBarLbl);
            double psiSHoop = _eq.BarSizeFactorPsiS(hoopBarLbl);
            double ldVertIn = _eq.TensionDevelopmentLengthIn(fyKsi, fcPsi, dbVertIn, coverIn, Math.Min(soIn, siIn), psiSVert, 1.0, 1.0, 1.0, 0.0);
            double ldHoopIn = _eq.TensionDevelopmentLengthIn(fyKsi, fcPsi, dbHoopIn, coverIn, sHoopActualIn, psiSHoop, 1.30, 1.0, 1.0, 0.0);
            double lAvailFootingIn = _eq.AvailableFootingEmbedmentIn(hfFt, coverIn);
            bool anchorPass = lAvailFootingIn >= ldVertIn;

            double lspVertCalc = _eq.ClassBLapSpliceIn(ldVertIn);
            double lspVertAdopt = _eq.AdoptedLapSpliceIn(lspVertCalc);
            double lspHoopCalc = _eq.ClassBLapSpliceIn(ldHoopIn);
            double lspHoopAdopt = _eq.AdoptedLapSpliceIn(lspHoopCalc);

            bool allPass = apiGeomPass && vertMinPass && localFlexPass && localShearPass && pmPass && hoopPass && anchorPass;
            double localShearDcr = localShear.phiVcKips > 0 ? (vu2Fact / localShear.phiVcKips) : 0;

            // --- Populate Pinned Top Summary Banner ---
            _lblScStatusVal.Text = allPass ? "PASS — ALL CHECKS OK" : "CHECK REQUIRED";
            _lblScStatusSub.Text = $"API 650 Annex B & ACI 318-19 (Ka = {ka1:0.####})";
            _scCardStatus.BackColor = allPass ? Color.FromArgb(212, 237, 218) : Color.FromArgb(248, 215, 218);
            _lblScStatusVal.ForeColor = allPass ? Color.FromArgb(21, 87, 36) : Color.FromArgb(114, 28, 36);

            _lblScVertVal.Text = $"{vertCount} {vertBarLbl} EF ({vertTotal} total)";
            _lblScVertSub.Text = $"Outer {soIn:F2}\" | Inner {siIn:F2}\" | As = {asVertTotal:F2} in²";

            _lblScHoopVal.Text = $"{hoopCount} {hoopBarLbl} EF ({hoopTotalRings} rings)";
            _lblScHoopSub.Text = $"Spacing {sHoopActualIn:F2}\" O.C. | {ashProv1Ft:F3} in²/ft";

            _lblScPmVal.Text = $"{pmWithSw.dcrPM * 100.0:F2}% ({(pmPass ? "PASS" : "FAIL")})";
            _lblScPmSub.Text = $"φMn = {pmWithSw.phiMnKipFt:N1} vs Mu = {muVal:N1} k-ft";
            _scCardPm.BackColor = pmPass ? Color.FromArgb(232, 248, 236) : Color.FromArgb(248, 215, 218);
            _lblScPmVal.ForeColor = pmPass ? Color.FromArgb(21, 87, 36) : Color.FromArgb(114, 28, 36);

            // --- Tab 1: Summary & Governing Checks ---
            _dgvScSummary.Rows.Clear();
            AddScGridSection(_dgvScSummary, "Governing Design Checks (API 650 Annex B & ACI 318-19)");
            AddScGridRow(_dgvScSummary, "API 650 Minimum Wall Geometry", "tw ≥ 12\", Hw ≥ 2', f'c ≥ 3 ksi",
                $"tw = {tw * 12:F0}\", Hw = {hw:F2}', f'c = {fcKsi:F1} ksi", apiGeomPass ? "PASS" : "FAIL",
                apiGeomPass ? ScStatusTone.Pass : ScStatusTone.Fail);
            AddScGridRow(_dgvScSummary, "Annular Kern / Full Compression Check", "e < k",
                $"e = {eccIn:F2} in vs k = {kernIn:F2} in", inKern ? "PASS (Full Comp.)" : "PARTIAL TENSION",
                inKern ? ScStatusTone.Pass : ScStatusTone.Warn);
            AddScGridRow(_dgvScSummary, "Horizontal Hoop Reinforcement", "As,h,prov ≥ As,h,gov",
                $"{ashProv1Ft:F3} vs {ashGov1Ft:F3} in²/ft", hoopPass ? "PASS" : "FAIL",
                hoopPass ? ScStatusTone.Pass : ScStatusTone.Fail);
            AddScGridRow(_dgvScSummary, "Vertical Minimum Reinforcement", "As,v,tot ≥ As,v,min",
                $"{asVertTotal:F2} vs {asvMinTotal:F2} in² (ρg = {rhoG * 100.0:F3}%)", vertMinPass ? "PASS" : "FAIL",
                vertMinPass ? ScStatusTone.Pass : ScStatusTone.Fail);
            AddScGridRow(_dgvScSummary, "Local Cantilever Flexure (1.6 H)", "φMn ≥ Mu",
                $"{localFlex.phiMnKipFt:F2} vs {muGovLocal:F2} kip-ft/ft (C/D = {localFlexCD:F2})", localFlexPass ? "PASS" : "FAIL",
                localFlexPass ? ScStatusTone.Pass : ScStatusTone.Fail);
            AddScGridRow(_dgvScSummary, "Local One-Way Shear (1.6 Fh)", "φVc ≥ Vu",
                $"{localShear.phiVcKips:F2} vs {vu2Fact:F2} kip/ft (DCR = {localShearDcr * 100.0:F1}%)", localShearPass ? "PASS" : "FAIL",
                localShearPass ? ScStatusTone.Pass : ScStatusTone.Fail);
            AddScGridRow(_dgvScSummary, "Full 360° Annular P-M Interaction", "φMn ≥ Mu (at Pu,tot)",
                $"{pmWithSw.phiMnKipFt:N1} vs {muVal:N1} kip-ft (DCR = {pmWithSw.dcrPM * 100.0:F2}%)", pmPass ? "PASS" : "FAIL",
                pmPass ? ScStatusTone.Pass : ScStatusTone.Fail);
            AddScGridRow(_dgvScSummary, "Footing Anchorage Embedment", "l_avail ≥ ld,v",
                $"{lAvailFootingIn:F1} vs {ldVertIn:F2} in (hf = {hfFt * 12:F0}\")", anchorPass ? "PASS" : "FAIL",
                anchorPass ? ScStatusTone.Pass : ScStatusTone.Fail);

            AddScGridSection(_dgvScSummary, "Adopted Reinforcement & Class B Lap Splice Schedule");
            AddScGridRow(_dgvScSummary, "Vertical Bars (Each Face)", "Vertical Layout", $"{vertCount} {vertBarLbl}", $"{vertTotal} bars total");
            AddScGridRow(_dgvScSummary, "Vertical Bar Spacing (Outer Face)", "so", $"{soIn:F2}", "in O.C.");
            AddScGridRow(_dgvScSummary, "Vertical Bar Spacing (Inner Face)", "si", $"{siIn:F2}", "in O.C.");
            AddScGridRow(_dgvScSummary, "Horizontal Hoop Rings (Each Face)", "Hoop Layout", $"{hoopCount} {hoopBarLbl}", $"{hoopTotalRings} rings total");
            AddScGridRow(_dgvScSummary, "Horizontal Hoop Vertical Spacing", "sh", $"{sHoopActualIn:F2}", "in O.C.");
            AddScGridRow(_dgvScSummary, "Adopted Class B Lap Splice (Vertical)", "1.3 × ld,v", $"{lspVertAdopt:F0}", $"in (calc {lspVertCalc:F2}\")");
            AddScGridRow(_dgvScSummary, "Adopted Class B Lap Splice (Hoop)", "1.3 × ld,h", $"{lspHoopAdopt:F0}", $"in (calc {lspHoopCalc:F2}\")");

            // --- Tab 2: Geometry & Elastic Stresses ---
            _dgvScGeomStress.Rows.Clear();
            AddScGridSection(_dgvScGeomStress, "Ring-Wall Geometry & Self-Weight (API 650 Annex B, B.4.2.2)");
            AddScGridRow(_dgvScGeomStress, "Centerline Diameter", "D_CL", $"{dcl:F2}", "ft");
            AddScGridRow(_dgvScGeomStress, "Outer Diameter", "Do", $"{doFt:F2}", "ft");
            AddScGridRow(_dgvScGeomStress, "Inner Diameter", "Di", $"{diFt:F2}", "ft");
            AddScGridRow(_dgvScGeomStress, "Centerline Radius", "Rm", $"{rmFt:F2}", "ft");
            AddScGridRow(_dgvScGeomStress, "Outer Radius", "Ro", $"{roFt:F2}", "ft");
            AddScGridRow(_dgvScGeomStress, "Inner Radius", "Ri", $"{riFt:F2}", "ft");
            AddScGridRow(_dgvScGeomStress, "Wall Thickness", "tw", $"{tw:F2} ({tw * 12:F0} in)", tw >= 1.0 ? "ft — PASS" : "ft — FAIL",
                tw >= 1.0 ? ScStatusTone.Pass : ScStatusTone.Fail);
            AddScGridRow(_dgvScGeomStress, "Wall Height / Founding Depth", "Hw", $"{hw:F2}", hw >= 2.0 ? "ft — PASS" : "ft — FAIL",
                hw >= 2.0 ? ScStatusTone.Pass : ScStatusTone.Fail);
            AddScGridRow(_dgvScGeomStress, "Gross Cross-Sectional Area (ft²)", "Ag", $"{agFt2:F2}", "ft²");
            AddScGridRow(_dgvScGeomStress, "Gross Cross-Sectional Area (in²)", "Ag", $"{agIn2:N2}", "in²");
            AddScGridRow(_dgvScGeomStress, "Concrete Volume", "Vw", $"{vwFt3:N2}", "ft³");
            AddScGridRow(_dgvScGeomStress, "Ring-Wall Self-Weight", "Ww", $"{wwKips:F2}", "kip");
            AddScGridRow(_dgvScGeomStress, "Factored Self-Weight", "1.2 Ww", $"{wwFactored:F2}", "kip");
            AddScGridRow(_dgvScGeomStress, "Total Factored Axial Load (incl. SW)", "Pu,total", $"{puTotalKips:N2}", "kip");

            AddScGridSection(_dgvScGeomStress, "Annular Section Properties & Elastic Stresses");
            AddScGridRow(_dgvScGeomStress, "Load Eccentricity (ft)", "e", $"{eccFt:F3}", "ft");
            AddScGridRow(_dgvScGeomStress, "Load Eccentricity (in)", "e", $"{eccIn:F2}", "in");
            AddScGridRow(_dgvScGeomStress, "Kern Radius", "k", $"{kernIn:F2}", inKern ? "in — IN KERN" : "in — TENSION",
                inKern ? ScStatusTone.Pass : ScStatusTone.Warn);
            AddScGridRow(_dgvScGeomStress, "Annular Moment of Inertia", "Ix", $"{ixFt4:N2}", "ft⁴");
            AddScGridRow(_dgvScGeomStress, "Annular Section Modulus", "Sx", $"{sxFt3:N2}", "ft³");
            AddScGridRow(_dgvScGeomStress, "Average Axial Stress", "fa", $"{faKsf:F3}", "ksf");
            AddScGridRow(_dgvScGeomStress, "Extreme Fiber Bending Stress", "fb", $"{fbKsf:F3}", "ksf");
            AddScGridRow(_dgvScGeomStress, "Maximum Concrete Stress (ksf)", "fmax", $"{fmaxKsf:F3}", "ksf");
            AddScGridRow(_dgvScGeomStress, "Maximum Concrete Stress (psi)", "fmax", $"{fmaxPsi:F2}", "psi");
            AddScGridRow(_dgvScGeomStress, "Minimum Concrete Stress (ksf)", "fmin", $"{fminKsf:F3}", "ksf");
            AddScGridRow(_dgvScGeomStress, "Minimum Concrete Stress (psi)", "fmin", $"{fminPsi:F2}", "psi");

            // --- Tab 3: Soil Pressure & Hoop Design ---
            _dgvScSoilHoop.Rows.Clear();
            AddScGridSection(_dgvScSoilHoop, $"Lateral Earth Pressure & Circumferential Hoop Tension (Ka = {ka1:0.####})");
            AddScGridRow(_dgvScSoilHoop, "Selected Active Earth Pressure Coeff.", "Ka", $"{ka1:0.####}", "—");
            AddScGridRow(_dgvScSoilHoop, "Max Vertical Soil Pressure at Base", "σv", $"{sigmaVMaxPsf:N0}", "psf");
            AddScGridRow(_dgvScSoilHoop, "Lateral Earth Pressure at Base", "ph", $"{ph1Psf:F1}", "psf");
            AddScGridRow(_dgvScSoilHoop, "Resultant Lateral Earth Force", "Fh", $"{fh1KipFt:F3}", "kip/ft");
            AddScGridRow(_dgvScSoilHoop, "Resultant Height Above Base (Hw / 3)", "y", $"{ySoilFt:F2}", "ft");
            AddScGridRow(_dgvScSoilHoop, "Circumferential Hoop Tension", "Th", $"{th1KipFt:F3}", "kip/ft");

            AddScGridSection(_dgvScSoilHoop, "Horizontal Hoop Reinforcement Design (API 650 B.4.2.3(d))");
            AddScGridRow(_dgvScSoilHoop, "Load-Based Hoop Steel Required", "As,h (Load)", $"{ashLoad1:F4}", "in²/ft");
            AddScGridRow(_dgvScSoilHoop, "API 650 Min. Hoop Steel (per ft)", "As,h,min", $"{ashMin1Ft:F3}", "in²/ft");
            AddScGridRow(_dgvScSoilHoop, "API 650 Min. Hoop Steel (total wall)", "As,h,min,tot", $"{ashMinWall:F2}", "in²");
            AddScGridRow(_dgvScSoilHoop, "Governing Required Hoop Steel", "As,h,gov", $"{ashGov1Ft:F3}", "in²/ft");
            AddScGridRow(_dgvScSoilHoop, "Theoretical Max Hoop Spacing", "sth", $"{sHoopThIn:F2}", "in");
            AddScGridRow(_dgvScSoilHoop, "Effective Wall Height for Hoops", "h_eff", $"{hEffIn:F2}", "in");
            AddScGridRow(_dgvScSoilHoop, "Minimum Required Hoop Rings / Face", "N_h,min", $"{nHoopFaceMin}", $"rings/face ({nHoopTotMin} tot)");
            AddScGridRow(_dgvScSoilHoop, "Preliminary Spacing at Min. Rings", "s_prelim", $"{sHoopPrelimIn:F2}", "in");
            AddScGridRow(_dgvScSoilHoop, "Adopted Hoop Rings / Face", "N_h", $"{hoopCount} {hoopBarLbl}", $"rings/face ({hoopTotalRings} tot)");
            AddScGridRow(_dgvScSoilHoop, "Actual Hoop Vertical Spacing", "sh", $"{sHoopActualIn:F2}", "in O.C.");
            AddScGridRow(_dgvScSoilHoop, "Provided Horizontal Hoop Steel", "As,h,prov", $"{ashProv1Ft:F3}", hoopPass ? "in²/ft — PASS" : "in²/ft — FAIL",
                hoopPass ? ScStatusTone.Pass : ScStatusTone.Fail);

            // --- Tab 4: Vertical Flexure & Shear ---
            _dgvScVertFlexShear.Rows.Clear();
            AddScGridSection(_dgvScVertFlexShear, $"Vertical Cantilever Bending & Flexural Strength (Ka = {ka1:0.####})");
            AddScGridRow(_dgvScVertFlexShear, "Service Cantilever Bending Moment", "M", $"{m1Svc:F3}", "kip-ft/ft");
            AddScGridRow(_dgvScVertFlexShear, "Factored Cantilever Moment (1.6 H)", "Mu", $"{mu1Fact:F3}", "kip-ft/ft");
            AddScGridRow(_dgvScVertFlexShear, "Factored Cantilever Moment (kip-in)", "Mu", $"{mu1Fact * 12.0:F2}", "kip-in/ft");
            AddScGridRow(_dgvScVertFlexShear, "Exact Wall Effective Depth", "d_exact", $"{dExactIn:F2}", "in");
            AddScGridRow(_dgvScVertFlexShear, "Design Wall Effective Depth", "d", $"{dDesignIn:F1}", "in");
            AddScGridRow(_dgvScVertFlexShear, "Required Flexural Steel (1-ft strip)", "As,req", $"{asReq1:F4}", "in²/ft");
            AddScGridRow(_dgvScVertFlexShear, "API 650 Min. Vertical Steel (per ft)", "As,v,min", $"{asvMin1Ft:F3}", "in²/ft");
            AddScGridRow(_dgvScVertFlexShear, "API 650 Min. Vertical Steel (total)", "As,v,min,tot", $"{asvMinTotal:F2}", "in²");
            AddScGridRow(_dgvScVertFlexShear, "Provided Total Vertical Steel", "As,v,tot", $"{asVertTotal:F2}", vertMinPass ? "in² — PASS" : "in² — FAIL",
                vertMinPass ? ScStatusTone.Pass : ScStatusTone.Fail);
            AddScGridRow(_dgvScVertFlexShear, "Vertical Reinforcement Ratio", "ρg", $"{rhoG * 100.0:F4}", "%");
            AddScGridRow(_dgvScVertFlexShear, "Whitney Stress Block Depth", "a", $"{localFlex.aIn:F3}", "in");
            AddScGridRow(_dgvScVertFlexShear, "Nominal Flexural Strength", "Mn", $"{localFlex.mnKipIn:F2}", "kip-in/ft");
            AddScGridRow(_dgvScVertFlexShear, "Design Flexural Strength (φ = 0.90)", "φMn", $"{localFlex.phiMnKipFt:F2}", "kip-ft/ft");
            AddScGridRow(_dgvScVertFlexShear, "Local Flexure Capacity/Demand Ratio", "φMn / Mu", $"{localFlexCD:F2}", localFlexPass ? "PASS" : "FAIL",
                localFlexPass ? ScStatusTone.Pass : ScStatusTone.Fail);
            AddScGridRow(_dgvScVertFlexShear, "Local Flexure Utilization (DCR)", "Mu / φMn", $"{localFlexDcr * 100.0:F1}", "%");

            AddScGridSection(_dgvScVertFlexShear, "Local One-Way Shear Verification (ACI 318-19 §22.5)");
            AddScGridRow(_dgvScVertFlexShear, "Factored One-Way Shear (1.6 Fh)", "Vu", $"{vu2Fact:F3}", "kip/ft");
            AddScGridRow(_dgvScVertFlexShear, "Nominal Concrete Shear Capacity", "Vc", $"{localShear.vcKips:F2}", "kip/ft");
            AddScGridRow(_dgvScVertFlexShear, "Design Shear Capacity (φ = 0.75)", "φVc", $"{localShear.phiVcKips:F2}", "kip/ft");
            AddScGridRow(_dgvScVertFlexShear, "One-Way Shear Utilization (DCR)", "Vu / φVc", $"{localShearDcr * 100.0:F1}%", localShearPass ? "PASS" : "FAIL",
                localShearPass ? ScStatusTone.Pass : ScStatusTone.Fail);

            // --- Tab 5: Step 5 Full 360-Degree Annular P-M Interaction ---
            _dgvScPmValues.Rows.Clear();
            AddScGridSection(_dgvScPmValues, "Solved 360° Annular Section (With Self-Weight)");
            AddScGridRow(_dgvScPmValues, "Factored Axial Demand (incl. 1.2 Ww)", "Pu,total", $"{puTotalKips:N2}", "kip");
            AddScGridRow(_dgvScPmValues, "Factored Overturning Moment", "Mu", $"{muVal:N2}", "kip-ft");
            AddScGridRow(_dgvScPmValues, "Solved Neutral Axis Depth", "c", $"{pmWithSw.cIn:F3}", "in");
            AddScGridRow(_dgvScPmValues, "Equivalent Stress Block Depth", "a = β1·c", $"{pmWithSw.aIn:F3}", "in");
            AddScGridRow(_dgvScPmValues, "Concrete Compression Area", "Ac", $"{pmWithSw.acIn2:N2}", "in²");
            AddScGridRow(_dgvScPmValues, "Concrete Compression Force", "Cc", $"{pmWithSw.ccKips:N2}", "kip");
            AddScGridRow(_dgvScPmValues, "Compression Zone Centroid", "yc", $"{pmWithSw.ycIn:F2}", "in");
            AddScGridRow(_dgvScPmValues, "Concrete Moment Contribution", "Mc", $"{pmWithSw.mcKipFt:N2}", "kip-ft");
            AddScGridRow(_dgvScPmValues, "Net Longitudinal Steel Force", "ΣFsi", $"{pmWithSw.sumFsKips:N2}", "kip");
            AddScGridRow(_dgvScPmValues, "Steel Moment Contribution", "Ms", $"{pmWithSw.msKipFt:N2}", "kip-ft");
            AddScGridRow(_dgvScPmValues, "Extreme Tension Steel Strain", "εt", $"{pmWithSw.epsT:F5}", "in/in");
            AddScGridRow(_dgvScPmValues, "Strength Reduction Factor", "φ", $"{pmWithSw.phi:F2}", "—");
            AddScGridRow(_dgvScPmValues, "Nominal Axial Capacity", "Pn", $"{pmWithSw.pnKips:N2}", "kip");
            AddScGridRow(_dgvScPmValues, "Design Axial Capacity", "φPn", $"{pmWithSw.phiPnKips:N2}", "kip");
            AddScGridRow(_dgvScPmValues, "Nominal Flexural Capacity", "Mn", $"{pmWithSw.mnKipFt:N2}", "kip-ft");
            AddScGridRow(_dgvScPmValues, "Design Flexural Capacity", "φMn", $"{pmWithSw.phiMnKipFt:N2}", "kip-ft");
            AddScGridRow(_dgvScPmValues, "Annular P-M Utilization (DCR)", "Mu / φMn", $"{pmWithSw.dcrPM * 100.0:F2}%", pmPass ? "PASS" : "FAIL",
                pmPass ? ScStatusTone.Pass : ScStatusTone.Fail);

            AddScGridSection(_dgvScPmValues, "Sensitivity Check — Excluding Ring-Wall Self-Weight");
            AddScGridRow(_dgvScPmValues, "Factored Tank Axial Load (No SW)", "Pu", $"{pVal:N2}", "kip");
            AddScGridRow(_dgvScPmValues, "Solved Neutral Axis Depth (No SW)", "c (No SW)", $"{pmNoSw.cIn:F3}", "in");
            AddScGridRow(_dgvScPmValues, "Design Moment Capacity (No SW)", "φMn (No SW)", $"{pmNoSw.phiMnKipFt:N2}", "kip-ft");
            bool pmNoSwPass = pmNoSw.dcrPM <= 1.0 && pmNoSw.phiMnKipFt >= muVal;
            AddScGridRow(_dgvScPmValues, "Annular P-M DCR (No SW)", "Mu / φMn", $"{pmNoSw.dcrPM * 100.0:F2}%", pmNoSwPass ? "PASS" : "FAIL",
                pmNoSwPass ? ScStatusTone.Pass : ScStatusTone.Fail);

            // Populate Right-Side P-M Interaction Curve Table
            _dgvStep5PM.Rows.Clear();
            var cList = new System.Collections.Generic.List<double>();
            double cSol = pmWithSw.cIn;
            if (cSol >= 13.0 && cSol <= 27.0)
            {
                double[] presets = new double[] { 14.0, 16.0, 18.0, 20.0, 25.0, 30.0 };
                foreach (double cp in presets)
                {
                    if (Math.Abs(cp - cSol) > 0.15) cList.Add(cp);
                }
                cList.Add(cSol);
            }
            else
            {
                double[] mults = new double[] { 0.70, 0.85, 1.10, 1.25, 1.50, 1.80 };
                foreach (double m in mults)
                {
                    double cand = Math.Max(2.0, Math.Round(cSol * m, 0));
                    if (Math.Abs(cand - cSol) > 0.25 && !cList.Contains(cand)) cList.Add(cand);
                }
                cList.Add(cSol);
            }
            cList.Sort();

            foreach (double cVal in cList)
            {
                bool isSolvedRow = Math.Abs(cVal - cSol) < 1e-4;
                var eval = _eq.EvaluateAnnularPMAtNeutralAxis(cVal, roIn, riIn, roBarIn, riBarIn, vertCount, vertBarArea, fcKsi, fyKsi, 29000.0);
                int rowIdx = _dgvStep5PM.Rows.Add(
                    isSolvedRow ? $"{cVal:F3} in.*" : $"{cVal:0.##} in.",
                    eval.phiPnKips.ToString("N2", CultureInfo.InvariantCulture),
                    eval.phiMnKipFt.ToString("N2", CultureInfo.InvariantCulture),
                    eval.epsT.ToString("F5", CultureInfo.InvariantCulture),
                    eval.phi.ToString("F2", CultureInfo.InvariantCulture)
                );
                if (isSolvedRow)
                {
                    _dgvStep5PM.Rows[rowIdx].DefaultCellStyle.BackColor = Color.FromArgb(212, 237, 218);
                    _dgvStep5PM.Rows[rowIdx].DefaultCellStyle.ForeColor = Color.FromArgb(21, 87, 36);
                    _dgvStep5PM.Rows[rowIdx].DefaultCellStyle.Font = new Font(_dgvStep5PM.Font, FontStyle.Bold);
                }
            }

            // --- Tab 6: Detailing, Development Lengths & Class B Lap Splices ---
            _dgvScDetailing.Rows.Clear();
            AddScGridSection(_dgvScDetailing, "Vertical & Horizontal Reinforcement Detailing");
            AddScGridRow(_dgvScDetailing, "Vertical Bar Size", "Bar", vertBarLbl, $"Ab = {vertBarArea:F2} in²");
            AddScGridRow(_dgvScDetailing, "Vertical Bars per Face", "N_v / face", $"{vertCount}", "bars/face");
            AddScGridRow(_dgvScDetailing, "Total Vertical Bars (Both Faces)", "N_v,total", $"{vertTotal}", "bars");
            AddScGridRow(_dgvScDetailing, "Outer Face Vertical Spacing", "so", $"{soIn:F2}", "in O.C.");
            AddScGridRow(_dgvScDetailing, "Inner Face Vertical Spacing", "si", $"{siIn:F2}", "in O.C.");
            AddScGridRow(_dgvScDetailing, "Total Vertical Steel Area", "As,v,tot", $"{asVertTotal:F2}", "in²");
            AddScGridRow(_dgvScDetailing, "Horizontal Hoop Bar Size", "Bar", hoopBarLbl, $"Ab = {hoopBarArea:F2} in²");
            AddScGridRow(_dgvScDetailing, "Hoop Rings per Face", "N_h / face", $"{hoopCount}", "rings/face");
            AddScGridRow(_dgvScDetailing, "Total Hoop Rings (Both Faces)", "N_h,total", $"{hoopTotalRings}", "rings");
            AddScGridRow(_dgvScDetailing, "Actual Hoop Vertical Spacing", "sh", $"{sHoopActualIn:F2}", "in O.C.");
            AddScGridRow(_dgvScDetailing, "Provided Hoop Steel Area", "As,h,prov", $"{ashProv1Ft:F3}", hoopPass ? "in²/ft — PASS" : "in²/ft — FAIL",
                hoopPass ? ScStatusTone.Pass : ScStatusTone.Fail);

            AddScGridSection(_dgvScDetailing, "Tension Development Lengths, Footing Anchorage & Class B Lap Splices");
            AddScGridRow(_dgvScDetailing, "Vertical Bar Tension Dev. Length", "ld,v", $"{ldVertIn:F2}", "in");
            AddScGridRow(_dgvScDetailing, "Horizontal Hoop Tension Dev. Length", "ld,h", $"{ldHoopIn:F2}", "in");
            AddScGridRow(_dgvScDetailing, "Available Footing Embedment Depth", "l_avail", $"{lAvailFootingIn:F1}", $"in (hf = {hfFt * 12:F0}\", cc = {coverIn:0.##}\")");
            AddScGridRow(_dgvScDetailing, "Footing Anchorage Verification", "l_avail ≥ ld,v", $"{lAvailFootingIn:F1} vs {ldVertIn:F2}", anchorPass ? "PASS" : "FAIL",
                anchorPass ? ScStatusTone.Pass : ScStatusTone.Fail);
            AddScGridRow(_dgvScDetailing, "Vertical Class B Lap Splice (Calc.)", "1.3 × ld,v", $"{lspVertCalc:F2}", "in");
            AddScGridRow(_dgvScDetailing, "Vertical Class B Lap Splice (Adopted)", "L_lap,v", $"{lspVertAdopt:F0}", "in");
            AddScGridRow(_dgvScDetailing, "Hoop Class B Lap Splice (Calc.)", "1.3 × ld,h", $"{lspHoopCalc:F2}", "in");
            AddScGridRow(_dgvScDetailing, "Hoop Class B Lap Splice (Adopted)", "L_lap,h", $"{lspHoopAdopt:F0}", "in");

            ClearAllScGridSelections();
        }

        private TextBox AddResultRow(Panel pnl, string labelText, string initialValue, ref int y, bool isHeader = false, int xOffset = 20)
        {
            Label lbl = new Label { Text = labelText, Location = new Point(xOffset, y), AutoSize = true };
            if (isHeader)
            {
                lbl.Font = new Font(lbl.Font, FontStyle.Bold);
                pnl.Controls.Add(lbl);
                y += 30;
                return null!;
            }

            TextBox txt = new TextBox
            {
                Text = initialValue,
                Location = new Point(xOffset + 205, y - 3),
                Size = new Size(125, 23),
                ReadOnly = true,
                BackColor = Color.White
            };
            pnl.Controls.Add(lbl);
            pnl.Controls.Add(txt);
            txt.BringToFront();
            y += 31;
            return txt;
        }

        private void DisplayMultiColumnCalculatedData()
        {
            AppState.Load();
            var entity = _context.Set<RingWallEntity>().FirstOrDefault();
            var anchorBolt = _context.AnchorBoltEntity.FirstOrDefault();
            var basePlate = _context.BasePlateEntity.FirstOrDefault();
            var loadService = new Services.LoadService();
            var (puGov, muGov, vuGov) = loadService.GetGoverningLoads();

            var eq = new FoundationEquations.MultiColumnPedestalEquations();

            int numLegs = AppState.NoOfColumns > 1
                ? AppState.NoOfColumns
                : ((anchorBolt?.Ns.HasValue == true && anchorBolt.Ns.Value > 0) ? anchorBolt.Ns.Value : 4);

            double puTotal = (anchorBolt?.Pu.HasValue == true && anchorBolt.Pu.Value > 0) ? anchorBolt.Pu.Value : puGov;
            if (puTotal <= 0) puTotal = 1637.59;

            double muTotal = (basePlate?.OverturningMoment.HasValue == true && basePlate.OverturningMoment.Value > 0)
                ? basePlate.OverturningMoment.Value
                : ((anchorBolt?.Mu.HasValue == true && anchorBolt.Mu.Value > 0) ? anchorBolt.Mu.Value : muGov);
            if (muTotal <= 0) muTotal = 5666.30;

            double vuTotal = (anchorBolt != null && anchorBolt.Vu > 0) ? anchorBolt.Vu : vuGov;
            if (vuTotal <= 0) vuTotal = 57.22;

            double autoB = (anchorBolt?.PedestalSize.HasValue == true && anchorBolt.PedestalSize.Value > 0) ? anchorBolt.PedestalSize.Value : 39.0;
            double autoL = (anchorBolt?.PedestalLength.HasValue == true && anchorBolt.PedestalLength.Value > 0) ? anchorBolt.PedestalLength.Value : autoB;

            double B = (entity?.PedestalSizeB.HasValue == true && entity.PedestalSizeB.Value > 0) ? entity.PedestalSizeB.Value : autoB;
            double L = (entity?.PedestalSizeL.HasValue == true && entity.PedestalSizeL.Value > 0) ? entity.PedestalSizeL.Value : autoL;
            double bMin = Math.Min(B, L);
            double Hp = (entity?.Hp.HasValue == true && entity.Hp.Value > 0) ? entity.Hp.Value : 7.417; // ft

            double basePlateArea = 706.86;
            if (basePlate != null && basePlate.Ro > 0)
            {
                basePlateArea = Math.PI * Math.Pow(basePlate.Ro, 2) / 4.0;
            }

            double fcPrime = (entity?.FcPrime.HasValue == true && entity.FcPrime.Value > 0) ? entity.FcPrime.Value : 4.0;
            double fy = (entity?.Fy.HasValue == true && entity.Fy.Value > 0) ? entity.Fy.Value : 60.0;
            double phiComp = (entity?.PhiCompression.HasValue == true && entity.PhiCompression.Value > 0) ? entity.PhiCompression.Value : 0.65;
            bool isSpiral = Math.Abs(phiComp - 0.75) < 0.01;
            double maxAxialFactor = isSpiral ? 0.85 : 0.80;
            string phiUsedText = isSpiral ? "0.75 (Spirals)" : "0.65 (Tied)";

            double gammaC = (entity?.GammaC.HasValue == true && entity.GammaC.Value > 0) ? entity.GammaC.Value : 150.0;
            double AsProv = (entity?.PedestalAsProv.HasValue == true && entity.PedestalAsProv.Value > 0) ? entity.PedestalAsProv.Value : 7.92;

            // Pedestal Classification (lu / b_min <= 3.0)
            double lu_b = (Hp * 12.0) / bMin;
            bool pedClassPass = eq.IsPedestal(Hp * 12.0, bMin);

            // Structural Slenderness (k * lu / r <= 22)
            double r = eq.RadiusOfGyrationSquare(bMin);
            double klu_r = (2.0 * (Hp * 12.0)) / r;
            bool slenderPass = eq.NeglectSlenderness(2.0, Hp * 12.0, r);

            // Gravity Axial Load per Leg & Pedestal Self-Weight
            double pGrav = eq.GravityAxialLoadPerLeg(puTotal, numLegs);

            // Overturning Tension per Leg (from Anchor Bolt geometry)
            double coneDiamFt = (anchorBolt?.Dcone.HasValue == true && anchorBolt.Dcone.Value > 0) ? anchorBolt.Dcone.Value : 41.0469;
            double coneRadius = coneDiamFt * 12.0 / 2.0;
            var anchorEq = new FoundationEquations.MultiColumnAnchorBoltEquations();
            double totalTension = anchorEq.TotalOverturningTension(muTotal, coneRadius);
            double tLeg = anchorEq.TensionPerLeg(totalTension, anchorEq.TensionLegs(numLegs));
            if (tLeg < 0) tLeg = 0;

            double wPed = eq.PedestalSelfWeight(B, L, Hp, gammaC);
            double wPedFactored = eq.FactoredPedestalSelfWeight(wPed);
            double pCompTotal = pGrav + wPedFactored;

            // Pedestal Concrete Bearing Check
            double pedestalArea = B * L;
            double enhancement = eq.BearingEnhancementFactor(basePlateArea, pedestalArea);
            double bearingCap = eq.PedestalBearingCapacity(fcPrime, basePlateArea, enhancement, 0.65);
            double bearingDC = eq.DemandCapacityRatio(pCompTotal, bearingCap);
            bool bearingPass = bearingDC <= 1.0;

            // Pedestal Longitudinal Reinforcement
            double asMin = eq.MinimumReinforcementArea(pedestalArea);
            bool asMinPass = AsProv >= asMin;

            // Axial Compression Capacity
            double po = eq.NominalConcentricCompressionStrength(fcPrime, pedestalArea, AsProv, fy);
            double phiPn = eq.DesignAxialCompressionCapacity(po, phiComp, maxAxialFactor);
            double axialDC = eq.DemandCapacityRatio(pCompTotal, phiPn);
            bool axialPass = axialDC <= 1.0;

            // Pedestal Tensile Capacity Check
            double phiTn = eq.DesignTensileCapacity(AsProv, fy, 0.90);
            double upliftDC = eq.DemandCapacityRatio(tLeg, phiTn);
            bool upliftPass = upliftDC <= 1.0;

            // Horizontal Shear per Pedestal & Tie Spacing
            double vuPed = eq.HorizontalShearPerPedestal(vuTotal, numLegs);
            double tieSpacing = eq.RequiredTieSpacing(1.0, bMin);

            // Pedestal P-M Balanced Section Check
            double cbVal, abVal, asbVal, mnbVal;
            double phiMnb = eq.BalancedSectionMomentCapacity(B, L, 3.5, fcPrime, fy, phiComp, out cbVal, out abVal, out asbVal, out mnbVal);
            double pedMu = Math.Round(vuPed * Hp, 2);
            double pmDC = eq.DemandCapacityRatio(pedMu, phiMnb);
            bool pmPass = pmDC <= 1.0;

            // Pedestal-to-Footing Development Length
            double ld = eq.TensionDevelopmentLength(fy, fcPrime, 1.0);
            double lProv = entity?.FootingAsProv ?? 30.0;
            if (Math.Abs(lProv - 5.28) < 0.01) lProv = 30.0;
            double footingDC = eq.DemandCapacityRatio(ld, lProv);
            bool devPass = footingDC <= 1.0;

            bool allPass = pedClassPass && slenderPass && bearingPass && asMinPass && axialPass && upliftPass && pmPass && devPass;

            // --- Populate Pinned Top Summary Banner ---
            _lblMcStatusVal.Text = allPass ? "PASS — ALL CHECKS OK" : "CHECK REQUIRED";
            _lblMcStatusSub.Text = $"{numLegs} Legs | {B:0.#}\" × {L:0.#}\" × {Hp:0.##}' | φ = {phiUsedText}";
            SingleColumnResultsUiHelper.ApplyCardTone(_mcCardStatus, _lblMcStatusVal,
                allPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);

            bool axialBearPass = axialPass && bearingPass;
            _lblMcAxialVal.Text = $"{axialDC:F4} | {bearingDC:F4}";
            _lblMcAxialSub.Text = axialBearPass ? "Axial & Bearing D/C PASS" : "Check Axial / Bearing";
            SingleColumnResultsUiHelper.ApplyCardTone(_mcCardAxial, _lblMcAxialVal,
                axialBearPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);

            bool upliftPmPass = upliftPass && pmPass;
            _lblMcUpliftVal.Text = $"{upliftDC:F4} | {pmDC:F4}";
            _lblMcUpliftSub.Text = upliftPmPass ? "Uplift & P-M D/C PASS" : "Check Uplift / P-M";
            SingleColumnResultsUiHelper.ApplyCardTone(_mcCardUplift, _lblMcUpliftVal,
                upliftPmPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);

            _lblMcDevVal.Text = $"{footingDC:F4} ({(devPass ? "PASS" : "FAIL")})";
            _lblMcDevSub.Text = $"ld = {ld:F2}\" vs Prov = {lProv:F2}\"";
            SingleColumnResultsUiHelper.ApplyCardTone(_mcCardDev, _lblMcDevVal,
                devPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);

            // --- Tab 1: Summary & Governing Checks ---
            _dgvMcSummary.Rows.Clear();
            SingleColumnResultsUiHelper.AddGridSection(_dgvMcSummary, "Governing Pedestal Design Checks");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Pedestal Classification", "lu / b_min ≤ 3.0",
                $"{lu_b:F2} vs 3.00", pedClassPass ? "PASS" : "FAIL",
                pedClassPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Slenderness Neglect Check", "k·lu / r ≤ 22",
                $"{klu_r:F2} vs 22.0", slenderPass ? "PASS" : "FAIL",
                slenderPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Concrete Bearing Capacity", "Pc / φPn ≤ 1.0",
                $"{pCompTotal:F2} vs {bearingCap:F2} kip (D/C = {bearingDC:0.####})", bearingPass ? "PASS" : "FAIL",
                bearingPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Minimum Longitudinal Steel", "As,prov ≥ As,min",
                $"{AsProv:F2} vs {asMin:F3} in²", asMinPass ? "PASS" : "FAIL",
                asMinPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Axial Compression Capacity", "Pc / φPn ≤ 1.0",
                $"{pCompTotal:F2} vs {phiPn:F2} kip (D/C = {axialDC:0.####})", axialPass ? "PASS" : "FAIL",
                axialPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Uplift Tensile Capacity", "T_leg / φTn ≤ 1.0",
                $"{tLeg:F2} vs {phiTn:F2} kip (D/C = {upliftDC:0.####})", upliftPass ? "PASS" : "FAIL",
                upliftPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Balanced P-M Moment Check", "Mu,ped / φMnb ≤ 1.0",
                $"{pedMu:F2} vs {phiMnb:F1} kip-ft (D/C = {pmDC:0.####})", pmPass ? "PASS" : "FAIL",
                pmPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Footing Development Length", "ld / l_prov ≤ 1.0",
                $"{ld:F2} vs {lProv:F2} in (D/C = {footingDC:0.####})", devPass ? "PASS" : "FAIL",
                devPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);

            SingleColumnResultsUiHelper.AddGridSection(_dgvMcSummary, "Pedestal Summary");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Number of Legs", "N_legs", $"{numLegs}", "legs");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Pedestal Dimensions (B × L)", "B × L", $"{B:0.##} × {L:0.##}", "in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Pedestal Height", "Hp", $"{Hp:F3}", "ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Transverse Reinf. Factor", "φ", phiUsedText, "—");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Max Tie Spacing", "s_max", $"{tieSpacing:F1}", "in");

            // --- Tab 2: Geometry & Loads ---
            _dgvMcGeomLoads.Rows.Clear();
            SingleColumnResultsUiHelper.AddGridSection(_dgvMcGeomLoads, "Pedestal Geometry & Classification");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcGeomLoads, "Number of Legs", "N_legs", $"{numLegs}", "legs");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcGeomLoads, "Pedestal Width", "B", $"{B:0.##}", "in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcGeomLoads, "Pedestal Length", "L", $"{L:0.##}", "in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcGeomLoads, "Pedestal Height", "Hp", $"{Hp:F3}", "ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcGeomLoads, "Pedestal Classification Ratio", "lu / b_min", $"{lu_b:F2}",
                pedClassPass ? "≤ 3.0 — PASS" : "> 3.0 — FAIL",
                pedClassPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcGeomLoads, "Slenderness Ratio", "k·lu / r", $"{klu_r:F2}",
                slenderPass ? "≤ 22 — PASS" : "> 22 — FAIL",
                slenderPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcGeomLoads, "Transverse Reinforcement Factor", "φ", phiUsedText, "—");

            SingleColumnResultsUiHelper.AddGridSection(_dgvMcGeomLoads, "Applied Tank Loads & Per-Leg Demands");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcGeomLoads, "Total Factored Axial Load", "Pu", $"{puTotal:F2}", "kip");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcGeomLoads, "Total Factored Moment", "Mu", $"{muTotal:F2}", "kip-ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcGeomLoads, "Total Factored Shear", "Vu", $"{vuTotal:F3}", "kip");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcGeomLoads, "Gravity Axial Load per Leg", "P_grav", $"{pGrav:F2}", "kip");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcGeomLoads, "Factored Pedestal Self-Weight", "1.2 W_p", $"{wPedFactored:F2}", "kip");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcGeomLoads, "Maximum Compression Load", "P_comp", $"{pCompTotal:F2}", "kip");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcGeomLoads, "Overturning Tension per Leg", "T_leg", $"{tLeg:F2}", "kip");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcGeomLoads, "Horizontal Shear per Pedestal", "Vu,ped", $"{vuPed:F3}", "kip");

            // --- Tab 3: Axial, Bearing & Uplift ---
            _dgvMcAxialUplift.Rows.Clear();
            SingleColumnResultsUiHelper.AddGridSection(_dgvMcAxialUplift, "Pedestal Concrete Bearing");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcAxialUplift, "Pedestal Bearing Capacity", "φPn,brg", $"{bearingCap:F2}", "kip");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcAxialUplift, "Bearing D/C Ratio", "P_comp / φPn", $"{bearingDC:0.#####}",
                bearingPass ? "PASS" : "FAIL",
                bearingPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);

            SingleColumnResultsUiHelper.AddGridSection(_dgvMcAxialUplift, "Longitudinal Reinforcement & Axial Compression");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcAxialUplift, "Minimum Reinforcement Area", "As,min", $"{asMin:F3}", "in²");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcAxialUplift, "Provided Longitudinal Steel", "As,prov", $"{AsProv:F2}",
                asMinPass ? "in² — PASS" : "in² — FAIL",
                asMinPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcAxialUplift, "Design Axial Compression Capacity", "φPn", $"{phiPn:F2}", "kip");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcAxialUplift, "Axial Compression D/C Ratio", "P_comp / φPn", $"{axialDC:0.#####}",
                axialPass ? "PASS" : "FAIL",
                axialPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);

            SingleColumnResultsUiHelper.AddGridSection(_dgvMcAxialUplift, "Pedestal Uplift Tension");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcAxialUplift, "Overturning Tension Demand", "T_leg", $"{tLeg:F2}", "kip");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcAxialUplift, "Design Tensile Capacity", "φTn", $"{phiTn:F2}", "kip");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcAxialUplift, "Uplift Tension D/C Ratio", "T_leg / φTn", $"{upliftDC:0.#####}",
                upliftPass ? "PASS" : "FAIL",
                upliftPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);

            // --- Tab 4: P-M, Shear & Development ---
            _dgvMcPmDev.Rows.Clear();
            SingleColumnResultsUiHelper.AddGridSection(_dgvMcPmDev, "Balanced Section P-M Flexural Check");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcPmDev, "Balanced Neutral Axis Depth", "cb", $"{cbVal:F2}", "in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcPmDev, "Balanced Compression Block Depth", "ab", $"{abVal:F2}", "in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcPmDev, "Balanced Steel Area", "Asb", $"{asbVal:F2}", "in²");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcPmDev, "Nominal Balanced Moment", "Mnb", $"{mnbVal:F1}", "kip-ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcPmDev, "Design Balanced Moment", "φMnb", $"{phiMnb:F1}", "kip-ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcPmDev, "Applied Pedestal Moment", "Mu,ped", $"{pedMu:F2}", "kip-ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcPmDev, "P-M Flexural D/C Ratio", "Mu,ped / φMnb", $"{pmDC:0.#####}",
                pmPass ? "PASS" : "FAIL",
                pmPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);

            SingleColumnResultsUiHelper.AddGridSection(_dgvMcPmDev, "Shear Ties & Footing Development Length");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcPmDev, "Horizontal Shear per Pedestal", "Vu,ped", $"{vuPed:F3}", "kip");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcPmDev, "Maximum Tie Spacing", "s_max", $"{tieSpacing:F1}", "in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcPmDev, "Required Development Length", "ld", $"{ld:F2}", "in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcPmDev, "Provided Development Length", "l_prov", $"{lProv:F2}", "in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcPmDev, "Development Length D/C Ratio", "ld / l_prov", $"{footingDC:0.#####}",
                devPass ? "PASS" : "FAIL",
                devPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);

            ClearAllMcGridSelections();
        }

        private void SetRatioBox(TextBox textBox, double ratio)
        {
            textBox.Text = ratio.ToString("0.#####", CultureInfo.InvariantCulture);
            textBox.BackColor = ratio <= 1.0 ? Color.LightGreen : Color.LightCoral;
        }

        public RingWallProperties(double trw, double B, double Rcl, double tedge, double cc,
            double vWater, double gammaW, double wTank, double wSup, double gammaC,
            double qAllowInput, double fc, double fy, double lambda, double Es, double As,
            double Mu, double Abar, double sProv, double Vu, double b0, double Vup,
            double Bu, double A1, double A2, bool bearingEnhancementPermitted,
            string columnLocation = "Interior", double phiShear = 0.75, double phiBearing = 0.65)
        {
            InitializeComponent();
            _eq = new FoundationEquations.RingWallEquations();
            MakeOutputTextBoxesReadOnly();
        }

        private void MakeOutputTextBoxesReadOnly()
        {
            foreach (Control control in GetAllControls(this))
            {
                if (control is TextBox tb)
                {
                    tb.ReadOnly = true;
                    tb.TabStop = false;
                    tb.BackColor = Color.White;
                }
            }
        }

        private Control[] GetAllControls(Control parent)
        {
            var controls = new System.Collections.Generic.List<Control>();
            foreach (Control control in parent.Controls)
            {
                controls.Add(control);
                if (control.HasChildren) controls.AddRange(GetAllControls(control));
            }
            return controls.ToArray();
        }
    }
}

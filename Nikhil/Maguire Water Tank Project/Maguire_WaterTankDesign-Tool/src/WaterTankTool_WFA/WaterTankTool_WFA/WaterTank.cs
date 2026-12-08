using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using WaterTankTool_WFA.Custom_Design_Control;
using WaterTankTool_WFA.Entity;
using WaterTankTool_WFA.Foundation_Design;
using WaterTankTool_WFA.Load;
using WaterTankTool_WFA.MultiColumn.Segments;
using WaterTankTool_WFA.Output.SpheroidTank;
using WaterTankTool_WFA.Services;
using WaterTankTool_WFA.Solver;
using WaterTankTool_WFA.Solver_Equation;

namespace WaterTankTool_WFA
{


    public partial class WaterTank : Form
    {
        StructuralDrawingForm tankDesign = new StructuralDrawingForm();
        WaterTankDbContext context;
        private Image drawingImage;
        private Point lastMousePosition;
        private bool isDragging = false;
        private bool _didDragMove = false;
        private DataGridView dimensionGridView;
        private bool isDimensionTableVisible = false;
        private bool isSolverVisible = false;

        private ToolStripStatusLabel appStatusLabel;
        private ToolStripStatusLabel selectedMaterialLabel;
        private ToolStripStatusLabel designDetailsLabel;
        private ToolStripStatusLabel noMaterialStatus;
        private ToolStripStatusLabel noLoadStatus;
        private StartupForm _startupForm;

        private List<(RectangleF Bounds, SegmentProperties Segment)> segmentLabels = new List<(RectangleF, SegmentProperties)>();
        private Point imageOffset = new Point(0, 0);
        private float zoomFactor = 1.0f;
        private float rotationAngle = 0.0f; // Rotation angle in degrees

        // Smooth animation & interactive viewport state
        private float _targetZoomFactor = 1.0f;
        private PointF _offsetF = new PointF(0f, 0f);
        private PointF _targetOffsetF = new PointF(0f, 0f);
        private bool _showSegmentCallouts = true;
        private bool _showLoadVectors = true;
        private ViewportDiagramMode _currentViewMode = ViewportDiagramMode.TankElevation;
        private int _hoveredSegmentIndex = -1;
        private System.Windows.Forms.Timer _animTimer = null!;
        private TankViewportSnapshot _viewportSnapshot = new TankViewportSnapshot();
        private List<SegmentHitRegion> _segmentHits = new List<SegmentHitRegion>();

        // Interactive collapsible workflow sidebar
        private Panel _sidebarPanel = null!;
        private FlowLayoutPanel _sidebarScroll = null!;
        private Button _btnToggleSidebar = null!;
        private Label _lblSidebarMode = null!;
        private bool _sidebarExpanded = true;
        private int _sidebarTargetWidth = 256;
        private readonly Dictionary<string, (Label badge, Panel dot)> _sidebarStatuses = new Dictionary<string, (Label, Panel)>();

        // Floating viewport HUD controls
        private Panel _hudViewBar = null!;
        private readonly Dictionary<ViewportDiagramMode, Button> _viewButtons = new Dictionary<ViewportDiagramMode, Button>();
        private Panel _hudSpecsPanel = null!;
        private Label _lblHudTankInfo = null!;
        private Label _lblHudLoadsInfo = null!;
        private Panel _hudZoomBar = null!;
        private Label _lblHudZoomPct = null!;
        private Button _btnHudCallouts = null!;
        private Button _btnHudLoads = null!;

        private bool isExpanded = false;
        private int expandedWidth = 420; // desired width when expanded
        private DataGridView dataGridView1;

        private TankType _tankType;

        public WaterTank(StartupForm startupForm)
        {
            InitializeComponent();
            var _context = WaterTankDbContext.GetInstance();
            context = _context;
            _startupForm = startupForm;
            _tankType = AppState.CurrentTankType;

            ApplyModernWorkspaceTheme();
            BuildInteractiveSidebar();
            BuildViewportHud();
            InitializeAnimationTimer();

            InitializeStatusStrip2();
            InitializeDataGridView();
            panelDrawTankCapacity();

            // Enable flicker-free double-buffering on the drawing viewport
            typeof(Control).GetProperty("DoubleBuffered", BindingFlags.NonPublic | BindingFlags.Instance)
                ?.SetValue(panel1, true, null);

            panel1.MouseWheel += panel1_MouseWheel;
            panel1.MouseDown += panel1_MouseDown;
            panel1.MouseMove += panel1_MouseMove;
            panel1.MouseUp += panel1_MouseUp;
            panel1.MouseClick += panel1_MouseClick;
            panel1.MouseLeave += (s, e) =>
            {
                if (_hoveredSegmentIndex != -1)
                {
                    _hoveredSegmentIndex = -1;
                    panel1.Cursor = Cursors.Default;
                    panel1.Invalidate();
                }
            };
            panel1.Resize += (s, e) =>
            {
                PositionViewportHud();
                panel1.Invalidate();
            };
            this.Resize += (s, e) => this.Invalidate();

            UpdateLoadStatus();
            RefreshWorkspaceDashboard();
            TriggerFitView(animate: true);
        }

        private void ApplyModernWorkspaceTheme()
        {
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MinimumSize = new Size(1060, 650);
            this.BackColor = Color.FromArgb(241, 245, 249);
            this.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            this.Text = _tankType == TankType.SingleColumn
                ? "Maguire Water Tank Design-Analysis Tool — Single Column"
                : "Maguire Water Tank Design-Analysis Tool — Multi-Column";

            // Modern dark-navy MenuStrip
            menuStrip1.Renderer = new ModernMenuRenderer();
            menuStrip1.BackColor = Color.FromArgb(22, 43, 68);
            menuStrip1.ForeColor = Color.White;
            menuStrip1.Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Regular);
            menuStrip1.Padding = new Padding(8, 3, 8, 3);
            menuStrip1.Stretch = true;

            // Modern light-slate ToolStrips & StatusStrip
            var toolRenderer = new ModernToolStripRenderer();
            toolStrip1.Renderer = toolRenderer;
            toolStrip1.BackColor = Color.FromArgb(244, 247, 251);
            toolStrip1.Padding = new Padding(6, 2, 6, 2);

            toolStrip3.Renderer = toolRenderer;
            toolStrip3.BackColor = Color.FromArgb(244, 247, 251);
            toolStrip3.Padding = new Padding(6, 2, 6, 2);

            toolStrip2.Renderer = toolRenderer;
            toolStrip2.BackColor = Color.FromArgb(248, 250, 252);
            toolStrip2.Visible = false; // Replaced by sleek floating Viewport HUD & status bar

            statusStrip2.Renderer = toolRenderer;
            statusStrip2.BackColor = Color.FromArgb(238, 243, 249);
            statusStrip2.Font = new Font("Segoe UI", 8.75F, FontStyle.Regular);

            panel1.BackColor = Color.FromArgb(248, 250, 253);
            panel1.BorderStyle = BorderStyle.None;
            panel1.Dock = DockStyle.Fill;
        }

        private void BuildInteractiveSidebar()
        {
            _sidebarPanel = new Panel
            {
                Dock = DockStyle.Left,
                Width = _sidebarTargetWidth,
                BackColor = Color.FromArgb(24, 41, 62)
            };
            _sidebarPanel.Paint += (s, e) =>
            {
                using var border = new Pen(Color.FromArgb(15, 29, 46), 1);
                e.Graphics.DrawLine(border, _sidebarPanel.Width - 1, 0, _sidebarPanel.Width - 1, _sidebarPanel.Height);
            };

            // Sidebar Top Header (Mode Badge + Smooth Collapse Button)
            Panel sbHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 52,
                BackColor = Color.FromArgb(18, 33, 52),
                Padding = new Padding(12, 10, 8, 10)
            };
            sbHeader.Paint += (s, e) =>
            {
                using var div = new Pen(Color.FromArgb(40, 62, 88), 1);
                e.Graphics.DrawLine(div, 0, sbHeader.Height - 1, sbHeader.Width, sbHeader.Height - 1);
            };

            _lblSidebarMode = new Label
            {
                Text = _tankType == TankType.SingleColumn ? "SINGLE COLUMN" : "MULTI-COLUMN",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = _tankType == TankType.SingleColumn ? Color.FromArgb(45, 140, 150) : Color.FromArgb(43, 108, 176),
                AutoSize = true,
                Padding = new Padding(8, 4, 8, 4),
                Location = new Point(12, 13)
            };
            sbHeader.Controls.Add(_lblSidebarMode);

            _btnToggleSidebar = new Button
            {
                Text = "«",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = Color.FromArgb(200, 218, 238),
                BackColor = Color.FromArgb(30, 52, 78),
                FlatStyle = FlatStyle.Flat,
                Size = new Size(30, 30),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Cursor = Cursors.Hand
            };
            _btnToggleSidebar.FlatAppearance.BorderSize = 0;
            _btnToggleSidebar.FlatAppearance.MouseOverBackColor = Color.FromArgb(45, 78, 114);
            _btnToggleSidebar.Location = new Point(sbHeader.Width - 38, 11);
            _btnToggleSidebar.Click += (s, e) =>
            {
                _sidebarExpanded = !_sidebarExpanded;
                _sidebarTargetWidth = _sidebarExpanded ? 256 : 46;
                _btnToggleSidebar.Text = _sidebarExpanded ? "«" : "»";
                _lblSidebarMode.Visible = _sidebarExpanded;
                _sidebarScroll.Visible = _sidebarExpanded;
            };
            sbHeader.Controls.Add(_btnToggleSidebar);
            sbHeader.SizeChanged += (s, e) =>
            {
                _btnToggleSidebar.Location = new Point(Math.Max(8, sbHeader.Width - 38), 11);
            };

            // Scrollable Workflow Sections
            _sidebarScroll = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = Color.FromArgb(24, 41, 62),
                Padding = new Padding(10, 10, 10, 16)
            };

            // Section 1: Model Definition
            AddSidebarSectionHeader("MODEL DEFINITION");
            AddSidebarNavItem("segments", "Define Segments", () =>
            {
                new Define_Segments(this).ShowDialog();
                RefreshWorkspaceDashboard();
            });
            AddSidebarNavItem("material", "Define Material", () =>
            {
                new Define_Materials(this).ShowDialog();
                RefreshWorkspaceDashboard();
            });

            // Section 2: Applied Loads
            AddSidebarSectionHeader("APPLIED LOADS");
            AddSidebarNavItem("wind", "Wind Load", () => { new Wind_Load().ShowDialog(); RefreshWorkspaceDashboard(); });
            AddSidebarNavItem("seismic", "Seismic Load", () => { new Seismic(this).ShowDialog(); RefreshWorkspaceDashboard(); });
            AddSidebarNavItem("snow", "Snow Load", () => { new Snow_Load().ShowDialog(); RefreshWorkspaceDashboard(); });
            AddSidebarNavItem("live", "Live Load", () => { new Live_Load().ShowDialog(); RefreshWorkspaceDashboard(); });
            AddSidebarNavItem("dead", "Dead Load", () => { new Dead_Load().ShowDialog(); RefreshWorkspaceDashboard(); });
            AddSidebarNavItem("water", "Water Load", () => { new Water_Load().ShowDialog(); RefreshWorkspaceDashboard(); });
            AddSidebarNavItem("combos", "Load Combinations", () => { new Load_Combinations().ShowDialog(); RefreshWorkspaceDashboard(); }, showStatusDot: false);
            AddSidebarNavItem("designtable", "Design Table", () => { new DesignTable().ShowDialog(); RefreshWorkspaceDashboard(); }, showStatusDot: false);

            // Section 3: Foundation Design
            AddSidebarSectionHeader("FOUNDATION DESIGN");
            AddSidebarNavItem("anchor", "Anchor Bolts", () =>
            {
                anchorToolStripMenuItem_Click(this, EventArgs.Empty);
                RefreshWorkspaceDashboard();
            });
            AddSidebarNavItem("baseplate", "Base Plate", () =>
            {
                basePlateToolStripMenuItem_Click(this, EventArgs.Empty);
                RefreshWorkspaceDashboard();
            });
            AddSidebarNavItem("ringwall", _tankType == TankType.SingleColumn ? "Ring Wall" : "Pedestal", () =>
            {
                designToolStripMenuItem_Click(this, EventArgs.Empty);
                RefreshWorkspaceDashboard();
            });
            AddSidebarNavItem("footing", "Footing", () =>
            {
                footingToolStripMenuItem_Click(this, EventArgs.Empty);
                RefreshWorkspaceDashboard();
            });

            // Section 4: Results & Export
            AddSidebarSectionHeader("RESULTS & EXPORT");
            Button btnResults = new Button
            {
                Text = "View Foundation Results",
                Width = 220,
                Height = 36,
                Margin = new Padding(2, 4, 2, 6),
                BackColor = Color.FromArgb(37, 118, 168),
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnResults.FlatAppearance.BorderSize = 0;
            btnResults.FlatAppearance.MouseOverBackColor = Color.FromArgb(46, 138, 194);
            btnResults.Click += (s, e) => analyzeToolStripMenuItem_Click(this, EventArgs.Empty);
            _sidebarScroll.Controls.Add(btnResults);

            Button btnExportSummary = new Button
            {
                Text = "Export Engineering Summary",
                Width = 220,
                Height = 34,
                Margin = new Padding(2, 0, 2, 8),
                BackColor = Color.FromArgb(34, 58, 86),
                ForeColor = Color.FromArgb(225, 236, 248),
                Font = new Font("Segoe UI", 8.75F, FontStyle.Regular),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnExportSummary.FlatAppearance.BorderSize = 1;
            btnExportSummary.FlatAppearance.BorderColor = Color.FromArgb(62, 92, 126);
            btnExportSummary.FlatAppearance.MouseOverBackColor = Color.FromArgb(46, 76, 110);
            btnExportSummary.Click += (s, e) => engineeringSummaryToolStripMenuItem_Click(this, EventArgs.Empty);
            _sidebarScroll.Controls.Add(btnExportSummary);

            _sidebarPanel.Controls.Add(_sidebarScroll);
            _sidebarPanel.Controls.Add(sbHeader);

            this.Controls.Add(_sidebarPanel);
            // Ensure Fill-docked viewport panel1 stays cleanly inside remaining space
            panel1.BringToFront();
        }

        private void AddSidebarSectionHeader(string title)
        {
            Label lbl = new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(132, 160, 192),
                Width = 220,
                Height = 22,
                Margin = new Padding(4, 10, 0, 2),
                TextAlign = ContentAlignment.BottomLeft
            };
            _sidebarScroll.Controls.Add(lbl);
        }

        private void AddSidebarNavItem(string key, string labelText, Action onClick, bool showStatusDot = true)
        {
            Panel row = new Panel
            {
                Width = 222,
                Height = 32,
                Margin = new Padding(1, 2, 1, 2),
                BackColor = Color.FromArgb(30, 50, 74),
                Cursor = Cursors.Hand
            };

            Panel dot = new Panel
            {
                Size = new Size(8, 8),
                Location = new Point(10, 12),
                BackColor = showStatusDot ? Color.FromArgb(245, 158, 11) : Color.FromArgb(100, 136, 175),
                Visible = showStatusDot
            };
            dot.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var b = new SolidBrush(dot.BackColor);
                e.Graphics.Clear(row.BackColor);
                e.Graphics.FillEllipse(b, 0, 0, dot.Width - 1, dot.Height - 1);
            };

            Label lblTitle = new Label
            {
                Text = labelText,
                Font = new Font("Segoe UI", 9F, FontStyle.Regular),
                ForeColor = Color.FromArgb(236, 243, 250),
                Location = new Point(showStatusDot ? 24 : 12, 7),
                AutoSize = true
            };

            Label lblBadge = new Label
            {
                Text = showStatusDot ? "Pending" : "›",
                Font = new Font("Segoe UI", 7.75F, FontStyle.Regular),
                ForeColor = Color.FromArgb(165, 188, 212),
                AutoSize = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            lblBadge.Location = new Point(row.Width - lblBadge.PreferredWidth - 10, 8);

            EventHandler enter = (s, e) =>
            {
                row.BackColor = Color.FromArgb(44, 74, 108);
                dot.Invalidate();
            };
            EventHandler leave = (s, e) =>
            {
                Point pt = row.PointToClient(Cursor.Position);
                if (!row.ClientRectangle.Contains(pt))
                {
                    row.BackColor = Color.FromArgb(30, 50, 74);
                    dot.Invalidate();
                }
            };
            EventHandler click = (s, e) => onClick();

            row.Controls.Add(lblBadge);
            row.Controls.Add(lblTitle);
            row.Controls.Add(dot);

            row.MouseEnter += enter;
            row.MouseLeave += leave;
            row.Click += click;
            foreach (Control c in row.Controls)
            {
                c.Cursor = Cursors.Hand;
                c.MouseEnter += enter;
                c.MouseLeave += leave;
                c.Click += click;
            }

            if (showStatusDot)
            {
                _sidebarStatuses[key] = (lblBadge, dot);
            }

            _sidebarScroll.Controls.Add(row);
        }

        private void SetSidebarStatus(string key, bool isDefined, string badgeText)
        {
            if (!_sidebarStatuses.TryGetValue(key, out var item)) return;
            item.dot.BackColor = isDefined ? Color.FromArgb(34, 197, 94) : Color.FromArgb(245, 158, 11);
            item.dot.Invalidate();
            item.badge.Text = badgeText;
            item.badge.ForeColor = isDefined ? Color.FromArgb(134, 239, 172) : Color.FromArgb(253, 224, 130);
            if (item.badge.Parent != null)
            {
                item.badge.Location = new Point(item.badge.Parent.Width - item.badge.PreferredWidth - 10, 8);
            }
        }

        public void RefreshWorkspaceDashboard()
        {
            try
            {
                UpdateMaterial();
                UpdateLoadStatus();

                int segCount = context.SegmentProperties?.Count() ?? 0;
                var material = context.MaterialProperties?.FirstOrDefault();
                bool hasWind = context.WindLoadEntity?.Any() == true;
                bool hasSeismic = context.SeismicLoadEntity?.Any() == true;
                bool hasSnow = context.SnowLoadEntity?.Any() == true;
                bool hasLive = context.LiveLoadEntity?.Any() == true;
                bool hasDead = context.DeadLoadEntity?.Any() == true;
                bool hasWater = segCount > 0;
                bool hasAnchor = context.AnchorBoltEntity?.Any() == true;
                bool hasBasePlate = context.BasePlateEntity?.Any() == true;
                var rw = context.RingWallEntity?.FirstOrDefault();
                bool hasRingWall = _tankType == TankType.SingleColumn
                    ? (rw != null && (rw.ScSchemaVersion ?? 0) >= 3)
                    : (rw != null && (rw.PedestalSizeB.HasValue || rw.Hp.HasValue));
                var ft = context.FootingEntity?.FirstOrDefault();
                bool hasFooting = _tankType == TankType.SingleColumn
                    ? (ft != null && (ft.ScSchemaVersion ?? 0) >= 1)
                    : (ft != null && ft.FootingSizeB.HasValue);

                SetSidebarStatus("segments", segCount > 0, segCount > 0 ? $"{segCount} segs" : "Pending");
                SetSidebarStatus("material", material != null, material != null ? "Ready" : "Missing");
                SetSidebarStatus("wind", hasWind, hasWind ? "Done" : "Pending");
                SetSidebarStatus("seismic", hasSeismic, hasSeismic ? "Done" : "Pending");
                SetSidebarStatus("snow", hasSnow, hasSnow ? "Done" : "Pending");
                SetSidebarStatus("live", hasLive, hasLive ? "Done" : "Pending");
                SetSidebarStatus("dead", hasDead, hasDead ? "Done" : "Pending");
                SetSidebarStatus("water", hasWater, hasWater ? "Auto" : "Pending");
                SetSidebarStatus("anchor", hasAnchor, hasAnchor ? "Done" : "Pending");
                SetSidebarStatus("baseplate", hasBasePlate, hasBasePlate ? "Done" : "Pending");
                SetSidebarStatus("ringwall", hasRingWall, hasRingWall ? "Done" : "Pending");
                SetSidebarStatus("footing", hasFooting, hasFooting ? "Done" : "Pending");

                // Update top-right floating HUD Model Summary Card & cached viewport snapshot (ZERO DB hits during Paint!)
                var tankCap = context.TankProperties?.FirstOrDefault();
                var wind = context.WindLoadEntity?.FirstOrDefault();
                var seismic = context.SeismicLoadEntity?.FirstOrDefault();
                var anchor = context.AnchorBoltEntity?.FirstOrDefault();
                var bp = context.BasePlateEntity?.FirstOrDefault();
                var (puGov, muGov, vuGov) = new LoadService().GetGoverningLoads();
                var cachedSegments = context.SegmentProperties?.OrderBy(s => s.HeightInitial).ToList() ?? new List<SegmentProperties>();

                double dConeVal = 21.0;
                if (_tankType == TankType.SingleColumn)
                {
                    if (bp != null && bp.Dbp > 0) dConeVal = bp.Dbp;
                    else if (rw?.ScDcl.HasValue == true && rw.ScDcl.Value > 0) dConeVal = rw.ScDcl.Value;
                    else if (cachedSegments.Count > 0) dConeVal = cachedSegments[0].DiameterFinal ?? cachedSegments[0].Diameter;
                }
                else
                {
                    dConeVal = (anchor?.Dcone.HasValue == true && anchor.Dcone.Value > 0) ? anchor.Dcone.Value : 38.0;
                }

                double rwHw = (rw?.Hw.HasValue == true && rw.Hw.Value > 0) ? rw.Hw.Value : 9.0;
                double rwTwFt = (rw != null && rw.Trw >= 1.0) ? rw.Trw : ((bp?.Wrw.HasValue == true && bp.Wrw.Value >= 1.0) ? bp.Wrw.Value : 2.0);
                double ftBf = (ft?.ScRadialWidthBf.HasValue == true && ft.ScRadialWidthBf.Value > 0) ? ft.ScRadialWidthBf.Value : 6.5;
                double ftHf = (ft?.ScThicknessHfFt.HasValue == true && ft.ScThicknessHfFt.Value > 0) ? ft.ScThicknessHfFt.Value : 3.0;

                var snap = new TankViewportSnapshot
                {
                    TankType = _tankType,
                    NumColumns = AppState.NoOfColumns > 1 ? AppState.NoOfColumns : 4,
                    Capacity = tankCap?.Capacity ?? "",
                    TotalWeight = tankCap?.TotalWeight ?? "",
                    ProjectedArea = tankCap?.ProjectedArea ?? "",
                    MaterialName = material?.MaterialName ?? "None",
                    Segments = cachedSegments,
                    HasWind = hasWind,
                    WindShearKips = wind?.WindShear ?? 0,
                    WindMomentKipFt = wind?.WindMoment ?? 0,
                    HasSeismic = hasSeismic,
                    SeismicShearKips = seismic?.V ?? 0,
                    HasSnow = hasSnow,
                    HasLive = hasLive,
                    GoverningPu = puGov,
                    GoverningMu = muGov,
                    GoverningVu = vuGov,
                    DconeFt = dConeVal,
                    NumBolts = (anchor != null && anchor.Nb > 0) ? anchor.Nb : (_tankType == TankType.SingleColumn ? 20 : 4),
                    BoltDiamIn = (anchor != null && anchor.Db > 0) ? anchor.Db : 1.5,
                    BoltCircleRadiusFt = (anchor != null && anchor.Rb > 0) ? anchor.Rb : (dConeVal / 2.0 + 0.25),
                    BoltEmbedHefIn = (anchor?.Hef.HasValue == true && anchor.Hef.Value > 0) ? anchor.Hef.Value : 30.0,
                    BasePlateThickIn = (bp != null && bp.T > 0) ? bp.T : 1.5,
                    RingWallHwFt = rwHw,
                    RingWallTwIn = rwTwFt * 12.0,
                    RingWallCoverIn = (rw != null && rw.Cc > 0) ? rw.Cc : 3.0,
                    RingWallVertBar = !string.IsNullOrWhiteSpace(rw?.VertBarLabel) ? rw.VertBarLabel! : "#5",
                    RingWallHoopBar = !string.IsNullOrWhiteSpace(rw?.HoopBarLabel) ? rw.HoopBarLabel! : "#5",
                    FootingBfFt = ftBf,
                    FootingHfFt = ftHf,
                    FootingBarLabel = !string.IsNullOrWhiteSpace(ft?.ScRadialBarLabel) ? ft.ScRadialBarLabel! : "#7",
                    MultiPedBIn = (rw?.PedestalSizeB.HasValue == true && rw.PedestalSizeB.Value > 0) ? rw.PedestalSizeB.Value : ((anchor?.PedestalSize.HasValue == true && anchor.PedestalSize.Value > 0) ? anchor.PedestalSize.Value : 39.0),
                    MultiPedLIn = (rw?.PedestalSizeL.HasValue == true && rw.PedestalSizeL.Value > 0) ? rw.PedestalSizeL.Value : ((anchor?.PedestalLength.HasValue == true && anchor.PedestalLength.Value > 0) ? anchor.PedestalLength.Value : 39.0),
                    MultiPedHpFt = (rw?.Hp.HasValue == true && rw.Hp.Value > 0) ? rw.Hp.Value : 5.5,
                    MultiFootBFt = (ft?.FootingSizeB.HasValue == true && ft.FootingSizeB.Value > 0) ? ft.FootingSizeB.Value : 13.5,
                    MultiFootLFt = (ft?.FootingSizeL.HasValue == true && ft.FootingSizeL.Value > 0) ? ft.FootingSizeL.Value : 13.5,
                    MultiFootHIn = (ft?.FootingThickness.HasValue == true && ft.FootingThickness.Value > 0) ? ft.FootingThickness.Value : 30.0,
                    MultiSoilQallowKsf = (ft?.Qallow.HasValue == true && ft.Qallow.Value > 0) ? ft.Qallow.Value : 3.0
                };

                // Populate live DCR preview bars & section soil pressures using existing solver engines
                PopulateSnapshotDcrPreview(snap, anchor, bp, rw, ft, puGov, muGov, vuGov);
                _viewportSnapshot = snap;

                if (_lblHudTankInfo != null && _lblHudLoadsInfo != null)
                {
                    string cap = tankCap?.Capacity ?? "Not Defined";
                    string wt = tankCap?.TotalWeight ?? "—";
                    string area = tankCap?.ProjectedArea ?? "—";
                    string matName = material?.MaterialName ?? "None";
                    _lblHudTankInfo.Text = $"Capacity: {cap}  |  Material: {matName}\nTotal Wt: {wt}  |  Proj. Area: {area}";

                    _lblHudLoadsInfo.Text = puGov > 0
                        ? $"Governing Loads:  Pu = {puGov:N1} k   |   Mu = {muGov:N1} k-ft   |   Vu = {vuGov:N1} k"
                        : "Governing Loads:  Define segments & loads to compute";
                }
                panel1.Invalidate();
            }
            catch
            {
                // Keep UI resilient even on empty/uninitialized project DBs
            }
        }

        private void PopulateSnapshotDcrPreview(
            TankViewportSnapshot snap,
            AnchorBoltEntity? anchor,
            BasePlateEntity? bp,
            RingWallEntity? rw,
            FootingEntity? ft,
            double puGov,
            double muGov,
            double vuGov)
        {
            var bars = new List<DcrChartBar>();
            try
            {
                if (_tankType == TankType.SingleColumn)
                {
                    // Anchor Bolt Interaction
                    if (anchor != null && anchor.Nb > 0 && anchor.Db > 0)
                    {
                        var abEq = new FoundationEquations.AnchorBoltEquations();
                        double tu = (anchor.Mu.HasValue && anchor.Mu.Value > 0)
                            ? abEq.TotalTensionDemandFromMoment(anchor.Mu.Value, 2.0 * anchor.Rb)
                            : anchor.Tu;
                        double tBolt = anchor.DistributionMethod == "Equal Distribution"
                            ? abEq.TensionDemandPerBolt_Equal(tu, anchor.Nb)
                            : (anchor.DistributionMethod == "Effective Bolts"
                                ? abEq.TensionDemandPerBolt_Effective(tu, anchor.Nb)
                                : abEq.TensionDemandPerBolt_CircularGroup(tu, anchor.Nb));
                        double vBolt = abEq.ShearDemandPerBolt(anchor.Vu, anchor.Nb);
                        double tCap = anchor.Fu.HasValue ? abEq.TensileDesignStrengthUltimate(anchor.Db, anchor.Fu.Value, anchor.Phi ?? 0.75)
                            : (anchor.Fy.HasValue ? abEq.TensileDesignStrength(anchor.Db, anchor.Fy.Value, anchor.Phi ?? 0.75) : 0);
                        double vCap = anchor.Fu.HasValue ? abEq.ShearDesignStrengthUltimate(anchor.Db, anchor.Fu.Value, anchor.Phi ?? 0.75)
                            : (anchor.Fy.HasValue ? abEq.ShearDesignStrength(anchor.Db, anchor.Fy.Value, anchor.Phi ?? 0.75) : 0);
                        if (tCap > 0 && vCap > 0)
                        {
                            double inter = abEq.InteractionCheck(tBolt, tCap, vBolt, vCap);
                            bars.Add(new DcrChartBar { Label = "Anchor Bolt Interaction", Ratio = inter });
                        }
                    }

                    // Base Plate Thickness
                    if (bp != null && bp.T > 0 && bp.T_req.HasValue && bp.T_req.Value > 0)
                    {
                        double bpRatio = bp.T_req.Value / bp.T;
                        bars.Add(new DcrChartBar { Label = "Base Plate Thickness (t_req / t)", Ratio = bpRatio });
                    }

                    // Ring Wall Annular P-M & Local Checks (only when saved with real project loads)
                    double puUse = (rw?.ScPu.HasValue == true && rw.ScPu.Value > 0) ? rw.ScPu.Value : puGov;
                    double muUse = (rw?.ScMu.HasValue == true && rw.ScMu.Value > 0) ? rw.ScMu.Value : muGov;
                    double vuUse = (rw?.ScVu.HasValue == true && rw.ScVu.Value > 0) ? rw.ScVu.Value : vuGov;

                    if (rw != null && (rw.ScSchemaVersion ?? 0) >= 3 && puUse > 0)
                    {
                        var rwEq = new FoundationEquations.RingWallEquations();
                        double dcl = snap.DconeFt;
                        double tw = snap.RingWallTwIn / 12.0;
                        double hw = snap.RingWallHwFt;
                        double fcPsi = (rw.ScFcPrime ?? 4000.0) > 100 ? (rw.ScFcPrime ?? 4000.0) : (rw.ScFcPrime ?? 4.0) * 1000.0;
                        double fcKsi = fcPsi / 1000.0;
                        double fyKsi = rw.ScFy ?? 60.0;
                        double ka = rw.ScKa ?? 0.30;
                        double gSoil = rw.ScGammaSoil ?? 125.0;
                        double gConc = rw.ScGammaC ?? 150.0;
                        double cov = snap.RingWallCoverIn;

                        double doFt = rwEq.OuterDiameterFt(dcl, tw);
                        double diFt = rwEq.InnerDiameterFt(dcl, tw);
                        double agFt2 = rwEq.RingWallCrossSectionalAreaFt2(doFt, diFt);
                        double ww = rwEq.AnnularWeightKips(rwEq.AnnularVolumeExactFt3(agFt2, hw), gConc);
                        double puTot = puUse + Math.Round(1.2 * ww, 3);
                        double ph = rwEq.LateralEarthPressureCasePsf(ka, gSoil, hw);
                        double fh = rwEq.ResultantLateralForceCaseKipPerFt(ph, hw);
                        double muLocal = rwEq.FactoredCantileverMomentCaseKipFtPerFt(rwEq.ServiceCantileverMomentCaseKipFtPerFt(ph, hw), 1.6);
                        double dbV = rwEq.BarDiameterFromLabelIn(snap.RingWallVertBar);
                        double dDes = rwEq.WallEffectiveDepthDesignIn(rwEq.WallEffectiveDepthIn(tw, cov, dbV));
                        double asReq = rwEq.RequiredFlexuralSteelPerFtIn2(muLocal, dDes, fcKsi, fyKsi, 12.0, 0.90);
                        int vCnt = rwEq.AutoVerticalBarsPerFace(dcl, tw, cov, dbV, rw.VertBarArea ?? 0.31, 12.0, asReq);
                        double roBar = (doFt * 6.0) - cov - dbV / 2.0;
                        double riBar = (diFt * 6.0) + cov + dbV / 2.0;
                        var pm = rwEq.SolveAnnularPMInteraction(puTot, muUse, doFt * 6.0, diFt * 6.0, roBar, riBar, vCnt, rw.VertBarArea ?? 0.31, fcKsi, fyKsi, 29000.0);
                        var sh = rwEq.PreliminaryOneWayShearCapacityKipPerFt(fcPsi, dDes, 12.0, 1.0, 0.75);

                        bars.Add(new DcrChartBar { Label = "Ring Wall Annular P-M", Ratio = pm.dcrPM });
                        bars.Add(new DcrChartBar { Label = "Ring Wall Local Shear", Ratio = sh.phiVcKips > 0 ? (1.6 * fh / sh.phiVcKips) : 0 });
                    }

                    // Annular Footing Checks (only when footing is saved or real project loads exist)
                    double ftPu = (ft?.ScPu.HasValue == true && ft.ScPu.Value > 0) ? ft.ScPu.Value : puUse;
                    double ftMu = (ft?.ScMu.HasValue == true && ft.ScMu.Value > 0) ? ft.ScMu.Value : muUse;
                    double ftVu = (ft?.ScVu.HasValue == true && ft.ScVu.Value > 0) ? ft.ScVu.Value : vuUse;
                    if (ftPu > 0)
                    {
                        var ftEq = new SingleColumnFootingEquations();
                        double fcFt = (ft?.FcPrime.HasValue == true && ft.FcPrime.Value > 0) ? ft.FcPrime.Value : 4.0;
                        double fyFt = (ft?.Fy.HasValue == true && ft.Fy.Value > 0) ? ft.Fy.Value : 60.0;
                        int radBars = (ft?.ScRadialBarCount.HasValue == true && ft.ScRadialBarCount.Value > 0)
                            ? ft.ScRadialBarCount.Value
                            : ftEq.DefaultRadialBarCountPerFace(snap.DconeFt);
                        var ftRes = ftEq.Calculate(
                            ftPu, ftMu, ftVu,
                            snap.DconeFt, snap.RingWallTwIn / 12.0, snap.RingWallHwFt,
                            snap.FootingBfFt, snap.FootingHfFt, fcFt, fyFt, ft?.ScGammaC ?? 150.0,
                            ft?.ConcreteCover ?? 3.0, ft?.Qallow ?? 3.0,
                            snap.FootingBarLabel, ft?.ScRadialBarArea ?? ftEq.BarAreaFromLabelIn2(snap.FootingBarLabel),
                            radBars, ft?.ScHoopBarCount ?? 6);

                        snap.ScQuMinKsf = ftRes.QuMinKsf;
                        snap.ScQuMaxKsf = ftRes.QuMaxKsf;

                        if (ft != null && (ft.ScSchemaVersion ?? 0) >= 1)
                        {
                            bars.Add(new DcrChartBar { Label = "Footing Radial Flexure", Ratio = ftRes.FlexureDcr });
                            bars.Add(new DcrChartBar { Label = "Footing One-Way Shear (Face)", Ratio = ftRes.OneWayDcrFace });
                            bars.Add(new DcrChartBar { Label = "Footing Two-Way Shear", Ratio = ftRes.TwoWayDcr });
                            bars.Add(new DcrChartBar
                            {
                                Label = "Footing ACI Min. Steel",
                                Ratio = ftRes.AsProvIn2PerFt > 0 ? ftRes.AsMinIn2PerFt / ftRes.AsProvIn2PerFt : 1.0,
                                Detail = ftRes.MinReinfPass ? $"{ftRes.AsProvIn2PerFt:F3} ≥ {ftRes.AsMinIn2PerFt:F3} (PASS)" : $"CHECK (Req ≥ {ftRes.RequiredRadialBarsPerFace} {ftRes.BarLabel})",
                                IsWarningOnly = !ftRes.MinReinfPass
                            });
                        }
                    }
                }
                else
                {
                    // Multi-Column DCR bars (driven strictly from real saved project loads & modules)
                    int nLegs = snap.NumColumns;
                    double puTot = (anchor?.Pu.HasValue == true && anchor.Pu.Value > 0) ? anchor.Pu.Value : puGov;
                    double muTot = (bp?.OverturningMoment.HasValue == true && bp.OverturningMoment.Value > 0) ? bp.OverturningMoment.Value : muGov;
                    double vuTot = (anchor != null && anchor.Vu > 0) ? anchor.Vu : vuGov;

                    if (anchor != null && anchor.Nb > 0 && (muTot > 0 || vuTot > 0))
                    {
                        var abEq = new FoundationEquations.MultiColumnAnchorBoltEquations();
                        double rLeg = abEq.LegRadiusInches(snap.DconeFt);
                        double tLeg = abEq.TensionPerLeg(abEq.TotalOverturningTension(muTot, rLeg), abEq.TensionLegs(nLegs));
                        double tBolt = abEq.TensionPerBolt(tLeg, anchor.Nb);
                        double vBolt = abEq.ShearPerBolt(abEq.ShearPerLeg(vuTot, nLegs), anchor.Nb);
                        double ab = anchor.Ab > 0 ? anchor.Ab : abEq.BoltArea(anchor.Db);
                        double phi = anchor.Phi ?? 0.75;
                        double fy = anchor.Fy ?? 36.0;
                        double inter = abEq.InteractionRatio(tBolt, abEq.SteelTensionCapacity(phi, ab, fy), vBolt, abEq.SteelShearCapacity(phi, ab, fy));
                        bars.Add(new DcrChartBar { Label = "Anchor Bolt Interaction", Ratio = inter });
                    }

                    if (bp != null && bp.T > 0 && bp.T_req.HasValue && bp.T_req.Value > 0)
                    {
                        bars.Add(new DcrChartBar { Label = "Base Plate Thickness", Ratio = bp.T_req.Value / bp.T });
                    }

                    if (rw != null && (rw.PedestalSizeB.HasValue || rw.Hp.HasValue) && puTot > 0)
                    {
                        var pedEq = new FoundationEquations.MultiColumnPedestalEquations();
                        double fcP = rw.FcPrime ?? 4.0;
                        double fyP = rw.Fy ?? 60.0;
                        double asP = rw.PedestalAsProv ?? 7.92;
                        double pComp = pedEq.GravityAxialLoadPerLeg(puTot, nLegs) + pedEq.FactoredPedestalSelfWeight(pedEq.PedestalSelfWeight(snap.MultiPedBIn, snap.MultiPedLIn, snap.MultiPedHpFt, rw.GammaC ?? 150.0));
                        double phiComp = rw.PhiCompression ?? 0.65;
                        double phiPn = pedEq.DesignAxialCompressionCapacity(pedEq.NominalConcentricCompressionStrength(fcP, snap.MultiPedBIn * snap.MultiPedLIn, asP, fyP), phiComp, Math.Abs(phiComp - 0.75) < 0.01 ? 0.85 : 0.80);
                        bars.Add(new DcrChartBar { Label = "Pedestal Axial Compression", Ratio = pedEq.DemandCapacityRatio(pComp, phiPn) });
                    }

                    if (puTot > 0)
                    {
                        var fEq = new FootingEquations();
                        double pFoot = fEq.FootingDesignLoad(fEq.FootingGravityLoad(puTot, nLegs), 1.2 * fEq.PedestalSelfWeight(snap.MultiPedBIn, snap.MultiPedLIn, snap.MultiPedHpFt, rw?.GammaC ?? 150.0));
                        double qApp = fEq.AppliedSoilPressure(pFoot, snap.MultiFootBFt * snap.MultiFootLFt);
                        snap.MultiSoilQuKsf = qApp;

                        if (ft != null && ft.FootingSizeB.HasValue)
                        {
                            double dEff = fEq.EffectiveDepth(snap.MultiFootHIn, ft.ConcreteCover ?? 3.0, ft.RebarDiameter ?? 1.0);
                            double bo = fEq.CriticalPunchingPerimeter(snap.MultiPedBIn, snap.MultiPedLIn, dEff);
                            double ao = fEq.AreaInsideCriticalPerimeter(snap.MultiPedBIn, snap.MultiPedLIn, dEff);
                            double vPunch = fEq.FactoredPunchingShear(pFoot, qApp, ao);
                            double phiVcPunch = fEq.DesignPunchingShearCapacity((ft.FcPrime ?? 4.0) * 1000.0, snap.MultiPedBIn, snap.MultiPedLIn, bo, dEff, ft.AlphaS ?? 40.0);
                            double mCant = fEq.GoverningCantileverProjection(snap.MultiFootBFt, snap.MultiFootLFt, snap.MultiPedBIn, snap.MultiPedLIn);
                            double v1Way = fEq.OneWayShearForcePerFt(qApp, mCant, dEff);
                            double phiVc1 = fEq.DesignOneWayShearCapacityPerFt((ft.FcPrime ?? 4.0) * 1000.0, dEff);
                            double muIn = fEq.FlexureMomentPerFt(qApp, mCant) * 12.0;
                            double phiMn = fEq.DesignFlexuralCapacityKipInPerFt(ft.BottomRebarArea ?? 0.677, ft.FcPrime ?? 4.0, ft.Fy ?? 60.0, dEff);

                            bars.Add(new DcrChartBar { Label = "Footing Soil Bearing", Ratio = fEq.DemandCapacityRatio(qApp, snap.MultiSoilQallowKsf) });
                            bars.Add(new DcrChartBar { Label = "Footing Punching Shear", Ratio = fEq.DemandCapacityRatio(vPunch, phiVcPunch) });
                            bars.Add(new DcrChartBar { Label = "Footing One-Way Shear", Ratio = fEq.DemandCapacityRatio(v1Way, phiVc1) });
                            bars.Add(new DcrChartBar { Label = "Footing Flexural Moment", Ratio = fEq.DemandCapacityRatio(muIn, phiMn) });
                        }
                    }
                }
            }
            catch
            {
                // Keep preview safe on incomplete projects
            }
            snap.DcrBars = bars;
        }

        private void BuildViewportHud()
        {
            // --- Top-Left Interactive 4-View Diagram Switcher Bar ---
            _hudViewBar = new Panel
            {
                Size = new Size(496, 36),
                Location = new Point(14, 12),
                BackColor = Color.White,
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };
            _hudViewBar.Paint += (s, e) =>
            {
                using var border = new Pen(Color.FromArgb(203, 213, 225), 1);
                e.Graphics.DrawRectangle(border, 0, 0, _hudViewBar.Width - 1, _hudViewBar.Height - 1);
            };

            AddViewTabButton(ViewportDiagramMode.TankElevation, "Tank Elevation", 4, 108);
            AddViewTabButton(ViewportDiagramMode.FoundationPlan, "Foundation Plan", 116, 116);
            AddViewTabButton(ViewportDiagramMode.FoundationSection, "Foundation Section", 236, 128);
            AddViewTabButton(ViewportDiagramMode.LoadAndDcrCharts, "Load & DCR Charts", 368, 124);
            UpdateViewTabButtonStyles();
            panel1.Controls.Add(_hudViewBar);

            // --- Top-Right Floating Live Model Summary Card ---
            _hudSpecsPanel = new Panel
            {
                Size = new Size(370, 74),
                BackColor = Color.FromArgb(245, 255, 255, 255),
                Padding = new Padding(12, 8, 12, 8),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            _hudSpecsPanel.Paint += (s, e) =>
            {
                using var border = new Pen(Color.FromArgb(203, 213, 225), 1);
                e.Graphics.DrawRectangle(border, 0, 0, _hudSpecsPanel.Width - 1, _hudSpecsPanel.Height - 1);
                using var accent = new SolidBrush(Color.FromArgb(27, 94, 138));
                e.Graphics.FillRectangle(accent, 0, 0, 4, _hudSpecsPanel.Height);
            };

            _lblHudTankInfo = new Label
            {
                Text = "Capacity: —  |  Material: None",
                Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(22, 43, 68),
                Location = new Point(12, 8),
                Size = new Size(348, 34)
            };
            _lblHudLoadsInfo = new Label
            {
                Text = "Governing Loads: —",
                Font = new Font("Segoe UI", 8F, FontStyle.Regular),
                ForeColor = Color.FromArgb(71, 85, 105),
                Location = new Point(12, 44),
                Size = new Size(348, 20)
            };
            _hudSpecsPanel.Controls.Add(_lblHudTankInfo);
            _hudSpecsPanel.Controls.Add(_lblHudLoadsInfo);
            panel1.Controls.Add(_hudSpecsPanel);

            // --- Bottom-Right Floating Interactive Viewport Control Bar ---
            _hudZoomBar = new Panel
            {
                Size = new Size(454, 38),
                BackColor = Color.White,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right
            };
            _hudZoomBar.Paint += (s, e) =>
            {
                using var border = new Pen(Color.FromArgb(203, 213, 225), 1);
                e.Graphics.DrawRectangle(border, 0, 0, _hudZoomBar.Width - 1, _hudZoomBar.Height - 1);
            };

            Button btnZoomOut = CreateHudButton("−", 6, 30);
            btnZoomOut.Click += (s, e) => AdjustZoomTarget(0.85f);

            _lblHudZoomPct = new Label
            {
                Text = "100%",
                Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                Location = new Point(38, 10),
                Size = new Size(46, 18),
                TextAlign = ContentAlignment.MiddleCenter
            };

            Button btnZoomIn = CreateHudButton("+", 86, 30);
            btnZoomIn.Click += (s, e) => AdjustZoomTarget(1.18f);

            Button btnFit = CreateHudButton("Fit View", 124, 62);
            btnFit.Click += (s, e) => TriggerFitView(animate: true);

            _btnHudCallouts = CreateHudButton("Labels: ON", 192, 82);
            _btnHudCallouts.BackColor = Color.FromArgb(224, 240, 255);
            _btnHudCallouts.ForeColor = Color.FromArgb(20, 72, 116);
            _btnHudCallouts.Click += (s, e) =>
            {
                _showSegmentCallouts = !_showSegmentCallouts;
                _btnHudCallouts.Text = _showSegmentCallouts ? "Labels: ON" : "Labels: OFF";
                _btnHudCallouts.BackColor = _showSegmentCallouts ? Color.FromArgb(224, 240, 255) : Color.FromArgb(241, 245, 249);
                _btnHudCallouts.ForeColor = _showSegmentCallouts ? Color.FromArgb(20, 72, 116) : Color.FromArgb(71, 85, 105);
                panel1.Invalidate();
            };

            _btnHudLoads = CreateHudButton("Loads: ON", 280, 80);
            _btnHudLoads.BackColor = Color.FromArgb(224, 240, 255);
            _btnHudLoads.ForeColor = Color.FromArgb(20, 72, 116);
            _btnHudLoads.Click += (s, e) =>
            {
                _showLoadVectors = !_showLoadVectors;
                _btnHudLoads.Text = _showLoadVectors ? "Loads: ON" : "Loads: OFF";
                _btnHudLoads.BackColor = _showLoadVectors ? Color.FromArgb(224, 240, 255) : Color.FromArgb(241, 245, 249);
                _btnHudLoads.ForeColor = _showLoadVectors ? Color.FromArgb(20, 72, 116) : Color.FromArgb(71, 85, 105);
                panel1.Invalidate();
            };

            Button btnExportPng = CreateHudButton("Export PNG", 366, 80);
            btnExportPng.Click += (s, e) => ExportDiagram(s!, e);

            _hudZoomBar.Controls.Add(btnZoomOut);
            _hudZoomBar.Controls.Add(_lblHudZoomPct);
            _hudZoomBar.Controls.Add(btnZoomIn);
            _hudZoomBar.Controls.Add(btnFit);
            _hudZoomBar.Controls.Add(_btnHudCallouts);
            _hudZoomBar.Controls.Add(_btnHudLoads);
            _hudZoomBar.Controls.Add(btnExportPng);
            panel1.Controls.Add(_hudZoomBar);

            PositionViewportHud();
        }

        private void AddViewTabButton(ViewportDiagramMode mode, string text, int x, int width)
        {
            Button btn = new Button
            {
                Text = text,
                Location = new Point(x, 4),
                Size = new Size(width, 28),
                Font = new Font("Segoe UI Semibold", 8.25F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.Click += (s, e) =>
            {
                if (_currentViewMode == mode) return;
                _currentViewMode = mode;
                _hoveredSegmentIndex = -1;
                UpdateViewTabButtonStyles();
                TriggerFitView(animate: true);
            };
            _viewButtons[mode] = btn;
            _hudViewBar.Controls.Add(btn);
        }

        private void UpdateViewTabButtonStyles()
        {
            foreach (var kv in _viewButtons)
            {
                bool active = kv.Key == _currentViewMode;
                kv.Value.BackColor = active ? Color.FromArgb(22, 43, 68) : Color.Transparent;
                kv.Value.ForeColor = active ? Color.White : Color.FromArgb(51, 65, 85);
                kv.Value.FlatAppearance.MouseOverBackColor = active
                    ? Color.FromArgb(22, 43, 68)
                    : Color.FromArgb(228, 238, 250);
            }

            if (_btnHudCallouts != null)
                _btnHudCallouts.Enabled = (_currentViewMode == ViewportDiagramMode.TankElevation);
            if (_btnHudLoads != null)
                _btnHudLoads.Enabled = (_currentViewMode == ViewportDiagramMode.TankElevation || _currentViewMode == ViewportDiagramMode.FoundationSection);
        }

        private Button CreateHudButton(string text, int x, int width)
        {
            Button btn = new Button
            {
                Text = text,
                Location = new Point(x, 5),
                Size = new Size(width, 28),
                Font = new Font("Segoe UI Semibold", 8.25F, FontStyle.Regular),
                BackColor = Color.FromArgb(244, 247, 251),
                ForeColor = Color.FromArgb(30, 41, 59),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = Color.FromArgb(214, 224, 236);
            btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(224, 238, 252);
            return btn;
        }

        private void PositionViewportHud()
        {
            if (_hudSpecsPanel != null)
            {
                _hudSpecsPanel.Location = new Point(Math.Max(14, panel1.ClientSize.Width - _hudSpecsPanel.Width - 16), 14);
            }
            if (_hudZoomBar != null)
            {
                _hudZoomBar.Location = new Point(
                    Math.Max(14, panel1.ClientSize.Width - _hudZoomBar.Width - 16),
                    Math.Max(14, panel1.ClientSize.Height - _hudZoomBar.Height - 14));
            }
        }

        private void InitializeAnimationTimer()
        {
            _animTimer = new System.Windows.Forms.Timer { Interval = 15 };
            _animTimer.Tick += (s, e) =>
            {
                bool dirtyCanvas = false;

                // Snappy cubic-like ease for zoom factor
                float dz = _targetZoomFactor - zoomFactor;
                if (Math.Abs(dz) > 0.002f)
                {
                    zoomFactor += dz * 0.34f;
                    dirtyCanvas = true;
                }
                else if (zoomFactor != _targetZoomFactor)
                {
                    zoomFactor = _targetZoomFactor;
                    dirtyCanvas = true;
                }

                // Snappy ease for pan offset
                float dx = _targetOffsetF.X - _offsetF.X;
                float dy = _targetOffsetF.Y - _offsetF.Y;
                if (Math.Abs(dx) > 0.5f || Math.Abs(dy) > 0.5f)
                {
                    _offsetF.X += dx * 0.34f;
                    _offsetF.Y += dy * 0.34f;
                    imageOffset = new Point((int)Math.Round(_offsetF.X), (int)Math.Round(_offsetF.Y));
                    dirtyCanvas = true;
                }
                else if (_offsetF != _targetOffsetF)
                {
                    _offsetF = _targetOffsetF;
                    imageOffset = new Point((int)Math.Round(_offsetF.X), (int)Math.Round(_offsetF.Y));
                    dirtyCanvas = true;
                }

                // Fast, clean sidebar slide without full-window layout stutter
                if (_sidebarPanel != null && _sidebarPanel.Width != _sidebarTargetWidth)
                {
                    int dw = _sidebarTargetWidth - _sidebarPanel.Width;
                    int step = Math.Abs(dw) <= 18 ? dw : (int)(dw * 0.45f);
                    if (step == 0) step = Math.Sign(dw);
                    this.SuspendLayout();
                    _sidebarPanel.Width += step;
                    this.ResumeLayout(true);
                    PositionViewportHud();
                    dirtyCanvas = true;
                }

                if (dirtyCanvas)
                {
                    if (_lblHudZoomPct != null)
                        _lblHudZoomPct.Text = $"{Math.Round(zoomFactor * 100)}%";
                    panel1.Invalidate();
                }
            };
            _animTimer.Start();
            this.FormClosing += (s, e) =>
            {
                _animTimer?.Stop();
                _animTimer?.Dispose();
            };
        }

        private void AdjustZoomTarget(float multiplier)
        {
            _targetZoomFactor = Math.Max(0.35f, Math.Min(3.5f, _targetZoomFactor * multiplier));
        }

        private void TriggerFitView(bool animate)
        {
            float fitZoom = 1.0f;
            float shiftX = 0f;
            float shiftY = 0f;

            if (_currentViewMode == ViewportDiagramMode.TankElevation)
            {
                if (panel1.ClientSize.Width > 200 && panel1.ClientSize.Height > 200)
                {
                    fitZoom = Math.Max(0.75f, Math.Min(1.35f, (panel1.ClientSize.Height * 0.80f) / 485f));
                }
                shiftX = (_showSegmentCallouts && _viewportSnapshot.Segments.Count > 0) ? -70f : 0f;
                shiftY = 6f;
            }
            else if (_currentViewMode == ViewportDiagramMode.FoundationPlan)
            {
                fitZoom = Math.Max(0.85f, Math.Min(1.25f, (panel1.ClientSize.Height * 0.72f) / 420f));
                shiftX = 0f;
                shiftY = 12f;
            }
            else if (_currentViewMode == ViewportDiagramMode.FoundationSection)
            {
                fitZoom = Math.Max(0.85f, Math.Min(1.20f, (panel1.ClientSize.Height * 0.74f) / 420f));
                shiftX = -75f;
                shiftY = 12f;
            }
            else
            {
                fitZoom = 1.0f;
                shiftX = 0f;
                shiftY = 0f;
            }

            _targetZoomFactor = fitZoom;
            _targetOffsetF = new PointF(shiftX, shiftY);

            if (!animate)
            {
                zoomFactor = _targetZoomFactor;
                _offsetF = _targetOffsetF;
                imageOffset = new Point((int)shiftX, (int)shiftY);
                if (_lblHudZoomPct != null) _lblHudZoomPct.Text = $"{Math.Round(zoomFactor * 100)}%";
                panel1.Invalidate();
            }
            else
            {
                zoomFactor = Math.Max(0.35f, fitZoom * 0.94f);
            }
        }

        private void InitializeStatusStrip2()
        {
            appStatusLabel = new ToolStripStatusLabel
            {
                Text = "Status: Ready",
                TextAlign = ContentAlignment.MiddleLeft
            };

            selectedMaterialLabel = new ToolStripStatusLabel
            {
                Text = "Selected Material: None",
                TextAlign = ContentAlignment.MiddleLeft
            };

            noMaterialStatus = new ToolStripStatusLabel
            {
                Text = "Please Add the Material Type!",
                ForeColor = Color.Red,
                Visible = true,
            };

            noLoadStatus = new ToolStripStatusLabel
            {
                Text = "Please add the Load!",
                ForeColor = Color.Red,
                Visible = true,
            };

            designDetailsLabel = new ToolStripStatusLabel
            {
                Text = $"Tank: - | Total Weight: 0Kips | Area: 0ft�",
                Spring = true,
                TextAlign = ContentAlignment.MiddleRight
            };

            statusStrip2.Items.Add(appStatusLabel);
            statusStrip2.Items.Add(new ToolStripSeparator());
            statusStrip2.Items.Add(selectedMaterialLabel);
            statusStrip2.Items.Add(new ToolStripSeparator());
            statusStrip2.Items.Add(noMaterialStatus);
            statusStrip2.Items.Add(noLoadStatus);
            statusStrip2.Items.Add(designDetailsLabel);
        }

        private void ExportDiagram(object sender, EventArgs e)
        {
            using (SaveFileDialog saveFileDialog = new SaveFileDialog())
            {
                saveFileDialog.Filter = "PNG Image|*.png|JPEG Image|*.jpg";
                saveFileDialog.Title = "Export Tank Elevation Diagram";
                if (saveFileDialog.ShowDialog() == DialogResult.OK)
                {
                    int exportWidth = Math.Max(1200, panel1.Width * 2);
                    int exportHeight = Math.Max(800, panel1.Height * 2);
                    using (Bitmap bitmap = new Bitmap(exportWidth, exportHeight))
                    {
                        using (Graphics g = Graphics.FromImage(bitmap))
                        {
                            g.ScaleTransform(2.0f, 2.0f);
                            TankViewportRenderer.Render(
                                g,
                                new Rectangle(0, 0, exportWidth / 2, exportHeight / 2),
                                _viewportSnapshot,
                                _currentViewMode,
                                zoomFactor,
                                _offsetF,
                                _showSegmentCallouts,
                                _showLoadVectors,
                                hoveredKey: -1,
                                drawBackgroundGrid: false);
                        }
                        bitmap.Save(saveFileDialog.FileName, saveFileDialog.FilterIndex == 1 ? ImageFormat.Png : ImageFormat.Jpeg);
                    }
                    MessageBox.Show("Diagram exported successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        private void panelDrawTankCapacity()
        {


            var tankCap = context.TankProperties?.FirstOrDefault();

            UpdateMaterial();
            UpdateLoadStatus();

            // ?? Image and status changes according to tank type
            Image singleImg = Properties.Resources.Tank_Design;
            Image multiImg = Properties.Resources.Multileg_Tank;

            if (tankCap?.Capacity != null)
            {
                switch (tankCap.Capacity)
                {
                    case "150,000 gallon":
                    case "250,000 gallon":
                    case "500,000 gallon":
                        drawingImage = (_tankType == TankType.SingleColumn)
                            ? singleImg
                            : multiImg;
                        UpdateAppStatus($"Tank Loaded: {tankCap.Capacity}");
                        UpdateDesignDetails(tankCap.Capacity, tankCap.TotalWeight, tankCap.ProjectedArea);
                        break;
                    default:
                        drawingImage = (_tankType == TankType.SingleColumn)
                            ? singleImg
                            : multiImg;
                        UpdateAppStatus($"Tank Loaded: {tankCap.Capacity}");
                        UpdateDesignDetails(tankCap.Capacity, tankCap.TotalWeight, tankCap.ProjectedArea);
                        break;
                }
            }
            else
            {
                drawingImage = null;
                UpdateAppStatus("No Tank Loaded");
                UpdateDesignDetails("-", "0", "0");
            }

            panel1.Invalidate();
        }

        private void UpdateDesignDetails(string tank, string weight, string area)
        {
            string tankTypeString = _tankType == TankType.SingleColumn ? "Single Pedestal" : "Multi-Leg";
            designDetailsLabel.Text = $"[{tankTypeString}] Tank: {tank} | Total Weight: {weight} | Area: {area}";
        }

        private void UpdateAppStatus(string status)
        {
            appStatusLabel.Text = $"Status: {status}";
        }

        private void UpdateMaterial()
        {
            var material = context.MaterialProperties.FirstOrDefault();
            if (material != null)
            {
                selectedMaterialLabel.Text = $"Material: {material.MaterialName}";
                noMaterialStatus.Visible = false;
            }
            else
            {
                selectedMaterialLabel.Text = "Material: None";
                noMaterialStatus.Visible = true;
            }
        }

        public void UpdateLoadStatus()
        {
            var liveLoad = context.LiveLoadEntity.FirstOrDefault();
            var seismicLoad = context.SeismicLoadEntity.FirstOrDefault();
            var snowLoad = context.SnowLoadEntity?.FirstOrDefault();
            var windLoad = context.WindLoadEntity.FirstOrDefault();

            noLoadStatus.Visible = (liveLoad == null || seismicLoad == null || snowLoad == null || windLoad == null);
        }

        public void OnSegmentAdded()
        {
            panelDrawTankCapacity();
            LoadData();
            RefreshWorkspaceDashboard();
            TriggerFitView(animate: true);
        }

        public void OnmaterialAdded() => RefreshWorkspaceDashboard();
        public void OnMaterialDeleted() => RefreshWorkspaceDashboard();
        public void OnSegmentDeleted()
        {
            panelDrawTankCapacity();
            LoadData();
            RefreshWorkspaceDashboard();
            panel1.Invalidate();
        }

        private void LoadData()
        {
            // Bind or refresh grid, if needed
        }

        public List<SegmentProperties> GetSegmentsFromDatabase()
            => context.SegmentProperties.ToList();

        private void addSegmentToolStripMenuItem_Click(object sender, EventArgs e)
        {
            SegmentDialogBox dialog = new SegmentDialogBox();
            dialog.ShowDialog();
        }

        private void materialToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Define_Materials dialog = new Define_Materials(this);
            dialog.ShowDialog();
        }

        private void optionsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Define_Segments define_Segments = new Define_Segments(this);
            define_Segments.ShowDialog();
        }

        private void toolStripButton4_Click(object sender, EventArgs e)
        {
            if (_tankType == TankType.SingleColumn)
            {
                Define_Segments define_Segments = new Define_Segments(this);
                define_Segments.ShowDialog();
            }
            else if (_tankType == TankType.MultiColumn)
            {
                Define_Segments define_Segments = new Define_Segments(this);
                define_Segments.ShowDialog();
            }

        }

        private void windLoadToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Wind_Load wind_Load = new Wind_Load();
            wind_Load.ShowDialog();
        }

        private void liveLoadToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Live_Load live_Load = new Live_Load();
            live_Load.ShowDialog();
        }

        private void deadLoadToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Dead_Load dead_Load = new Dead_Load();
            dead_Load.ShowDialog();
        }

        private void waterLoadToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Water_Load water_Load = new Water_Load();
            water_Load.ShowDialog();
        }

        private void seismicLoadToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Seismic seismic = new Seismic(this);
            seismic.ShowDialog();
        }

        private void pasteToolStripButton1_Click(object sender, EventArgs e)
        {
            AdjustZoomTarget(1.15f);
        }

        private void aboutToolStripMenuItem_Click(object sender, EventArgs e)
        {
            About about = new About();
            about.ShowDialog();
        }


        private void solveToolStripMenuItem_Click(object sender, EventArgs e)
        {
            //Solver_Output solver_Output = new Solver_Output(this);
            //solver_Output.ShowDialog();
        }

        private void newToolStripMenuItem_Click(object sender, EventArgs e)
        {
            CreateNewProject();
        }

        private void CreateNewProject()
        {
            using (SaveFileDialog saveFileDialog = new SaveFileDialog())
            {
                saveFileDialog.Filter = "Project Files (*.proj)|*.proj";
                saveFileDialog.Title = "Create New Project";
                if (saveFileDialog.ShowDialog() == DialogResult.OK)
                {
                    string projectPath = saveFileDialog.FileName;
                    try
                    {
                        File.WriteAllText(projectPath, "Default project content or structure.");
                        string projectFolder = Path.GetDirectoryName(projectPath);
                        Directory.CreateDirectory(Path.Combine(projectFolder, "Assets"));
                        Directory.CreateDirectory(Path.Combine(projectFolder, "Data"));
                        InitializeNewProjectUI();

                        // Create metadata and save project.json
                        string projectName = Path.GetFileNameWithoutExtension(projectPath);
                        var metadata = new ProjectMetadata
                        {
                            ProjectName = projectName,
                            Type = _tankType, // <---- Use the current selected tank type here!
                            ProjectFilePath = projectPath
                        };
                        string metaPath = Path.Combine(projectFolder, "project.json");
                        File.WriteAllText(metaPath, System.Text.Json.JsonSerializer.Serialize(metadata, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));

                        _startupForm.OpenProject(projectPath, _tankType); // <-- Pass tank type!
                        MessageBox.Show("New project created successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Error creating new project: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }


        private void InitializeNewProjectUI()
        {
            // Add custom initialization if required
        }

        private void toolStripButton5_Click(object sender, EventArgs e)
        {
            //Solver_Output solver = new Solver_Output(this);
            //solver.ShowDialog();
        }

        private void toolStripButton6_Click(object sender, EventArgs e)
        {
            Define_Materials define_Materials = new Define_Materials(this);
            define_Materials.ShowDialog();
        }

        private void panel1_Paint(object sender, PaintEventArgs e)
        {
            if (panel1.ClientRectangle.Width <= 0 || panel1.ClientRectangle.Height <= 0) return;

            // Render directly into panel1's built-in DoubleBuffered surface (ZERO per-frame bitmap allocations, ZERO DB queries!)
            _segmentHits = TankViewportRenderer.Render(
                e.Graphics,
                panel1.ClientRectangle,
                _viewportSnapshot,
                _currentViewMode,
                zoomFactor,
                _offsetF,
                _showSegmentCallouts,
                _showLoadVectors,
                _hoveredSegmentIndex,
                drawBackgroundGrid: true);

            // Subtle interactive hint in bottom-left of canvas
            using (var hintFont = new Font("Segoe UI", 8.25F, FontStyle.Regular))
            using (var hintBrush = new SolidBrush(Color.FromArgb(120, 136, 156)))
            {
                string hint = _currentViewMode switch
                {
                    ViewportDiagramMode.FoundationPlan => "Drag to pan   •   Scroll to zoom   •   Hover or click any anchor bolt / leg for exact coordinates",
                    ViewportDiagramMode.FoundationSection => "Drag to pan   •   Scroll to zoom   •   Toggle 'Loads: ON/OFF' to show/hide bearing pressure diagram",
                    ViewportDiagramMode.LoadAndDcrCharts => "Live graphical overview of governing loads & foundation utilization ratios   •   Click 'Export PNG' to save chart",
                    _ => _viewportSnapshot.Segments.Count > 0
                        ? "Drag canvas to pan   •   Scroll wheel to zoom   •   Hover/click any tank segment or callout for details"
                        : "Use the left Workflow Navigator to define Tank Segments, Material, and Loads"
                };
                e.Graphics.DrawString(hint, hintFont, hintBrush, 16, panel1.ClientRectangle.Height - 26);
            }
        }

        private void panel1_MouseWheel(object sender, MouseEventArgs e)
        {
            if (_currentViewMode == ViewportDiagramMode.LoadAndDcrCharts) return;

            float oldTargetZoom = _targetZoomFactor;
            float factor = (e.Delta > 0) ? 1.15f : (1f / 1.15f);
            _targetZoomFactor = Math.Max(0.35f, Math.Min(3.5f, _targetZoomFactor * factor));
            float scaleChange = _targetZoomFactor / oldTargetZoom;

            float mouseRelX = e.X - (panel1.Width / 2f) - _targetOffsetF.X;
            float mouseRelY = e.Y - (panel1.Height / 2f) - _targetOffsetF.Y;
            _targetOffsetF.X -= mouseRelX * (scaleChange - 1f);
            _targetOffsetF.Y -= mouseRelY * (scaleChange - 1f);
        }

        private void panel1_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && _currentViewMode != ViewportDiagramMode.LoadAndDcrCharts)
            {
                isDragging = true;
                _didDragMove = false;
                lastMousePosition = e.Location;
                panel1.Cursor = Cursors.SizeAll;
            }
        }

        private void panel1_MouseMove(object sender, MouseEventArgs e)
        {
            if (isDragging)
            {
                int deltaX = e.X - lastMousePosition.X;
                int deltaY = e.Y - lastMousePosition.Y;
                if (Math.Abs(deltaX) > 2 || Math.Abs(deltaY) > 2) _didDragMove = true;

                _offsetF.X += deltaX;
                _offsetF.Y += deltaY;
                _targetOffsetF = _offsetF;
                imageOffset = new Point((int)Math.Round(_offsetF.X), (int)Math.Round(_offsetF.Y));
                lastMousePosition = e.Location;
                panel1.Invalidate();
                return;
            }

            // Bidirectional hover hit-test for tank segments, callout pills, anchor bolts, and legs
            int newHover = -1;
            for (int i = 0; i < _segmentHits.Count; i++)
            {
                var h = _segmentHits[i];
                if ((!h.LabelBounds.IsEmpty && h.LabelBounds.Contains(e.Location)) || h.ShapeBounds.Contains(e.Location))
                {
                    newHover = h.HighlightKey;
                    break;
                }
            }

            if (newHover != _hoveredSegmentIndex)
            {
                _hoveredSegmentIndex = newHover;
                panel1.Cursor = newHover >= 0 ? Cursors.Hand : Cursors.Default;
                panel1.Invalidate();
            }
        }

        private void panel1_MouseUp(object sender, MouseEventArgs e)
        {
            if (isDragging)
            {
                isDragging = false;
                panel1.Cursor = _hoveredSegmentIndex >= 0 ? Cursors.Hand : Cursors.Default;
            }
        }

        private void panel1_MouseClick(object sender, MouseEventArgs e)
        {
            if (_didDragMove) return;

            foreach (var h in _segmentHits)
            {
                if ((!h.LabelBounds.IsEmpty && h.LabelBounds.Contains(e.Location)) || h.ShapeBounds.Contains(e.Location))
                {
                    if (!string.IsNullOrWhiteSpace(h.CustomTitle) && !string.IsNullOrWhiteSpace(h.CustomDetail))
                    {
                        MessageBox.Show(h.CustomDetail, h.CustomTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
                        break;
                    }
                    if (h.Segment != null)
                    {
                        var segment = h.Segment;
                        double segH = Math.Round(segment.HeightFinal - segment.HeightInitial, 3);
                        double segD = Math.Round(segment.DiameterFinal ?? segment.Diameter, 3);
                        MessageBox.Show(
                            $"Segment Name: {segment.SegmentName}\n" +
                            $"Segment Type: {segment.SegmentType}\n" +
                            $"Elevation: {segment.HeightInitial:0.##} ft → {segment.HeightFinal:0.##} ft\n" +
                            $"Height: {segH:0.###} ft\n" +
                            $"Diameter: {segD:0.###} ft\n" +
                            $"Plate Thickness: {segment.Thickness:0.####} in",
                            "Segment Details", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        break;
                    }
                }
            }
        }

        private void rotateButton_Click(object sender, EventArgs e)
        {
            rotationAngle = (rotationAngle + 15) % 360;
            panel1.Invalidate();
        }

        private void toolStripButton3_Click(object sender, EventArgs e)
        {
            AdjustZoomTarget(1f / 1.15f);
        }

        private void snowLoadToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Snow_Load snow_Load = new Snow_Load();
            snow_Load.ShowDialog();
        }

        private void openToolStripMenuItem_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog openFileDialog = new OpenFileDialog())
            {
                openFileDialog.Filter = "Project Files (*.proj)|*.proj";
                openFileDialog.Title = "Open Project";

                if (openFileDialog.ShowDialog() == DialogResult.OK)
                {
                    string projectPath = openFileDialog.FileName;

                    try
                    {
                        // Optional: Load project metadata if available
                        string projectFolder = Path.GetDirectoryName(projectPath);
                        string metaPath = Path.Combine(projectFolder, "project.json");

                        TankType projectTankType = _tankType; // Default to current
                        if (File.Exists(metaPath))
                        {
                            var metadataJson = File.ReadAllText(metaPath);
                            var metadata = System.Text.Json.JsonSerializer.Deserialize<ProjectMetadata>(metadataJson);
                            if (metadata != null)
                            {
                                projectTankType = metadata.Type;
                            }
                        }

                        // Call the same startup form handler you use for new projects
                        _startupForm.OpenProject(projectPath, projectTankType);
                        MessageBox.Show("Project opened successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Error opening project: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void splitContainer1_Panel1_Paint_1(object sender, PaintEventArgs e) { }
        private void newToolStripButton_Click(object sender, EventArgs e) { CreateNewProject(); }
        private void splitContainer2_Panel2_Paint_1(object sender, PaintEventArgs e) { }
        private void splitContainer2_Panel1_Paint(object sender, PaintEventArgs e) { }
        private void toolStripTextBox1_Click(object sender, EventArgs e) { }
        private void toolStripTextBox2_Click(object sender, EventArgs e) { }
        private void statusStrip2_ItemClicked(object sender, ToolStripItemClickedEventArgs e) { }
        private void Form1_Click(object sender, EventArgs e) { }
        private void toolStripMenuItem1_Click(object sender, EventArgs e) { }
        private void toolStripMenuItem2_Click(object sender, EventArgs e) { }
        private void Form1_Load(object sender, EventArgs e)
        {
            PositionViewportHud();
            RefreshWorkspaceDashboard();
            TriggerFitView(animate: true);
            panel1.Invalidate();
        }
        private void toolStripContainer1_ContentPanel_Load(object sender, EventArgs e) { }
        private void splitContainer2_Panel2_Paint(object sender, PaintEventArgs e) { }
        private void splitContainer2_SplitterMoved(object sender, SplitterEventArgs e) { }
        private void splitContainer3_Panel2_Paint(object sender, PaintEventArgs e) { }
        private void splitContainer3_Panel1_Paint(object sender, PaintEventArgs e) { }
        private void splitContainer1_Panel1_Paint(object sender, PaintEventArgs e) { }
        private void splitContainer1_Panel2_Paint(object sender, PaintEventArgs e) { }
        private void toolStripStatusLabel1_Click(object sender, EventArgs e) { }
        private void tableLayoutPanel1_Paint(object sender, PaintEventArgs e) { }
        private void toolsToolStripMenuItem_Click(object sender, EventArgs e) { }
        private void toolStrip3_ItemClicked(object sender, ToolStripItemClickedEventArgs e) { }
        private void toolStrip2_ItemClicked(object sender, ToolStripItemClickedEventArgs e) { }
        private void toolStripButton1_Click(object sender, EventArgs e) { }
        private void helpToolStripButton_Click(object sender, EventArgs e)
        {
            Help help = new Help();
            help.ShowDialog();
        }
        private void toolStripButton2_Click(object sender, EventArgs e)
        {
            Live_Load live_Load = new Live_Load();
            live_Load.ShowDialog();
            RefreshWorkspaceDashboard();
        }
        private void toolStripButton1_Click_1(object sender, EventArgs e)
        {
            Snow_Load snow_Load = new Snow_Load();
            snow_Load.ShowDialog();
            RefreshWorkspaceDashboard();
        }
        private void toolStripButton7_Click(object sender, EventArgs e)
        {
            Wind_Load wind_Load = new Wind_Load();
            wind_Load.ShowDialog();
            RefreshWorkspaceDashboard();
        }
        private void toolStripButton10_Click(object sender, EventArgs e)
        {
            Dead_Load dead_Load = new Dead_Load();
            dead_Load.ShowDialog();
            RefreshWorkspaceDashboard();
        }
        private void toolStripButton8_Click(object sender, EventArgs e)
        {
            Seismic seismic = new Seismic(this);
            seismic.ShowDialog();
            RefreshWorkspaceDashboard();
        }
        private void toolStripButton9_Click(object sender, EventArgs e)
        {
            ExportDiagram(sender, e);
        }

        private void InitializeDataGridView()
        {
            dataGridView1 = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoGenerateColumns = true,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            };
            //panel2.Controls.Add(dataGridView1);
        }

        private void button1_Click(object sender, EventArgs e)
        {
            if (!isExpanded)
            {
                panel2.Width = expandedWidth;
                panel2.Visible = true;
                dataGridView1.Visible = true;
                var data = context.SegmentProperties.ToList();
                data.Sort((x, y) => y.HeightInitial.CompareTo(x.HeightInitial));
                dataGridView1.DataSource = data;
                button1.Text = "Close";
            }
            else
            {
                panel2.Width = 30;
                dataGridView1.Visible = false;
                button1.Text = "<";
            }
            isExpanded = !isExpanded;
        }

        private void toolStripButton11_Click(object sender, EventArgs e)
        {
            Water_Load water_ = new Water_Load();
            water_.ShowDialog();
        }

        private void toolStripButton12_Click(object sender, EventArgs e)
        {
            Load_Combinations load_Combinations = new Load_Combinations();
            load_Combinations.ShowDialog();
        }

        private void toolStripButton13_Click(object sender, EventArgs e)
        {
            DesignTable designTable = new DesignTable();
            designTable.ShowDialog();
        }

        private void basePlateToolStripMenuItem_Click(object sender, EventArgs e)
        {
            BasePlateParameters basePlateParameters = new BasePlateParameters();
            basePlateParameters.ShowDialog();
            RefreshWorkspaceDashboard();
        }

        private void anchorToolStripMenuItem_Click(object sender, EventArgs e)
        {
            using (AnchorBoltSelectionForm selectionForm = new AnchorBoltSelectionForm())
            {
                if (selectionForm.ShowDialog() == DialogResult.OK)
                {
                    AnchorBoltParameters anchorBoltParameters = new AnchorBoltParameters();
                    anchorBoltParameters.ShowDialog();
                    RefreshWorkspaceDashboard();
                }
            }
        }

        private void sideChairsToolStripMenuItem_Click(object sender, EventArgs e)
        {

        }

        private void exportOutputToolStripMenuItem_Click(object sender, EventArgs e)
        {


            var builder = new FabricationOutputRowBuilder(this);
            var row = builder.BuildFromCurrentDesign();


            var exporter = new ExportFabricationOutput();
            exporter.RunExport(row, this);
        }

        private void engineeringSummaryToolStripMenuItem_Click(object sender, EventArgs e)
        {
            var exporter = new ExportEngineeringSummary();
            exporter.RunExport(this);
        }

        private void analyzeToolStripMenuItem_Click(object sender, EventArgs e)
        {
            OutputModal outputModal = new OutputModal();
            outputModal.ShowDialog();
        }

        private void designToolStripMenuItem_Click(object sender, EventArgs e)
        {
            RingWallFoundation ringWallFoundation = new RingWallFoundation();
            ringWallFoundation.ShowDialog();
            RefreshWorkspaceDashboard();
        }

        private void footingToolStripMenuItem_Click(object sender, EventArgs e)
        {
            WaterTankTool_WFA.Foundation_Design.FootingParameters footingParams = new WaterTankTool_WFA.Foundation_Design.FootingParameters();
            footingParams.ShowDialog();
            RefreshWorkspaceDashboard();
        }

        private void materialToolStripMenuItem1_Click(object sender, EventArgs e)
        {
            FoundationMaterial foundationMaterial = new FoundationMaterial();
            foundationMaterial.ShowDialog();
        }

        private void geoTechnicalPropertiesToolStripMenuItem_Click(object sender, EventArgs e)
        {
            GeoTechnicalProperties geoTechnicalProperties = new GeoTechnicalProperties();
            geoTechnicalProperties.ShowDialog();
        }

        private void loadToolStripMenuItem1_Click(object sender, EventArgs e)
        {
            FoundationLoad foundationLoad = new FoundationLoad();
            foundationLoad.ShowDialog();
        }
    }
}

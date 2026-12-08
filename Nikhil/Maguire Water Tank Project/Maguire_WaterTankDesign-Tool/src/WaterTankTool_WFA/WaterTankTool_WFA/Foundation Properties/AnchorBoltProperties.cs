using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using WaterTankTool_WFA.Entity;
using WaterTankTool_WFA.Foundation_Design;
using WaterTankTool_WFA.Solver_Equation;

namespace WaterTankTool_WFA.Foundation_Properties
{
    public partial class AnchorBoltProperties : Form
    {
        private readonly WaterTankDbContext _context;

        // Single-Leg Tabbed UI Controls (strictly isolated from Multi-Leg)
        private bool _scUiInitialized = false;
        private Panel _scCardStatus = null!, _scCardLayout = null!, _scCardInter = null!, _scCardBreak = null!;
        private Label _lblScStatusVal = null!, _lblScStatusSub = null!;
        private Label _lblScLayoutVal = null!, _lblScLayoutSub = null!;
        private Label _lblScInterVal = null!, _lblScInterSub = null!;
        private Label _lblScBreakVal = null!, _lblScBreakSub = null!;
        private TabControl _scTabControl = null!;
        private DataGridView _dgvScSummary = null!, _dgvScGeom = null!, _dgvScStrength = null!, _dgvScBolts = null!;

        // Multi-Leg Tabbed UI Controls (UI presentation only — zero calculation changes)
        private bool _mcUiInitialized = false;
        private Panel _mcCardStatus = null!, _mcCardDemands = null!, _mcCardInter = null!, _mcCardEdge = null!;
        private Label _lblMcStatusVal = null!, _lblMcStatusSub = null!;
        private Label _lblMcDemandsVal = null!, _lblMcDemandsSub = null!;
        private Label _lblMcInterVal = null!, _lblMcInterSub = null!;
        private Label _lblMcEdgeVal = null!, _lblMcEdgeSub = null!;
        private TabControl _mcTabControl = null!;
        private DataGridView _dgvMcSummary = null!, _dgvMcLoadsSteel = null!, _dgvMcConcrete = null!;

        public AnchorBoltProperties()
        {
            InitializeComponent();

            _context = WaterTankDbContext.GetInstance();

            this.Load += AnchorBoltProperties_Load;
            ModernInputFormTheme.Attach(
                this,
                AppState.CurrentTankType == TankType.MultiColumn
                    ? "Multi-Leg Anchor Bolt Design Results"
                    : "Single-Leg Anchor Bolt Design Results",
                "ACI 318-19 Chapter 17 anchorage demand, strength interaction & concrete checks",
                InputFormCategory.Results);
        }

        private void AnchorBoltProperties_Load(object? sender, EventArgs e)
        {
            AppState.Load();
            if (AppState.CurrentTankType == TankType.MultiColumn)
            {
                SetupMultiColumnUI();
            }
            else
            {
                SetupSingleColumnUI();
            }
            LoadAnchorBoltCalculatedValues();
        }

        private void SetupMultiColumnUI()
        {
            if (_mcUiInitialized) return;
            _mcUiInitialized = true;

            foreach (Control ctrl in this.Controls)
            {
                ctrl.Visible = false;
            }

            this.Text = "Multi-Leg Anchor Bolt Properties";
            this.Size = new Size(1020, 620);
            this.MinimumSize = new Size(920, 540);
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = true;
            this.CenterToScreen();
            this.BackColor = Color.White;
            this.Font = new Font("Segoe UI", 9F, FontStyle.Regular);

            var banner = SingleColumnResultsUiHelper.CreateSummaryBanner(
                "OVERALL STATUS", "PER-BOLT DEMANDS", "INTERACTION CHECK", "EDGE DISTANCE");
            _mcCardStatus = banner.card1; _lblMcStatusVal = banner.val1; _lblMcStatusSub = banner.sub1;
            _mcCardDemands = banner.card2; _lblMcDemandsVal = banner.val2; _lblMcDemandsSub = banner.sub2;
            _mcCardInter = banner.card3; _lblMcInterVal = banner.val3; _lblMcInterSub = banner.sub3;
            _mcCardEdge = banner.card4; _lblMcEdgeVal = banner.val4; _lblMcEdgeSub = banner.sub4;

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

            TabPage tabLoads = new TabPage("Loads & Steel Capacities") { BackColor = Color.White, Padding = new Padding(6) };
            _dgvMcLoadsSteel = SingleColumnResultsUiHelper.CreateEngineeringGrid();
            tabLoads.Controls.Add(_dgvMcLoadsSteel);
            _mcTabControl.TabPages.Add(tabLoads);

            TabPage tabConc = new TabPage("Concrete & Edge Distance") { BackColor = Color.White, Padding = new Padding(6) };
            _dgvMcConcrete = SingleColumnResultsUiHelper.CreateEngineeringGrid();
            tabConc.Controls.Add(_dgvMcConcrete);
            _mcTabControl.TabPages.Add(tabConc);

            _mcTabControl.SelectedIndexChanged += (s, e) => ClearAllMcSelections();

            pnlTabHost.Controls.Add(_mcTabControl);
            this.Controls.Add(pnlTabHost);
            this.Controls.Add(banner.banner);
        }

        private void ClearAllMcSelections()
        {
            _dgvMcSummary?.ClearSelection();
            _dgvMcLoadsSteel?.ClearSelection();
            _dgvMcConcrete?.ClearSelection();
        }

        private void SetupSingleColumnUI()
        {
            if (_scUiInitialized) return;
            _scUiInitialized = true;

            foreach (Control ctrl in this.Controls)
            {
                ctrl.Visible = false;
            }

            this.Text = "Anchor Bolt Properties";
            this.Size = new Size(1020, 620);
            this.MinimumSize = new Size(920, 540);
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = true;
            this.CenterToScreen();
            this.BackColor = Color.White;
            this.Font = new Font("Segoe UI", 9F, FontStyle.Regular);

            var banner = SingleColumnResultsUiHelper.CreateSummaryBanner(
                "OVERALL STATUS", "BOLT LAYOUT", "INTERACTION CHECK", "CONCRETE BREAKOUT");
            _scCardStatus = banner.card1; _lblScStatusVal = banner.val1; _lblScStatusSub = banner.sub1;
            _scCardLayout = banner.card2; _lblScLayoutVal = banner.val2; _lblScLayoutSub = banner.sub2;
            _scCardInter = banner.card3; _lblScInterVal = banner.val3; _lblScInterSub = banner.sub3;
            _scCardBreak = banner.card4; _lblScBreakVal = banner.val4; _lblScBreakSub = banner.sub4;

            Panel pnlTabHost = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(10, 8, 10, 10),
                BackColor = Color.White
            };

            _scTabControl = SingleColumnResultsUiHelper.CreateTabControl();

            TabPage tabSummary = new TabPage("Summary & Checks") { BackColor = Color.White, Padding = new Padding(6) };
            _dgvScSummary = SingleColumnResultsUiHelper.CreateEngineeringGrid(
                "Design Check / Item", "Criterion / Symbol", "Result (Demand vs Capacity)", "Status / Value", 34, 20, 28, 18);
            tabSummary.Controls.Add(_dgvScSummary);
            _scTabControl.TabPages.Add(tabSummary);

            TabPage tabGeom = new TabPage("Geometry & Spacing") { BackColor = Color.White, Padding = new Padding(6) };
            _dgvScGeom = SingleColumnResultsUiHelper.CreateEngineeringGrid();
            tabGeom.Controls.Add(_dgvScGeom);
            _scTabControl.TabPages.Add(tabGeom);

            TabPage tabStrength = new TabPage("Strength & Breakout") { BackColor = Color.White, Padding = new Padding(6) };
            _dgvScStrength = SingleColumnResultsUiHelper.CreateEngineeringGrid();
            tabStrength.Controls.Add(_dgvScStrength);
            _scTabControl.TabPages.Add(tabStrength);

            TabPage tabBolts = new TabPage("Bolt Coordinates") { BackColor = Color.White, Padding = new Padding(6) };
            _dgvScBolts = SingleColumnResultsUiHelper.CreateBoltCoordinatesGrid();
            tabBolts.Controls.Add(_dgvScBolts);
            _scTabControl.TabPages.Add(tabBolts);

            _scTabControl.SelectedIndexChanged += (s, e) => ClearAllScSelections();

            pnlTabHost.Controls.Add(_scTabControl);
            this.Controls.Add(pnlTabHost);
            this.Controls.Add(banner.banner);
        }

        private void ClearAllScSelections()
        {
            _dgvScSummary?.ClearSelection();
            _dgvScGeom?.ClearSelection();
            _dgvScStrength?.ClearSelection();
            _dgvScBolts?.ClearSelection();
        }

        private void LoadAnchorBoltCalculatedValues()
        {
            try
            {
                var anchorBolt = _context.AnchorBoltEntity.FirstOrDefault();

                if (anchorBolt == null)
                {
                    MessageBox.Show(
                        "No anchor bolt data found. Please enter anchor bolt parameters first.",
                        "No Data",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return;
                }

                CalculateAnchorBoltValues(anchorBolt);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Failed to load anchor bolt values.\n{ex.Message}",
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void CalculateAnchorBoltValues(AnchorBoltEntity anchorBolt)
        {
            if (AppState.CurrentTankType == TankType.MultiColumn)
            {
                CalculateMultiColumnAnchorBoltValues(anchorBolt);
                return;
            }

            var eq = new FoundationEquations.AnchorBoltEquations();

            double area = eq.CrossSectionalArea(anchorBolt.Db);
            double holeArea = eq.HoleArea(anchorBolt.Dh);
            double angularSpacing = eq.BoltAngularSpacing(anchorBolt.Nb);
            double arcSpacing = eq.ArcSpacing(anchorBolt.Rb, anchorBolt.Nb);
            double chordSpacing = eq.ChordSpacing(anchorBolt.Rb, anchorBolt.Nb);

            double? boltsPerSegment = null;
            bool boltsPerSegmentIsInteger = true;
            if (anchorBolt.Ns.HasValue && anchorBolt.Ns.Value > 0)
            {
                boltsPerSegment = eq.BoltsPerSegment(anchorBolt.Nb, anchorBolt.Ns.Value);
                boltsPerSegmentIsInteger = eq.BoltsPerSegmentIsInteger(anchorBolt.Nb, anchorBolt.Ns.Value);
            }

            double? clearEdgeDistance = null;
            bool? edgeSafe = null;
            if (anchorBolt.E.HasValue)
            {
                clearEdgeDistance = eq.ClearEdgeDistance(anchorBolt.E.Value, anchorBolt.Dh);
                // Section 10: Clear Edge Distance Check (SAFE if >= 1.5 in)
                edgeSafe = clearEdgeDistance.Value >= 1.5;
            }

            // --- Updated Calculation Logic ---
            double totalTensionTu = anchorBolt.Tu;
            if (anchorBolt.Mu.HasValue && anchorBolt.Mu.Value > 0)
            {
                // Calculate Tu from Mu if Mu is provided: Tu = Mu / (0.67 * D)
                totalTensionTu = eq.TotalTensionDemandFromMoment(anchorBolt.Mu.Value, 2.0 * anchorBolt.Rb);
            }

            double tensionPerBolt;
            // Use selected Distribution Method
            switch (anchorBolt.DistributionMethod)
            {
                case "Equal Distribution":
                    tensionPerBolt = eq.TensionDemandPerBolt_Equal(totalTensionTu, anchorBolt.Nb);
                    break;
                case "Effective Bolts":
                    tensionPerBolt = eq.TensionDemandPerBolt_Effective(totalTensionTu, anchorBolt.Nb);
                    break;
                case "Circular Group":
                default:
                    tensionPerBolt = eq.TensionDemandPerBolt_CircularGroup(totalTensionTu, anchorBolt.Nb);
                    break;
            }

            double shearPerBolt = eq.ShearDemandPerBolt(anchorBolt.Vu, anchorBolt.Nb);

            double tensileCapacity = 0;
            if (anchorBolt.Fu.HasValue)
            {
                tensileCapacity = eq.TensileDesignStrengthUltimate(
                    anchorBolt.Db,
                    anchorBolt.Fu.Value,
                    anchorBolt.Phi ?? 0.75);
            }
            else if (anchorBolt.Fy.HasValue)
            {
                tensileCapacity = eq.TensileDesignStrength(
                    anchorBolt.Db,
                    anchorBolt.Fy.Value,
                    anchorBolt.Phi ?? 0.75);
            }

            double shearCapacity = 0;
            if (anchorBolt.Fu.HasValue)
            {
                // φVn = φ * Ab * (0.6 * Fu)
                shearCapacity = eq.ShearDesignStrengthUltimate(
                    anchorBolt.Db,
                    anchorBolt.Fu.Value,
                    anchorBolt.Phi ?? 0.75);
            }
            else if (anchorBolt.Fy.HasValue)
            {
                shearCapacity = eq.ShearDesignStrength(
                    anchorBolt.Db,
                    anchorBolt.Fy.Value,
                    anchorBolt.Phi ?? 0.75);
            }
            // --- End Updated Logic ---

            double interaction = 0;
            bool interactionPass = false;
            bool hasCapacity = tensileCapacity > 0 && shearCapacity > 0;
            if (hasCapacity)
            {
                interaction = eq.InteractionCheck(
                    tensionPerBolt,
                    tensileCapacity,
                    shearPerBolt,
                    shearCapacity);

                interactionPass = eq.InteractionPass(interaction);
            }

            // --- Sections 15, 16, 17 ---
            bool? embedmentPass = null;
            double? designBreakoutCapacity = null;
            double? breakoutUtilization = null;
            bool? breakoutPass = null;

            if (anchorBolt.Hef.HasValue)
            {
                embedmentPass = anchorBolt.Hef.Value >= (8.0 * anchorBolt.Db);
                if (anchorBolt.FcPrime.HasValue)
                {
                    double breakoutCapacity = eq.ConcreteBreakoutStrength(24, anchorBolt.FcPrime.Value, anchorBolt.Hef.Value);
                    double breakoutCapacityKips = breakoutCapacity / 1000.0;
                    designBreakoutCapacity = (anchorBolt.Phi ?? 0.75) * breakoutCapacityKips;
                    breakoutUtilization = eq.ConcreteBreakoutUtilization(tensionPerBolt, breakoutCapacityKips, anchorBolt.Phi ?? 0.75);
                    breakoutPass = breakoutUtilization.Value <= 1.0;
                }
            }

            bool allPass =
                (edgeSafe ?? true) &&
                (embedmentPass ?? true) &&
                (breakoutPass ?? true) &&
                (!hasCapacity || interactionPass);

            string distMethod = string.IsNullOrWhiteSpace(anchorBolt.DistributionMethod)
                ? "Circular Group"
                : anchorBolt.DistributionMethod!;

            // --- Populate Pinned Top Summary Banner ---
            _lblScStatusVal.Text = allPass ? "PASS — ALL CHECKS OK" : "CHECK REQUIRED";
            _lblScStatusSub.Text = $"Method: {distMethod}";
            SingleColumnResultsUiHelper.ApplyCardTone(_scCardStatus, _lblScStatusVal,
                allPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);

            _lblScLayoutVal.Text = $"{anchorBolt.Nb} Bolts @ Ø{anchorBolt.Db:0.###} in";
            _lblScLayoutSub.Text = $"Rb = {anchorBolt.Rb:F2} ft | hef = {(anchorBolt.Hef?.ToString("0.##") ?? "—")} in";

            if (hasCapacity)
            {
                _lblScInterVal.Text = $"{interaction:F4} ({(interactionPass ? "PASS" : "FAIL")})";
                _lblScInterSub.Text = $"Tu/b = {tensionPerBolt:F2} k | Vu/b = {shearPerBolt:F2} k";
                SingleColumnResultsUiHelper.ApplyCardTone(_scCardInter, _lblScInterVal,
                    interactionPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            }
            else
            {
                _lblScInterVal.Text = "N/A";
                _lblScInterSub.Text = "Enter Fy or Fu for capacity";
                SingleColumnResultsUiHelper.ApplyCardTone(_scCardInter, _lblScInterVal, SingleColumnResultsUiHelper.StatusTone.Warn);
            }

            if (designBreakoutCapacity.HasValue && breakoutUtilization.HasValue && breakoutPass.HasValue)
            {
                _lblScBreakVal.Text = $"{breakoutUtilization.Value:F4} ({(breakoutPass.Value ? "PASS" : "FAIL")})";
                _lblScBreakSub.Text = $"φNb = {designBreakoutCapacity.Value:N2} kip";
                SingleColumnResultsUiHelper.ApplyCardTone(_scCardBreak, _lblScBreakVal,
                    breakoutPass.Value ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            }
            else
            {
                _lblScBreakVal.Text = "N/A";
                _lblScBreakSub.Text = "Enter hef and f'c";
                SingleColumnResultsUiHelper.ApplyCardTone(_scCardBreak, _lblScBreakVal, SingleColumnResultsUiHelper.StatusTone.Normal);
            }

            // --- Tab 1: Summary & Governing Checks ---
            _dgvScSummary.Rows.Clear();
            SingleColumnResultsUiHelper.AddGridSection(_dgvScSummary, "Governing Anchor Bolt Design Checks");
            if (clearEdgeDistance.HasValue && edgeSafe.HasValue)
            {
                SingleColumnResultsUiHelper.AddGridRow(_dgvScSummary, "Clear Edge Distance Check", "e_clear ≥ 1.50 in",
                    $"{clearEdgeDistance.Value:F4} in vs 1.50 in", edgeSafe.Value ? "PASS" : "FAIL",
                    edgeSafe.Value ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            }
            if (embedmentPass.HasValue && anchorBolt.Hef.HasValue)
            {
                SingleColumnResultsUiHelper.AddGridRow(_dgvScSummary, "Minimum Embedment Depth Check", "hef ≥ 8 × db",
                    $"{anchorBolt.Hef.Value:F2} in vs {8.0 * anchorBolt.Db:F2} in", embedmentPass.Value ? "PASS" : "FAIL",
                    embedmentPass.Value ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            }
            if (hasCapacity)
            {
                SingleColumnResultsUiHelper.AddGridRow(_dgvScSummary, "Combined Tension–Shear Interaction", "(Tu/φTn)² + (Vu/φVn)² ≤ 1.0",
                    $"Ratio = {interaction:F4}", interactionPass ? "PASS" : "FAIL",
                    interactionPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            }
            else
            {
                SingleColumnResultsUiHelper.AddGridRow(_dgvScSummary, "Combined Tension–Shear Interaction", "(Tu/φTn)² + (Vu/φVn)² ≤ 1.0",
                    "Missing Fy / Fu", "WARNING", SingleColumnResultsUiHelper.StatusTone.Warn);
            }
            if (designBreakoutCapacity.HasValue && breakoutUtilization.HasValue && breakoutPass.HasValue)
            {
                SingleColumnResultsUiHelper.AddGridRow(_dgvScSummary, "Concrete Breakout Utilization", "Tu,bolt / φNb ≤ 1.0",
                    $"{tensionPerBolt:F2} vs {designBreakoutCapacity.Value:N2} kip (Ratio = {breakoutUtilization.Value:F4})",
                    breakoutPass.Value ? "PASS" : "FAIL",
                    breakoutPass.Value ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            }

            SingleColumnResultsUiHelper.AddGridSection(_dgvScSummary, "Key Anchor Bolt Input Echo & Demands");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScSummary, "Number of Anchor Bolts", "Nb", $"{anchorBolt.Nb}", "bolts");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScSummary, "Bolt Diameter", "db", $"{anchorBolt.Db:F3}", "in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScSummary, "Bolt Circle Radius", "Rb", $"{anchorBolt.Rb:F3}", "ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScSummary, "Base Plate Thickness", "tbp", $"{anchorBolt.Tbp:F4}", "in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScSummary, "Overturning Moment", "Mu", $"{(anchorBolt.Mu ?? 0):F4}", "kip-ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScSummary, "Total Uplift Tension Demand", "Tu", $"{totalTensionTu:F4}", "kip");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScSummary, "Load Distribution Method", "Method", distMethod, "—");

            // --- Tab 2: Geometry & Spacing ---
            _dgvScGeom.Rows.Clear();
            SingleColumnResultsUiHelper.AddGridSection(_dgvScGeom, "Anchor Bolt Geometry & Circular Layout");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScGeom, "Bolt Cross-Sectional Area", "Ab", $"{area:F4}", "in²");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScGeom, "Bolt Hole Area", "Ah", $"{holeArea:F4}", "in²");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScGeom, "Bolt Angular Spacing", "Δθ", $"{angularSpacing:F4}", "deg");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScGeom, "Arc Spacing Along Bolt Circle", "s_arc", $"{(arcSpacing * 12.0):F2}", "in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScGeom, "Chord Spacing Between Bolts", "s_chord", $"{(chordSpacing * 12.0):F2}", "in");
            if (boltsPerSegment.HasValue)
            {
                SingleColumnResultsUiHelper.AddGridRow(_dgvScGeom, "Bolts per Segment", "Nb / Ns", $"{boltsPerSegment.Value:F4}",
                    boltsPerSegmentIsInteger ? "bolts/seg" : "NON-INTEGER",
                    boltsPerSegmentIsInteger ? SingleColumnResultsUiHelper.StatusTone.Normal : SingleColumnResultsUiHelper.StatusTone.Warn);
            }
            if (clearEdgeDistance.HasValue && edgeSafe.HasValue)
            {
                SingleColumnResultsUiHelper.AddGridRow(_dgvScGeom, "Clear Edge Distance", "e_clear", $"{clearEdgeDistance.Value:F4}",
                    edgeSafe.Value ? "in — PASS" : "in — FAIL",
                    edgeSafe.Value ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            }
            SingleColumnResultsUiHelper.AddGridRow(_dgvScGeom, "Base Plate Thickness (Reference)", "tbp", $"{anchorBolt.Tbp:F4}", "in");

            // --- Tab 3: Strength & Breakout ---
            _dgvScStrength.Rows.Clear();
            SingleColumnResultsUiHelper.AddGridSection(_dgvScStrength, "Factored Bolt Demands");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScStrength, "Overturning Moment", "Mu", $"{(anchorBolt.Mu ?? 0):F4}", "kip-ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScStrength, "Total Uplift Tension", "Tu", $"{totalTensionTu:F4}", "kip");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScStrength, "Tension Distribution Method", "Method", distMethod, "—");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScStrength, "Tension Demand per Bolt", "Tu,bolt", $"{tensionPerBolt:F4}", "kip");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScStrength, "Shear Demand per Bolt", "Vu,bolt", $"{shearPerBolt:F4}", "kip");

            SingleColumnResultsUiHelper.AddGridSection(_dgvScStrength, "Steel Capacities & Combined Interaction");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScStrength, "Tensile Design Strength", "φTn",
                tensileCapacity > 0 ? $"{tensileCapacity:F4}" : "—", "kip");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScStrength, "Shear Design Strength", "φVn",
                shearCapacity > 0 ? $"{shearCapacity:F4}" : "—", "kip");
            if (hasCapacity)
            {
                SingleColumnResultsUiHelper.AddGridRow(_dgvScStrength, "Tension–Shear Interaction Ratio", "I", $"{interaction:F4}",
                    interactionPass ? "PASS" : "FAIL",
                    interactionPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            }

            SingleColumnResultsUiHelper.AddGridSection(_dgvScStrength, "Concrete Embedment & Breakout (ACI 318)");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScStrength, "Concrete Compressive Strength", "f'c",
                $"{(anchorBolt.FcPrime ?? 0):F1}", "psi");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScStrength, "Effective Embedment Depth", "hef",
                $"{(anchorBolt.Hef ?? 0):F2}", "in");
            if (embedmentPass.HasValue)
            {
                SingleColumnResultsUiHelper.AddGridRow(_dgvScStrength, "Minimum Embedment Check (hef ≥ 8db)", "8 × db",
                    $"{8.0 * anchorBolt.Db:F2} in min", embedmentPass.Value ? "PASS" : "FAIL",
                    embedmentPass.Value ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            }
            if (designBreakoutCapacity.HasValue && breakoutUtilization.HasValue && breakoutPass.HasValue)
            {
                SingleColumnResultsUiHelper.AddGridRow(_dgvScStrength, "Design Concrete Breakout Capacity", "φNb",
                    $"{designBreakoutCapacity.Value:F2}", "kip");
                SingleColumnResultsUiHelper.AddGridRow(_dgvScStrength, "Concrete Breakout Utilization", "Tu,bolt / φNb",
                    $"{breakoutUtilization.Value:F4}", breakoutPass.Value ? "PASS" : "FAIL",
                    breakoutPass.Value ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            }

            // --- Tab 4: Complete Bolt Coordinates Table ---
            _dgvScBolts.Rows.Clear();
            for (int i = 1; i <= anchorBolt.Nb; i++)
            {
                double angle = eq.BoltAngle(anchorBolt.Ab, i, anchorBolt.Nb);
                double x = eq.BoltXCoordinate(anchorBolt.Rb, angle);
                double y = eq.BoltYCoordinate(anchorBolt.Rb, angle);
                _dgvScBolts.Rows.Add($"Bolt {i}", $"{angle:F2}°", $"{x:F3}", $"{y:F3}", GetBoltLocationDescription(angle));
            }

            ClearAllScSelections();
        }

        private void PopulateBoltDropdown(AnchorBoltEntity anchorBolt)
        {
            comboBoxBoltSelect.Items.Clear();
            for (int i = 1; i <= anchorBolt.Nb; i++)
            {
                comboBoxBoltSelect.Items.Add($"Bolt {i}");
            }

            if (comboBoxBoltSelect.Items.Count > 0)
            {
                comboBoxBoltSelect.SelectedIndex = 0;
            }
        }

        private void comboBoxBoltSelect_SelectedIndexChanged(object sender, EventArgs e)
        {
            var anchorBolt = _context.AnchorBoltEntity.FirstOrDefault();
            if (anchorBolt == null) return;

            int boltIndex = comboBoxBoltSelect.SelectedIndex + 1;
            var eq = new FoundationEquations.AnchorBoltEquations();

            double angle = eq.BoltAngle(anchorBolt.Ab, boltIndex, anchorBolt.Nb);
            double x = eq.BoltXCoordinate(anchorBolt.Rb, angle);
            double y = eq.BoltYCoordinate(anchorBolt.Rb, angle);

            textBoxAngleDetail.Text = angle.ToString("F2");
            textBoxXCoordDetail.Text = x.ToString("F2");
            textBoxYCoordDetail.Text = y.ToString("F2");
            textBoxLocationDetail.Text = GetBoltLocationDescription(angle);
        }

        private string GetBoltLocationDescription(double angle)
        {
            // Normalize angle to 0-360 range
            double normAngle = angle % 360;
            if (normAngle < 0) normAngle += 360;

            if (normAngle == 0 || normAngle == 360) return "Right";
            if (normAngle > 0 && normAngle < 90) return "Upper-right";
            if (normAngle == 90) return "Top";
            if (normAngle > 90 && normAngle < 180) return "Upper-left";
            if (normAngle == 180) return "Left";
            if (normAngle > 180 && normAngle < 270) return "Lower-left";
            if (normAngle == 270) return "Bottom";
            if (normAngle > 270 && normAngle < 360) return "Lower-right";

            return "Unknown";
        }

        private void SetInteractionStatus(double? interactionValue, bool? interactionPass, bool isWarning = false)
        {
            textBox14.BackColor = Color.White;
            textBox14.ForeColor = Color.Black;
            labelStatus.Text = "";
            labelStatus.ForeColor = Color.Black;

            if (!interactionValue.HasValue)
            {
                textBox14.Text = "";
                textBox14.BackColor = Color.LightYellow;
                labelStatus.Text = "WARNING";
                labelStatus.ForeColor = Color.Goldenrod;
                return;
            }

            textBox14.Text = interactionValue.Value.ToString("F4");

            if (isWarning)
            {
                textBox14.BackColor = Color.Khaki;
                labelStatus.Text = "WARNING";
                labelStatus.ForeColor = Color.Goldenrod;
            }
            else if (interactionPass == true)
            {
                textBox14.BackColor = Color.LightGreen;
                labelStatus.Text = "PASS";
                labelStatus.ForeColor = Color.Green;
            }
            else
            {
                textBox14.BackColor = Color.LightCoral;
                labelStatus.Text = "FAIL";
                labelStatus.ForeColor = Color.Red;
            }
        }

        private void CalculateMultiColumnAnchorBoltValues(AnchorBoltEntity anchorBolt)
        {
            var eq = new FoundationEquations.MultiColumnAnchorBoltEquations();

            // Override labels for Multi-Column
            label1.Text = "Tension Side Legs:";
            label2.Text = "Leg Radius (in):";
            label3.Text = "Tension Force (kips):";
            label6.Text = "Tension per Bolt (kips):";
            label7.Text = "Required Steel Area (in²):";
            label8.Text = "Steel Tension Capacity (kips):";
            label9.Text = "Steel Shear Capacity (kips):";
            label18.Text = "Concrete Breakout (kips):";
            label10.Text = "Pullout Capacity (kips):";
            label11.Text = "Pryout Capacity (kips):";
            label12.Text = "Interaction Check:";
            label13.Text = "Edge Distance (in):";
            label14.Text = "Required Min Edge (in):";

            // Hide unused single column specific fields
            label15.Visible = textBox15.Visible = false;
            label16.Visible = textBox16.Visible = false;
            label17.Visible = textBox17.Visible = false;
            labelBreakoutStatus.Visible = false;
            
            labelTbp.Text = "Shear Vu (kips):";
            labelTbp.Visible = textBoxTbp.Visible = true;
            labelMu.Text = "Moment Mu (k-ft):";
            labelMu.Visible = textBoxMu.Visible = true;
            labelFcPrime.Text = "Axial Pu (kips):";
            labelFcPrime.Visible = textBoxFcPrime.Visible = true;
            labelHef.Text = "Shear per Bolt (kips):";
            labelHef.Visible = textBoxHef.Visible = true;
            labelDistMethod.Text = "Number of Legs (Columns):";
            labelDistMethod.Visible = textBoxDistMethod.Visible = true;
            textBoxDistMethod.Size = new Size(80, 23);
            groupBoxBoltDetail.Visible = false;
            
            // Step 1
            AppState.Load();
            int totalColumns = AppState.NoOfColumns > 1 ? AppState.NoOfColumns : 4;
            int tensionLegs = eq.TensionLegs(totalColumns);
            
            // Step 2
            double dcone = anchorBolt.Dcone ?? 0;
            double legRadius = eq.LegRadiusInches(dcone);
            
            // Step 3
            double mu = anchorBolt.Mu ?? 0;
            double totalTension = eq.TotalOverturningTension(mu, legRadius);
            double tensionPerLeg = eq.TensionPerLeg(totalTension, tensionLegs);
            
            // Step 4
            int nb = anchorBolt.Nb;
            double tensionPerBolt = eq.TensionPerBolt(tensionPerLeg, nb);
            
            // Step 5
            double phi = anchorBolt.Phi ?? 0.75;
            double fy = anchorBolt.Fy ?? 36.0;
            double requiredArea = eq.RequiredSteelArea(tensionPerBolt, phi, fy);
            
            // Step 6 / 7
            double db = anchorBolt.Db;
            double boltArea = anchorBolt.Ab > 0 ? anchorBolt.Ab : eq.BoltArea(db);
            double tensionCapacity = eq.SteelTensionCapacity(phi, boltArea, fy);
            
            // Step 8
            double vu = anchorBolt.Vu;
            double shearPerLeg = eq.ShearPerLeg(vu, totalColumns);
            double shearPerBolt = eq.ShearPerBolt(shearPerLeg, nb);
            double shearCapacity = eq.SteelShearCapacity(phi, boltArea, fy);
            
            // Step 9
            double hef = anchorBolt.Hef ?? 35.0;
            double fcPrime = anchorBolt.FcPrime ?? 4000.0;
            double kc = 24;
            double breakoutCapacity = eq.ConcreteBreakoutStrength(phi, kc, fcPrime, hef);
            
            // Step 10
            double washerSize = anchorBolt.WasherSize ?? 5.0;
            double washerArea = Math.Pow(washerSize, 2);
            double pulloutCapacity = eq.PulloutStrength(washerArea, fcPrime);
            
            // Step 11
            double pryoutCapacity = eq.PryoutStrength(breakoutCapacity, hef);
            
            // Step 12
            double interaction = eq.InteractionRatio(tensionPerBolt, tensionCapacity, shearPerBolt, shearCapacity);
            
            // Step 13
            double pedestalSize = anchorBolt.PedestalLength ?? anchorBolt.PedestalSize ?? 39.0;
            double boltSpacing = anchorBolt.BoltSpacingLength ?? anchorBolt.BoltSpacing ?? 12.0;
            double edgeDistance = (anchorBolt.E.HasValue && anchorBolt.E.Value > 0) ? anchorBolt.E.Value : eq.EdgeDistance(pedestalSize, boltSpacing);
            double minEdgeDistance = eq.MinimumEdgeDistance(db);

            // Status Check (exact same pass/fail criteria)
            double pu = anchorBolt.Pu ?? 0;
            bool tensionPass = tensionCapacity > tensionPerBolt;
            bool shearPass = shearCapacity > shearPerBolt;
            bool breakoutPass = breakoutCapacity > tensionPerBolt;
            bool pulloutPass = pulloutCapacity > tensionPerBolt;
            bool pryoutPass = pryoutCapacity > shearPerBolt;
            bool interactionPass = interaction <= 1.0;
            bool edgePass = edgeDistance >= minEdgeDistance;
            bool allPass = tensionPass && shearPass && breakoutPass && pulloutPass && pryoutPass && interactionPass && edgePass;

            // --- Populate Pinned Top Summary Banner ---
            _lblMcStatusVal.Text = allPass ? "PASS — ALL CHECKS OK" : "CHECK REQUIRED";
            _lblMcStatusSub.Text = $"{totalColumns} Legs ({tensionLegs} tension side) | {nb} Bolts/Leg";
            SingleColumnResultsUiHelper.ApplyCardTone(_mcCardStatus, _lblMcStatusVal,
                allPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);

            _lblMcDemandsVal.Text = $"T = {tensionPerBolt:F2} k | V = {shearPerBolt:F3} k";
            _lblMcDemandsSub.Text = $"Req. Steel Area = {requiredArea:F2} in² (Bolt Ø{db:0.###}\")";

            _lblMcInterVal.Text = $"{interaction:F4} ({(interactionPass ? "PASS" : "FAIL")})";
            _lblMcInterSub.Text = "Combined Tension–Shear (Limit ≤ 1.0)";
            SingleColumnResultsUiHelper.ApplyCardTone(_mcCardInter, _lblMcInterVal,
                interactionPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);

            _lblMcEdgeVal.Text = $"{edgeDistance:F2}\" vs {minEdgeDistance:F2}\" ({(edgePass ? "PASS" : "FAIL")})";
            _lblMcEdgeSub.Text = "Provided vs Required Min. Edge";
            SingleColumnResultsUiHelper.ApplyCardTone(_mcCardEdge, _lblMcEdgeVal,
                edgePass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);

            // --- Tab 1: Summary & Governing Checks ---
            _dgvMcSummary.Rows.Clear();
            SingleColumnResultsUiHelper.AddGridSection(_dgvMcSummary, "Governing Anchor Bolt Design Checks");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Steel Tension Capacity", "φTn > Tu,bolt",
                $"{tensionCapacity:F2} vs {tensionPerBolt:F2} kip", tensionPass ? "PASS" : "FAIL",
                tensionPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Steel Shear Capacity", "φVn > Vu,bolt",
                $"{shearCapacity:F2} vs {shearPerBolt:F3} kip", shearPass ? "PASS" : "FAIL",
                shearPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Concrete Breakout Capacity", "φNb > Tu,bolt",
                $"{breakoutCapacity:F2} vs {tensionPerBolt:F2} kip", breakoutPass ? "PASS" : "FAIL",
                breakoutPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Concrete Pullout Capacity", "φNp > Tu,bolt",
                $"{pulloutCapacity:F2} vs {tensionPerBolt:F2} kip", pulloutPass ? "PASS" : "FAIL",
                pulloutPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Concrete Pryout Capacity", "φVcp > Vu,bolt",
                $"{pryoutCapacity:F2} vs {shearPerBolt:F3} kip", pryoutPass ? "PASS" : "FAIL",
                pryoutPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Combined Tension–Shear Interaction", "I ≤ 1.0",
                $"Ratio = {interaction:F4}", interactionPass ? "PASS" : "FAIL",
                interactionPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Minimum Edge Distance", "e ≥ e_min",
                $"{edgeDistance:F2} in vs {minEdgeDistance:F2} in", edgePass ? "PASS" : "FAIL",
                edgePass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);

            SingleColumnResultsUiHelper.AddGridSection(_dgvMcSummary, "Governing Loads & Leg Summary");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Number of Legs (Columns)", "N_legs", $"{totalColumns}", "legs");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Tension Side Legs", "N_tens", $"{tensionLegs}", "legs");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Leg Circle Radius", "R_leg", $"{legRadius:F2}", "in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Factored Axial Load", "Pu", $"{pu:F4}", "kip");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Factored Overturning Moment", "Mu", $"{mu:F4}", "kip-ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Factored Base Shear", "Vu", $"{vu:F4}", "kip");

            // --- Tab 2: Loads & Steel Capacities ---
            _dgvMcLoadsSteel.Rows.Clear();
            SingleColumnResultsUiHelper.AddGridSection(_dgvMcLoadsSteel, "Applied Loads & Per-Bolt Demands");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcLoadsSteel, "Number of Legs (Columns)", "N_legs", $"{totalColumns}", "legs");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcLoadsSteel, "Tension Side Legs", "N_tens", $"{tensionLegs}", "legs");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcLoadsSteel, "Leg Radius", "R_leg", $"{legRadius:F2}", "in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcLoadsSteel, "Axial Load", "Pu", $"{pu:F4}", "kip");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcLoadsSteel, "Overturning Moment", "Mu", $"{mu:F4}", "kip-ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcLoadsSteel, "Total Shear", "Vu", $"{vu:F4}", "kip");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcLoadsSteel, "Tension Force per Leg", "T_leg", $"{tensionPerLeg:F2}", "kip");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcLoadsSteel, "Tension Demand per Bolt", "Tu,bolt", $"{tensionPerBolt:F2}", "kip");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcLoadsSteel, "Shear Demand per Bolt", "Vu,bolt", $"{shearPerBolt:F3}", "kip");

            SingleColumnResultsUiHelper.AddGridSection(_dgvMcLoadsSteel, "Steel Capacities & Interaction");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcLoadsSteel, "Required Steel Area per Bolt", "As,req", $"{requiredArea:F2}", "in²");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcLoadsSteel, "Provided Bolt Area", "Ab", $"{boltArea:F3}", "in²");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcLoadsSteel, "Steel Tension Capacity", "φTn", $"{tensionCapacity:F2}",
                tensionPass ? "kip — PASS" : "kip — FAIL",
                tensionPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcLoadsSteel, "Steel Shear Capacity", "φVn", $"{shearCapacity:F2}",
                shearPass ? "kip — PASS" : "kip — FAIL",
                shearPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcLoadsSteel, "Combined Interaction Ratio", "I", $"{interaction:F4}",
                interactionPass ? "PASS" : "FAIL",
                interactionPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);

            // --- Tab 3: Concrete & Edge Distance ---
            _dgvMcConcrete.Rows.Clear();
            SingleColumnResultsUiHelper.AddGridSection(_dgvMcConcrete, "Concrete Anchorage Capacities");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcConcrete, "Effective Embedment Depth", "hef", $"{hef:F2}", "in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcConcrete, "Concrete Compressive Strength", "f'c", $"{fcPrime:F1}", "psi");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcConcrete, "Concrete Breakout Capacity", "φNb", $"{breakoutCapacity:F2}",
                breakoutPass ? "kip — PASS" : "kip — FAIL",
                breakoutPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcConcrete, "Concrete Pullout Capacity", "φNp", $"{pulloutCapacity:F2}",
                pulloutPass ? "kip — PASS" : "kip — FAIL",
                pulloutPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcConcrete, "Concrete Pryout Capacity", "φVcp", $"{pryoutCapacity:F2}",
                pryoutPass ? "kip — PASS" : "kip — FAIL",
                pryoutPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);

            SingleColumnResultsUiHelper.AddGridSection(_dgvMcConcrete, "Pedestal Edge Distance Check");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcConcrete, "Provided Edge Distance", "e", $"{edgeDistance:F2}", "in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcConcrete, "Required Minimum Edge Distance", "e_min", $"{minEdgeDistance:F2}", "in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcConcrete, "Edge Distance Verification", "e ≥ e_min",
                $"{edgeDistance:F2} vs {minEdgeDistance:F2} in", edgePass ? "PASS" : "FAIL",
                edgePass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);

            ClearAllMcSelections();
        }

        private string BuildBoltAnglesText(FoundationEquations.AnchorBoltEquations eq, AnchorBoltEntity anchorBolt)
        {
            var sb = new StringBuilder();

            for (int i = 1; i <= anchorBolt.Nb; i++)
            {
                double angle = eq.BoltAngle(anchorBolt.Ab, i, anchorBolt.Nb);

                if (i > 1)
                    sb.Append(Environment.NewLine);

                sb.Append($"Bolt {i}: {angle:F2}°");
            }

            return sb.ToString();
        }

        private string BuildBoltCoordinatesText(FoundationEquations.AnchorBoltEquations eq, AnchorBoltEntity anchorBolt)
        {
            var sb = new StringBuilder();

            for (int i = 1; i <= anchorBolt.Nb; i++)
            {
                double angle = eq.BoltAngle(anchorBolt.Ab, i, anchorBolt.Nb);
                double x = eq.BoltXCoordinate(anchorBolt.Rb, angle);
                double y = eq.BoltYCoordinate(anchorBolt.Rb, angle);

                if (i > 1)
                    sb.Append(Environment.NewLine);

                sb.Append($"Bolt {i}: ({x:F2}, {y:F2})");
            }

            return sb.ToString();
        }

        private void textBox14_DoubleClick(object sender, EventArgs e)
        {
            AnchorBoltParameters anchorBoltParameters = new AnchorBoltParameters();
            if (anchorBoltParameters.ShowDialog() == DialogResult.OK)
            {
                LoadAnchorBoltCalculatedValues();
            }
        }
    }
}

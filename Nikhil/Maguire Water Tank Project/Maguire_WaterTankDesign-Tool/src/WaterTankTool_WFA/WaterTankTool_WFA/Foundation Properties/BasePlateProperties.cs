using System;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using WaterTankTool_WFA.Entity;
using WaterTankTool_WFA.Solver_Equation;

namespace WaterTankTool_WFA.Foundation_Properties
{
    public partial class BasePlateProperties : Form
    {
        private readonly WaterTankDbContext _context;
        private BasePlateEntity? _entity;

        // Single-Leg Tabbed UI Controls (strictly isolated from Multi-Leg)
        private bool _scUiInitialized = false;
        private Panel _scCardStatus = null!, _scCardThick = null!, _scCardComp = null!, _scCardWeight = null!;
        private Label _lblScStatusVal = null!, _lblScStatusSub = null!;
        private Label _lblScThickVal = null!, _lblScThickSub = null!;
        private Label _lblScCompVal = null!, _lblScCompSub = null!;
        private Label _lblScWeightVal = null!, _lblScWeightSub = null!;
        private TabControl _scTabControl = null!;
        private DataGridView _dgvScSummary = null!, _dgvScGeom = null!, _dgvScBearing = null!, _dgvScBolts = null!;

        // Multi-Leg Tabbed UI Controls (UI presentation only — zero calculation changes)
        private bool _mcUiInitialized = false;
        private Panel _mcCardStatus = null!, _mcCardCap = null!, _mcCardThick = null!, _mcCardStress = null!;
        private Label _lblMcStatusVal = null!, _lblMcStatusSub = null!;
        private Label _lblMcCapVal = null!, _lblMcCapSub = null!;
        private Label _lblMcThickVal = null!, _lblMcThickSub = null!;
        private Label _lblMcStressVal = null!, _lblMcStressSub = null!;
        private TabControl _mcTabControl = null!;
        private DataGridView _dgvMcSummary = null!, _dgvMcGeom = null!, _dgvMcBearing = null!;

        public BasePlateProperties()
        {
            InitializeComponent();
            _context = WaterTankDbContext.GetInstance();
            this.Load += BasePlateProperties_Load;
            ModernInputFormTheme.Attach(
                this,
                AppState.CurrentTankType == TankType.MultiColumn
                    ? "Multi-Leg Base Plate Design Results"
                    : "Single-Leg Base Plate Design Results",
                "Steel base plate bearing stress, thickness verification & layout summary",
                InputFormCategory.Results);
        }

        private void BasePlateProperties_Load(object? sender, EventArgs e)
        {
            AppState.Load();
            _entity = _context.BasePlateEntity.FirstOrDefault();

            if (AppState.CurrentTankType == TankType.MultiColumn)
            {
                SetupMultiColumnUI();
            }
            else
            {
                SetupSingleColumnUI();
            }

            if (_entity != null)
            {
                DisplayCalculatedData();
            }
        }

        private void SetupMultiColumnUI()
        {
            if (_mcUiInitialized) return;
            _mcUiInitialized = true;

            foreach (Control ctrl in this.Controls)
            {
                ctrl.Visible = false;
            }

            this.Text = "Multi-Leg Base Plate Properties";
            this.Size = new Size(1020, 620);
            this.MinimumSize = new Size(920, 540);
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = true;
            this.CenterToScreen();
            this.BackColor = Color.White;
            this.Font = new Font("Segoe UI", 9F, FontStyle.Regular);

            var banner = SingleColumnResultsUiHelper.CreateSummaryBanner(
                "OVERALL STATUS", "BEARING CAPACITY", "PLATE THICKNESS", "BEARING STRESS");
            _mcCardStatus = banner.card1; _lblMcStatusVal = banner.val1; _lblMcStatusSub = banner.sub1;
            _mcCardCap = banner.card2; _lblMcCapVal = banner.val2; _lblMcCapSub = banner.sub2;
            _mcCardThick = banner.card3; _lblMcThickVal = banner.val3; _lblMcThickSub = banner.sub3;
            _mcCardStress = banner.card4; _lblMcStressVal = banner.val4; _lblMcStressSub = banner.sub4;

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

            TabPage tabGeom = new TabPage("Geometry & Weights") { BackColor = Color.White, Padding = new Padding(6) };
            _dgvMcGeom = SingleColumnResultsUiHelper.CreateEngineeringGrid();
            tabGeom.Controls.Add(_dgvMcGeom);
            _mcTabControl.TabPages.Add(tabGeom);

            TabPage tabBearing = new TabPage("Bearing & Thickness") { BackColor = Color.White, Padding = new Padding(6) };
            _dgvMcBearing = SingleColumnResultsUiHelper.CreateEngineeringGrid();
            tabBearing.Controls.Add(_dgvMcBearing);
            _mcTabControl.TabPages.Add(tabBearing);

            _mcTabControl.SelectedIndexChanged += (s, e) => ClearAllMcSelections();

            pnlTabHost.Controls.Add(_mcTabControl);
            this.Controls.Add(pnlTabHost);
            this.Controls.Add(banner.banner);
        }

        private void ClearAllMcSelections()
        {
            _dgvMcSummary?.ClearSelection();
            _dgvMcGeom?.ClearSelection();
            _dgvMcBearing?.ClearSelection();
        }

        private void SetupSingleColumnUI()
        {
            if (_scUiInitialized) return;
            _scUiInitialized = true;

            foreach (Control ctrl in this.Controls)
            {
                ctrl.Visible = false;
            }

            this.Text = "Base Plate Properties";
            this.Size = new Size(1020, 620);
            this.MinimumSize = new Size(920, 540);
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = true;
            this.CenterToScreen();
            this.BackColor = Color.White;
            this.Font = new Font("Segoe UI", 9F, FontStyle.Regular);

            var banner = SingleColumnResultsUiHelper.CreateSummaryBanner(
                "OVERALL STATUS", "PLATE THICKNESS", "COMPACTNESS RATIO", "TOTAL PLATE WEIGHT");
            _scCardStatus = banner.card1; _lblScStatusVal = banner.val1; _lblScStatusSub = banner.sub1;
            _scCardThick = banner.card2; _lblScThickVal = banner.val2; _lblScThickSub = banner.sub2;
            _scCardComp = banner.card3; _lblScCompVal = banner.val3; _lblScCompSub = banner.sub3;
            _scCardWeight = banner.card4; _lblScWeightVal = banner.val4; _lblScWeightSub = banner.sub4;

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

            TabPage tabGeom = new TabPage("Geometry & Weights") { BackColor = Color.White, Padding = new Padding(6) };
            _dgvScGeom = SingleColumnResultsUiHelper.CreateEngineeringGrid();
            tabGeom.Controls.Add(_dgvScGeom);
            _scTabControl.TabPages.Add(tabGeom);

            TabPage tabBearing = new TabPage("Bearing & Thickness") { BackColor = Color.White, Padding = new Padding(6) };
            _dgvScBearing = SingleColumnResultsUiHelper.CreateEngineeringGrid();
            tabBearing.Controls.Add(_dgvScBearing);
            _scTabControl.TabPages.Add(tabBearing);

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
            _dgvScBearing?.ClearSelection();
            _dgvScBolts?.ClearSelection();
        }

        private void DisplayCalculatedData()
        {
            if (_entity == null) return;

            if (AppState.CurrentTankType == TankType.MultiColumn)
            {
                DisplayMultiColumnCalculatedData();
                return;
            }

            var eq = new FoundationEquations.BasePlateEquations();

            // Geometric results
            double grossArea = eq.GrossArea(_entity.Ro, _entity.Ri, _entity.Theta);
            double netArea = eq.NetArea(_entity.Ro, _entity.Ri, _entity.Theta, _entity.Nh, _entity.Dh);
            double volume = eq.Volume(_entity.Ro, _entity.Ri, _entity.Theta, _entity.T);
            double weightPerSegment = eq.WeightPerSegment(_entity.Ro, _entity.Ri, _entity.Theta, _entity.T, _entity.Rs);
            double totalWeight = eq.TotalWeight(weightPerSegment, _entity.N);

            double outerArcLength = eq.OuterArcLength(_entity.Ro, _entity.Theta);
            double innerArcLength = eq.InnerArcLength(_entity.Ri, _entity.Theta);
            double radialWidth = eq.RadialWidth(_entity.Ro, _entity.Ri);
            double centroidRadius = eq.CentroidRadius(_entity.Ro, _entity.Ri, _entity.Theta);
            double centroidAngle = eq.CentroidAngle(_entity.A ?? 0, _entity.Theta);

            // Structural results
            double coneDiameterFt = _entity.Dbp; // cone diameter Dcone
            double momentKipFt = _entity.OverturningMoment ?? 0;
            double pu = _entity.Pu ?? 0;

            double mKipIn = eq.ConvertMomentToKipIn(momentKipFt);
            double mStrip = eq.CircumferentialMomentPerUnitStrip(mKipIn, coneDiameterFt);

            double areaA1 = grossArea * 144.0;
            double x1 = (_entity.Ro - _entity.Ri) * 12.0; // width of base plate (in)
            double x2 = (_entity.Wrw ?? 2.0 * (_entity.Ro - _entity.Ri)) * 12.0;

            double fcPrimeKsi = _entity.Fc_prime > 100 ? _entity.Fc_prime / 1000.0 : _entity.Fc_prime;
            double fp = (_entity.A2.HasValue && _entity.A2.Value > 0)
                ? eq.MaximumDesignBearingStress(fcPrimeKsi, _entity.A2.Value, areaA1, 0.90)
                : eq.MaximumDesignBearingStress(fcPrimeKsi, x2, x1, 0.90);

            double eVal = eq.EquivalentEccentricity(mStrip, pu, coneDiameterFt);

            double designStripN = x1; // Base plate width N = Ro - Ri
            double bearingLimit = eq.BearingConditionLimit(designStripN);

            double mCritical = eq.CriticalSection(designStripN);
            double mPlu = eq.StripPlasticMoment(mStrip);
            double treq = eq.RequiredThickness(mPlu, _entity.Fy, 0.90);

            double compactness = eq.CompactnessRatio(designStripN, _entity.T);

            bool thicknessPass = _entity.T >= treq;
            bool compactnessPass = compactness <= 11.22;
            bool allPass = thicknessPass && compactnessPass;

            // Centroid
            double xc = eq.CentroidX(_entity.Ro, _entity.Ri, _entity.Theta, _entity.A ?? 0);
            double yc = eq.CentroidY(_entity.Ro, _entity.Ri, _entity.Theta, _entity.A ?? 0);

            // Save results back to entity (preserved identically)
            _entity.Fp = fp;
            _entity.Phi_Pp = eVal;
            _entity.BearingUtilization = compactness;
            _entity.L = mCritical;
            _entity.Mu = mPlu;
            _entity.T_req = treq;
            _entity.ThicknessUtilization = mStrip;
            _context.SaveChanges();

            // --- Populate Pinned Top Summary Banner ---
            _lblScStatusVal.Text = allPass ? "PASS — ALL CHECKS OK" : "CHECK REQUIRED";
            _lblScStatusSub.Text = $"Dcone = {coneDiameterFt:F2} ft | Fy = {_entity.Fy:F0} ksi";
            SingleColumnResultsUiHelper.ApplyCardTone(_scCardStatus, _lblScStatusVal,
                allPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);

            _lblScThickVal.Text = $"{_entity.T:F2}\" vs {treq:F3}\" ({(thicknessPass ? "PASS" : "FAIL")})";
            _lblScThickSub.Text = $"Provided t vs Required t_req";
            SingleColumnResultsUiHelper.ApplyCardTone(_scCardThick, _lblScThickVal,
                thicknessPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);

            _lblScCompVal.Text = $"{compactness:F2} ({(compactnessPass ? "PASS" : "FAIL")})";
            _lblScCompSub.Text = $"Limit N/t ≤ 11.22 (N = {designStripN:F2}\")";
            SingleColumnResultsUiHelper.ApplyCardTone(_scCardComp, _lblScCompVal,
                compactnessPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);

            _lblScWeightVal.Text = $"{totalWeight:N2} lb";
            _lblScWeightSub.Text = $"{_entity.N} segments ({weightPerSegment:N2} lb/seg)";

            // --- Tab 1: Summary & Governing Checks ---
            _dgvScSummary.Rows.Clear();
            SingleColumnResultsUiHelper.AddGridSection(_dgvScSummary, "Governing Base Plate Design Checks");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScSummary, "Base Plate Thickness Check", "t ≥ t_req",
                $"{_entity.T:F4} in vs {treq:F4} in", thicknessPass ? "PASS" : "FAIL",
                thicknessPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvScSummary, "Plate Compactness Ratio Check", "N / t ≤ 11.22",
                $"{compactness:F4} vs 11.22", compactnessPass ? "PASS" : "FAIL",
                compactnessPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            bool fullBearing = eVal <= bearingLimit;
            SingleColumnResultsUiHelper.AddGridRow(_dgvScSummary, "Bearing Eccentricity Condition", "e vs N / 6",
                $"e = {eVal:F4} in vs N/6 = {bearingLimit:F4} in", fullBearing ? "FULL BEARING" : "PARTIAL BEARING",
                fullBearing ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Warn);

            SingleColumnResultsUiHelper.AddGridSection(_dgvScSummary, "Key Base Plate Summary");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScSummary, "Tank Cone Diameter", "Dcone", $"{coneDiameterFt:F2}", "ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScSummary, "Outer Radius", "Ro", $"{_entity.Ro:F3}", "ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScSummary, "Inner Radius", "Ri", $"{_entity.Ri:F3}", "ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScSummary, "Radial Width", "N = Ro - Ri", $"{radialWidth:F4} ft ({designStripN:F2}\")", "ft / in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScSummary, "Max Design Bearing Stress", "Fp", $"{fp:F4}", "ksi");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScSummary, "Circumferential Strip Moment", "M_strip", $"{mStrip:F4}", "kip-in/in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScSummary, "Total Base Plate Weight", "W_total", $"{totalWeight:F4}", "lb");

            // --- Tab 2: Geometry & Weights ---
            _dgvScGeom.Rows.Clear();
            SingleColumnResultsUiHelper.AddGridSection(_dgvScGeom, "Annular Segment Areas, Volume & Weights");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScGeom, "Gross Area per Segment", "Ag", $"{grossArea:F4}", "ft²");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScGeom, "Net Area per Segment", "An", $"{netArea:F4}", "ft²");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScGeom, "Volume per Segment", "V", $"{volume:F4}", "ft³");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScGeom, "Weight per Segment", "W_seg", $"{weightPerSegment:F4}", "lb");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScGeom, "Total Weight (All Segments)", "W_total", $"{totalWeight:F4}", "lb");

            SingleColumnResultsUiHelper.AddGridSection(_dgvScGeom, "Arcs, Width & Segment Centroid");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScGeom, "Outer Arc Length", "Lo", $"{outerArcLength:F4}", "ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScGeom, "Inner Arc Length", "Li", $"{innerArcLength:F4}", "ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScGeom, "Radial Width", "N", $"{radialWidth:F4}", "ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScGeom, "Centroid Radius", "rc", $"{centroidRadius:F4}", "ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScGeom, "Centroid Angle", "θc", $"{centroidAngle:F4}", "deg");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScGeom, "Centroid X Coordinate", "Xc", $"{xc:F4}", "ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScGeom, "Centroid Y Coordinate", "Yc", $"{yc:F4}", "ft");

            // --- Tab 3: Bearing & Thickness ---
            _dgvScBearing.Rows.Clear();
            SingleColumnResultsUiHelper.AddGridSection(_dgvScBearing, "Applied Loads & Circumferential Strip Moment");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScBearing, "Factored Axial Load", "Pu", $"{pu:F3}", "kip");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScBearing, "Factored Overturning Moment (kip-ft)", "Mu", $"{momentKipFt:F3}", "kip-ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScBearing, "Factored Overturning Moment (kip-in)", "Mu", $"{mKipIn:N2}", "kip-in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScBearing, "Circumferential Moment per Unit Strip", "M_strip", $"{mStrip:F4}", "kip-in/in");

            SingleColumnResultsUiHelper.AddGridSection(_dgvScBearing, "Concrete Bearing & Eccentricity");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScBearing, "Concrete Compressive Strength", "f'c", $"{fcPrimeKsi:F2}", "ksi");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScBearing, "Maximum Design Bearing Stress", "Fp", $"{fp:F4}", "ksi");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScBearing, "Equivalent Eccentricity", "e", $"{eVal:F4}", "in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScBearing, "Bearing Condition Limit (N / 6)", "N / 6", $"{bearingLimit:F4}", "in");

            SingleColumnResultsUiHelper.AddGridSection(_dgvScBearing, "Thickness & Compactness Verification");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScBearing, "Critical Section Projection", "m", $"{mCritical:F4}", "in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScBearing, "Strip Plastic Moment", "M_plu", $"{mPlu:F4}", "kip-in/in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScBearing, "Provided Base Plate Thickness", "t", $"{_entity.T:F4}", "in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScBearing, "Required Base Plate Thickness", "t_req", $"{treq:F4}",
                thicknessPass ? "in — PASS" : "in — FAIL",
                thicknessPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvScBearing, "Compactness Ratio (N / t)", "N / t", $"{compactness:F4}",
                compactnessPass ? "PASS (≤ 11.22)" : "FAIL (> 11.22)",
                compactnessPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);

            // --- Tab 4: Complete Bolt Coordinates Table ---
            _dgvScBolts.Rows.Clear();
            var boltEq = new FoundationEquations.AnchorBoltEquations();
            int totalBolts = _entity.Nb ?? (_entity.N * _entity.Nh);
            if (totalBolts <= 0) totalBolts = _entity.Nh;
            double rb = _entity.Rb ?? (_entity.Ro + _entity.Ri) / 2.0;
            double startAngle = _entity.A ?? 0;
            double step = totalBolts > 0 ? 360.0 / totalBolts : (_entity.Nh > 1 ? _entity.Theta / (_entity.Nh - 1) : 0);

            for (int i = 0; i < totalBolts; i++)
            {
                double angle = startAngle + (i * step);
                double bx = boltEq.BoltXCoordinate(rb, angle);
                double by = boltEq.BoltYCoordinate(rb, angle);
                _dgvScBolts.Rows.Add($"Bolt {i + 1}", $"{angle:F2}°", $"{bx:F3}", $"{by:F3}", GetBoltLocationDescription(angle));
            }

            ClearAllScSelections();
        }

        private void DisplayMultiColumnCalculatedData()
        {
            if (_entity == null) return;

            var eq = new FoundationEquations.MultiColumnBasePlateEquations();

            // Fetch Anchor Bolt for Pedestal Size and Number of Pedestals
            AppState.Load();
            var anchorBolt = _context.AnchorBoltEntity.FirstOrDefault();
            int totalLegs = AppState.NoOfColumns > 1 ? AppState.NoOfColumns : ((anchorBolt != null && anchorBolt.Ns > 0) ? anchorBolt.Ns.Value : 4);

            double p = 39.0;
            double l = 39.0;
            if (anchorBolt != null && anchorBolt.PedestalSize > 0)
            {
                p = anchorBolt.PedestalSize.Value;
                l = (anchorBolt.PedestalLength.HasValue && anchorBolt.PedestalLength.Value > 0)
                    ? anchorBolt.PedestalLength.Value
                    : anchorBolt.PedestalSize.Value;
            }

            double d_o = _entity.Ro > 0 ? _entity.Ro : 30.0;
            double dpip = _entity.Dbp > 0 ? _entity.Dbp : 20.04;
            double t = _entity.T > 0 ? _entity.T : 1.50;
            double fy = _entity.Fy > 0 ? _entity.Fy : 36.0;
            double fcPrimePsi = _entity.Fc_prime > 0 ? _entity.Fc_prime : 4000.0;
            double fcPrimeKsi = fcPrimePsi > 100 ? fcPrimePsi / 1000.0 : fcPrimePsi;
            double totalMuKipFt = _entity.OverturningMoment ?? 0;
            double totalPuKips = _entity.Pu ?? 0;

            // Calculations (100% preserved)
            double a1 = eq.BasePlateArea(d_o);
            double a2 = eq.PedestalArea(p, l);
            double fp = eq.MaximumBearingStress(fcPrimeKsi, a2, a1, 0.65);
            double fpLimit = eq.BearingStressLimit(fcPrimeKsi, 0.65);
            double pn = eq.BearingCapacity(fp, a1);

            double muPedFt = eq.FactoredMomentPerPedestal(totalMuKipFt, totalLegs);
            double muPedIn = eq.ConvertMomentToKipIn(muPedFt);
            double puPed = totalLegs > 0 ? Math.Round(totalPuKips / totalLegs, 2) : totalPuKips;
            double puComp = eq.AppliedLoadPerCompressionPedestal(totalPuKips, totalLegs);
            double eVal = eq.EquivalentEccentricity(muPedIn, puPed);
            double nLimit = eq.BearingConditionLimit(d_o);

            double colArea = eq.ColumnBearingArea(dpip);
            double qVal = eq.BearingPressure(puPed, colArea);
            double mVal = eq.PlateProjection(d_o, dpip);
            double mplu = eq.StripPlasticMoment(qVal, mVal);
            double treq = eq.RequiredThickness(mplu, fy, 0.90);

            // Weights
            double volPerPlate = a1 * t; // cu. in.
            double weightPerPlate = (volPerPlate / 1728.0) * 0.490; // kips
            double totalWeight = weightPerPlate * totalLegs;

            // Pass/Fail checks (100% preserved)
            bool capacityPass = pn >= puComp;
            bool thicknessPass = t >= treq;
            bool bearingPass = fp <= fpLimit;
            bool fullBearing = eVal <= nLimit;
            bool allPass = capacityPass && thicknessPass && bearingPass;

            // Save results back to entity (100% preserved)
            _entity.Fp = fp;
            _entity.Phi_Pp = eVal;
            _entity.BearingUtilization = fp / (fpLimit > 0 ? fpLimit : 1.0);
            _entity.L = mVal;
            _entity.Mu = mplu;
            _entity.T_req = treq;
            _entity.ThicknessUtilization = qVal;
            _context.SaveChanges();

            // --- Populate Pinned Top Summary Banner ---
            _lblMcStatusVal.Text = allPass ? "PASS — ALL CHECKS OK" : "CHECK REQUIRED";
            _lblMcStatusSub.Text = $"{totalLegs} Legs | Fy = {fy:F0} ksi | f'c = {fcPrimeKsi:F1} ksi";
            SingleColumnResultsUiHelper.ApplyCardTone(_mcCardStatus, _lblMcStatusVal,
                allPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);

            _lblMcCapVal.Text = $"{pn:N1} vs {puComp:N1} k";
            _lblMcCapSub.Text = capacityPass ? "Bearing Capacity PASS" : "Bearing Capacity FAIL";
            SingleColumnResultsUiHelper.ApplyCardTone(_mcCardCap, _lblMcCapVal,
                capacityPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);

            _lblMcThickVal.Text = $"{t:F2}\" vs {treq:F3}\" ({(thicknessPass ? "PASS" : "FAIL")})";
            _lblMcThickSub.Text = "Provided t vs Required tp";
            SingleColumnResultsUiHelper.ApplyCardTone(_mcCardThick, _lblMcThickVal,
                thicknessPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);

            _lblMcStressVal.Text = $"{fp:F3} vs {fpLimit:F3} ksi";
            _lblMcStressSub.Text = bearingPass ? "Bearing Stress Limit PASS" : "Bearing Stress Limit FAIL";
            SingleColumnResultsUiHelper.ApplyCardTone(_mcCardStress, _lblMcStressVal,
                bearingPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);

            // --- Tab 1: Summary & Governing Checks ---
            _dgvMcSummary.Rows.Clear();
            SingleColumnResultsUiHelper.AddGridSection(_dgvMcSummary, "Governing Base Plate Design Checks");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Bearing Capacity Check", "Pn ≥ Pu,comp",
                $"{pn:F2} vs {puComp:F2} kip", capacityPass ? "PASS" : "FAIL",
                capacityPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Base Plate Thickness Check", "t ≥ tp",
                $"{t:F4} in vs {treq:F4} in", thicknessPass ? "PASS" : "FAIL",
                thicknessPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Bearing Stress Limit Check", "Fp ≤ Fp,limit",
                $"{fp:F4} vs {fpLimit:F4} ksi", bearingPass ? "PASS" : "FAIL",
                bearingPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Bearing Eccentricity Condition", "e vs N / 6",
                $"e = {eVal:F2} in vs N/6 = {nLimit:F4} in", fullBearing ? "FULL BEARING" : "PARTIAL BEARING",
                fullBearing ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Warn);

            SingleColumnResultsUiHelper.AddGridSection(_dgvMcSummary, "Key Multi-Leg Plate Summary");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Number of Legs", "N_legs", $"{totalLegs}", "legs");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Base Plate Area", "A1", $"{a1:F2}", "in²");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Pedestal Area", "A2", $"{a2:F2}", "in²");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Weight per Plate", "W_plate", $"{weightPerPlate:F4}", "kip");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Total Weight (All Legs)", "W_total", $"{totalWeight:F4}", "kip");

            // --- Tab 2: Geometry & Weights ---
            _dgvMcGeom.Rows.Clear();
            SingleColumnResultsUiHelper.AddGridSection(_dgvMcGeom, "Plate & Pedestal Geometry");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcGeom, "Base Plate Area", "A1", $"{a1:F2}", "in²");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcGeom, "Pedestal Area", "A2", $"{a2:F2}", "in²");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcGeom, "Cantilever Projection", "m", $"{mVal:F4}", "in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcGeom, "Bearing Condition Limit", "N / 6", $"{nLimit:F4}", "in");

            SingleColumnResultsUiHelper.AddGridSection(_dgvMcGeom, "Plate Volume & Weights");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcGeom, "Plate Volume (per Plate)", "V", $"{volPerPlate:F2}", "in³");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcGeom, "Weight per Plate", "W_plate", $"{weightPerPlate:F4}", "kip");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcGeom, "Total Weight (All Legs)", "W_total", $"{totalWeight:F4}", "kip");

            // --- Tab 3: Bearing & Thickness ---
            _dgvMcBearing.Rows.Clear();
            SingleColumnResultsUiHelper.AddGridSection(_dgvMcBearing, "Per-Pedestal Loads & Eccentricity");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcBearing, "Factored Moment per Pedestal (kip-ft)", "Mu,ped", $"{muPedFt:F2}", "kip-ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcBearing, "Factored Moment per Pedestal (kip-in)", "Mu,ped", $"{muPedIn:F2}", "kip-in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcBearing, "Applied Load per Pedestal", "Pu,ped", $"{puPed:F2}", "kip");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcBearing, "Compression Pedestal Load", "Pu,comp", $"{puComp:F2}", "kip");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcBearing, "Equivalent Eccentricity", "e", $"{eVal:F2}", "in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcBearing, "Bearing Pressure", "q", $"{qVal:F4}", "ksi");

            SingleColumnResultsUiHelper.AddGridSection(_dgvMcBearing, "Bearing Capacity & Required Plate Thickness");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcBearing, "Bearing Capacity", "Pn", $"{pn:F2}",
                capacityPass ? "kip — PASS" : "kip — FAIL",
                capacityPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcBearing, "Bearing Stress", "Fp", $"{fp:F4}", "ksi");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcBearing, "Bearing Stress Limit", "Fp,limit", $"{fpLimit:F4}",
                bearingPass ? "ksi — PASS" : "ksi — FAIL",
                bearingPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcBearing, "Strip Plastic Moment", "Mplu", $"{mplu:F4}", "kip-in/in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcBearing, "Provided Plate Thickness", "t", $"{t:F4}", "in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcBearing, "Required Plate Thickness", "tp", $"{treq:F4}",
                thicknessPass ? "in — PASS" : "in — FAIL",
                thicknessPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);

            ClearAllMcSelections();
        }

        private void PopulateBoltDropdown()
        {
            if (_entity == null) return;

            comboBoxBoltSelect.Items.Clear();
            int totalBolts = _entity.Nb ?? (_entity.N * _entity.Nh);
            if (totalBolts <= 0) totalBolts = _entity.Nh;

            for (int i = 1; i <= totalBolts; i++)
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
            if (_entity == null) return;

            int boltIndexInSegment = comboBoxBoltSelect.SelectedIndex;
            var boltEq = new FoundationEquations.AnchorBoltEquations();
            
            double rb = _entity.Rb ?? (_entity.Ro + _entity.Ri) / 2.0;
            double startAngle = _entity.A ?? 0;
            
            // If there's only 1 bolt, it's at startAngle. 
            // If multiple, they are spaced across Theta.
            double totalBolts = _entity.Nb ?? (_entity.N * _entity.Nh);
            double step = totalBolts > 0 ? 360.0 / totalBolts : (_entity.Nh > 1 ? _entity.Theta / (_entity.Nh - 1) : 0);
            double angle = startAngle + (boltIndexInSegment * step);

            double x = boltEq.BoltXCoordinate(rb, angle);
            double y = boltEq.BoltYCoordinate(rb, angle);

            textBoxAngleDetail.Text = angle.ToString("F2");
            textBoxXCoordDetail.Text = x.ToString("F2");
            textBoxYCoordDetail.Text = y.ToString("F2");
            textBoxLocationDetail.Text = GetBoltLocationDescription(angle);
        }

        private string GetBoltLocationDescription(double angle)
        {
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
    }
}

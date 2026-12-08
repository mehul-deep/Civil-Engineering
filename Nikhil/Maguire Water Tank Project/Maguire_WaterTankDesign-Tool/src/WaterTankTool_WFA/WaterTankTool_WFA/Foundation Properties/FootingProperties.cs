using System;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using WaterTankTool_WFA.Entity;
using WaterTankTool_WFA.Services;
using WaterTankTool_WFA.Solver_Equation;

namespace WaterTankTool_WFA.Foundation_Properties
{
    public class FootingProperties : Form
    {
        private readonly WaterTankDbContext _context;
        private readonly FootingEquations _eq;

        // Multi-Leg Tabbed UI Controls (UI presentation only — zero calculation changes)
        private Panel _mcCardStatus = null!, _mcCardSoil = null!, _mcCardShear = null!, _mcCardFlex = null!;
        private Label _lblMcStatusVal = null!, _lblMcStatusSub = null!;
        private Label _lblMcSoilVal = null!, _lblMcSoilSub = null!;
        private Label _lblMcShearVal = null!, _lblMcShearSub = null!;
        private Label _lblMcFlexVal = null!, _lblMcFlexSub = null!;
        private TabControl _mcTabControl = null!;
        private DataGridView _dgvMcSummary = null!, _dgvMcLoadsSoil = null!, _dgvMcShear = null!, _dgvMcFlexDowels = null!;

        public FootingProperties()
        {
            AppState.Load();
            _context = WaterTankDbContext.GetInstance();
            _eq = new FootingEquations();

            if (AppState.CurrentTankType == TankType.MultiColumn)
            {
                SetupUI();
                LoadAndCalculate();
            }
            else
            {
                SetupSingleColumnUI();
                LoadAndCalculateSingleColumn();
            }

            ModernInputFormTheme.Attach(
                this,
                AppState.CurrentTankType == TankType.MultiColumn
                    ? "Multi-Leg Spread Footing Results"
                    : "Single-Leg Annular Footing Results",
                AppState.CurrentTankType == TankType.MultiColumn
                    ? "ACI 318-19 soil bearing, punching shear, one-way shear & flexure checks"
                    : "ACI 318-19 annular footing bearing, radial flexure, shear & minimum steel checks",
                InputFormCategory.Results);
        }

        private void SetupUI()
        {
            this.Text = "Multi-Leg Footing Properties";
            this.Size = new Size(1050, 640);
            this.MinimumSize = new Size(940, 550);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = true;
            this.BackColor = Color.White;
            this.Font = new Font("Segoe UI", 9F, FontStyle.Regular);

            var banner = SingleColumnResultsUiHelper.CreateSummaryBanner(
                "OVERALL STATUS", "SOIL & SLIDING", "SHEAR D/C (2-WAY / 1-WAY)", "FLEXURE & BEARING D/C");
            _mcCardStatus = banner.card1; _lblMcStatusVal = banner.val1; _lblMcStatusSub = banner.sub1;
            _mcCardSoil = banner.card2; _lblMcSoilVal = banner.val2; _lblMcSoilSub = banner.sub2;
            _mcCardShear = banner.card3; _lblMcShearVal = banner.val3; _lblMcShearSub = banner.sub3;
            _mcCardFlex = banner.card4; _lblMcFlexVal = banner.val4; _lblMcFlexSub = banner.sub4;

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

            TabPage tabLoads = new TabPage("Loads, Bearing & Sliding") { BackColor = Color.White, Padding = new Padding(6) };
            _dgvMcLoadsSoil = SingleColumnResultsUiHelper.CreateEngineeringGrid();
            tabLoads.Controls.Add(_dgvMcLoadsSoil);
            _mcTabControl.TabPages.Add(tabLoads);

            TabPage tabShear = new TabPage("Punching & One-Way Shear") { BackColor = Color.White, Padding = new Padding(6) };
            _dgvMcShear = SingleColumnResultsUiHelper.CreateEngineeringGrid();
            tabShear.Controls.Add(_dgvMcShear);
            _mcTabControl.TabPages.Add(tabShear);

            TabPage tabFlex = new TabPage("Flexure, Bearing & Dowels") { BackColor = Color.White, Padding = new Padding(6) };
            _dgvMcFlexDowels = SingleColumnResultsUiHelper.CreateEngineeringGrid();
            tabFlex.Controls.Add(_dgvMcFlexDowels);
            _mcTabControl.TabPages.Add(tabFlex);

            _mcTabControl.SelectedIndexChanged += (s, e) => ClearAllMcSelections();

            pnlTabHost.Controls.Add(_mcTabControl);
            this.Controls.Add(pnlTabHost);
            this.Controls.Add(banner.banner);
        }

        private void ClearAllMcSelections()
        {
            _dgvMcSummary?.ClearSelection();
            _dgvMcLoadsSoil?.ClearSelection();
            _dgvMcShear?.ClearSelection();
            _dgvMcFlexDowels?.ClearSelection();
        }

        private void LoadAndCalculate()
        {
            AppState.Load();
            var entity = _context.FootingEntity?.FirstOrDefault();
            var ringWall = _context.RingWallEntity?.FirstOrDefault();
            var anchorBolt = _context.AnchorBoltEntity?.FirstOrDefault();
            var basePlate = _context.BasePlateEntity?.FirstOrDefault();
            var loadService = new LoadService();
            var (puGov, muGov, vuGov) = loadService.GetGoverningLoads();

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

            // Pedestal geometry & material
            double B_ped = (ringWall?.PedestalSizeB.HasValue == true && ringWall.PedestalSizeB.Value > 0)
                ? ringWall.PedestalSizeB.Value
                : ((anchorBolt?.PedestalSize.HasValue == true && anchorBolt.PedestalSize.Value > 0) ? anchorBolt.PedestalSize.Value : 39.0);
            double L_ped = (ringWall?.PedestalSizeL.HasValue == true && ringWall.PedestalSizeL.Value > 0)
                ? ringWall.PedestalSizeL.Value
                : ((anchorBolt?.PedestalLength.HasValue == true && anchorBolt.PedestalLength.Value > 0) ? anchorBolt.PedestalLength.Value : B_ped);

            double Hp = (entity?.PedestalHeightHp.HasValue == true && entity.PedestalHeightHp.Value > 0)
                ? entity.PedestalHeightHp.Value
                : ((ringWall?.Hp.HasValue == true && ringWall.Hp.Value > 0) ? ringWall.Hp.Value : 5.5);

            double gammaC = (ringWall?.GammaC.HasValue == true && ringWall.GammaC.Value > 0) ? ringWall.GammaC.Value : 150.0;
            double fcPrime = (entity?.FcPrime.HasValue == true && entity.FcPrime.Value > 0)
                ? entity.FcPrime.Value
                : ((ringWall?.FcPrime.HasValue == true && ringWall.FcPrime.Value > 0) ? ringWall.FcPrime.Value : 4.0);
            double fy = (entity?.Fy.HasValue == true && entity.Fy.Value > 0)
                ? entity.Fy.Value
                : ((ringWall?.Fy.HasValue == true && ringWall.Fy.Value > 0) ? ringWall.Fy.Value : 60.0);
            double alphaS = (entity?.AlphaS.HasValue == true && entity.AlphaS.Value > 0) ? entity.AlphaS.Value : 40.0;

            // Footing inputs
            double B_footing = (entity?.FootingSizeB.HasValue == true && entity.FootingSizeB.Value > 0) ? entity.FootingSizeB.Value : 13.5;
            double L_footing = (entity?.FootingSizeL.HasValue == true && entity.FootingSizeL.Value > 0) ? entity.FootingSizeL.Value : 13.5;
            double h_footing = (entity?.FootingThickness.HasValue == true && entity.FootingThickness.Value > 0) ? entity.FootingThickness.Value : 30.0;
            double cover = (entity?.ConcreteCover.HasValue == true && entity.ConcreteCover.Value > 0) ? entity.ConcreteCover.Value : 3.0;
            double qAllow = (entity?.Qallow.HasValue == true && entity.Qallow.Value > 0) ? entity.Qallow.Value : 3.0;
            double muFriction = (entity?.FrictionCoeff.HasValue == true && entity.FrictionCoeff.Value > 0) ? entity.FrictionCoeff.Value : 0.50;
            double bottomAs = (entity?.BottomRebarArea.HasValue == true && entity.BottomRebarArea.Value > 0) ? entity.BottomRebarArea.Value : 0.677;
            double db = (entity?.RebarDiameter.HasValue == true && entity.RebarDiameter.Value > 0) ? entity.RebarDiameter.Value : 1.0;

            double autoDowelAs = (ringWall?.PedestalAsProv.HasValue == true && ringWall.PedestalAsProv.Value > 0) ? ringWall.PedestalAsProv.Value : 7.92;
            double dowelAs = (entity?.TopRebarArea.HasValue == true && entity.TopRebarArea.Value > 0) ? entity.TopRebarArea.Value : autoDowelAs;
            double db_dowel = (entity?.DowelDiameter.HasValue == true && entity.DowelDiameter.Value > 0) ? entity.DowelDiameter.Value : 0.75;

            // Step 1: Footing Load (Pc = P_leg + 1.2 * W_p)
            double pLeg = _eq.FootingGravityLoad(puTotal, numLegs);
            double pedWeight = _eq.PedestalSelfWeight(B_ped, L_ped, Hp, gammaC);
            double pedWeightFactored = 1.2 * pedWeight;
            double pFootingDesign = _eq.FootingDesignLoad(pLeg, pedWeightFactored);

            // Step 2 & 3: Preliminary Footing Size & Soil Bearing Check
            double areaReq = _eq.RequiredFootingArea(pFootingDesign, qAllow);
            double areaProv = B_footing * L_footing;
            double qApplied = _eq.AppliedSoilPressure(pFootingDesign, areaProv);

            // Sliding Check
            double vLeg = vuTotal / numLegs;
            double fsSliding = _eq.SlidingFactorOfSafety(muFriction, pFootingDesign, vLeg);

            // Step 4 & 5: Effective Depth & Two-Way Punching Shear
            double d = _eq.EffectiveDepth(h_footing, cover, db);
            double b_o = _eq.CriticalPunchingPerimeter(B_ped, L_ped, d);
            double a_o = _eq.AreaInsideCriticalPerimeter(B_ped, L_ped, d);
            double pSoilInside = qApplied * a_o;
            double v_u_punch = _eq.FactoredPunchingShear(pFootingDesign, qApplied, a_o);
            double phi_v_c_force = _eq.DesignPunchingShearCapacity(fcPrime * 1000.0, B_ped, L_ped, b_o, d, alphaS);
            double punchingUtilization = _eq.DemandCapacityRatio(v_u_punch, phi_v_c_force);

            // Step 7: One-Way Shear (per 1-ft-wide strip)
            double m = _eq.GoverningCantileverProjection(B_footing, L_footing, B_ped, L_ped);
            double v_u_oneway = _eq.OneWayShearForcePerFt(qApplied, m, d);
            double phi_v_c_oneway = _eq.DesignOneWayShearCapacityPerFt(fcPrime * 1000.0, d);
            double oneWayUtilization = _eq.DemandCapacityRatio(v_u_oneway, phi_v_c_oneway);

            // Step 8: Flexure and Reinforcement (per 1-ft-wide strip)
            double mu_flexure_ft = _eq.FlexureMomentPerFt(qApplied, m); // kip-ft/ft
            double mu_flexure_in = mu_flexure_ft * 12.0; // kip-in/ft
            double as_req = _eq.RequiredFlexuralSteelPerFt(mu_flexure_in, fcPrime, fy, d);
            double as_min = _eq.MinimumReinforcementPerFt(h_footing);
            double as_design = Math.Max(as_req, as_min);
            double flexureAsDC = _eq.DemandCapacityRatio(as_design, bottomAs);

            double phi_mn_in = _eq.DesignFlexuralCapacityKipInPerFt(bottomAs, fcPrime, fy, d);
            double flexureMomentDC = _eq.DemandCapacityRatio(mu_flexure_in, phi_mn_in);

            // Step 9: Pedestal/Footing Bearing
            double n1_bearing = _eq.PedestalBearingCapacity(fcPrime, B_ped, L_ped);
            double pedBearingDC = _eq.DemandCapacityRatio(pFootingDesign, n1_bearing);

            // Step 10: Dowel Reinforcement
            double as_dowel_min = _eq.DowelMinimumArea(B_ped, L_ped);
            double dowelDC = _eq.DemandCapacityRatio(as_dowel_min, dowelAs);

            // Step 11: Compression Development Length
            double ldc = _eq.DevelopmentLength(fy * 1000.0, fcPrime * 1000.0, db_dowel);

            // Exact same pass/fail criteria
            double soilDC = _eq.DemandCapacityRatio(qApplied, qAllow);
            bool soilPass = soilDC <= 1.0;
            bool slidePass = fsSliding >= 1.5;
            bool punchPass = punchingUtilization <= 1.0;
            bool oneWayPass = oneWayUtilization <= 1.0;
            bool flexAsPass = flexureAsDC <= 1.0;
            bool flexMomPass = flexureMomentDC <= 1.0;
            bool pedBearPass = pedBearingDC <= 1.0;
            bool dowelPass = dowelDC <= 1.0;
            bool allPass = soilPass && slidePass && punchPass && oneWayPass && flexAsPass && flexMomPass && pedBearPass && dowelPass;

            // --- Populate Pinned Top Summary Banner ---
            _lblMcStatusVal.Text = allPass ? "PASS — ALL CHECKS OK" : "CHECK REQUIRED";
            _lblMcStatusSub.Text = $"{numLegs} Legs | {B_footing:0.##}' × {L_footing:0.##}' × {h_footing:0.#}\"";
            SingleColumnResultsUiHelper.ApplyCardTone(_mcCardStatus, _lblMcStatusVal,
                allPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);

            bool soilSlidePass = soilPass && slidePass;
            _lblMcSoilVal.Text = $"D/C {soilDC:F3} | FS {fsSliding:F2}";
            _lblMcSoilSub.Text = soilSlidePass ? "Soil Bearing & Sliding PASS" : "Check Bearing / Sliding";
            SingleColumnResultsUiHelper.ApplyCardTone(_mcCardSoil, _lblMcSoilVal,
                soilSlidePass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);

            bool shearBothPass = punchPass && oneWayPass;
            _lblMcShearVal.Text = $"{punchingUtilization:F3} | {oneWayUtilization:F3}";
            _lblMcShearSub.Text = shearBothPass ? "Punching & 1-Way Shear PASS" : "Check Shear Capacity";
            SingleColumnResultsUiHelper.ApplyCardTone(_mcCardShear, _lblMcShearVal,
                shearBothPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);

            bool flexBearPass = flexAsPass && flexMomPass && pedBearPass && dowelPass;
            _lblMcFlexVal.Text = $"Flx {flexureMomentDC:F3} | Brg {pedBearingDC:F3}";
            _lblMcFlexSub.Text = flexBearPass ? "Flexure, Bearing & Dowels PASS" : "Check Flexure / Bearing";
            SingleColumnResultsUiHelper.ApplyCardTone(_mcCardFlex, _lblMcFlexVal,
                flexBearPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);

            // --- Tab 1: Summary & Governing Checks ---
            _dgvMcSummary.Rows.Clear();
            SingleColumnResultsUiHelper.AddGridSection(_dgvMcSummary, "Governing Footing Design Checks");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Soil Bearing Capacity", "q_u / q_allow ≤ 1.0",
                $"{qApplied:F3} vs {qAllow:F2} ksf (D/C = {soilDC:F4})", soilPass ? "PASS" : "FAIL",
                soilPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Sliding Factor of Safety", "FS ≥ 1.50",
                $"FS = {fsSliding:F2} vs 1.50", slidePass ? "PASS" : "FAIL",
                slidePass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Two-Way Punching Shear", "Vu / φVc ≤ 1.0",
                $"{v_u_punch:F2} vs {phi_v_c_force:F1} kip (D/C = {punchingUtilization:F4})", punchPass ? "PASS" : "FAIL",
                punchPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "One-Way Beam Shear", "Vu / φVc ≤ 1.0",
                $"{v_u_oneway:F3} vs {phi_v_c_oneway:F2} kip/ft (D/C = {oneWayUtilization:F4})", oneWayPass ? "PASS" : "FAIL",
                oneWayPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Flexural Steel Reinforcement", "As,des / As,prov ≤ 1.0",
                $"{as_design:F3} vs {bottomAs:F3} in²/ft (D/C = {flexureAsDC:F4})", flexAsPass ? "PASS" : "FAIL",
                flexAsPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Flexural Moment Capacity", "Mu / φMn ≤ 1.0",
                $"{mu_flexure_in:F2} vs {phi_mn_in:F1} kip-in/ft (D/C = {flexureMomentDC:F4})", flexMomPass ? "PASS" : "FAIL",
                flexMomPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Pedestal-to-Footing Bearing", "Pc / N1 ≤ 1.0",
                $"{pFootingDesign:F2} vs {n1_bearing:F1} kip (D/C = {pedBearingDC:F4})", pedBearPass ? "PASS" : "FAIL",
                pedBearPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Dowel Reinforcement Area", "As,min / As,prov ≤ 1.0",
                $"{as_dowel_min:F3} vs {dowelAs:F2} in² (D/C = {dowelDC:F4})", dowelPass ? "PASS" : "FAIL",
                dowelPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);

            SingleColumnResultsUiHelper.AddGridSection(_dgvMcSummary, "Footing Geometry Summary");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Number of Legs", "N_legs", $"{numLegs}", "legs");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Design Footing Load", "Pc", $"{pFootingDesign:F2}", "kip");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Provided Footing Area", "Af", $"{areaProv:F2}", "ft²");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Effective Depth", "d", $"{d:F2}", "in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcSummary, "Compression Development Length", "ldc", $"{ldc:F2}", "in");

            // --- Tab 2: Loads, Bearing & Sliding ---
            _dgvMcLoadsSoil.Rows.Clear();
            SingleColumnResultsUiHelper.AddGridSection(_dgvMcLoadsSoil, "Footing Gravity Loads");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcLoadsSoil, "Number of Legs", "N_legs", $"{numLegs}", "legs");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcLoadsSoil, "Total Factored Axial Load", "Pu", $"{puTotal:F2}", "kip");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcLoadsSoil, "Gravity Load per Leg", "P_leg", $"{pLeg:F2}", "kip");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcLoadsSoil, "Factored Pedestal Self-Weight", "1.2 W_p", $"{pedWeightFactored:F2}", "kip");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcLoadsSoil, "Design Footing Load", "Pc", $"{pFootingDesign:F2}", "kip");

            SingleColumnResultsUiHelper.AddGridSection(_dgvMcLoadsSoil, "Soil Bearing & Sliding Stability");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcLoadsSoil, "Required Footing Area", "A_req", $"{areaReq:F2}", "ft²");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcLoadsSoil, "Provided Footing Area", "Af", $"{areaProv:F2}", "ft²");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcLoadsSoil, "Applied Soil Pressure", "q_u", $"{qApplied:F3}", "ksf");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcLoadsSoil, "Allowable Soil Pressure", "q_allow", $"{qAllow:F2}", "ksf");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcLoadsSoil, "Soil Bearing D/C Ratio", "q_u / q_allow", $"{soilDC:F4}",
                soilPass ? "PASS" : "FAIL",
                soilPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcLoadsSoil, "Horizontal Shear per Leg", "V_leg", $"{vLeg:F2}", "kip");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcLoadsSoil, "Sliding Factor of Safety", "FS_slide", $"{fsSliding:F2}",
                slidePass ? "≥ 1.50 — PASS" : "< 1.50 — FAIL",
                slidePass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);

            // --- Tab 3: Punching & One-Way Shear ---
            _dgvMcShear.Rows.Clear();
            SingleColumnResultsUiHelper.AddGridSection(_dgvMcShear, "Two-Way Punching Shear");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcShear, "Effective Depth", "d", $"{d:F2}", "in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcShear, "Critical Punching Perimeter", "bo", $"{b_o:F2}", "in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcShear, "Area Inside Critical Perimeter", "Ao", $"{a_o:F2}", "ft²");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcShear, "Soil Reaction Inside Perimeter", "P_soil", $"{pSoilInside:F2}", "kip");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcShear, "Punching Shear Demand", "Vu", $"{v_u_punch:F2}", "kip");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcShear, "Punching Shear Capacity", "φVc", $"{phi_v_c_force:F1}", "kip");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcShear, "Punching Shear D/C Ratio", "Vu / φVc", $"{punchingUtilization:F4}",
                punchPass ? "PASS" : "FAIL",
                punchPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);

            SingleColumnResultsUiHelper.AddGridSection(_dgvMcShear, "One-Way Shear (1-ft Strip)");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcShear, "Governing Cantilever Projection", "l", $"{m:F3}", "ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcShear, "One-Way Shear Demand", "Vu", $"{v_u_oneway:F3}", "kip/ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcShear, "One-Way Shear Capacity", "φVc", $"{phi_v_c_oneway:F2}", "kip/ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcShear, "One-Way Shear D/C Ratio", "Vu / φVc", $"{oneWayUtilization:F4}",
                oneWayPass ? "PASS" : "FAIL",
                oneWayPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);

            // --- Tab 4: Flexure, Bearing & Dowels ---
            _dgvMcFlexDowels.Rows.Clear();
            SingleColumnResultsUiHelper.AddGridSection(_dgvMcFlexDowels, "Flexural Design & Reinforcement (1-ft Strip)");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcFlexDowels, "Factored Flexural Moment (kip-ft/ft)", "Mu", $"{mu_flexure_ft:F2}", "kip-ft/ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcFlexDowels, "Factored Flexural Moment (kip-in/ft)", "Mu", $"{mu_flexure_in:F2}", "kip-in/ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcFlexDowels, "Required Flexural Steel", "As,req", $"{as_req:F3}", "in²/ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcFlexDowels, "Minimum Flexural Steel", "As,min", $"{as_min:F3}", "in²/ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcFlexDowels, "Provided Bottom Rebar Area", "As,prov", $"{bottomAs:F3}", "in²/ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcFlexDowels, "Flexural Steel D/C Ratio", "As,des / As,prov", $"{flexureAsDC:F4}",
                flexAsPass ? "PASS" : "FAIL",
                flexAsPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcFlexDowels, "Design Flexural Capacity", "φMn", $"{phi_mn_in:F1}", "kip-in/ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcFlexDowels, "Flexural Moment D/C Ratio", "Mu / φMn", $"{flexureMomentDC:F4}",
                flexMomPass ? "PASS" : "FAIL",
                flexMomPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);

            SingleColumnResultsUiHelper.AddGridSection(_dgvMcFlexDowels, "Pedestal Bearing, Dowels & Development Length");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcFlexDowels, "Pedestal Bearing Capacity", "N1", $"{n1_bearing:F1}", "kip");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcFlexDowels, "Pedestal Bearing D/C Ratio", "Pc / N1", $"{pedBearingDC:F4}",
                pedBearPass ? "PASS" : "FAIL",
                pedBearPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcFlexDowels, "Minimum Dowel Area", "As,dowel,min", $"{as_dowel_min:F3}", "in²");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcFlexDowels, "Provided Dowel Area", "As,dowel", $"{dowelAs:F2}", "in²");
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcFlexDowels, "Dowel Steel D/C Ratio", "As,min / As,prov", $"{dowelDC:F4}",
                dowelPass ? "PASS" : "FAIL",
                dowelPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvMcFlexDowels, "Compression Development Length", "ldc", $"{ldc:F2}", "in");

            ClearAllMcSelections();
        }

        // =========================================================================
        // SINGLE-LEG ANNULAR RING-WALL FOOTING RESULTS UI (footingsingleleg.pdf)
        // Pinned Summary Banner + Tabbed 4-Column Engineering Tables
        // =========================================================================
        private Panel _scCardStatus = null!, _scCardFlex = null!, _scCardShear = null!, _scCardMinReinf = null!;
        private Label _lblScStatusVal = null!, _lblScStatusSub = null!;
        private Label _lblScFlexVal = null!, _lblScFlexSub = null!;
        private Label _lblScShearVal = null!, _lblScShearSub = null!;
        private Label _lblScMinReinfVal = null!, _lblScMinReinfSub = null!;
        private TabControl _scTabControl = null!;
        private DataGridView _dgvScSummary = null!, _dgvScGeomSoil = null!, _dgvScFlex = null!, _dgvScShear = null!, _dgvScMinReinf = null!;

        private void SetupSingleColumnUI()
        {
            this.Text = "Footing Properties";
            this.Size = new Size(1050, 640);
            this.MinimumSize = new Size(940, 550);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = true;
            this.BackColor = Color.White;
            this.Font = new Font("Segoe UI", 9F, FontStyle.Regular);

            var banner = SingleColumnResultsUiHelper.CreateSummaryBanner(
                "OVERALL STATUS", "RADIAL FLEXURE DCR", "SHEAR DCR (1-WAY / 2-WAY)", "ACI MIN. REINFORCEMENT");
            _scCardStatus = banner.card1; _lblScStatusVal = banner.val1; _lblScStatusSub = banner.sub1;
            _scCardFlex = banner.card2; _lblScFlexVal = banner.val2; _lblScFlexSub = banner.sub2;
            _scCardShear = banner.card3; _lblScShearVal = banner.val3; _lblScShearSub = banner.sub3;
            _scCardMinReinf = banner.card4; _lblScMinReinfVal = banner.val4; _lblScMinReinfSub = banner.sub4;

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

            TabPage tabGeom = new TabPage("Geometry & Soil") { BackColor = Color.White, Padding = new Padding(6) };
            _dgvScGeomSoil = SingleColumnResultsUiHelper.CreateEngineeringGrid();
            tabGeom.Controls.Add(_dgvScGeomSoil);
            _scTabControl.TabPages.Add(tabGeom);

            TabPage tabFlex = new TabPage("Depth & Flexure") { BackColor = Color.White, Padding = new Padding(6) };
            _dgvScFlex = SingleColumnResultsUiHelper.CreateEngineeringGrid();
            tabFlex.Controls.Add(_dgvScFlex);
            _scTabControl.TabPages.Add(tabFlex);

            TabPage tabShear = new TabPage("One-Way & Two-Way Shear") { BackColor = Color.White, Padding = new Padding(6) };
            _dgvScShear = SingleColumnResultsUiHelper.CreateEngineeringGrid();
            tabShear.Controls.Add(_dgvScShear);
            _scTabControl.TabPages.Add(tabShear);

            TabPage tabMin = new TabPage("Min. Reinforcement") { BackColor = Color.White, Padding = new Padding(6) };
            _dgvScMinReinf = SingleColumnResultsUiHelper.CreateEngineeringGrid();
            tabMin.Controls.Add(_dgvScMinReinf);
            _scTabControl.TabPages.Add(tabMin);

            _scTabControl.SelectedIndexChanged += (s, e) => ClearAllScSelections();

            pnlTabHost.Controls.Add(_scTabControl);
            this.Controls.Add(pnlTabHost);
            this.Controls.Add(banner.banner);
        }

        private void ClearAllScSelections()
        {
            _dgvScSummary?.ClearSelection();
            _dgvScGeomSoil?.ClearSelection();
            _dgvScFlex?.ClearSelection();
            _dgvScShear?.ClearSelection();
            _dgvScMinReinf?.ClearSelection();
        }

        private void LoadAndCalculateSingleColumn()
        {
            var entity = _context.FootingEntity?.FirstOrDefault();
            var ringWall = _context.RingWallEntity?.FirstOrDefault();
            var anchorBolt = _context.AnchorBoltEntity?.FirstOrDefault();
            var basePlate = _context.BasePlateEntity?.FirstOrDefault();
            var loadService = new LoadService();
            var (puGov, muGov, vuGov) = loadService.GetGoverningLoads();
            var scEq = new SingleColumnFootingEquations();

            bool hasSc = entity != null && entity.ScSchemaVersion >= 1;

            // Inherited tank & ring-wall dimensions
            double dConeFt = 21.0;
            if (basePlate != null && basePlate.Dbp > 0)
            {
                dConeFt = basePlate.Dbp;
            }
            else if (ringWall?.ScDcl.HasValue == true && ringWall.ScDcl.Value > 0)
            {
                dConeFt = ringWall.ScDcl.Value;
            }
            else
            {
                var bottomSeg = _context.SegmentProperties?.OrderBy(s => s.HeightInitial).FirstOrDefault();
                if (bottomSeg != null && (bottomSeg.DiameterFinal ?? bottomSeg.Diameter) > 0)
                    dConeFt = bottomSeg.DiameterFinal ?? bottomSeg.Diameter;
                else if (anchorBolt != null && anchorBolt.Rb > 0)
                    dConeFt = Math.Round(2.0 * anchorBolt.Rb - 0.5, 2);
            }

            double twFt = (ringWall != null && ringWall.Trw >= 1.0)
                ? ringWall.Trw
                : ((basePlate?.Wrw.HasValue == true && basePlate.Wrw.Value >= 1.0) ? basePlate.Wrw.Value : 2.0);
            double hwFt = (ringWall?.Hw.HasValue == true && ringWall.Hw.Value > 0) ? ringWall.Hw.Value : 9.0;

            // Governing loads
            double puTank = (hasSc && entity!.ScPu.HasValue && entity.ScPu.Value > 0)
                ? entity.ScPu.Value
                : (puGov > 0 ? puGov : (ringWall?.ScPu ?? basePlate?.Pu ?? anchorBolt?.Pu ?? 1650.556));
            double muTank = (hasSc && entity!.ScMu.HasValue && entity.ScMu.Value > 0)
                ? entity.ScMu.Value
                : (muGov > 0 ? muGov : (ringWall?.ScMu ?? basePlate?.OverturningMoment ?? anchorBolt?.Mu ?? 2903.379));
            double vuTank = (hasSc && entity!.ScVu.HasValue && entity.ScVu.Value > 0)
                ? entity.ScVu.Value
                : (vuGov > 0 ? vuGov : (ringWall?.ScVu ?? ((anchorBolt != null && anchorBolt.Vu > 0) ? anchorBolt.Vu : 53.4327)));

            // Footing geometry & materials
            double bfFt = (hasSc && entity!.ScRadialWidthBf.HasValue && entity.ScRadialWidthBf.Value > 0)
                ? entity.ScRadialWidthBf.Value
                : ((ringWall?.ScBf.HasValue == true && ringWall.ScBf.Value > 0) ? ringWall.ScBf.Value : 6.5);
            double hfFt = (hasSc && entity!.ScThicknessHfFt.HasValue && entity.ScThicknessHfFt.Value > 0)
                ? entity.ScThicknessHfFt.Value
                : ((ringWall?.ScHf.HasValue == true && ringWall.ScHf.Value > 0) ? ringWall.ScHf.Value : 3.0);

            double rwFcKsi = 4.0;
            if (ringWall?.ScFcPrime.HasValue == true && ringWall.ScFcPrime.Value > 0)
                rwFcKsi = ringWall.ScFcPrime.Value > 100 ? ringWall.ScFcPrime.Value / 1000.0 : ringWall.ScFcPrime.Value;
            double fcKsi = (hasSc && entity!.FcPrime.HasValue && entity.FcPrime.Value > 0) ? entity.FcPrime.Value : rwFcKsi;
            double fyKsi = (hasSc && entity!.Fy.HasValue && entity.Fy.Value > 0)
                ? entity.Fy.Value
                : ((ringWall?.ScFy.HasValue == true && ringWall.ScFy.Value > 0) ? ringWall.ScFy.Value : 60.0);
            double gammaC = (hasSc && entity!.ScGammaC.HasValue && entity.ScGammaC.Value > 0)
                ? entity.ScGammaC.Value
                : ((ringWall?.ScGammaC.HasValue == true && ringWall.ScGammaC.Value > 0) ? ringWall.ScGammaC.Value : 150.0);
            double coverIn = (hasSc && entity!.ConcreteCover.HasValue && entity.ConcreteCover.Value > 0)
                ? entity.ConcreteCover.Value
                : ((ringWall != null && ringWall.Cc > 0) ? ringWall.Cc : 3.0);
            double qAllowKsf = (hasSc && entity!.Qallow.HasValue && entity.Qallow.Value > 0) ? entity.Qallow.Value : 3.0;

            string barLabel = (hasSc && !string.IsNullOrWhiteSpace(entity!.ScRadialBarLabel)) ? entity.ScRadialBarLabel! : "#7";
            double barArea = (hasSc && entity!.ScRadialBarArea.HasValue && entity.ScRadialBarArea.Value > 0)
                ? entity.ScRadialBarArea.Value
                : scEq.BarAreaFromLabelIn2(barLabel);
            int radBars = (hasSc && entity!.ScRadialBarCount.HasValue && entity.ScRadialBarCount.Value > 0)
                ? entity.ScRadialBarCount.Value
                : scEq.DefaultRadialBarCountPerFace(dConeFt);
            int hoopBars = (hasSc && entity!.ScHoopBarCount.HasValue && entity.ScHoopBarCount.Value > 0)
                ? entity.ScHoopBarCount.Value
                : 6;

            var r = scEq.Calculate(
                puTank, muTank, vuTank,
                dConeFt, twFt, hwFt,
                bfFt, hfFt,
                fcKsi, fyKsi, gammaC, coverIn, qAllowKsf,
                barLabel, barArea, radBars, hoopBars);

            // --- Populate Pinned Top Summary Banner ---
            if (r.AllChecksPass)
            {
                _lblScStatusVal.Text = "PASS — ALL CHECKS OK";
                _lblScStatusSub.Text = $"ACI 318-19 | Bf = {r.BfFt:F2} ft, hf = {r.HfFt:F2} ft";
                SingleColumnResultsUiHelper.ApplyCardTone(_scCardStatus, _lblScStatusVal, SingleColumnResultsUiHelper.StatusTone.Pass);
            }
            else if (r.AllStrengthChecksPass && !r.MinReinfPass)
            {
                _lblScStatusVal.Text = "STRENGTH PASS — MIN REINF";
                _lblScStatusSub.Text = $"Increase to ≥ {r.RequiredRadialBarsPerFace} {r.BarLabel}/face";
                SingleColumnResultsUiHelper.ApplyCardTone(_scCardStatus, _lblScStatusVal, SingleColumnResultsUiHelper.StatusTone.Warn);
            }
            else
            {
                _lblScStatusVal.Text = "CHECK REQUIRED";
                _lblScStatusSub.Text = "Strength or soil contact deficiency";
                SingleColumnResultsUiHelper.ApplyCardTone(_scCardStatus, _lblScStatusVal, SingleColumnResultsUiHelper.StatusTone.Fail);
            }

            _lblScFlexVal.Text = $"{r.FlexureDcr * 100.0:F2}% ({(r.FlexurePass ? "PASS" : "FAIL")})";
            _lblScFlexSub.Text = $"Mu = {r.MuRadialGovKipFtPerFt:F2} vs φMn = {r.PhiMnKipFtPerFt:F2} k-ft/ft";
            SingleColumnResultsUiHelper.ApplyCardTone(_scCardFlex, _lblScFlexVal,
                r.FlexurePass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);

            bool bothShearPass = r.OneWayPass && r.TwoWayPass;
            _lblScShearVal.Text = $"{r.OneWayDcrFace * 100.0:F1}% / {r.TwoWayDcr * 100.0:F1}%";
            _lblScShearSub.Text = bothShearPass ? "1-Way & 2-Way Shear PASS" : "Check Shear Capacity";
            SingleColumnResultsUiHelper.ApplyCardTone(_scCardShear, _lblScShearVal,
                bothShearPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);

            _lblScMinReinfVal.Text = r.MinReinfPass ? "PASS" : "DEFICIENT (CHECK)";
            _lblScMinReinfSub.Text = $"{r.RadialBarCountPerFace} {r.BarLabel}/face (req ≥ {r.RequiredRadialBarsPerFace})";
            SingleColumnResultsUiHelper.ApplyCardTone(_scCardMinReinf, _lblScMinReinfVal,
                r.MinReinfPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Warn);

            // --- Tab 1: Summary & Governing Checks ---
            _dgvScSummary.Rows.Clear();
            SingleColumnResultsUiHelper.AddGridSection(_dgvScSummary, "Governing Footing Design Checks (ACI 318-19)");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScSummary, "Full Soil Contact Check", "qu,min > 0",
                $"qu,min = {r.QuMinKsf:F3} ksf (qu,max = {r.QuMaxKsf:F3} ksf)",
                r.FullSoilContact ? "FULL CONTACT (PASS)" : "PARTIAL UPLIFT",
                r.FullSoilContact ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvScSummary, "Radial Cantilever Flexure", "φMn ≥ Mu",
                $"{r.PhiMnKipFtPerFt:F2} vs {r.MuRadialGovKipFtPerFt:F3} kip-ft/ft (DCR = {r.FlexureDcr * 100.0:F2}%)",
                r.FlexurePass ? "PASS" : "FAIL",
                r.FlexurePass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            string critSummary = r.CriticalSectionBeyondEdge
                ? $"d ({r.DFt:F3}') ≥ Lc ({r.LcFt:F2}') → Vu,d = 0.00 kip/ft"
                : $"{r.PhiVcOneWayKipPerFt:F2} vs {r.VuOneWayAtDKipPerFt:F2} kip/ft";
            SingleColumnResultsUiHelper.AddGridRow(_dgvScSummary, "One-Way Shear (Critical Section d)", "φVc ≥ Vu,d",
                critSummary, "PASS", SingleColumnResultsUiHelper.StatusTone.Pass);
            SingleColumnResultsUiHelper.AddGridRow(_dgvScSummary, "One-Way Shear (Face-of-Wall Screen)", "φVc ≥ Vu,o",
                $"{r.PhiVcOneWayKipPerFt:F2} vs {r.VuOneWayFaceKipPerFt:F2} kip/ft (DCR = {r.OneWayDcrFace * 100.0:F2}%)",
                r.OneWayPass ? "PASS" : "FAIL",
                r.OneWayPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvScSummary, "Two-Way Punching Shear (Ringwall)", "φVc ≥ Vu",
                $"{r.PhiVcTwoWayKips:N2} vs {r.VuTwoWayKips:N2} kip (DCR = {r.TwoWayDcr * 100.0:F2}%)",
                r.TwoWayPass ? "PASS" : "FAIL",
                r.TwoWayPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvScSummary, "ACI 318-19 Minimum Reinforcement", "As,prov ≥ As,min",
                $"{r.AsProvIn2PerFt:F3} vs {r.AsMinIn2PerFt:F4} in²/ft",
                r.MinReinfPass ? "PASS" : "DEFICIENT — CHECK",
                r.MinReinfPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Warn);

            SingleColumnResultsUiHelper.AddGridSection(_dgvScSummary, "Footing Geometry & Reinforcement Layout Summary");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScSummary, "Footing Radial Width", "Bf", $"{r.BfFt:F2}", "ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScSummary, "Footing Thickness", "hf", $"{r.HfFt:F2} ft ({r.HfIn:F0} in)", "ft / in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScSummary, "Bearing Area", "Af", $"{r.AfFt2:F2}", "ft²");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScSummary, "Concrete Volume", "Vf", $"{r.VfFt3:N2}", "ft³");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScSummary, "Radial Bars (Top & Bottom)", "Radial Layout",
                $"{r.RadialBarCountPerFace} {r.BarLabel} / face", $"{r.RadialBarCountPerFace * 2} bars total");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScSummary, "Hoop Rings (Top & Bottom)", "Hoop Layout",
                $"{r.HoopBarCountPerLevel} {r.BarLabel} / level", $"{r.HoopBarCountPerLevel * 2} rings total");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScSummary, "Required Radial Bars (for As,min)", "N_rad,req",
                $"{r.RequiredRadialBarsPerFace} {r.BarLabel} / face", $"s_max = {r.MaxSpacingSmaxIn:F2} in");

            // --- Tab 2: Geometry, Vertical Load & Soil Pressure ---
            _dgvScGeomSoil.Rows.Clear();
            SingleColumnResultsUiHelper.AddGridSection(_dgvScGeomSoil, "Annular Footing Geometry");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScGeomSoil, "Tank Cone Centerline Diameter", "Dcone", $"{r.DConeFt:F2}", "ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScGeomSoil, "Centerline Radius", "Rcl", $"{r.RclFt:F2}", "ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScGeomSoil, "Ring-Wall Inner Radius", "Ri", $"{r.RiFt:F2}", "ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScGeomSoil, "Ring-Wall Outer Radius", "Ro", $"{r.RoFt:F2}", "ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScGeomSoil, "Footing Radial Width", "Bf", $"{r.BfFt:F2}", "ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScGeomSoil, "Footing Half-Width", "Lf = Bf / 2", $"{r.LfFt:F2}", "ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScGeomSoil, "Footing Inner Radius", "Rfi", $"{r.RfiFt:F2}", "ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScGeomSoil, "Footing Outer Radius", "Rfo", $"{r.RfoFt:F2}", "ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScGeomSoil, "Cantilever Projection (ft)", "Lc", $"{r.LcFt:F2}", "ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScGeomSoil, "Cantilever Projection (in)", "Lc", $"{r.LcIn:F1}", "in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScGeomSoil, "Footing Bearing Area", "Af", $"{r.AfFt2:F2}", "ft²");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScGeomSoil, "Footing Concrete Volume", "Vf", $"{r.VfFt3:N2}", "ft³");

            SingleColumnResultsUiHelper.AddGridSection(_dgvScGeomSoil, "Factored Vertical Load Transferred to Footing (ACI 318-19 §§5.3, 13.2.6)");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScGeomSoil, "Factored Tank Vertical Load", "Pu,tank", $"{r.PuTankKips:N2}", "kip");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScGeomSoil, "Ring-Wall Self-Weight", "W_ringwall", $"{r.WRingWallKips:F2}", "kip");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScGeomSoil, "Factored Ring-Wall Weight", "1.2 × W_rw", $"{r.FactoredWRingWallKips:F2}", "kip");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScGeomSoil, "Total Factored Vertical Load", "Pu,total", $"{r.PuTotalKips:N2}", "kip");

            SingleColumnResultsUiHelper.AddGridSection(_dgvScGeomSoil, "Preliminary Soil-Pressure Distribution (LRFD)");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScGeomSoil, "Annular Moment of Inertia", "If", $"{r.IfFt4:N2}", "ft⁴");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScGeomSoil, "Average Factored Soil Pressure", "qu,avg", $"{r.QuAvgKsf:F3}", "ksf");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScGeomSoil, "Overturning Pressure Component", "qM", $"{r.QmKsf:F3}", "ksf");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScGeomSoil, "Maximum Factored Soil Pressure", "qu,max", $"{r.QuMaxKsf:F3}", "ksf");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScGeomSoil, "Minimum Factored Soil Pressure", "qu,min", $"{r.QuMinKsf:F3}",
                r.FullSoilContact ? "ksf — FULL CONTACT" : "ksf — UPLIFT",
                r.FullSoilContact ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);
            SingleColumnResultsUiHelper.AddGridRow(_dgvScGeomSoil, "Allowable Service Bearing (Reference)", "q_allow", $"{r.QAllowKsf:F2}", "ksf (ASD)");

            // --- Tab 3: Effective Depth & Radial Flexure ---
            _dgvScFlex.Rows.Clear();
            SingleColumnResultsUiHelper.AddGridSection(_dgvScFlex, "Footing Thickness & Effective Depth");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScFlex, "Footing Thickness (ft)", "hf", $"{r.HfFt:F2}", "ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScFlex, "Footing Thickness (in)", "hf", $"{r.HfIn:F1}", "in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScFlex, "Clear Concrete Cover", "cc", $"{r.CoverIn:F2}", "in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScFlex, "Selected Reinforcing Bar Size", "Bar", r.BarLabel, $"db = {r.BarDiameterIn:F3} in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScFlex, "Effective Depth (in)", "d", $"{r.DIn:F2}", "in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScFlex, "Effective Depth (ft)", "d", $"{r.DFt:F3}", "ft");

            SingleColumnResultsUiHelper.AddGridSection(_dgvScFlex, "Radial Flexural Demand (1-ft Strip)");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScFlex, "Inner Cantilever Moment", "Mu,i", $"{r.MuInnerKipFtPerFt:F3}", "kip-ft/ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScFlex, "Outer Cantilever Moment", "Mu,o", $"{r.MuOuterKipFtPerFt:F3}", "kip-ft/ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScFlex, "Governing Radial Moment", "Mu,radial", $"{r.MuRadialGovKipFtPerFt:F3}", "kip-ft/ft (Outer)");

            SingleColumnResultsUiHelper.AddGridSection(_dgvScFlex, "Radial Flexural Strength (ACI 318-19)");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScFlex, "Radial Bars Provided per Face", "N_rad", $"{r.RadialBarCountPerFace}", $"{r.BarLabel} bars/face");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScFlex, "Outer Ring-Wall Face Bar Spacing", "so", $"{r.OuterBarSpacingIn:F3}", "in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScFlex, "Single Bar Cross-Sectional Area", "Ab", $"{r.BarAreaIn2:F2}", "in²");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScFlex, "Provided Radial Steel (1-ft strip)", "As,prov", $"{r.AsProvIn2PerFt:F3}", "in²/ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScFlex, "Whitney Compression Block Depth", "a", $"{r.CompBlockAIn:F3}", "in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScFlex, "Nominal Flexural Strength", "Mn", $"{r.MnKipFtPerFt:F2}", "kip-ft/ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScFlex, "Design Flexural Strength (φ = 0.90)", "φMn", $"{r.PhiMnKipFtPerFt:F2}", "kip-ft/ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScFlex, "Radial Flexure Utilization (DCR)", "Mu / φMn", $"{r.FlexureDcr * 100.0:F2}%",
                r.FlexurePass ? "PASS" : "FAIL",
                r.FlexurePass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);

            // --- Tab 4: One-Way & Two-Way Shear ---
            _dgvScShear.Rows.Clear();
            SingleColumnResultsUiHelper.AddGridSection(_dgvScShear, "One-Way Shear (ACI 318-19 §§13.2.7, 22.5)");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScShear, "Critical Section Offset vs Projection", "d vs Lc",
                $"{r.DFt:F3} ft vs {r.LcFt:F2} ft",
                r.CriticalSectionBeyondEdge ? "Beyond Edge (Vu,d = 0)" : "Within Cantilever");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScShear, "One-Way Shear at Critical Section d", "Vu,d", $"{r.VuOneWayAtDKipPerFt:F3}", "kip/ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScShear, "Conservative Face-of-Wall Shear", "Vu,o", $"{r.VuOneWayFaceKipPerFt:F2}", "kip/ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScShear, "Nominal One-Way Shear Capacity", "Vc", $"{r.VcOneWayKipPerFt:F2}", "kip/ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScShear, "Design One-Way Shear Capacity (φ = 0.75)", "φVc", $"{r.PhiVcOneWayKipPerFt:F2}", "kip/ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScShear, "One-Way Shear DCR (Face-of-Wall)", "Vu,o / φVc", $"{r.OneWayDcrFace * 100.0:F2}%",
                r.OneWayPass ? "PASS" : "FAIL",
                r.OneWayPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);

            SingleColumnResultsUiHelper.AddGridSection(_dgvScShear, "Two-Way Shear Around Continuous Ringwall (ACI 318-19 §22.6)");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScShear, "Critical Section Offset (in)", "d / 2", $"{r.HalfDIn:F2}", "in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScShear, "Critical Section Offset (ft)", "d / 2", $"{r.HalfDFt:F3}", "ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScShear, "Inner Critical Perimeter Radius", "Rci", $"{r.RciFt:F3}", "ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScShear, "Outer Critical Perimeter Radius", "Rco", $"{r.RcoFt:F3}", "ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScShear, "Critical Shear Perimeter (ft)", "bo", $"{r.BoFt:F2}", "ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScShear, "Critical Shear Perimeter (in)", "bo", $"{r.BoIn:N2}", "in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScShear, "Area Inside Critical Perimeter", "Ac", $"{r.AcFt2:F2}", "ft²");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScShear, "Upward Soil Reaction Inside Perimeter", "P_soil", $"{r.PSoilInsideKips:N2}", "kip");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScShear, "Two-Way Factored Shear Demand", "Vu,2-way", $"{r.VuTwoWayKips:N2}", "kip");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScShear, "Two-Way Nominal Shear Capacity", "Vc,2-way", $"{r.VcTwoWayKips:N2}", "kip");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScShear, "Two-Way Design Shear Capacity (φ = 0.75)", "φVc,2-way", $"{r.PhiVcTwoWayKips:N2}", "kip");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScShear, "Two-Way Shear Utilization (DCR)", "Vu / φVc", $"{r.TwoWayDcr * 100.0:F2}%",
                r.TwoWayPass ? "PASS" : "FAIL",
                r.TwoWayPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Fail);

            // --- Tab 5: ACI 318-19 Minimum Reinforcement Check ---
            _dgvScMinReinf.Rows.Clear();
            SingleColumnResultsUiHelper.AddGridSection(_dgvScMinReinf, "Minimum Reinforcement Verification (ACI 318-19 §§13.3.2.1, 7.6.1.1, 8.6.1.1)");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScMinReinf, "Footing Thickness", "hf", $"{r.HfIn:F1}", "in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScMinReinf, "Minimum Required Radial Steel", "As,min = 0.0018·b·hf", $"{r.AsMinIn2PerFt:F4}", "in²/ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScMinReinf, "Provided Radial Steel (Outer Face)", "As,prov", $"{r.AsProvIn2PerFt:F3}", "in²/ft");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScMinReinf, "Minimum Reinforcement Verification", "As,prov ≥ As,min",
                $"{r.AsProvIn2PerFt:F3} vs {r.AsMinIn2PerFt:F4}",
                r.MinReinfPass ? "PASS" : "DEFICIENT — CHECK",
                r.MinReinfPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Warn);
            SingleColumnResultsUiHelper.AddGridRow(_dgvScMinReinf, "Maximum Allowed Bar Spacing", "s_max", $"{r.MaxSpacingSmaxIn:F2}", "in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScMinReinf, "Provided Outer-Face Bar Spacing", "so", $"{r.OuterBarSpacingIn:F2}", "in");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScMinReinf, "Required Radial Bars (Outer Face)", "N_rad,req", $"{r.RequiredRadialBarsPerFace}", $"{r.BarLabel} bars/face");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScMinReinf, "Provided Radial Bars (Each Face)", "N_rad", $"{r.RadialBarCountPerFace}", $"{r.BarLabel} bars/face");
            SingleColumnResultsUiHelper.AddGridRow(_dgvScMinReinf, "Detailing Action / Guidance", "Action",
                r.MinReinfPass
                    ? "Provided radial steel satisfies ACI 318-19 minimum reinforcement."
                    : $"Increase radial bars to ≥ {r.RequiredRadialBarsPerFace} {r.BarLabel}/face (s ≤ {r.MaxSpacingSmaxIn:F2} in) or select larger bar size.",
                r.MinReinfPass ? "OK" : "ACTION NEEDED",
                r.MinReinfPass ? SingleColumnResultsUiHelper.StatusTone.Pass : SingleColumnResultsUiHelper.StatusTone.Warn);

            ClearAllScSelections();
        }
    }
}

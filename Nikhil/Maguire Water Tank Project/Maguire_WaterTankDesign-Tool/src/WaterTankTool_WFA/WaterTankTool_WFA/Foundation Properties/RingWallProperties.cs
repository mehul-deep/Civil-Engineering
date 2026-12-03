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

        private void SetupMultiColumnUI()
        {
            this.Text = "Multi-Leg Pedestal Design Results";
            this.Size = new Size(880, 560);
            tabControl1.Visible = false;

            Panel pnl = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            this.Controls.Add(pnl);

            int yLeft = 14;
            int yRight = 14;
            int col1 = 15;
            int col2 = 445;

            _txtNumLegs = AddResultRow(pnl, "Number of Legs:", "", ref yLeft, false, col1);
            _txtPedClass = AddResultRow(pnl, "Pedestal Class (lu/b_min):", "", ref yLeft, false, col1);
            _txtSlender = AddResultRow(pnl, "Slenderness (klu/r):", "", ref yLeft, false, col1);
            _txtPuTotal = AddResultRow(pnl, "Axial Pu (kip):", "", ref yLeft, false, col1);
            _txtPgravity = AddResultRow(pnl, "Gravity Axial Load/Leg (kip):", "", ref yLeft, false, col1);
            _txtMuTotal = AddResultRow(pnl, "Moment Mu (k-ft):", "", ref yLeft, false, col1);
            _txtTleg = AddResultRow(pnl, "Overturning Tension/Leg (kip):", "", ref yLeft, false, col1);
            _txtPcompTotal = AddResultRow(pnl, "Max Compression Load (kip):", "", ref yLeft, false, col1);
            _txtBearingCap = AddResultRow(pnl, "Bearing Capacity φPn (kip):", "", ref yLeft, false, col1);
            _txtBearingDC = AddResultRow(pnl, "Bearing D/C Ratio:", "", ref yLeft, false, col1);
            _txtAsMin = AddResultRow(pnl, "Min Reinforcement As,min (in2):", "", ref yLeft, false, col1);
            _txtAsProv = AddResultRow(pnl, "Provided As (in2):", "", ref yLeft, false, col1);
            _txtPhiPn = AddResultRow(pnl, "Axial Compression φPn (kip):", "", ref yLeft, false, col1);
            _txtAxialDC = AddResultRow(pnl, "Axial D/C Ratio:", "", ref yLeft, false, col1);

            _txtPhiUsed = AddResultRow(pnl, "Transverse Reinf. Factor φ:", "", ref yRight, false, col2);
            _txtUpliftCap = AddResultRow(pnl, "Tensile Capacity φTn (kip):", "", ref yRight, false, col2);
            _txtUpliftDC = AddResultRow(pnl, "Uplift D/C Ratio:", "", ref yRight, false, col2);
            _txtPM_CbAb = AddResultRow(pnl, "Balanced cb / ab (in):", "", ref yRight, false, col2);
            _txtPM_Asb = AddResultRow(pnl, "Balanced Steel Asb (in2):", "", ref yRight, false, col2);
            _txtPM_Mnb = AddResultRow(pnl, "Balanced Moment Mnb (kip-ft):", "", ref yRight, false, col2);
            _txtPM_PhiMn = AddResultRow(pnl, "Design Moment φMnb (kip-ft):", "", ref yRight, false, col2);
            _txtPM_Mu = AddResultRow(pnl, "Pedestal Moment Mu,ped (k-ft):", "", ref yRight, false, col2);
            _txtPM_DC = AddResultRow(pnl, "P-M D/C Ratio:", "", ref yRight, false, col2);
            _txtVuTotal = AddResultRow(pnl, "Shear Vu (kip):", "", ref yRight, false, col2);
            _txtShearPed = AddResultRow(pnl, "Shear Vu,ped (kip):", "", ref yRight, false, col2);
            _txtTieSpacing = AddResultRow(pnl, "Tie Spacing s_max (in):", "", ref yRight, false, col2);
            _txtFootingLd = AddResultRow(pnl, "Development Length ld (in):", "", ref yRight, false, col2);
            _txtFootingLdProv = AddResultRow(pnl, "Provided Dev. Length (in):", "", ref yRight, false, col2);
            _txtFootingDC = AddResultRow(pnl, "Development D/C Ratio:", "", ref yRight, false, col2);
        }

        private TextBox _txtNumLegs = null!, _txtPedClass = null!, _txtSlender = null!, _txtPgravity = null!, _txtTleg = null!, _txtPcompTotal = null!;
        private TextBox _txtPuTotal = null!, _txtMuTotal = null!, _txtVuTotal = null!, _txtPhiUsed = null!;
        private TextBox _txtBearingCap = null!, _txtBearingDC = null!, _txtAsMin = null!, _txtAsProv = null!;
        private TextBox _txtPhiPn = null!, _txtAxialDC = null!;
        private TextBox _txtUpliftCap = null!, _txtUpliftDC = null!;
        private TextBox _txtPM_CbAb = null!, _txtPM_Asb = null!, _txtPM_Mnb = null!, _txtPM_Mu = null!, _txtPM_PhiMn = null!, _txtPM_DC = null!;
        private TextBox _txtShearPed = null!, _txtTieSpacing = null!;
        private TextBox _txtFootingLd = null!, _txtFootingLdProv = null!, _txtFootingDC = null!;

        // Single-Column Results Controls (Final Updated Ring Wall.pdf — API 650 Annex B + ACI 318-19)
        private TextBox _scDiams = null!, _scRadii = null!, _scWallGeom = null!, _scVolWt = null!;
        private TextBox _scEccKern = null!, _scIxSx = null!, _scStressFaFb = null!, _scStressMaxMin = null!;
        private TextBox _scSoilPress = null!, _scSoilForce = null!, _scHoopTension = null!, _scHoopLoadSteel = null!, _scHoopApiMin = null!, _scHoopPrelim = null!;

        private TextBox _scVertMomentSvc = null!, _scVertMomentFact = null!, _scVertReqSteel = null!, _scVertApiMin = null!;
        private TextBox _scVertFlexCap = null!, _scVertFlexCD = null!, _scVertShear = null!;
        private TextBox _scAnnPuC = null!, _scAnnConc = null!, _scAnnSteel = null!, _scAnnCapDcr = null!, _scAnnNoSw = null!;
        private TextBox _scDetailVert = null!, _scDetailHoop = null!, _scDevLengths = null!, _scLapSplices = null!;

        private DataGridView _dgvStep5PM = null!;
        private TextBox _scPmSummary = null!;

        private void SetupSingleColumnUI()
        {
            this.Text = "Ring Wall Properties";
            this.Size = new Size(1410, 615);
            this.CenterToScreen();
            tabControl1.Visible = false;

            Panel pnl = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            this.Controls.Add(pnl);

            int yL = 12;
            int yM = 12;
            int col1 = 12;
            int col2 = 482;
            int col3 = 956;

            // Column 1: Geometry, Annular Elastic Stresses & Lateral Soil / Hoop Tension
            _scDiams = AddScResultRow(pnl, "Diameters D_CL / Do / Di (ft):", ref yL, col1);
            _scRadii = AddScResultRow(pnl, "Radii Rm / Ro / Ri (ft):", ref yL, col1);
            _scWallGeom = AddScResultRow(pnl, "Wall tw / Hw / Gross Area Ag:", ref yL, col1);
            _scVolWt = AddScResultRow(pnl, "Volume Vw / Self-Wt Ww / 1.2Ww:", ref yL, col1);
            _scEccKern = AddScResultRow(pnl, "Eccentricity e vs Kern Radius k:", ref yL, col1);
            _scIxSx = AddScResultRow(pnl, "Annular Ix / Section Mod. Sx:", ref yL, col1);
            _scStressFaFb = AddScResultRow(pnl, "Elastic Stress fa / fb (ksf):", ref yL, col1);
            _scStressMaxMin = AddScResultRow(pnl, "Max / Min Stress fmax / fmin:", ref yL, col1);
            _scSoilPress = AddScResultRow(pnl, "Soil Pressure σv / ph (Ka):", ref yL, col1);
            _scSoilForce = AddScResultRow(pnl, "Lateral Force Fh / Resultant y:", ref yL, col1);
            _scHoopTension = AddScResultRow(pnl, "Hoop Tension Th (kip/ft):", ref yL, col1);
            _scHoopLoadSteel = AddScResultRow(pnl, "Hoop Steel Load As,h:", ref yL, col1);
            _scHoopApiMin = AddScResultRow(pnl, "API Min Hoop As,h,min / Gov:", ref yL, col1);
            _scHoopPrelim = AddScResultRow(pnl, "Prelim. Hoop sth / Min Rings:", ref yL, col1);

            // Column 2: Vertical Flexure/Shear, Full Annular P-M & ACI Detailing / Development / Splices
            _scVertMomentSvc = AddScResultRow(pnl, "Cantilever Moment M (Service):", ref yM, col2);
            _scVertMomentFact = AddScResultRow(pnl, "Factored Moment Mu (1.6H):", ref yM, col2);
            _scVertReqSteel = AddScResultRow(pnl, "Depth d / Flexural As,req:", ref yM, col2);
            _scVertApiMin = AddScResultRow(pnl, "API Min Vert As,v,min / ρg:", ref yM, col2);
            _scVertFlexCap = AddScResultRow(pnl, "Local Flexure a / Mn / φMn:", ref yM, col2);
            _scVertFlexCD = AddScResultRow(pnl, "Local Flexure C/D (φMn / Mu):", ref yM, col2);
            _scVertShear = AddScResultRow(pnl, "Local Shear Vu vs Vc / φVc:", ref yM, col2);
            _scAnnPuC = AddScResultRow(pnl, "Annular Pu,tot / Solved c / a:", ref yM, col2);
            _scAnnConc = AddScResultRow(pnl, "Comp. Block Ac / Cc / yc / Mc:", ref yM, col2);
            _scAnnSteel = AddScResultRow(pnl, "Steel ΣFsi / Ms / Strain εt:", ref yM, col2);
            _scAnnCapDcr = AddScResultRow(pnl, "Annular Pn / Mn / φMn / DCR:", ref yM, col2);
            _scAnnNoSw = AddScResultRow(pnl, "Excl. SW c / φMn / DCR:", ref yM, col2);
            _scDetailVert = AddScResultRow(pnl, "Vert Detailing (Outer / Inner):", ref yM, col2);
            _scDetailHoop = AddScResultRow(pnl, "Hoop Detailing (Rings / Prov):", ref yM, col2);
            _scDevLengths = AddScResultRow(pnl, "Dev. Length ld,v / ld,h / Footing:", ref yM, col2);
            _scLapSplices = AddScResultRow(pnl, "Class B Lap Splice (V / H):", ref yM, col2);

            // Column 3: Full Annular ACI 318-19 P-M Interaction Table & Governing Summary
            GroupBox grpPM = new GroupBox
            {
                Text = "Full Annular ACI 318-19 P-M Interaction Table",
                Location = new Point(col3, 10),
                Size = new Size(422, 540)
            };
            pnl.Controls.Add(grpPM);

            _dgvStep5PM = new DataGridView
            {
                Location = new Point(10, 24),
                Size = new Size(402, 290),
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                BackgroundColor = Color.White,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };
            _dgvStep5PM.Columns.Add("colC", "NA Depth c (in)");
            _dgvStep5PM.Columns.Add("colPhiPn", "φPn (kip)");
            _dgvStep5PM.Columns.Add("colPhiMn", "φMn (kip-ft)");
            _dgvStep5PM.Columns.Add("colEpsT", "εt");
            _dgvStep5PM.Columns.Add("colPhi", "φ");
            _dgvStep5PM.Columns[0].FillWeight = 24;
            _dgvStep5PM.Columns[1].FillWeight = 23;
            _dgvStep5PM.Columns[2].FillWeight = 27;
            _dgvStep5PM.Columns[3].FillWeight = 16;
            _dgvStep5PM.Columns[4].FillWeight = 10;
            foreach (DataGridViewColumn col in _dgvStep5PM.Columns)
            {
                col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                col.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
                col.SortMode = DataGridViewColumnSortMode.NotSortable;
            }
            grpPM.Controls.Add(_dgvStep5PM);

            Label lblPmSum = new Label
            {
                Text = "Governing Annular P-M & Reinforcement Detailing Summary:",
                Location = new Point(10, 324),
                AutoSize = true,
                Font = new Font(this.Font, FontStyle.Bold)
            };
            grpPM.Controls.Add(lblPmSum);

            _scPmSummary = new TextBox
            {
                Location = new Point(10, 346),
                Size = new Size(402, 182),
                Multiline = true,
                ReadOnly = true,
                BackColor = Color.LightGreen,
                Font = new Font("Consolas", 8.5F, FontStyle.Regular)
            };
            grpPM.Controls.Add(_scPmSummary);
        }

        private TextBox AddScResultRow(Panel pnl, string labelText, ref int y, int xOffset)
        {
            Label lbl = new Label { Text = labelText, Location = new Point(xOffset, y + 3), AutoSize = true };
            TextBox txt = new TextBox
            {
                Location = new Point(xOffset + 196, y),
                Size = new Size(262, 23),
                ReadOnly = true,
                BackColor = Color.White
            };
            pnl.Controls.Add(lbl);
            pnl.Controls.Add(txt);
            txt.BringToFront();
            y += 33;
            return txt;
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

            // --- Populate Column 1 ---
            _scDiams.Text = $"{dcl:F2} / {doFt:F2} / {diFt:F2} ft";
            _scRadii.Text = $"{rmFt:F2} / {roFt:F2} / {riFt:F2} ft";
            _scWallGeom.Text = $"{tw:F2}' ({tw * 12:F0}\") / {hw:F2}' / {agFt2:F2} ft² ({agIn2:N0} in²)";
            _scWallGeom.BackColor = apiGeomPass ? Color.LightGreen : Color.LightCoral;
            _scVolWt.Text = $"{vwFt3:N2} ft³ / {wwKips:F2} k / {wwFactored:F2} k";
            _scEccKern.Text = $"{eccFt:F3}' ({eccIn:F2}\") {(inKern ? "<" : ">=")} {kernIn:F2}\" ({(inKern ? "COMP" : "TENS")})";
            _scEccKern.BackColor = inKern ? Color.LightGreen : Color.LemonChiffon;
            _scIxSx.Text = $"{ixFt4:N2} ft⁴ / {sxFt3:N2} ft³";
            _scStressFaFb.Text = $"fa = {faKsf:F3} / fb = {fbKsf:F3} ksf";
            _scStressMaxMin.Text = $"{fmaxKsf:F3} / {fminKsf:F3} ksf ({fmaxPsi:F2} / {fminPsi:F2} psi)";
            _scSoilPress.Text = $"{sigmaVMaxPsf:N0} / {ph1Psf:F1} psf (Ka = {ka1:0.####})";
            _scSoilForce.Text = $"Fh = {fh1KipFt:F3} k/ft / y = {ySoilFt:F2} ft";
            _scHoopTension.Text = $"Th = {th1KipFt:F3} k/ft (Rm = {rmFt:F2} ft)";
            _scHoopLoadSteel.Text = $"{ashLoad1:F4} in²/ft (Ka = {ka1:0.####})";
            _scHoopApiMin.Text = $"{ashMin1Ft:F3} in²/ft ({ashMinWall:F2} in²) / Gov={ashGov1Ft:F3}";
            _scHoopPrelim.Text = $"sth={sHoopThIn:F2}\" / Min {nHoopFaceMin}/face ({nHoopTotMin} tot) @ {sHoopPrelimIn:F2}\"";

            // --- Populate Column 2 ---
            _scVertMomentSvc.Text = $"M = {m1Svc:F3} kip-ft/ft (Ka = {ka1:0.####})";
            _scVertMomentFact.Text = $"Mu = {mu1Fact:F3} kip-ft/ft ({mu1Fact * 12.0:F2} k-in/ft)";
            _scVertReqSteel.Text = $"d = {dDesignIn:F1}\" ({dExactIn:F2}\") / As,req = {asReq1:F4} in²/ft";
            _scVertApiMin.Text = $"{asvMinTotal:F2} in² ({asvMin1Ft:F3}/ft) / ρg={rhoG * 100.0:F4}% ({(vertMinPass ? "PASS" : "FAIL")})";
            _scVertApiMin.BackColor = vertMinPass ? Color.LightGreen : Color.LightCoral;
            _scVertFlexCap.Text = $"a={localFlex.aIn:F3}\" / Mn={localFlex.mnKipIn:F2} k-in / φMn={localFlex.phiMnKipFt:F2} k-ft";
            _scVertFlexCD.Text = $"{localFlex.phiMnKipFt:F2} / {muGovLocal:F2} = {localFlexCD:F2} (DCR {localFlexDcr * 100.0:F1}% {(localFlexPass ? "PASS" : "FAIL")})";
            _scVertFlexCD.BackColor = localFlexPass ? Color.LightGreen : Color.LightCoral;
            _scVertShear.Text = $"{vu2Fact:F2} k/ft vs Vc={localShear.vcKips:F2} / φVc={localShear.phiVcKips:F2} ({(localShearPass ? "PASS" : "FAIL")})";
            _scVertShear.BackColor = localShearPass ? Color.LightGreen : Color.LightCoral;
            _scAnnPuC.Text = $"{puTotalKips:N2} k / c={pmWithSw.cIn:F3}\" / a={pmWithSw.aIn:F3}\"";
            _scAnnConc.Text = $"Ac={pmWithSw.acIn2:N1} / Cc={pmWithSw.ccKips:N1} k / yc={pmWithSw.ycIn:F2}\"";
            _scAnnSteel.Text = $"ΣFsi={pmWithSw.sumFsKips:N1} k / Ms={pmWithSw.msKipFt:N1} / εt={pmWithSw.epsT:F5}";
            _scAnnCapDcr.Text = $"Pn={pmWithSw.pnKips:N1} / φMn={pmWithSw.phiMnKipFt:N1} k-ft ({pmWithSw.dcrPM * 100.0:F2}% {(pmPass ? "PASS" : "FAIL")})";
            _scAnnCapDcr.BackColor = pmPass ? Color.LightGreen : Color.LightCoral;
            _scAnnNoSw.Text = $"c={pmNoSw.cIn:F3}\" / φMn={pmNoSw.phiMnKipFt:N2} k-ft ({pmNoSw.dcrPM * 100.0:F2}%)";
            _scDetailVert.Text = $"{vertCount} {vertBarLbl} EF ({vertTotal} tot, {asVertTotal:F2} in²) @ {soIn:F2}\"/ {siIn:F2}\"";
            _scDetailHoop.Text = $"{hoopCount} {hoopBarLbl} EF ({hoopTotalRings} tot) @ {sHoopActualIn:F2}\" ({ashProv1Ft:F3} {(hoopPass ? "PASS" : "FAIL")})";
            _scDetailHoop.BackColor = hoopPass ? Color.LightGreen : Color.LightCoral;
            _scDevLengths.Text = $"V:{ldVertIn:F2}\" / H:{ldHoopIn:F2}\" / Avail:{lAvailFootingIn:F1}\" ({(anchorPass ? "PASS" : "FAIL")})";
            _scDevLengths.BackColor = anchorPass ? Color.LightGreen : Color.LightCoral;
            _scLapSplices.Text = $"V:{lspVertCalc:F2}\" (Adopt {lspVertAdopt:F0}\") / H:{lspHoopCalc:F2}\" (Adopt {lspHoopAdopt:F0}\")";

            // --- Populate Column 3 (Full Annular ACI 318-19 P-M Interaction Table) ---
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
                    _dgvStep5PM.Rows[rowIdx].DefaultCellStyle.BackColor = Color.LightGreen;
                    _dgvStep5PM.Rows[rowIdx].DefaultCellStyle.Font = new Font(_dgvStep5PM.Font, FontStyle.Bold);
                }
            }

            bool allPass = apiGeomPass && vertMinPass && localFlexPass && localShearPass && pmPass && hoopPass && anchorPass;
            _scPmSummary.Text =
                $"WITH SELF-WEIGHT (Pu,tot = {puTotalKips:N2} kip):\r\n" +
                $"  Demand   (Pu, Mu)   = ({puTotalKips:N2} k, {muVal:N2} k-ft)\r\n" +
                $"  Capacity (φPn, φMn) = ({pmWithSw.phiPnKips:N2} k, {pmWithSw.phiMnKipFt:N2} k-ft)\r\n" +
                $"  c = {pmWithSw.cIn:F3}\" | εt = {pmWithSw.epsT:F5} (φ={pmWithSw.phi:F2}) | DCR = {pmWithSw.dcrPM * 100.0:F2}% {(pmPass ? "PASS" : "FAIL")}\r\n" +
                $"EXCL. SELF-WEIGHT (Pu = {pVal:N2} kip):\r\n" +
                $"  c = {pmNoSw.cIn:F3}\" | φMn = {pmNoSw.phiMnKipFt:N2} k-ft | DCR = {pmNoSw.dcrPM * 100.0:F2}%\r\n" +
                $"REBAR SCHEDULE (Cover = {coverIn:0.##}\", hf = {hfFt * 12:0.#}\"):\r\n" +
                $"  Vert: {vertCount} {vertBarLbl} EF ({vertTotal} tot) @ {soIn:F2}\" Out / {siIn:F2}\" In\r\n" +
                $"  Hoop: {hoopCount} {hoopBarLbl} EF ({hoopTotalRings} rings) @ {sHoopActualIn:F2}\" O.C.\r\n" +
                $"  Dev/Splice: V {ldVertIn:F2}\"/{lspVertAdopt:F0}\" | H {ldHoopIn:F2}\"/{lspHoopAdopt:F0}\" | STATUS: {(allPass ? "PASS" : "CHECK")}";
            _scPmSummary.BackColor = allPass ? Color.LightGreen : Color.LightCoral;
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

            _txtNumLegs.Text = numLegs.ToString(CultureInfo.InvariantCulture);
            _txtPuTotal.Text = puTotal.ToString("F2", CultureInfo.InvariantCulture);
            _txtMuTotal.Text = muTotal.ToString("F2", CultureInfo.InvariantCulture);
            _txtVuTotal.Text = vuTotal.ToString("F3", CultureInfo.InvariantCulture);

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
            _txtPhiUsed.Text = isSpiral ? "0.75 (Spirals)" : "0.65 (Tied)";

            double gammaC = (entity?.GammaC.HasValue == true && entity.GammaC.Value > 0) ? entity.GammaC.Value : 150.0;
            double AsProv = (entity?.PedestalAsProv.HasValue == true && entity.PedestalAsProv.Value > 0) ? entity.PedestalAsProv.Value : 7.92;

            // Step 1A: Pedestal Classification (lu / b_min <= 3.0)
            double lu_b = (Hp * 12.0) / bMin;
            _txtPedClass.Text = lu_b.ToString("F2", CultureInfo.InvariantCulture) + " <= 3.0";
            _txtPedClass.BackColor = eq.IsPedestal(Hp * 12.0, bMin) ? Color.LightGreen : Color.LightCoral;

            // Step 1B: Structural Slenderness (k * lu / r <= 22)
            double r = eq.RadiusOfGyrationSquare(bMin);
            double klu_r = (2.0 * (Hp * 12.0)) / r;
            _txtSlender.Text = klu_r.ToString("F2", CultureInfo.InvariantCulture) + " <= 22";
            _txtSlender.BackColor = eq.NeglectSlenderness(2.0, Hp * 12.0, r) ? Color.LightGreen : Color.LightCoral;

            // Step 2: Gravity Axial Load per Leg & Pedestal Self-Weight
            double pGrav = eq.GravityAxialLoadPerLeg(puTotal, numLegs);
            _txtPgravity.Text = pGrav.ToString("F2", CultureInfo.InvariantCulture);

            // Overturning Tension per Leg (from Anchor Bolt geometry)
            double coneDiamFt = (anchorBolt?.Dcone.HasValue == true && anchorBolt.Dcone.Value > 0) ? anchorBolt.Dcone.Value : 41.0469;
            double coneRadius = coneDiamFt * 12.0 / 2.0;
            var anchorEq = new FoundationEquations.MultiColumnAnchorBoltEquations();
            double totalTension = anchorEq.TotalOverturningTension(muTotal, coneRadius);
            double tLeg = anchorEq.TensionPerLeg(totalTension, anchorEq.TensionLegs(numLegs));
            if (tLeg < 0) tLeg = 0;
            _txtTleg.Text = tLeg.ToString("F2", CultureInfo.InvariantCulture);

            double wPed = eq.PedestalSelfWeight(B, L, Hp, gammaC);
            double wPedFactored = eq.FactoredPedestalSelfWeight(wPed);
            double pCompTotal = pGrav + wPedFactored;
            _txtPcompTotal.Text = pCompTotal.ToString("F2", CultureInfo.InvariantCulture);

            // Step 4: Pedestal Concrete Bearing Check
            double pedestalArea = B * L;
            double enhancement = eq.BearingEnhancementFactor(basePlateArea, pedestalArea);
            double bearingCap = eq.PedestalBearingCapacity(fcPrime, basePlateArea, enhancement, 0.65);
            _txtBearingCap.Text = bearingCap.ToString("F2", CultureInfo.InvariantCulture);

            double bearingDC = eq.DemandCapacityRatio(pCompTotal, bearingCap);
            SetRatioBox(_txtBearingDC, bearingDC);

            // Step 5: Pedestal Longitudinal Reinforcement
            double asMin = eq.MinimumReinforcementArea(pedestalArea);
            _txtAsMin.Text = asMin.ToString("F3", CultureInfo.InvariantCulture);
            _txtAsProv.Text = AsProv.ToString("F2", CultureInfo.InvariantCulture);
            _txtAsProv.BackColor = AsProv >= asMin ? Color.LightGreen : Color.LightCoral;

            // Step 6: Axial Compression Capacity
            double po = eq.NominalConcentricCompressionStrength(fcPrime, pedestalArea, AsProv, fy);
            double phiPn = eq.DesignAxialCompressionCapacity(po, phiComp, maxAxialFactor);
            _txtPhiPn.Text = phiPn.ToString("F2", CultureInfo.InvariantCulture);

            double axialDC = eq.DemandCapacityRatio(pCompTotal, phiPn);
            SetRatioBox(_txtAxialDC, axialDC);

            // Step 7: Pedestal Tensile Capacity Check
            double phiTn = eq.DesignTensileCapacity(AsProv, fy, 0.90);
            _txtUpliftCap.Text = phiTn.ToString("F2", CultureInfo.InvariantCulture);

            double upliftDC = eq.DemandCapacityRatio(tLeg, phiTn);
            SetRatioBox(_txtUpliftDC, upliftDC);

            // Step 9: Horizontal Shear per Pedestal & Tie Spacing (computed before Step 8 moment demand)
            double vuPed = eq.HorizontalShearPerPedestal(vuTotal, numLegs);
            _txtShearPed.Text = vuPed.ToString("F3", CultureInfo.InvariantCulture);

            double tieSpacing = eq.RequiredTieSpacing(1.0, bMin);
            _txtTieSpacing.Text = tieSpacing.ToString("F1", CultureInfo.InvariantCulture);

            // Step 8: Pedestal P-M Balanced Section Check (ACI 318 / Professor's Method)
            double cbVal, abVal, asbVal, mnbVal;
            double phiMnb = eq.BalancedSectionMomentCapacity(B, L, 3.5, fcPrime, fy, phiComp, out cbVal, out abVal, out asbVal, out mnbVal);
            _txtPM_CbAb.Text = $"{cbVal.ToString("F2", CultureInfo.InvariantCulture)} / {abVal.ToString("F2", CultureInfo.InvariantCulture)}";
            _txtPM_Asb.Text = asbVal.ToString("F2", CultureInfo.InvariantCulture);
            _txtPM_Mnb.Text = mnbVal.ToString("F1", CultureInfo.InvariantCulture);
            _txtPM_PhiMn.Text = phiMnb.ToString("F1", CultureInfo.InvariantCulture);

            double pedMu = Math.Round(vuPed * Hp, 2); // Shear at top of pedestal * clear height Hp
            _txtPM_Mu.Text = pedMu.ToString("F2", CultureInfo.InvariantCulture);

            double pmDC = eq.DemandCapacityRatio(pedMu, phiMnb);
            SetRatioBox(_txtPM_DC, pmDC);

            // Step 10: Pedestal-to-Footing Development Length
            double ld = eq.TensionDevelopmentLength(fy, fcPrime, 1.0);
            _txtFootingLd.Text = ld.ToString("F2", CultureInfo.InvariantCulture);

            double lProv = entity?.FootingAsProv ?? 30.0;
            if (Math.Abs(lProv - 5.28) < 0.01) lProv = 30.0;
            _txtFootingLdProv.Text = lProv.ToString("F2", CultureInfo.InvariantCulture);

            double footingDC = eq.DemandCapacityRatio(ld, lProv);
            SetRatioBox(_txtFootingDC, footingDC);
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

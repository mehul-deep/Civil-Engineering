using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using ClosedXML.Excel;
using WaterTankTool_WFA.Entity;
using WaterTankTool_WFA.Services;
using WaterTankTool_WFA.Solver_Equation;

namespace WaterTankTool_WFA.Output.SpheroidTank
{
    internal class ExportEngineeringSummary
    {
        public void RunExport(IWin32Window owner = null)
        {
            AppState.Load();
            var context = WaterTankDbContext.GetInstance();
            var tankProps = context.TankProperties?.FirstOrDefault();
            var basePlate = context.BasePlateEntity?.FirstOrDefault();
            var anchorBolt = context.AnchorBoltEntity?.FirstOrDefault();
            var ringWall = context.RingWallEntity?.FirstOrDefault();
            var footing = context.FootingEntity?.FirstOrDefault();
            var material = context.MaterialProperties?.FirstOrDefault();
            var baseSegments = context.SegmentProperties?.Where(s => s.SegmentType == "Base").ToList();
            var colSegments = context.SegmentProperties?.Where(s => s.SegmentType == "Cylinder").ToList();

            using var sfd = new SaveFileDialog
            {
                Title = "Export Engineering Summary",
                Filter = "Excel Workbook (*.xlsx)|*.xlsx",
                FileName = $"EngineeringSummary_{DateTime.Now:yyyyMMdd_HHmm}.xlsx",
                AddExtension = true,
                OverwritePrompt = true
            };

            if (sfd.ShowDialog(owner) != DialogResult.OK)
                return;

            using var wb = new XLWorkbook();
            var ws = wb.Worksheets.Add("Engineering Summary");

            int row = 1;

            // Title Block
            ws.Cell(row, 1).Value = "MAGUIRE WATER TANK PROJECT - ENGINEERING DESIGN & CAPACITY SUMMARY";
            ws.Range(row, 1, row, 4).Merge();
            ws.Cell(row, 1).Style.Font.FontName = "Tahoma";
            ws.Cell(row, 1).Style.Font.FontSize = 14;
            ws.Cell(row, 1).Style.Font.Bold = true;
            ws.Cell(row, 1).Style.Fill.BackgroundColor = XLColor.FromHtml("#1F497D");
            ws.Cell(row, 1).Style.Font.FontColor = XLColor.White;
            ws.Cell(row, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            ws.Row(row).Height = 30;
            row += 2;

            // Section 1: General Project & Geometry
            row = AddSectionHeader(ws, row, "1. PROJECT & TANK GEOMETRY OVERVIEW");
            row = AddDataRow(ws, row, "Tank Designation", $"TANK-{tankProps?.TankNumber ?? 1}", "Capacity (MG)", tankProps?.Capacity ?? "100 MG");

            double baseConeDia = (double)(baseSegments?.FirstOrDefault()?.DiameterFinal ?? 0);
            double baseConeHt = (double)(baseSegments?.LastOrDefault()?.HeightFinal ?? 0);
            row = AddDataRow(ws, row, "Base Cone Diameter (ft)", baseConeDia, "Base Cone Height (ft)", baseConeHt);

            double colDia = (double)(colSegments?.FirstOrDefault()?.Diameter ?? 0);
            double colHt = ((double)(colSegments?.LastOrDefault()?.HeightFinal ?? 0)) - ((double)(colSegments?.FirstOrDefault()?.HeightInitial ?? 0));
            row = AddDataRow(ws, row, "Column Diameter (ft)", colDia, "Column Height (ft)", colHt);
            row++;

            // Section 2: Governing Structural Demands
            row = AddSectionHeader(ws, row, "2. GOVERNING STRUCTURAL LOADS & DEMANDS");
            double mu = anchorBolt?.Mu ?? basePlate?.OverturningMoment ?? 0;
            double pu = anchorBolt?.Pu ?? basePlate?.Pu ?? 0;
            double vu = anchorBolt?.Vu ?? 0;
            if (AppState.CurrentTankType == TankType.MultiColumn && (pu <= 0 || mu <= 0 || vu <= 0))
            {
                var (puGov, muGov, vuGov) = new LoadService().GetGoverningLoads();
                if (pu <= 0) pu = puGov;
                if (mu <= 0) mu = muGov;
                if (vu <= 0) vu = vuGov;
            }
            row = AddDataRow(ws, row, "Overturning Moment (Mu) (kip-ft)", Math.Round(mu, 4), "Factored Axial Load (Pu) (kips)", Math.Round(pu, 4));
            row = AddDataRow(ws, row, "Base Shear Force (Vu) (kips)", Math.Round(vu, 4), "Governing Load Factor", "1.667 (Ultimate)");
            row++;

            // Section 3: Anchor Bolt Design (ACI 318-19 Appendix D / Chapter 17)
            if (AppState.CurrentTankType == TankType.MultiColumn)
            {
                row = AddSectionHeader(ws, row, "3. ANCHOR BOLT DESIGN & BREAKOUT CHECK (ACI 318-19 - MULTI-LEG TOWER)");
                var mcEq = new FoundationEquations.MultiColumnAnchorBoltEquations();
                int totalCols = AppState.NoOfColumns > 1
                    ? AppState.NoOfColumns
                    : ((anchorBolt != null && anchorBolt.Ns.HasValue && anchorBolt.Ns.Value > 0) ? anchorBolt.Ns.Value : 4);
                int tensionLegs = mcEq.TensionLegs(totalCols);
                int nb = anchorBolt?.Nb ?? 4;
                double db = anchorBolt?.Db ?? 1.5;
                double dcone = anchorBolt?.Dcone ?? 41.0469;
                double legRadius = mcEq.LegRadiusInches(dcone);
                double abMu = (anchorBolt?.Mu.HasValue == true && anchorBolt.Mu.Value > 0)
                    ? anchorBolt.Mu.Value
                    : ((basePlate?.OverturningMoment.HasValue == true && basePlate.OverturningMoment.Value > 0) ? basePlate.OverturningMoment.Value : mu);
                double totalTension = mcEq.TotalOverturningTension(abMu, legRadius);
                double tensionPerLeg = mcEq.TensionPerLeg(totalTension, tensionLegs);
                double tensionPerBolt = mcEq.TensionPerBolt(tensionPerLeg, nb);

                double fy = anchorBolt?.Fy ?? 36.0;
                double fu = anchorBolt?.Fu ?? 58.0;
                double phi = anchorBolt?.Phi ?? 0.75;
                double requiredArea = mcEq.RequiredSteelArea(tensionPerBolt, phi, fy);
                double boltArea = (anchorBolt != null && anchorBolt.Ab > 0) ? anchorBolt.Ab : mcEq.BoltArea(db);
                double tensionCapacity = mcEq.SteelTensionCapacity(phi, boltArea, fy);

                double boltVu = (anchorBolt != null && anchorBolt.Vu > 0) ? anchorBolt.Vu : vu;
                double shearPerLeg = mcEq.ShearPerLeg(boltVu, totalCols);
                double shearPerBolt = mcEq.ShearPerBolt(shearPerLeg, nb);
                double shearCapacity = mcEq.SteelShearCapacity(phi, boltArea, fy);

                double hef = anchorBolt?.Hef ?? 35.0;
                double fcPrime = anchorBolt?.FcPrime ?? (basePlate?.Fc_prime ?? 4000.0);
                double breakoutCapacity = mcEq.ConcreteBreakoutStrength(phi, 24, fcPrime, hef);

                double washerSize = anchorBolt?.WasherSize ?? 5.0;
                double washerArea = Math.Pow(washerSize, 2);
                double pulloutCapacity = mcEq.PulloutStrength(washerArea, fcPrime);
                double pryoutCapacity = mcEq.PryoutStrength(breakoutCapacity, hef);
                double interaction = mcEq.InteractionRatio(tensionPerBolt, tensionCapacity, shearPerBolt, shearCapacity);

                double pedB = (anchorBolt?.PedestalSize.HasValue == true && anchorBolt.PedestalSize.Value > 0) ? anchorBolt.PedestalSize.Value : 39.0;
                double pedL = (anchorBolt?.PedestalLength.HasValue == true && anchorBolt.PedestalLength.Value > 0) ? anchorBolt.PedestalLength.Value : pedB;
                double bsB = (anchorBolt?.BoltSpacing.HasValue == true && anchorBolt.BoltSpacing.Value > 0) ? anchorBolt.BoltSpacing.Value : 12.0;
                double bsL = (anchorBolt?.BoltSpacingLength.HasValue == true && anchorBolt.BoltSpacingLength.Value > 0) ? anchorBolt.BoltSpacingLength.Value : bsB;

                double calcEdge = Math.Min(mcEq.EdgeDistance(pedB, bsB), mcEq.EdgeDistance(pedL, bsL));
                double edgeDist = (anchorBolt != null && anchorBolt.E.HasValue && anchorBolt.E.Value > 0) ? anchorBolt.E.Value : calcEdge;
                double minEdgeDist = mcEq.MinimumEdgeDistance(db);

                row = AddDataRow(ws, row, "Total Tower Columns / Legs", totalCols, "Tension Resisting Legs", tensionLegs);
                row = AddDataRow(ws, row, "Bolts per Pedestal (Nb)", nb, "Nominal Bolt Diameter (db) (in)", db);
                row = AddDataRow(ws, row, "Column Centerline Dia (Dcl) (ft)", dcone, "Leg Radius from Center (in)", Math.Round(legRadius, 4));
                row = AddDataRow(ws, row, "Overturning Moment (Mu) (kip-ft)", Math.Round(abMu, 4), "Total Overturning Uplift (kips)", Math.Round(totalTension, 4));
                row = AddDataRow(ws, row, "Tension per Leg (kips)", Math.Round(tensionPerLeg, 4), "Tension per Bolt (Tu/bolt) (kips)", Math.Round(tensionPerBolt, 4));
                row = AddDataRow(ws, row, "Shear per Leg (kips)", Math.Round(shearPerLeg, 4), "Shear per Bolt (Vu/bolt) (kips)", Math.Round(shearPerBolt, 4));
                row = AddDataRow(ws, row, "Bolt Yield Strength (Fy) (ksi)", fy, "Bolt Ultimate Strength (Fu) (ksi)", fu);
                row = AddDataRow(ws, row, "Concrete Strength (f'c) (psi)", fcPrime, "Embedment Depth (hef) (in)", hef);
                row = AddDataRow(ws, row, "Required Steel Area (in²)", Math.Round(requiredArea, 4), "Actual Bolt Area (Ab) (in²)", Math.Round(boltArea, 4));
                row = AddDataRow(ws, row, "Tensile Capacity (phi*Ns) (kips)", Math.Round(tensionCapacity, 4), "Shear Capacity (phi*Vs) (kips)", Math.Round(shearCapacity, 4));
                row = AddDataRow(ws, row, "Breakout Capacity (phi*Ncb) (kips)", Math.Round(breakoutCapacity, 4), "Pullout Capacity (Np) (kips)", Math.Round(pulloutCapacity, 4));
                row = AddDataRow(ws, row, "Pryout Capacity (Vcp) (kips)", Math.Round(pryoutCapacity, 4), "Pedestal Size (B x L) (in)", $"{pedB} x {pedL}");
                row = AddDataRow(ws, row, "Bolt Spacing (b x l) (in)", $"{bsB} x {bsL}", "Actual / Min Edge Dist (in)", $"{Math.Round(edgeDist, 2)} / {Math.Round(minEdgeDist, 2)}");
                bool abPass = interaction <= 1.0 && tensionCapacity > tensionPerBolt && shearCapacity > shearPerBolt && breakoutCapacity > tensionPerBolt && pulloutCapacity > tensionPerBolt && pryoutCapacity > shearPerBolt && edgeDist >= minEdgeDist;
                row = AddDataRow(ws, row, "Combined Interaction Ratio", Math.Round(interaction, 4), "Design Status", abPass ? "PASS / OK" : "EXCEEDS CAPACITY");
                row++;
            }
            else
            {
                row = AddSectionHeader(ws, row, "3. ANCHOR BOLT DESIGN & BREAKOUT CHECK (ACI 318-19 - SINGLE-COLUMN STANDPIPE)");
                var scEq = new FoundationEquations.AnchorBoltEquations();
                int nb = anchorBolt?.Nb ?? (basePlate?.Nb ?? 0);
                double db = anchorBolt?.Db ?? 0;
                double dh = anchorBolt?.Dh ?? 0;
                double rb = anchorBolt?.Rb ?? 0;
                row = AddDataRow(ws, row, "Total Anchor Bolts (Nb)", nb, "Bolt Nominal Diameter (db) (in)", db);
                row = AddDataRow(ws, row, "Hole Diameter (dh) (in)", dh, "Bolt Circle Radius (rb) (in/ft)", rb);

                double fy = anchorBolt?.Fy ?? 36;
                double fu = anchorBolt?.Fu ?? 58;
                double fc = anchorBolt?.FcPrime ?? (basePlate?.Fc_prime ?? 4000);
                double hef = anchorBolt?.Hef ?? 24;
                row = AddDataRow(ws, row, "Bolt Yield Strength (Fy) (ksi)", fy, "Bolt Ultimate Strength (Fu) (ksi)", fu);
                row = AddDataRow(ws, row, "Concrete Strength (f'c) (psi)", fc, "Embedment Depth (hef) (in)", hef);

                double totalTensionTu = anchorBolt?.Tu ?? 0;
                if (anchorBolt != null && anchorBolt.Mu.HasValue && anchorBolt.Mu.Value > 0)
                {
                    totalTensionTu = scEq.TotalTensionDemandFromMoment(anchorBolt.Mu.Value, 2.0 * rb);
                }

                double tensionPerBolt = 0;
                string distMethod = anchorBolt?.DistributionMethod ?? "Circular Group";
                if (nb > 0)
                {
                    switch (distMethod)
                    {
                        case "Equal Distribution":
                            tensionPerBolt = scEq.TensionDemandPerBolt_Equal(totalTensionTu, nb);
                            break;
                        case "Effective Bolts":
                            tensionPerBolt = scEq.TensionDemandPerBolt_Effective(totalTensionTu, nb);
                            break;
                        case "Circular Group":
                        default:
                            tensionPerBolt = scEq.TensionDemandPerBolt_CircularGroup(totalTensionTu, nb);
                            break;
                    }
                }

                double boltVu = anchorBolt?.Vu ?? 0;
                double shearPerBolt = nb > 0 ? scEq.ShearDemandPerBolt(boltVu, nb) : 0;
                row = AddDataRow(ws, row, "Total Uplift Tension (Tu) (kips)", Math.Round(totalTensionTu, 4), "Distribution Method", distMethod);
                row = AddDataRow(ws, row, "Tension Demand / Bolt (Nua) (kips)", Math.Round(tensionPerBolt, 4), "Shear Demand / Bolt (Vua) (kips)", Math.Round(shearPerBolt, 4));

                double tensileCapacity = 0;
                if (anchorBolt != null && anchorBolt.Fu.HasValue) tensileCapacity = scEq.TensileDesignStrengthUltimate(db, anchorBolt.Fu.Value, anchorBolt.Phi ?? 0.75);
                else if (anchorBolt != null && anchorBolt.Fy.HasValue) tensileCapacity = scEq.TensileDesignStrength(db, anchorBolt.Fy.Value, anchorBolt.Phi ?? 0.75);

                double shearCapacity = 0;
                if (anchorBolt != null && anchorBolt.Fu.HasValue) shearCapacity = scEq.ShearDesignStrengthUltimate(db, anchorBolt.Fu.Value, anchorBolt.Phi ?? 0.75);
                else if (anchorBolt != null && anchorBolt.Fy.HasValue) shearCapacity = scEq.ShearDesignStrength(db, anchorBolt.Fy.Value, anchorBolt.Phi ?? 0.75);

                double breakoutCapacity = scEq.ConcreteBreakoutStrength(24, fc, hef) / 1000.0 * (anchorBolt?.Phi ?? 0.75);
                double breakoutUtil = breakoutCapacity > 0 ? scEq.ConcreteBreakoutUtilization(tensionPerBolt, breakoutCapacity / (anchorBolt?.Phi ?? 0.75), anchorBolt?.Phi ?? 0.75) : 0;

                row = AddDataRow(ws, row, "Tensile Design Strength (phi*Nn) (kips)", Math.Round(tensileCapacity, 4), "Shear Design Strength (phi*Vn) (kips)", Math.Round(shearCapacity, 4));
                row = AddDataRow(ws, row, "Breakout Strength (phi*Ncb) (kips)", Math.Round(breakoutCapacity, 4), "Breakout Utilization Ratio", Math.Round(breakoutUtil, 4));

                double interaction = 0.0;
                string status = "OK";
                if (tensileCapacity > 0 && shearCapacity > 0)
                {
                    interaction = scEq.InteractionCheck(tensionPerBolt, tensileCapacity, shearPerBolt, shearCapacity);
                    if (interaction > 1.0) status = "EXCEEDS CAPACITY";
                }
                row = AddDataRow(ws, row, "Combined Interaction Ratio", Math.Round(interaction, 4), "Design Status", status);
                row++;
            }

            // Section 4: Base Plate Design (AISC LRFD Annular Strip Method)
            if (AppState.CurrentTankType == TankType.MultiColumn)
            {
                row = AddSectionHeader(ws, row, "4. BASE PLATE DESIGN & BEARING STRESS (AISC LRFD - MULTI-LEG TOWER)");
                var mcBpEq = new FoundationEquations.MultiColumnBasePlateEquations();
                int totalLegs = AppState.NoOfColumns > 1
                    ? AppState.NoOfColumns
                    : ((anchorBolt != null && anchorBolt.Ns.HasValue && anchorBolt.Ns.Value > 0) ? anchorBolt.Ns.Value : 4);
                double p = (anchorBolt?.PedestalSize.HasValue == true && anchorBolt.PedestalSize.Value > 0) ? anchorBolt.PedestalSize.Value : 39.0;
                double l = (anchorBolt?.PedestalLength.HasValue == true && anchorBolt.PedestalLength.Value > 0) ? anchorBolt.PedestalLength.Value : p;
                double d_o = (basePlate != null && basePlate.Ro > 0) ? basePlate.Ro : 30.0;
                double dpip = (basePlate != null && basePlate.Dbp > 0) ? basePlate.Dbp : 20.04;
                double t = (basePlate != null && basePlate.T > 0) ? basePlate.T : 1.50;
                double fy = (basePlate != null && basePlate.Fy > 0) ? basePlate.Fy : 36.0;
                double fcPrimePsi = (basePlate != null && basePlate.Fc_prime > 0) ? basePlate.Fc_prime : (anchorBolt?.FcPrime ?? 4000.0);
                double fcPrimeKsi = fcPrimePsi > 100 ? fcPrimePsi / 1000.0 : fcPrimePsi;
                double totalMuKipFt = (basePlate?.OverturningMoment.HasValue == true && basePlate.OverturningMoment.Value > 0)
                    ? basePlate.OverturningMoment.Value
                    : mu;
                double totalPuKips = (basePlate?.Pu.HasValue == true && basePlate.Pu.Value > 0)
                    ? basePlate.Pu.Value
                    : pu;

                double a1 = mcBpEq.BasePlateArea(d_o);
                double a2 = mcBpEq.PedestalArea(p, l);
                double fp = mcBpEq.MaximumBearingStress(fcPrimeKsi, a2, a1, 0.65);
                double fpLimit = mcBpEq.BearingStressLimit(fcPrimeKsi, 0.65);
                double pn = mcBpEq.BearingCapacity(fp, a1);

                double muPedFt = mcBpEq.FactoredMomentPerPedestal(totalMuKipFt, totalLegs);
                double muPedIn = mcBpEq.ConvertMomentToKipIn(muPedFt);
                double puPed = totalLegs > 0 ? Math.Round(totalPuKips / totalLegs, 2) : totalPuKips;
                double puComp = mcBpEq.AppliedLoadPerCompressionPedestal(totalPuKips, totalLegs);
                double eVal = mcBpEq.EquivalentEccentricity(muPedIn, puPed);
                double nLimit = mcBpEq.BearingConditionLimit(d_o);

                double colArea = mcBpEq.ColumnBearingArea(dpip);
                double qVal = mcBpEq.BearingPressure(puPed, colArea);
                double mVal = mcBpEq.PlateProjection(d_o, dpip);
                double mplu = mcBpEq.StripPlasticMoment(qVal, mVal);
                double treq = mcBpEq.RequiredThickness(mplu, fy, 0.90);

                double volPerPlate = a1 * t;
                double weightPerPlate = (volPerPlate / 1728.0) * 0.490;
                double totalWeight = weightPerPlate * totalLegs;

                row = AddDataRow(ws, row, "Tower Supporting Legs (Ns)", totalLegs, "Pipe Column Diameter Dpip (in)", dpip);
                row = AddDataRow(ws, row, "Outer Diameter Do (in)", d_o, "Pedestal Size B x L (in)", $"{p} x {l}");
                row = AddDataRow(ws, row, "Base Plate Area A1 (in²)", Math.Round(a1, 4), "Supporting Area A2 (in²)", Math.Round(a2, 4));
                row = AddDataRow(ws, row, "Bearing Stress Fp (ksi)", Math.Round(fp, 4), "Bearing Stress Limit (ksi)", Math.Round(fpLimit, 4));
                row = AddDataRow(ws, row, "Bearing Capacity Pn (kips)", Math.Round(pn, 4), "Max Compression Load Pu,comp (kips)", Math.Round(puComp, 4));
                row = AddDataRow(ws, row, "Factored Axial Load Pu,ped (kips)", Math.Round(puPed, 4), "Factored Moment Mu,ped (kip-ft)", Math.Round(muPedFt, 4));
                row = AddDataRow(ws, row, "Equivalent Eccentricity e (in)", Math.Round(eVal, 4), "Bearing Limit N/6 (in)", Math.Round(nLimit, 4));
                row = AddDataRow(ws, row, "Bearing Pressure Demand q (ksi)", Math.Round(qVal, 4), "Cantilever Projection m (in)", Math.Round(mVal, 4));
                row = AddDataRow(ws, row, "Plastic Moment Mplu (kip-in/in)", Math.Round(mplu, 4), "Required Thickness treq (in)", Math.Round(treq, 4));
                row = AddDataRow(ws, row, "Provided Plate Thickness t (in)", t, "Total Weight across all Legs (kips)", Math.Round(totalWeight, 4));
                row = AddDataRow(ws, row, "Base Plate Design Status", (t >= treq && pn >= puComp && fp <= fpLimit) ? "PASS / OK" : "CHECK THICKNESS / BEARING", "Weight per Plate (kips)", Math.Round(weightPerPlate, 4));
                row++;
            }
            else
            {
                row = AddSectionHeader(ws, row, "4. BASE PLATE DESIGN & BEARING STRESS (AISC LRFD - SINGLE-COLUMN STANDPIPE)");
                var scBpEq = new FoundationEquations.BasePlateEquations();
                double dbp = basePlate?.Dbp ?? (baseConeDia * 12);
                double ro = basePlate?.Ro ?? ((baseConeDia * 12 / 2) + 7);
                double ri = basePlate?.Ri ?? (ro - 12);
                double wrw = basePlate?.Wrw ?? 1.5;
                row = AddDataRow(ws, row, "Base Plate Diameter (Dbp) (in)", dbp, "Ring Wall Width (Wrw) (ft)", wrw);
                row = AddDataRow(ws, row, "Outside Radius (Ro) (in)", ro, "Inside Radius (Ri) (in)", ri);

                double grossArea = scBpEq.GrossArea(ro, ri, basePlate?.Theta ?? 360.0);
                double netArea = scBpEq.NetArea(ro, ri, basePlate?.Theta ?? 360.0, basePlate?.Nh ?? 0, basePlate?.Dh ?? 0);
                double areaA1 = grossArea * 144.0;
                double x1 = (ro - ri) * 12.0;
                double x2 = (wrw * 12.0);

                double fcPrimeKsi = (basePlate?.Fc_prime ?? 4000) > 100 ? (basePlate?.Fc_prime ?? 4000) / 1000.0 : (basePlate?.Fc_prime ?? 4000);
                double fp = (basePlate != null && basePlate.A2.HasValue && basePlate.A2.Value > 0)
                    ? scBpEq.MaximumDesignBearingStress(fcPrimeKsi, basePlate.A2.Value, areaA1, 0.90)
                    : scBpEq.MaximumDesignBearingStress(fcPrimeKsi, x2, x1, 0.90);

                double a2 = basePlate?.A2 ?? (x2 * x2);
                double bearUtil = basePlate?.BearingUtilization ?? 0;
                row = AddDataRow(ws, row, "Supporting Area A2 (sq in)", Math.Round(a2, 4), "Bearing Stress Demand (fp) (ksi)", Math.Round(fp, 4));

                double bpPu = basePlate?.Pu ?? pu;
                double bpMu = basePlate?.OverturningMoment ?? mu;
                double mKipIn = scBpEq.ConvertMomentToKipIn(bpMu);
                double mStrip = scBpEq.CircumferentialMomentPerUnitStrip(mKipIn, dbp);
                double eVal = scBpEq.EquivalentEccentricity(mStrip, bpPu, dbp);
                double bearingLimit = scBpEq.BearingConditionLimit(x1);
                double mCritical = scBpEq.CriticalSection(x1);
                double mPlu = scBpEq.StripPlasticMoment(mStrip);
                double treq = scBpEq.RequiredThickness(mPlu, basePlate?.Fy ?? 36.0, 0.90);

                row = AddDataRow(ws, row, "Circumferential Moment Mstrip (kip-in/in)", Math.Round(mStrip, 4), "Equivalent Eccentricity e (in)", Math.Round(eVal, 4));
                row = AddDataRow(ws, row, "Bearing Condition Limit N/6 (in)", Math.Round(bearingLimit, 4), "Critical Section Cantilever m (in)", Math.Round(mCritical, 4));
                row = AddDataRow(ws, row, "Strip Plastic Moment Mplu (kip-in/in)", Math.Round(mPlu, 4), "Design Bearing Strength (phi Pp) (kips)", Math.Round(basePlate?.Phi_Pp ?? 0, 4));

                double t = basePlate?.T ?? 0;
                double thkUtil = basePlate?.ThicknessUtilization ?? (t > 0 ? treq / t : 0);
                row = AddDataRow(ws, row, "Actual Plate Thickness (t) (in)", t, "Required Thickness (treq) (in)", Math.Round(treq, 4));
                row = AddDataRow(ws, row, "Thickness Utilization Ratio", Math.Round(thkUtil, 4), "Plate Compactness Status", thkUtil <= 1.0 ? "COMPACT / OK" : "CHECK THICKNESS");
                row++;
            }

            int nextSection = 5;

            // Multi-Column Only: Section 5 (Pedestal) & Section 6 (Footing)
            if (AppState.CurrentTankType == TankType.MultiColumn)
            {
                int numLegs = AppState.NoOfColumns > 1
                    ? AppState.NoOfColumns
                    : ((anchorBolt != null && anchorBolt.Ns.HasValue && anchorBolt.Ns.Value > 0) ? anchorBolt.Ns.Value : 4);

                // --- SECTION 5: PEDESTAL DESIGN (ACI 318-19) ---
                row = AddSectionHeader(ws, row, $"{nextSection++}. REINFORCED CONCRETE PEDESTAL DESIGN (ACI 318-19 - MULTI-LEG TOWER)");
                var pedEq = new FoundationEquations.MultiColumnPedestalEquations();
                var abEq = new FoundationEquations.MultiColumnAnchorBoltEquations();

                double autoB = (anchorBolt?.PedestalSize.HasValue == true && anchorBolt.PedestalSize.Value > 0) ? anchorBolt.PedestalSize.Value : 39.0;
                double autoL = (anchorBolt?.PedestalLength.HasValue == true && anchorBolt.PedestalLength.Value > 0) ? anchorBolt.PedestalLength.Value : autoB;
                double pedB = (ringWall?.PedestalSizeB.HasValue == true && ringWall.PedestalSizeB.Value > 0) ? ringWall.PedestalSizeB.Value : autoB;
                double pedL = (ringWall?.PedestalSizeL.HasValue == true && ringWall.PedestalSizeL.Value > 0) ? ringWall.PedestalSizeL.Value : autoL;
                double bMin = Math.Min(pedB, pedL);
                double hpFt = (ringWall?.Hp.HasValue == true && ringWall.Hp.Value > 0) ? ringWall.Hp.Value : 7.417;

                double bpArea = (basePlate != null && basePlate.Ro > 0) ? (Math.PI * Math.Pow(basePlate.Ro, 2) / 4.0) : 706.86;
                double pedFc = (ringWall?.FcPrime.HasValue == true && ringWall.FcPrime.Value > 0) ? ringWall.FcPrime.Value : 4.0;
                double pedFy = (ringWall?.Fy.HasValue == true && ringWall.Fy.Value > 0) ? ringWall.Fy.Value : 60.0;
                double phiComp = (ringWall?.PhiCompression.HasValue == true && ringWall.PhiCompression.Value > 0) ? ringWall.PhiCompression.Value : 0.65;
                bool isSpiral = Math.Abs(phiComp - 0.75) < 0.01;
                double maxAxialFactor = isSpiral ? 0.85 : 0.80;
                double gammaC = (ringWall?.GammaC.HasValue == true && ringWall.GammaC.Value > 0) ? ringWall.GammaC.Value : 150.0;
                double asProv = (ringWall?.PedestalAsProv.HasValue == true && ringWall.PedestalAsProv.Value > 0) ? ringWall.PedestalAsProv.Value : 7.92;

                double lu_b = (hpFt * 12.0) / bMin;
                double rGyr = pedEq.RadiusOfGyrationSquare(bMin);
                double klu_r = (2.0 * (hpFt * 12.0)) / rGyr;

                double pGrav = pedEq.GravityAxialLoadPerLeg(pu, numLegs);
                double coneDiamFt = (anchorBolt?.Dcone.HasValue == true && anchorBolt.Dcone.Value > 0) ? anchorBolt.Dcone.Value : 41.0469;
                double tLeg = Math.Max(0, abEq.TensionPerLeg(abEq.TotalOverturningTension(mu, coneDiamFt * 6.0), abEq.TensionLegs(numLegs)));

                double wPed = pedEq.PedestalSelfWeight(pedB, pedL, hpFt, gammaC);
                double wPedFactored = pedEq.FactoredPedestalSelfWeight(wPed);
                double pCompTotal = pGrav + wPedFactored;

                double pedArea = pedB * pedL;
                double bearEnh = pedEq.BearingEnhancementFactor(bpArea, pedArea);
                double pedBearCap = pedEq.PedestalBearingCapacity(pedFc, bpArea, bearEnh, 0.65);
                double pedBearDC = pedEq.DemandCapacityRatio(pCompTotal, pedBearCap);

                double pedAsMin = pedEq.MinimumReinforcementArea(pedArea);
                double po = pedEq.NominalConcentricCompressionStrength(pedFc, pedArea, asProv, pedFy);
                double phiPn = pedEq.DesignAxialCompressionCapacity(po, phiComp, maxAxialFactor);
                double axialDC = pedEq.DemandCapacityRatio(pCompTotal, phiPn);

                double phiTn = pedEq.DesignTensileCapacity(asProv, pedFy, 0.90);
                double upliftDC = pedEq.DemandCapacityRatio(tLeg, phiTn);

                double vuPed = pedEq.HorizontalShearPerPedestal(vu, numLegs);
                double tieSpacing = pedEq.RequiredTieSpacing(1.0, bMin);

                double cbVal, abVal, asbVal, mnbVal;
                double phiMnb = pedEq.BalancedSectionMomentCapacity(pedB, pedL, 3.5, pedFc, pedFy, phiComp, out cbVal, out abVal, out asbVal, out mnbVal);
                double pedMu = Math.Round(vuPed * hpFt, 2);
                double pmDC = pedEq.DemandCapacityRatio(pedMu, phiMnb);

                double ld = pedEq.TensionDevelopmentLength(pedFy, pedFc, 1.0);
                double lProv = ringWall?.FootingAsProv ?? 30.0;
                if (Math.Abs(lProv - 5.28) < 0.01) lProv = 30.0;
                double ldDC = pedEq.DemandCapacityRatio(ld, lProv);

                bool pedAllPass = asProv >= pedAsMin && pedBearDC <= 1.0 && axialDC <= 1.0 && upliftDC <= 1.0 && pmDC <= 1.0 && ldDC <= 1.0;

                row = AddDataRow(ws, row, "Pedestal Size B x L (in)", $"{pedB} x {pedL}", "Pedestal Clear Height Hp (ft)", Math.Round(hpFt, 4));
                row = AddDataRow(ws, row, "Concrete Strength f'c (ksi)", pedFc, "Reinforcing Steel fy (ksi)", pedFy);
                row = AddDataRow(ws, row, "Transverse Reinforcement (phi)", isSpiral ? "0.75 (Spirals)" : "0.65 (Tied)", "Classification lu/b_min (<= 3.0)", Math.Round(lu_b, 2));
                row = AddDataRow(ws, row, "Slenderness k*lu/r (<= 22)", Math.Round(klu_r, 2), "Gravity Axial Load/Leg (kips)", Math.Round(pGrav, 2));
                row = AddDataRow(ws, row, "Max Compression Demand (kips)", Math.Round(pCompTotal, 2), "Overturning Tension/Leg (kips)", Math.Round(tLeg, 2));
                row = AddDataRow(ws, row, "Bearing Capacity phi*Pn (kips)", Math.Round(pedBearCap, 2), "Bearing D/C Ratio", Math.Round(pedBearDC, 4));
                row = AddDataRow(ws, row, "Min Longitudinal Steel As,min (in²)", Math.Round(pedAsMin, 3), "Provided Steel As,prov (in²)", Math.Round(asProv, 2));
                row = AddDataRow(ws, row, "Axial Compression Cap. phi*Pn (kips)", Math.Round(phiPn, 2), "Axial Compression D/C Ratio", Math.Round(axialDC, 4));
                row = AddDataRow(ws, row, "Tensile Capacity phi*Tn (kips)", Math.Round(phiTn, 2), "Uplift Tension D/C Ratio", Math.Round(upliftDC, 4));
                row = AddDataRow(ws, row, "Balanced Section cb / ab (in)", $"{cbVal:F2} / {abVal:F2}", "Design Moment Cap. phi*Mnb (kip-ft)", Math.Round(phiMnb, 1));
                row = AddDataRow(ws, row, "Pedestal Moment Demand Mu (kip-ft)", Math.Round(pedMu, 2), "P-M Interaction D/C Ratio", Math.Round(pmDC, 4));
                row = AddDataRow(ws, row, "Horizontal Shear/Leg Vu,ped (kips)", Math.Round(vuPed, 3), "Max Tie Spacing s_max (in)", Math.Round(tieSpacing, 1));
                row = AddDataRow(ws, row, "Tension Dev. Length ld / l_prov (in)", $"{ld:F2} / {lProv:F2}", "Pedestal Design Status", pedAllPass ? "PASS / OK" : "CHECK PEDESTAL");
                row++;

                // --- SECTION 6: SPREAD FOOTING DESIGN (ACI 318-19) ---
                row = AddSectionHeader(ws, row, $"{nextSection++}. ISOLATED SPREAD FOOTING DESIGN (ACI 318-19 - MULTI-LEG TOWER)");
                var ftEq = new FootingEquations();

                double hpFoot = (footing?.PedestalHeightHp.HasValue == true && footing.PedestalHeightHp.Value > 0)
                    ? footing.PedestalHeightHp.Value
                    : ((ringWall?.Hp.HasValue == true && ringWall.Hp.Value > 0) ? ringWall.Hp.Value : 5.5);
                double ftFc = (footing?.FcPrime.HasValue == true && footing.FcPrime.Value > 0) ? footing.FcPrime.Value : pedFc;
                double ftFy = (footing?.Fy.HasValue == true && footing.Fy.Value > 0) ? footing.Fy.Value : pedFy;
                double alphaS = (footing?.AlphaS.HasValue == true && footing.AlphaS.Value > 0) ? footing.AlphaS.Value : 40.0;

                double ftB = (footing?.FootingSizeB.HasValue == true && footing.FootingSizeB.Value > 0) ? footing.FootingSizeB.Value : 13.5;
                double ftL = (footing?.FootingSizeL.HasValue == true && footing.FootingSizeL.Value > 0) ? footing.FootingSizeL.Value : 13.5;
                double ftH = (footing?.FootingThickness.HasValue == true && footing.FootingThickness.Value > 0) ? footing.FootingThickness.Value : 30.0;
                double ftCover = (footing?.ConcreteCover.HasValue == true && footing.ConcreteCover.Value > 0) ? footing.ConcreteCover.Value : 3.0;
                double qAllow = (footing?.Qallow.HasValue == true && footing.Qallow.Value > 0) ? footing.Qallow.Value : 3.0;
                double muFriction = (footing?.FrictionCoeff.HasValue == true && footing.FrictionCoeff.Value > 0) ? footing.FrictionCoeff.Value : 0.50;
                double bottomAs = (footing?.BottomRebarArea.HasValue == true && footing.BottomRebarArea.Value > 0) ? footing.BottomRebarArea.Value : 0.677;
                double ftDb = (footing?.RebarDiameter.HasValue == true && footing.RebarDiameter.Value > 0) ? footing.RebarDiameter.Value : 1.0;
                double dowelAs = (footing?.TopRebarArea.HasValue == true && footing.TopRebarArea.Value > 0) ? footing.TopRebarArea.Value : asProv;
                double dbDowel = (footing?.DowelDiameter.HasValue == true && footing.DowelDiameter.Value > 0) ? footing.DowelDiameter.Value : 0.75;

                double pLeg = ftEq.FootingGravityLoad(pu, numLegs);
                double pedWt = ftEq.PedestalSelfWeight(pedB, pedL, hpFoot, gammaC);
                double pedWtFactored = 1.2 * pedWt;
                double pFootDesign = ftEq.FootingDesignLoad(pLeg, pedWtFactored);

                double areaReq = ftEq.RequiredFootingArea(pFootDesign, qAllow);
                double areaProv = ftB * ftL;
                double qApplied = ftEq.AppliedSoilPressure(pFootDesign, areaProv);
                double soilDC = ftEq.DemandCapacityRatio(qApplied, qAllow);

                double vLeg = vu / numLegs;
                double fsSliding = ftEq.SlidingFactorOfSafety(muFriction, pFootDesign, vLeg);

                double dEff = ftEq.EffectiveDepth(ftH, ftCover, ftDb);
                double b_o = ftEq.CriticalPunchingPerimeter(pedB, pedL, dEff);
                double a_o = ftEq.AreaInsideCriticalPerimeter(pedB, pedL, dEff);
                double vuPunch = ftEq.FactoredPunchingShear(pFootDesign, qApplied, a_o);
                double phiVcPunch = ftEq.DesignPunchingShearCapacity(ftFc * 1000.0, pedB, pedL, b_o, dEff, alphaS);
                double punchDC = ftEq.DemandCapacityRatio(vuPunch, phiVcPunch);

                double cantProj = ftEq.GoverningCantileverProjection(ftB, ftL, pedB, pedL);
                double vuOneWay = ftEq.OneWayShearForcePerFt(qApplied, cantProj, dEff);
                double phiVcOneWay = ftEq.DesignOneWayShearCapacityPerFt(ftFc * 1000.0, dEff);
                double oneWayDC = ftEq.DemandCapacityRatio(vuOneWay, phiVcOneWay);

                double muFlexFt = ftEq.FlexureMomentPerFt(qApplied, cantProj);
                double muFlexIn = muFlexFt * 12.0;
                double asReq = ftEq.RequiredFlexuralSteelPerFt(muFlexIn, ftFc, ftFy, dEff);
                double asMin = ftEq.MinimumReinforcementPerFt(ftH);
                double asDesign = Math.Max(asReq, asMin);
                double flexSteelDC = ftEq.DemandCapacityRatio(asDesign, bottomAs);

                double phiMnIn = ftEq.DesignFlexuralCapacityKipInPerFt(bottomAs, ftFc, ftFy, dEff);
                double flexMomDC = ftEq.DemandCapacityRatio(muFlexIn, phiMnIn);

                double n1Bear = ftEq.PedestalBearingCapacity(ftFc, pedB, pedL);
                double ftPedBearDC = ftEq.DemandCapacityRatio(pFootDesign, n1Bear);

                double asDowelMin = ftEq.DowelMinimumArea(pedB, pedL);
                double dowelDC = ftEq.DemandCapacityRatio(asDowelMin, dowelAs);
                double ldc = ftEq.DevelopmentLength(ftFy * 1000.0, ftFc * 1000.0, dbDowel);

                bool ftAllPass = soilDC <= 1.0 && fsSliding >= 1.5 && punchDC <= 1.0 && oneWayDC <= 1.0 && flexSteelDC <= 1.0 && flexMomDC <= 1.0 && ftPedBearDC <= 1.0 && dowelDC <= 1.0;

                row = AddDataRow(ws, row, "Footing Dimensions B x L (ft)", $"{Math.Round(ftB, 4)} x {Math.Round(ftL, 4)}", "Footing Thickness h / Cover cc (in)", $"{ftH} / {ftCover}");
                row = AddDataRow(ws, row, "Gravity Load/Leg P_leg (kips)", Math.Round(pLeg, 2), "Factored Pedestal Wt 1.2*Wp (kips)", Math.Round(pedWtFactored, 2));
                row = AddDataRow(ws, row, "Design Footing Load Pc (kips)", Math.Round(pFootDesign, 2), "Effective Depth d (in)", Math.Round(dEff, 2));
                row = AddDataRow(ws, row, "Required Area A_req (ft²)", Math.Round(areaReq, 2), "Provided Area A_f (ft²)", Math.Round(areaProv, 2));
                row = AddDataRow(ws, row, "Soil Pressure q_u / q_allow (ksf)", $"{qApplied:F3} / {qAllow:F2}", "Soil Bearing D/C Ratio", Math.Round(soilDC, 4));
                row = AddDataRow(ws, row, "Shear/Leg V_leg (kips)", Math.Round(vLeg, 2), "Sliding Factor of Safety (>= 1.5)", Math.Round(fsSliding, 2));
                row = AddDataRow(ws, row, "Punching Perimeter bo (in) / Ao (ft²)", $"{b_o:F2} / {a_o:F2}", "Punching Demand Vu / Cap. phi*Vc (kips)", $"{vuPunch:F2} / {phiVcPunch:F1}");
                row = AddDataRow(ws, row, "Punching Shear D/C Ratio", Math.Round(punchDC, 4), "Cantilever Projection l (ft)", Math.Round(cantProj, 3));
                row = AddDataRow(ws, row, "1-Way Shear Vu / Cap. phi*Vc (kip/ft)", $"{vuOneWay:F3} / {phiVcOneWay:F2}", "One-Way Shear D/C Ratio", Math.Round(oneWayDC, 4));
                row = AddDataRow(ws, row, "Flexure Mu (kip-ft/ft) / (kip-in/ft)", $"{muFlexFt:F2} / {muFlexIn:F2}", "As,req / As,min / Prov (in²/ft)", $"{asReq:F3} / {asMin:F3} / {bottomAs:F3}");
                row = AddDataRow(ws, row, "Flexural Cap. phi*Mn (kip-in/ft)", Math.Round(phiMnIn, 1), "Flexure Moment D/C Ratio", Math.Round(flexMomDC, 4));
                row = AddDataRow(ws, row, "Pedestal Bearing N1 (kips)", Math.Round(n1Bear, 1), "Pedestal Bearing D/C Ratio", Math.Round(ftPedBearDC, 4));
                row = AddDataRow(ws, row, "Dowel Steel As,min / Prov (in²)", $"{asDowelMin:F3} / {dowelAs:F2}", "Dowel Steel D/C Ratio", Math.Round(dowelDC, 4));
                row = AddDataRow(ws, row, "Comp. Dev. Length ldc (in)", Math.Round(ldc, 2), "Footing Design Status", ftAllPass ? "PASS / OK" : "CHECK FOOTING");
                row++;
            }
            else
            {
                // Single-Column Only: Section 5 (Annular Concrete Ring Wall — Final Updated Ring Wall.pdf, API 650 Annex B + ACI 318-19)
                row = AddSectionHeader(ws, row, $"{nextSection++}. ANNULAR CONCRETE RING WALL FOUNDATION DESIGN (API 650 ANNEX B / ACI 318-19 - SINGLE-LEG)");
                var rwEq = new FoundationEquations.RingWallEquations();
                var (puGov, muGov, vuGov) = new LoadService().GetGoverningLoads();

                bool isFinalSchema = ringWall != null && (ringWall.ScSchemaVersion ?? 0) >= 3;

                double rwP = (isFinalSchema && ringWall!.ScPu.HasValue && ringWall.ScPu.Value > 0)
                    ? ringWall.ScPu.Value
                    : (puGov > 0 ? puGov : (pu > 0 ? pu : (basePlate?.Pu ?? 1653.556)));
                double rwMu = (isFinalSchema && ringWall!.ScMu.HasValue && ringWall.ScMu.Value > 0)
                    ? ringWall.ScMu.Value
                    : (muGov > 0 ? muGov : (mu > 0 ? mu : (basePlate?.OverturningMoment ?? 2903.3789)));
                double rwVu = (isFinalSchema && ringWall!.ScVu.HasValue && ringWall.ScVu.Value > 0)
                    ? ringWall.ScVu.Value
                    : (vuGov > 0 ? vuGov : (vu > 0 ? vu : 53.43));

                double coneDiamFt = 21.0;
                if (basePlate != null && basePlate.Dbp > 0)
                    coneDiamFt = basePlate.Dbp;
                else if (baseConeDia > 0)
                    coneDiamFt = baseConeDia;
                else if (anchorBolt != null && anchorBolt.Rb > 0)
                    coneDiamFt = Math.Round(2.0 * anchorBolt.Rb - 0.5, 2);

                double dcl = coneDiamFt > 0 ? coneDiamFt : ((isFinalSchema && ringWall!.ScDcl.HasValue && ringWall.ScDcl.Value > 0) ? ringWall.ScDcl.Value : 21.0);
                double tw = (basePlate?.Wrw.HasValue == true && basePlate.Wrw.Value >= 1.0)
                    ? basePlate.Wrw.Value
                    : ((isFinalSchema && ringWall!.Trw >= 1.0) ? ringWall.Trw : 2.0);
                double hw = (isFinalSchema && ringWall!.Hw.HasValue && ringWall.Hw.Value > 0) ? ringWall.Hw.Value : 9.0;
                double hfFt = (footing?.FootingThickness.HasValue == true && footing.FootingThickness.Value > 0)
                    ? (footing.FootingThickness.Value / 12.0)
                    : ((isFinalSchema && ringWall!.ScHf.HasValue && ringWall.ScHf.Value > 0) ? ringWall.ScHf.Value : 3.0);
                double coverIn = (isFinalSchema && ringWall!.Cc > 0) ? ringWall.Cc : 3.0;

                double fcPsi = (isFinalSchema && ringWall!.ScFcPrime.HasValue && ringWall.ScFcPrime.Value > 0)
                    ? (ringWall.ScFcPrime.Value > 100 ? ringWall.ScFcPrime.Value : ringWall.ScFcPrime.Value * 1000.0)
                    : 4000.0;
                double fcKsi = fcPsi / 1000.0;
                double fyKsi = (isFinalSchema && ringWall!.ScFy.HasValue && ringWall.ScFy.Value > 0) ? ringWall.ScFy.Value : 60.0;
                double gammaC = (isFinalSchema && ringWall!.ScGammaC.HasValue && ringWall.ScGammaC.Value > 0) ? ringWall.ScGammaC.Value : 150.0;
                double gammaSoil = (isFinalSchema && ringWall!.ScGammaSoil.HasValue && ringWall.ScGammaSoil.Value > 0) ? ringWall.ScGammaSoil.Value : 125.0;
                double ka1 = (isFinalSchema && ringWall!.ScKa.HasValue && ringWall.ScKa.Value > 0) ? ringWall.ScKa.Value : 0.30;
                double ka2 = 0.50;
                int soilCaseMode = 1; // Driven directly by selected Active Earth Coeff. Ka (0.30, 0.50, or custom)

                string vertBarLbl = (isFinalSchema && !string.IsNullOrWhiteSpace(ringWall!.VertBarLabel)) ? ringWall.VertBarLabel! : "#5";
                double vertBarArea = (isFinalSchema && ringWall!.VertBarArea.HasValue && ringWall.VertBarArea.Value > 0) ? ringWall.VertBarArea.Value : 0.31;
                double dbVertIn = rwEq.BarDiameterFromLabelIn(vertBarLbl);

                string hoopBarLbl = (isFinalSchema && !string.IsNullOrWhiteSpace(ringWall!.HoopBarLabel)) ? ringWall.HoopBarLabel! : "#5";
                double hoopBarArea = (isFinalSchema && ringWall!.HoopBarArea.HasValue && ringWall.HoopBarArea.Value > 0) ? ringWall.HoopBarArea.Value : 0.31;
                double dbHoopIn = rwEq.BarDiameterFromLabelIn(hoopBarLbl);

                // Step 1: Geometry & Self-Weight
                double doFt = rwEq.OuterDiameterFt(dcl, tw);
                double diFt = rwEq.InnerDiameterFt(dcl, tw);
                double roFt = rwEq.OuterRadiusFromDiamFt(doFt);
                double riFt = rwEq.InnerRadiusFromDiamFt(diFt);
                double rmFt = rwEq.CenterlineRadiusFromDiamFt(dcl);
                double roIn = roFt * 12.0;
                double riIn = riFt * 12.0;
                double agFt2 = rwEq.RingWallCrossSectionalAreaFt2(doFt, diFt);
                double agIn2 = rwEq.AnnularGrossAreaIn2(doFt, diFt);
                double vwFt3 = rwEq.AnnularVolumeExactFt3(agFt2, hw);
                double wwKips = rwEq.AnnularWeightKips(vwFt3, gammaC);
                double wwFactored = Math.Round(1.2 * wwKips, 3);
                double puTotalKips = rwP + wwFactored;
                bool apiGeomPass = tw >= 1.0 && hw >= 2.0 && fcPsi >= 3000.0;

                // Step 2: Annular Section Properties & Elastic Stresses
                double eccFt = rwEq.AnnularLoadEccentricityFt(rwMu, rwP);
                double eccIn = rwEq.AnnularLoadEccentricityIn(rwMu, rwP);
                double ixFt4 = rwEq.AnnularMomentOfInertiaFt4(roFt, riFt);
                double ixIn4 = rwEq.AnnularMomentOfInertiaIn4(roFt, riFt);
                double sxFt3 = rwEq.AnnularSectionModulusFt3(ixFt4, roFt);
                double kernIn = rwEq.AnnularKernRadiusIn(ixIn4, agIn2, roIn);
                double faKsf = rwEq.AnnularAverageAxialStressKsf(rwP, agFt2);
                double fbKsf = rwEq.AnnularBendingStressKsf(rwMu, sxFt3);
                double fmaxKsf = rwEq.AnnularMaxStressKsf(faKsf, fbKsf);
                double fminKsf = rwEq.AnnularMinStressKsf(faKsf, fbKsf);
                double fmaxPsi = rwEq.KsfToPsi(fmaxKsf);
                double fminPsi = rwEq.KsfToPsi(fminKsf);

                // Step 3: Lateral Earth Pressure & Circumferential Hoop Tension (Case 1 & Case 2)
                double sigmaVMaxPsf = rwEq.MaxVerticalSoilPressurePsf(gammaSoil, hw);
                double ph1Psf = rwEq.LateralEarthPressureCasePsf(ka1, gammaSoil, hw);
                double ph2Psf = rwEq.LateralEarthPressureCasePsf(ka2, gammaSoil, hw);
                double fh1KipFt = rwEq.ResultantLateralForceCaseKipPerFt(ph1Psf, hw);
                double fh2KipFt = rwEq.ResultantLateralForceCaseKipPerFt(ph2Psf, hw);
                double th1KipFt = rwEq.CircumferentialHoopTensionCaseKipPerFt(ph1Psf, rmFt);
                double th2KipFt = rwEq.CircumferentialHoopTensionCaseKipPerFt(ph2Psf, rmFt);
                double ashLoad1 = rwEq.RequiredHoopSteelLoadBasedIn2PerFt(th1KipFt, fyKsi, 0.90);
                double ashLoad2 = rwEq.RequiredHoopSteelLoadBasedIn2PerFt(th2KipFt, fyKsi, 0.90);
                double ashMinWall = rwEq.ApiMinHorizontalSteelTotalIn2(tw, hw);
                double ashMin1Ft = rwEq.ApiMinHorizontalSteelPerFtIn2(tw);
                double ashLoadGov = soilCaseMode == 1 ? ashLoad1 : (soilCaseMode == 2 ? ashLoad2 : Math.Max(ashLoad1, ashLoad2));
                double ashGov1Ft = Math.Max(ashMin1Ft, ashLoadGov);
                double sHoopThIn = rwEq.TheoreticalHorizontalSpacingIn(hoopBarArea, ashGov1Ft);
                double hEffIn = rwEq.EffectiveWallHeightForHoopsIn(hw, coverIn, dbHoopIn);
                int nHoopSpacesMin = rwEq.RequiredMinHoopSpaces(hEffIn, sHoopThIn);
                int nHoopFaceMin = nHoopSpacesMin + 1;

                // Step 4: Vertical Bending Moment, Shear & Vertical Reinforcement
                double m1Svc = rwEq.ServiceCantileverMomentCaseKipFtPerFt(ph1Psf, hw);
                double m2Svc = rwEq.ServiceCantileverMomentCaseKipFtPerFt(ph2Psf, hw);
                double mu1Fact = rwEq.FactoredCantileverMomentCaseKipFtPerFt(m1Svc, 1.6);
                double mu2Fact = rwEq.FactoredCantileverMomentCaseKipFtPerFt(m2Svc, 1.6);
                double dExactIn = rwEq.WallEffectiveDepthIn(tw, coverIn, dbVertIn);
                double dDesignIn = rwEq.WallEffectiveDepthDesignIn(dExactIn);
                double asReq1 = rwEq.RequiredFlexuralSteelPerFtIn2(mu1Fact, dDesignIn, fcKsi, fyKsi, 12.0, 0.90);
                double asReq2 = rwEq.RequiredFlexuralSteelPerFtIn2(mu2Fact, dDesignIn, fcKsi, fyKsi, 12.0, 0.90);
                double asvMinTotal = rwEq.ApiMinVerticalSteelTotalIn2(agIn2);
                double asvMin1Ft = rwEq.ApiMinVerticalSteelPerFtIn2(tw);
                double asReqFlexGov = soilCaseMode == 1 ? asReq1 : (soilCaseMode == 2 ? asReq2 : Math.Max(asReq1, asReq2));
                int vertCount = rwEq.AutoVerticalBarsPerFace(dcl, tw, coverIn, dbVertIn, vertBarArea, 12.0, asReqFlexGov);

                double roBarIn = roIn - coverIn - (dbVertIn / 2.0);
                double riBarIn = riIn + coverIn + (dbVertIn / 2.0);
                double soIn = (2.0 * Math.PI * roBarIn) / vertCount;
                double siIn = (2.0 * Math.PI * riBarIn) / vertCount;
                int vertTotal = vertCount * 2;
                double asVertTotal = vertTotal * vertBarArea;
                double rhoG = agIn2 > 0 ? (asVertTotal / agIn2) : 0;
                bool vertMinPass = asVertTotal >= asvMinTotal;

                double muGovLocal = soilCaseMode == 1 ? mu1Fact : (soilCaseMode == 2 ? mu2Fact : Math.Max(mu1Fact, mu2Fact));
                double sFlexEval = Math.Max(12.0, soIn);
                double asTensionFace1Ft = vertBarArea * (12.0 / sFlexEval);
                var localFlex = rwEq.PreliminaryFlexuralStrengthPerFt(asTensionFace1Ft, dDesignIn, fcKsi, fyKsi, 12.0, 0.90);
                double localFlexCD = muGovLocal > 0 ? (localFlex.phiMnKipFt / muGovLocal) : 0;
                bool localFlexPass = localFlex.phiMnKipFt >= muGovLocal;

                double fhGov = soilCaseMode == 1 ? fh1KipFt : (soilCaseMode == 2 ? fh2KipFt : Math.Max(fh1KipFt, fh2KipFt));
                double vu2Fact = Math.Round(1.6 * fhGov, 3);
                var localShear = rwEq.PreliminaryOneWayShearCapacityKipPerFt(fcPsi, dDesignIn, 12.0, 1.0, 0.75);
                bool localShearPass = localShear.phiVcKips >= vu2Fact;

                // Step 5: Full Annular P-M Interaction (With & Without Self-Weight)
                var pmWithSw = rwEq.SolveAnnularPMInteraction(puTotalKips, rwMu, roIn, riIn, roBarIn, riBarIn, vertCount, vertBarArea, fcKsi, fyKsi, 29000.0);
                var pmNoSw = rwEq.SolveAnnularPMInteraction(rwP, rwMu, roIn, riIn, roBarIn, riBarIn, vertCount, vertBarArea, fcKsi, fyKsi, 29000.0);
                bool pmPass = pmWithSw.dcrPM <= 1.0 && pmWithSw.phiMnKipFt >= rwMu;

                // Step 6: Detailing, Development Length & Class B Lap Splices
                int hoopCount = rwEq.AutoHoopRingsPerFace(hw, coverIn, dbHoopIn, hoopBarArea, ashGov1Ft, 8.0);
                int hoopTotalRings = hoopCount * 2;
                double sHoopActualIn = hoopCount > 1 ? (hEffIn / (hoopCount - 1)) : hEffIn;
                double ashProv1Ft = sHoopActualIn > 0 ? (2.0 * hoopBarArea * (12.0 / sHoopActualIn)) : 0;
                bool hoopPass = ashProv1Ft >= ashGov1Ft && hoopCount >= nHoopFaceMin;

                double psiSVert = rwEq.BarSizeFactorPsiS(vertBarLbl);
                double psiSHoop = rwEq.BarSizeFactorPsiS(hoopBarLbl);
                double ldVertIn = rwEq.TensionDevelopmentLengthIn(fyKsi, fcPsi, dbVertIn, coverIn, Math.Min(soIn, siIn), psiSVert, 1.0, 1.0, 1.0, 0.0);
                double ldHoopIn = rwEq.TensionDevelopmentLengthIn(fyKsi, fcPsi, dbHoopIn, coverIn, sHoopActualIn, psiSHoop, 1.30, 1.0, 1.0, 0.0);
                double lAvailFootingIn = rwEq.AvailableFootingEmbedmentIn(hfFt, coverIn);
                bool anchorPass = lAvailFootingIn >= ldVertIn;
                double lspVertCalc = rwEq.ClassBLapSpliceIn(ldVertIn);
                double lspVertAdopt = rwEq.AdoptedLapSpliceIn(lspVertCalc);
                double lspHoopCalc = rwEq.ClassBLapSpliceIn(ldHoopIn);
                double lspHoopAdopt = rwEq.AdoptedLapSpliceIn(lspHoopCalc);

                bool rwAllPass = apiGeomPass && vertMinPass && localFlexPass && localShearPass && pmPass && hoopPass && anchorPass;

                row = AddDataRow(ws, row, "Diameters D_CL / Do / Di (ft)", $"{dcl:F2} / {doFt:F2} / {diFt:F2}", "Radii Rm / Ro / Ri (ft)", $"{rmFt:F2} / {roFt:F2} / {riFt:F2}");
                row = AddDataRow(ws, row, "Wall Thickness tw / Height Hw (ft)", $"{tw:F2} ({tw * 12:F0} in) / {hw:F2}", "Gross Area Ag (ft² / in²)", $"{agFt2:F2} ft² / {agIn2:N2} in²");
                row = AddDataRow(ws, row, "Volume Vw (ft³) / Self-Wt Ww (kips)", $"{vwFt3:N2} / {wwKips:F2} (1.2Ww = {wwFactored:F2})", "Factored Axial Pu / Pu,total (kips)", $"{rwP:N2} / {puTotalKips:N2}");
                row = AddDataRow(ws, row, "Eccentricity e vs Kern Radius k (in)", $"{eccFt:F3}' ({eccIn:F2}\") vs {kernIn:F2}\"", "Annular Ix (ft⁴) / Section Mod Sx (ft³)", $"{ixFt4:N2} / {sxFt3:N2}");
                row = AddDataRow(ws, row, "Elastic Stress fa / fb (ksf)", $"{faKsf:F3} / {fbKsf:F3}", "Max / Min Concrete Stress (ksf / psi)", $"{fmaxKsf:F3} / {fminKsf:F3} ksf ({fmaxPsi:F2} / {fminPsi:F2} psi)");
                row = AddDataRow(ws, row, "Soil Pressure σv / ph (psf)", $"{sigmaVMaxPsf:N0} / {ph1Psf:F1} (Ka={ka1:0.####})", "Lateral Force Fh (kip/ft)", Math.Round(fh1KipFt, 3));
                row = AddDataRow(ws, row, "Hoop Tension Th (kip/ft)", Math.Round(th1KipFt, 3), "Hoop Load Steel As,h (in²/ft)", Math.Round(ashLoad1, 4));
                row = AddDataRow(ws, row, "API Min Hoop As,h,min / Gov (in²/ft)", $"{ashMin1Ft:F3} ({ashMinWall:F2} in² tot) / {ashGov1Ft:F3}", "Prelim. Hoop sth / Min Rings per Face", $"{sHoopThIn:F2} in / {nHoopFaceMin} EF ({nHoopFaceMin * 2} tot)");
                row = AddDataRow(ws, row, "Cantilever Service Moment M (k-ft/ft)", Math.Round(m1Svc, 3), "Factored Moment Mu (1.6H) (k-ft/ft)", Math.Round(mu1Fact, 3));
                row = AddDataRow(ws, row, "Eff. Depth d / Flexural As,req", $"{dDesignIn:F1}\" ({dExactIn:F2}\") / {asReq1:F4} in²/ft", "API Min Vert As,v,min / Ratio ρg", $"{asvMinTotal:F2} in² ({asvMin1Ft:F3}/ft) / {rhoG * 100.0:F4}%");
                row = AddDataRow(ws, row, "Local Flexure φMn / C-D Ratio", $"{localFlex.phiMnKipFt:F2} kip-ft/ft / C/D = {localFlexCD:F2} ({(localFlexPass ? "PASS" : "FAIL")})", "Local Shear Vu vs Vc / φVc (kip/ft)", $"{vu2Fact:F2} vs {localShear.vcKips:F2} / {localShear.phiVcKips:F2} ({(localShearPass ? "PASS" : "FAIL")})");
                row = AddDataRow(ws, row, "Annular P-M Solved c / a / εt / φ", $"{pmWithSw.cIn:F3}\" / {pmWithSw.aIn:F3}\" / {pmWithSw.epsT:F5} / {pmWithSw.phi:F2}", "Annular Comp. Ac / Cc / yc / Mc", $"{pmWithSw.acIn2:N2} in² / {pmWithSw.ccKips:N2} k / {pmWithSw.ycIn:F2}\" / {pmWithSw.mcKipFt:N2} k-ft");
                row = AddDataRow(ws, row, "Annular Steel ΣFsi / Ms / Pn / Mn", $"{pmWithSw.sumFsKips:N2} k / {pmWithSw.msKipFt:N2} / {pmWithSw.pnKips:N2} k / {pmWithSw.mnKipFt:N2} k-ft", "Annular Design φPn / φMn / DCR", $"{pmWithSw.phiPnKips:N2} k / {pmWithSw.phiMnKipFt:N2} k-ft / {pmWithSw.dcrPM * 100.0:F2}% ({(pmPass ? "PASS" : "FAIL")})");
                row = AddDataRow(ws, row, "No-SW Sensitivity c / φMn / DCR", $"{pmNoSw.cIn:F3}\" / {pmNoSw.phiMnKipFt:N2} k-ft / {pmNoSw.dcrPM * 100.0:F2}%", "Vertical Rebar Detailing (Outer / Inner)", $"{vertCount} {vertBarLbl} EF ({vertTotal} tot, {asVertTotal:F2} in²) @ {soIn:F2}\" / {siIn:F2}\"");
                row = AddDataRow(ws, row, "Horizontal Hoop Rings Detailing", $"{hoopCount} {hoopBarLbl} EF ({hoopTotalRings} rings) @ {sHoopActualIn:F2}\" ({ashProv1Ft:F3} in²/ft)", "Dev. Length ld,v / ld,h / Footing Avail", $"{ldVertIn:F2}\" / {ldHoopIn:F2}\" / {lAvailFootingIn:F1}\" ({(anchorPass ? "PASS" : "FAIL")})");
                row = AddDataRow(ws, row, "Class B Lap Splice Vert / Hoop (in)", $"V: {lspVertCalc:F2}\" (Adopt {lspVertAdopt:F0}\") / H: {lspHoopCalc:F2}\" (Adopt {lspHoopAdopt:F0}\")", "Ring Wall Design Status", rwAllPass ? "PASS / OK" : "CHECK RING WALL");
                row++;

                // Single-Column Only: Section 6 (Annular Concrete Footing — footingsingleleg.pdf, ACI 318-19 Steps 1-9)
                row = AddSectionHeader(ws, row, $"{nextSection++}. ANNULAR CONCRETE FOOTING DESIGN (ACI 318-19 - SINGLE-LEG)");
                var scFtEq = new SingleColumnFootingEquations();
                bool hasScFt = footing != null && (footing.ScSchemaVersion ?? 0) >= 1;

                double scFtPu = (hasScFt && footing!.ScPu.HasValue && footing.ScPu.Value > 0) ? footing.ScPu.Value : rwP;
                double scFtMu = (hasScFt && footing!.ScMu.HasValue && footing.ScMu.Value > 0) ? footing.ScMu.Value : rwMu;
                double scFtVu = (hasScFt && footing!.ScVu.HasValue && footing.ScVu.Value > 0) ? footing.ScVu.Value : rwVu;
                double scFtBf = (hasScFt && footing!.ScRadialWidthBf.HasValue && footing.ScRadialWidthBf.Value > 0)
                    ? footing.ScRadialWidthBf.Value
                    : ((isFinalSchema && ringWall!.ScBf.HasValue && ringWall.ScBf.Value > 0) ? ringWall.ScBf.Value : 6.5);
                double scFtHf = (hasScFt && footing!.ScThicknessHfFt.HasValue && footing.ScThicknessHfFt.Value > 0)
                    ? footing.ScThicknessHfFt.Value
                    : hfFt;
                double scFtFc = (hasScFt && footing!.FcPrime.HasValue && footing.FcPrime.Value > 0) ? footing.FcPrime.Value : fcKsi;
                double scFtFy = (hasScFt && footing!.Fy.HasValue && footing.Fy.Value > 0) ? footing.Fy.Value : fyKsi;
                double scFtGammaC = (hasScFt && footing!.ScGammaC.HasValue && footing.ScGammaC.Value > 0) ? footing.ScGammaC.Value : gammaC;
                double scFtCover = (hasScFt && footing!.ConcreteCover.HasValue && footing.ConcreteCover.Value > 0) ? footing.ConcreteCover.Value : coverIn;
                double scFtQallow = (hasScFt && footing!.Qallow.HasValue && footing.Qallow.Value > 0) ? footing.Qallow.Value : 3.0;
                string scFtBarLbl = (hasScFt && !string.IsNullOrWhiteSpace(footing!.ScRadialBarLabel)) ? footing.ScRadialBarLabel! : "#7";
                double scFtBarArea = (hasScFt && footing!.ScRadialBarArea.HasValue && footing.ScRadialBarArea.Value > 0)
                    ? footing.ScRadialBarArea.Value
                    : scFtEq.BarAreaFromLabelIn2(scFtBarLbl);
                int scFtRadBars = (hasScFt && footing!.ScRadialBarCount.HasValue && footing.ScRadialBarCount.Value > 0)
                    ? footing.ScRadialBarCount.Value
                    : scFtEq.DefaultRadialBarCountPerFace(dcl);
                int scFtHoopBars = (hasScFt && footing!.ScHoopBarCount.HasValue && footing.ScHoopBarCount.Value > 0)
                    ? footing.ScHoopBarCount.Value
                    : 6;

                var ftRes = scFtEq.Calculate(
                    scFtPu, scFtMu, scFtVu,
                    dcl, tw, hw,
                    scFtBf, scFtHf,
                    scFtFc, scFtFy, scFtGammaC, scFtCover, scFtQallow,
                    scFtBarLbl, scFtBarArea, scFtRadBars, scFtHoopBars);

                string ftStatus = ftRes.AllChecksPass
                    ? "PASS / OK"
                    : (ftRes.AllStrengthChecksPass ? "STRENGTH PASS — MIN REINF CHECK" : "CHECK FOOTING");

                row = AddDataRow(ws, row, "Footing Width Bf / Thickness hf (ft)", $"{ftRes.BfFt:F2} ft / {ftRes.HfFt:F2} ft ({ftRes.HfIn:F0} in)", "Wall Radii Rcl / Ri / Ro (ft)", $"{ftRes.RclFt:F2} / {ftRes.RiFt:F2} / {ftRes.RoFt:F2}");
                row = AddDataRow(ws, row, "Footing Radii Rfi / Rfo (ft)", $"{ftRes.RfiFt:F2} / {ftRes.RfoFt:F2}", "Cantilever Projection Lc (ft / in)", $"{ftRes.LcFt:F2} ft ({ftRes.LcIn:F1} in)");
                row = AddDataRow(ws, row, "Bearing Area Af / Volume Vf", $"{ftRes.AfFt2:F2} ft² / {ftRes.VfFt3:N2} ft³", "Ring-Wall Self-Wt W_rw / 1.2W (kip)", $"{ftRes.WRingWallKips:F2} / {ftRes.FactoredWRingWallKips:F2}");
                row = AddDataRow(ws, row, "Total Factored Load Pu,total (kip)", Math.Round(ftRes.PuTotalKips, 2), "Annular Moment of Inertia If (ft⁴)", Math.Round(ftRes.IfFt4, 2));
                row = AddDataRow(ws, row, "Avg / Moment Soil Press qu,avg / qM (ksf)", $"{ftRes.QuAvgKsf:F3} / {ftRes.QmKsf:F3}", "Max / Min Soil Pressure qu (ksf)", $"{ftRes.QuMaxKsf:F3} / {ftRes.QuMinKsf:F3} ({(ftRes.FullSoilContact ? "FULL CONTACT" : "UPLIFT")})");
                row = AddDataRow(ws, row, "Effective Depth d (in / ft)", $"{ftRes.DIn:F2} in ({ftRes.DFt:F3} ft)", "Rebar Layout (Top & Bottom)", $"{ftRes.RadialBarCountPerFace} {ftRes.BarLabel} rad/face, {ftRes.HoopBarCountPerLevel} {ftRes.BarLabel} hoop/lvl");
                row = AddDataRow(ws, row, "Radial Moments Mu,i / Mu,o (k-ft/ft)", $"{ftRes.MuInnerKipFtPerFt:F3} / {ftRes.MuOuterKipFtPerFt:F3} (Gov: {ftRes.MuRadialGovKipFtPerFt:F3})", "Outer-Face Spacing so / As,prov", $"{ftRes.OuterBarSpacingIn:F3} in / {ftRes.AsProvIn2PerFt:F3} in²/ft");
                row = AddDataRow(ws, row, "Flexure Block a / Mn / φMn (k-ft/ft)", $"a={ftRes.CompBlockAIn:F3}\" | {ftRes.MnKipFtPerFt:F2} / {ftRes.PhiMnKipFtPerFt:F2}", "Radial Flexure DCR", $"{ftRes.FlexureDcr * 100.0:F2}% ({(ftRes.FlexurePass ? "PASS" : "FAIL")})");
                row = AddDataRow(ws, row, "1-Way Shear Vu,d / Face Vu,o (kip/ft)", $"{ftRes.VuOneWayAtDKipPerFt:F2} / {ftRes.VuOneWayFaceKipPerFt:F2}", "1-Way Cap. Vc / φVc & DCR", $"{ftRes.VcOneWayKipPerFt:F2} / {ftRes.PhiVcOneWayKipPerFt:F2} ({ftRes.OneWayDcrFace * 100.0:F2}% {(ftRes.OneWayPass ? "PASS" : "FAIL")})");
                row = AddDataRow(ws, row, "2-Way Crit. Radii Rci / Rco (ft)", $"{ftRes.RciFt:F3} / {ftRes.RcoFt:F3} (d/2 = {ftRes.HalfDIn:F2}\")", "2-Way Perimeter bo / Area Ac", $"{ftRes.BoFt:F2} ft ({ftRes.BoIn:N2}\") / {ftRes.AcFt2:F2} ft²");
                row = AddDataRow(ws, row, "2-Way P_soil / Demand Vu (kip)", $"{ftRes.PSoilInsideKips:N2} / {ftRes.VuTwoWayKips:N2}", "2-Way Cap. Vc / φVc & DCR", $"{ftRes.VcTwoWayKips:N2} / {ftRes.PhiVcTwoWayKips:N2} ({ftRes.TwoWayDcr * 100.0:F2}% {(ftRes.TwoWayPass ? "PASS" : "FAIL")})");
                row = AddDataRow(ws, row, "ACI Min Steel As,min vs As,prov (in²/ft)", $"{ftRes.AsMinIn2PerFt:F4} vs {ftRes.AsProvIn2PerFt:F3} ({(ftRes.MinReinfPass ? "PASS" : "DEFICIENT")})", "Min Steel s_max / Req. Radial Bars", $"{ftRes.MaxSpacingSmaxIn:F2} in / {ftRes.RequiredRadialBarsPerFace} {ftRes.BarLabel}/face — {ftStatus}");
                row++;
            }

            // Material & Geotechnical Properties
            row = AddSectionHeader(ws, row, $"{nextSection}. MATERIAL & GEOTECHNICAL PROPERTIES");
            row = AddDataRow(ws, row, "Material Name", material?.MaterialName ?? "A36 Structural Steel", "Material Type", material?.MaterialType ?? "Carbon Steel");
            row = AddDataRow(ws, row, "Density (pcf)", material?.Density ?? 490, "Modulus of Elasticity (E) (ksi)", material?.ModulusOfElasticity ?? 29000);
            row = AddDataRow(ws, row, "Tensile Yield Stress (Fy) (psi)", material?.TensileYieldStress ?? 36000, "Tensile Ultimate Stress (Fu) (psi)", material?.TensileUltimateStress ?? 58000);

            // Format table borders and widths
            ws.Columns(1, 4).AdjustToContents();
            ws.Column(1).Width = Math.Max(ws.Column(1).Width, 32);
            ws.Column(2).Width = Math.Max(ws.Column(2).Width, 20);
            ws.Column(3).Width = Math.Max(ws.Column(3).Width, 32);
            ws.Column(4).Width = Math.Max(ws.Column(4).Width, 20);

            var fullRange = ws.Range(3, 1, row - 1, 4);
            fullRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            fullRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;

            wb.SaveAs(sfd.FileName);
            MessageBox.Show(owner, "Engineering Summary exported successfully.", "Export Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private static int AddSectionHeader(IXLWorksheet ws, int row, string title)
        {
            ws.Cell(row, 1).Value = title;
            ws.Range(row, 1, row, 4).Merge();
            var cell = ws.Cell(row, 1);
            cell.Style.Font.FontName = "Tahoma";
            cell.Style.Font.FontSize = 11;
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#D9E1F2");
            cell.Style.Font.FontColor = XLColor.FromHtml("#1F497D");
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            ws.Row(row).Height = 24;
            return row + 1;
        }

        private static int AddDataRow(IXLWorksheet ws, int row, string label1, object val1, string label2, object val2)
        {
            ws.Cell(row, 1).Value = label1;
            ws.Cell(row, 1).Style.Font.Bold = true;
            ws.Cell(row, 1).Style.Fill.BackgroundColor = XLColor.FromHtml("#F2F2F2");
            SetCellValue(ws.Cell(row, 2), val1);

            ws.Cell(row, 3).Value = label2;
            ws.Cell(row, 3).Style.Font.Bold = true;
            ws.Cell(row, 3).Style.Fill.BackgroundColor = XLColor.FromHtml("#F2F2F2");
            SetCellValue(ws.Cell(row, 4), val2);

            ws.Row(row).Height = 20;
            return row + 1;
        }

        private static void SetCellValue(IXLCell cell, object value)
        {
            if (value == null)
            {
                cell.Clear(XLClearOptions.Contents);
                return;
            }
            switch (value)
            {
                case string s: cell.SetValue(s); break;
                case int i: cell.SetValue(i); break;
                case double d: cell.SetValue(d); break;
                case float f: cell.SetValue((double)f); break;
                case decimal m: cell.SetValue((double)m); break;
                case bool b: cell.SetValue(b); break;
                default: cell.SetValue(value.ToString() ?? ""); break;
            }
        }
    }
}

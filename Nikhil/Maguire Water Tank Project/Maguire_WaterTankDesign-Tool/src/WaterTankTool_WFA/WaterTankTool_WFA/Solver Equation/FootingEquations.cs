using System;

namespace WaterTankTool_WFA.Solver_Equation
{
    public class FootingEquations
    {
        // Step 1: Footing Load
        public double FootingGravityLoad(double puTotal, int numLegs)
        {
            if (numLegs <= 0) return puTotal;
            return puTotal / numLegs;
        }

        public double PedestalSelfWeight(double bpInches, double lpInches, double hpFeet, double gammaCPcf = 150.0)
        {
            return (bpInches / 12.0) * (lpInches / 12.0) * hpFeet * (gammaCPcf / 1000.0);
        }

        public double FootingDesignLoad(double pLeg, double factoredPedestalWeight)
        {
            return pLeg + factoredPedestalWeight;
        }

        public double CompressionSideLoad(double pLeg, double tLeg, double pedestalWeight)
        {
            return pLeg + tLeg + pedestalWeight;
        }

        // Step 2 & 3: Soil Bearing
        public double RequiredFootingArea(double pTotal, double qAllow)
        {
            if (qAllow <= 0) return 0;
            return pTotal / qAllow;
        }

        public double AppliedSoilPressure(double pTotal, double areaProvided)
        {
            if (areaProvided <= 0) return 0;
            return pTotal / areaProvided;
        }

        // Sliding Check
        public double SlidingFactorOfSafety(double mu, double pTotal, double vLeg)
        {
            if (vLeg <= 0) return 999;
            return (mu * pTotal) / vLeg;
        }

        // Step 4 & 5: Effective Depth & Two-Way Punching Shear Check
        public double EffectiveDepth(double hInches, double coverInches, double barDiameter)
        {
            return hInches - coverInches - (barDiameter / 2.0);
        }

        public double CriticalPunchingPerimeter(double bpInches, double lpInches, double d)
        {
            return 2.0 * (bpInches + d) + 2.0 * (lpInches + d);
        }

        public double AreaInsideCriticalPerimeter(double bpInches, double lpInches, double d)
        {
            return ((bpInches + d) * (lpInches + d)) / 144.0; // ft2
        }

        public double FactoredPunchingShear(double pTotal, double qU, double areaInsidePerimeter)
        {
            double pSoil = qU * areaInsidePerimeter;
            return Math.Max(0, pTotal - pSoil);
        }

        public double DesignPunchingShearCapacity(double fcPrimePsi, double bpInches, double lpInches, double boInches, double dInches, double alphaS = 40.0, double phi = 0.75, double lambda = 1.0)
        {
            double minSide = Math.Max(1.0, Math.Min(bpInches, lpInches));
            double maxSide = Math.Max(bpInches, lpInches);
            double beta = maxSide / minSide;

            double sqrtFc = Math.Sqrt(fcPrimePsi);
            double vc1 = 4.0 * lambda * sqrtFc * boInches * dInches / 1000.0;
            double vc2 = (2.0 + 4.0 / beta) * lambda * sqrtFc * boInches * dInches / 1000.0;
            double vc3 = (2.0 + (alphaS * dInches) / Math.Max(1.0, boInches)) * lambda * sqrtFc * boInches * dInches / 1000.0;

            double vcMin = Math.Min(vc1, Math.Min(vc2, vc3));
            return phi * vcMin; // kips
        }

        public double DemandCapacityRatio(double demand, double capacity)
        {
            if (capacity <= 0) return 999;
            return demand / capacity;
        }

        // Step 7: One-Way Shear (per 1-ft-wide strip, ACI 318)
        public double GoverningCantileverProjection(double bFootFt, double lFootFt, double bpInches, double lpInches)
        {
            double projB = (bFootFt - (bpInches / 12.0)) / 2.0;
            double projL = (lFootFt - (lpInches / 12.0)) / 2.0;
            return Math.Max(projB, projL); // ft
        }

        public double OneWayShearForcePerFt(double quKsf, double cantileverFt, double dInches)
        {
            double dFeet = dInches / 12.0;
            return Math.Max(0, quKsf * (cantileverFt - dFeet) * 1.0); // kips per 1-ft strip
        }

        public double DesignOneWayShearCapacityPerFt(double fcPrimePsi, double dInches, double phi = 0.75, double lambda = 1.0)
        {
            double bwInches = 12.0; // 1-ft-wide strip
            double Vc = (2.0 * lambda * Math.Sqrt(fcPrimePsi) * bwInches * dInches) / 1000.0; // kips/ft
            return phi * Vc; // kips/ft
        }

        // Step 8: Flexure and Reinforcement (per 1-ft-wide strip)
        public double FlexureMomentPerFt(double quKsf, double cantileverFt)
        {
            return (quKsf * cantileverFt * cantileverFt) / 2.0; // kip-ft/ft
        }

        public double RequiredFlexuralSteelPerFt(double muKipInPerFt, double fcPrimeKsi, double fyKsi, double dInches, double phi = 0.90)
        {
            if (muKipInPerFt <= 0 || fcPrimeKsi <= 0 || fyKsi <= 0 || dInches <= 0) return 0;
            double b = 12.0;
            double k = 0.85 * fcPrimeKsi * b;
            double rad = (dInches * dInches) - (2.0 * muKipInPerFt) / (phi * k);
            if (rad < 0) rad = 0;
            return (k / fyKsi) * (dInches - Math.Sqrt(rad)); // in2/ft
        }

        public double MinimumReinforcementPerFt(double hInches)
        {
            return 0.0018 * 12.0 * hInches; // in2/ft
        }

        public double DesignFlexuralCapacityKipInPerFt(double asProvIn2PerFt, double fcPrimeKsi, double fyKsi, double dInches, double phi = 0.90)
        {
            if (asProvIn2PerFt <= 0 || fcPrimeKsi <= 0 || fyKsi <= 0) return 0;
            double b = 12.0;
            double a = (asProvIn2PerFt * fyKsi) / (0.85 * fcPrimeKsi * b);
            double Mn = asProvIn2PerFt * fyKsi * (dInches - a / 2.0); // kip-in/ft
            return phi * Mn; // kip-in/ft
        }

        // Step 9: Pedestal/Footing Bearing
        public double PedestalBearingCapacity(double fcPrimeKsi, double bpInches, double lpInches, double phi = 0.65)
        {
            double A1 = bpInches * lpInches;
            return phi * 0.85 * fcPrimeKsi * A1; // kips
        }

        // Step 10: Dowel Reinforcement
        public double DowelMinimumArea(double bpInches, double lpInches)
        {
            double Ag = bpInches * lpInches;
            return 0.005 * Ag; // in2
        }

        // Step 11: Compression Development Length
        public double DevelopmentLength(double fyPsi, double fcPrimePsi, double dbInches)
        {
            double ldc = (fyPsi * 1.0) / (50.0 * 1.0 * Math.Sqrt(fcPrimePsi)) * dbInches;
            double minLdc = Math.Max(0.0003 * fyPsi * dbInches, 8.0);
            return Math.Max(ldc, minLdc); // inches
        }
    }

    // =========================================================================
    // SINGLE-LEG ANNULAR RING-WALL FOOTING EQUATIONS (footingsingleleg.pdf)
    // ACI 318-19 Steps 1-9 — Strictly isolated from Multi-Leg FootingEquations
    // =========================================================================
    public class SingleColumnFootingResult
    {
        // Inputs Echo
        public double PuTankKips { get; set; }
        public double MuKipFt { get; set; }
        public double VuKips { get; set; }
        public double DConeFt { get; set; }
        public double TwFt { get; set; }
        public double HwFt { get; set; }
        public double BfFt { get; set; }
        public double HfFt { get; set; }
        public double HfIn { get; set; }
        public double FcKsi { get; set; }
        public double FcPsi { get; set; }
        public double FyKsi { get; set; }
        public double GammaCPcf { get; set; }
        public double CoverIn { get; set; }
        public double QAllowKsf { get; set; }
        public string BarLabel { get; set; } = "#7";
        public double BarDiameterIn { get; set; }
        public double BarAreaIn2 { get; set; }
        public int RadialBarCountPerFace { get; set; }
        public int HoopBarCountPerLevel { get; set; }

        // Step 1: Geometry
        public double RclFt { get; set; }
        public double RiFt { get; set; }
        public double RoFt { get; set; }
        public double DiFt { get; set; }
        public double DoFt { get; set; }
        public double LfFt { get; set; }
        public double RfiFt { get; set; }
        public double RfoFt { get; set; }
        public double LcFt { get; set; }
        public double LcIn { get; set; }
        public double AfFt2 { get; set; }
        public double VfFt3 { get; set; }

        // Step 2: Factored Vertical Load Transferred to Footing
        public double WRingWallKips { get; set; }
        public double FactoredWRingWallKips { get; set; }
        public double PuTotalKips { get; set; }

        // Step 3: Preliminary Soil-Pressure Distribution
        public double IfFt4 { get; set; }
        public double QuAvgKsf { get; set; }
        public double QmKsf { get; set; }
        public double QuMaxKsf { get; set; }
        public double QuMinKsf { get; set; }
        public bool FullSoilContact { get; set; }

        // Step 4: Effective Depth
        public double DIn { get; set; }
        public double DFt { get; set; }

        // Step 5: Radial Flexural Demand
        public double MuInnerKipFtPerFt { get; set; }
        public double MuOuterKipFtPerFt { get; set; }
        public double MuRadialGovKipFtPerFt { get; set; }

        // Step 6: Radial Flexural Strength
        public double OuterBarSpacingIn { get; set; }
        public double AsProvIn2PerFt { get; set; }
        public double CompBlockAIn { get; set; }
        public double MnKipFtPerFt { get; set; }
        public double PhiMnKipFtPerFt { get; set; }
        public double FlexureDcr { get; set; }
        public bool FlexurePass { get; set; }

        // Step 7: One-Way Shear
        public bool CriticalSectionBeyondEdge { get; set; }
        public double VuOneWayAtDKipPerFt { get; set; }
        public double VuOneWayFaceKipPerFt { get; set; }
        public double VcOneWayKipPerFt { get; set; }
        public double PhiVcOneWayKipPerFt { get; set; }
        public double OneWayDcrAtD { get; set; }
        public double OneWayDcrFace { get; set; }
        public bool OneWayPass { get; set; }

        // Step 8: Two-Way Shear Around Continuous Ringwall
        public double HalfDIn { get; set; }
        public double HalfDFt { get; set; }
        public double RciFt { get; set; }
        public double RcoFt { get; set; }
        public double BoFt { get; set; }
        public double BoIn { get; set; }
        public double AcFt2 { get; set; }
        public double PSoilInsideKips { get; set; }
        public double VuTwoWayKips { get; set; }
        public double VcTwoWayKips { get; set; }
        public double PhiVcTwoWayKips { get; set; }
        public double TwoWayDcr { get; set; }
        public bool TwoWayPass { get; set; }

        // Step 9: Minimum Reinforcement Check (ACI 318-19)
        public double AsMinIn2PerFt { get; set; }
        public bool MinReinfPass { get; set; }
        public double MaxSpacingSmaxIn { get; set; }
        public int RequiredRadialBarsPerFace { get; set; }

        // Overall status
        public bool AllStrengthChecksPass => FullSoilContact && FlexurePass && OneWayPass && TwoWayPass;
        public bool AllChecksPass => AllStrengthChecksPass && MinReinfPass;
    }

    public class SingleColumnFootingEquations
    {
        public double BarDiameterFromLabelIn(string? barLabel)
        {
            switch ((barLabel ?? "#7").Trim().ToUpperInvariant())
            {
                case "#3": return 0.375;
                case "#4": return 0.500;
                case "#5": return 0.625;
                case "#6": return 0.750;
                case "#7": return 0.875;
                case "#8": return 1.000;
                case "#9": return 1.128;
                case "#10": return 1.270;
                case "#11": return 1.410;
                default: return 0.875;
            }
        }

        public double BarAreaFromLabelIn2(string? barLabel)
        {
            switch ((barLabel ?? "#7").Trim().ToUpperInvariant())
            {
                case "#3": return 0.11;
                case "#4": return 0.20;
                case "#5": return 0.31;
                case "#6": return 0.44;
                case "#7": return 0.60;
                case "#8": return 0.79;
                case "#9": return 1.00;
                case "#10": return 1.27;
                case "#11": return 1.56;
                default: return 0.60;
            }
        }

        public int DefaultRadialBarCountPerFace(double dClFt)
        {
            if (dClFt <= 0) return 66;
            return Math.Max(12, (int)Math.Round(Math.PI * dClFt, MidpointRounding.AwayFromZero));
        }

        // Step 1: Footing Geometry
        public double CenterlineRadiusFt(double dConeFt) => dConeFt / 2.0;
        public double RingWallInnerRadiusFt(double rClFt, double twFt) => rClFt - twFt / 2.0;
        public double RingWallOuterRadiusFt(double rClFt, double twFt) => rClFt + twFt / 2.0;
        public double FootingHalfWidthFt(double bfFt) => bfFt / 2.0;
        public double FootingInnerRadiusFt(double rClFt, double bfFt) => rClFt - bfFt / 2.0;
        public double FootingOuterRadiusFt(double rClFt, double bfFt) => rClFt + bfFt / 2.0;
        public double CantileverProjectionFt(double bfFt, double twFt) => (bfFt - twFt) / 2.0;
        public double FootingBearingAreaFt2(double rFoFt, double rFiFt) => Math.PI * (rFoFt * rFoFt - rFiFt * rFiFt);
        public double FootingVolumeFt3(double afFt2, double hfFt) => afFt2 * hfFt;

        // Step 2: Factored Vertical Load Transferred to Footing (ACI 318-19 §§5.3, 13.2.6)
        public double RingWallSelfWeightKips(double dOutFt, double dInFt, double hwFt, double gammaCPcf = 150.0)
        {
            return (Math.PI / 4.0) * (dOutFt * dOutFt - dInFt * dInFt) * hwFt * (gammaCPcf / 1000.0);
        }

        public double FactoredRingWallWeightKips(double wRingWallKips) => 1.2 * wRingWallKips;
        public double TotalFactoredVerticalLoadKips(double puTankKips, double factoredWRingWallKips) => puTankKips + factoredWRingWallKips;

        // Step 3: Preliminary Soil-Pressure Distribution (ACI 318-19 §§13.2.6, 13.3.1)
        public double AnnularMomentOfInertiaFt4(double rFoFt, double rFiFt)
        {
            return (Math.PI / 4.0) * (Math.Pow(rFoFt, 4) - Math.Pow(rFiFt, 4));
        }

        public double AverageFactoredSoilPressureKsf(double puTotalKips, double afFt2)
        {
            return afFt2 > 0 ? puTotalKips / afFt2 : 0.0;
        }

        public double OverturningSoilPressureComponentKsf(double muKipFt, double rFoFt, double ifFt4)
        {
            return ifFt4 > 0 ? (muKipFt * rFoFt) / ifFt4 : 0.0;
        }

        public double MaxFactoredSoilPressureKsf(double quAvgKsf, double qmKsf) => quAvgKsf + qmKsf;
        public double MinFactoredSoilPressureKsf(double quAvgKsf, double qmKsf) => quAvgKsf - qmKsf;

        // Step 4: Footing Thickness & Effective Depth (ACI 318-19 §§13.3.2, 20.6.1.3, 22.5)
        public double EffectiveDepthIn(double hfIn, double coverIn, double dbIn) => hfIn - coverIn - (dbIn / 2.0);
        public double EffectiveDepthFt(double dIn) => dIn / 12.0;

        // Step 5: Radial Flexural Demand (ACI 318-19 §§13.2.6, 13.3.2)
        public double OuterCantileverMomentKipFtPerFt(double quAvgKsf, double muKipFt, double ifFt4, double roFt, double lcFt)
        {
            double uniformTerm = (quAvgKsf * lcFt * lcFt) / 2.0;
            double momentTerm = ifFt4 > 0
                ? (muKipFt / ifFt4) * ((roFt * lcFt * lcFt) / 2.0 + (lcFt * lcFt * lcFt) / 3.0)
                : 0.0;
            return uniformTerm + momentTerm;
        }

        public double InnerCantileverMomentKipFtPerFt(double quAvgKsf, double muKipFt, double ifFt4, double riFt, double lcFt)
        {
            double uniformTerm = (quAvgKsf * lcFt * lcFt) / 2.0;
            double momentTerm = ifFt4 > 0
                ? (muKipFt / ifFt4) * ((riFt * lcFt * lcFt) / 2.0 - (lcFt * lcFt * lcFt) / 3.0)
                : 0.0;
            return uniformTerm + momentTerm;
        }

        public double GoverningRadialMomentKipFtPerFt(double muOuter, double muInner) => Math.Max(muOuter, muInner);

        // Step 6: Radial Flexural Strength (ACI 318-19 §§13.3.2, 7.4, 7.6, 21.2)
        public double OuterFaceRadialBarSpacingIn(double roFt, int numRadialBarsPerFace)
        {
            return numRadialBarsPerFace > 0 ? (2.0 * Math.PI * roFt * 12.0) / numRadialBarsPerFace : 0.0;
        }

        public double ProvidedRadialSteelPerFtIn2(double abIn2, double outerSpacingIn)
        {
            return outerSpacingIn > 0 ? abIn2 * (12.0 / outerSpacingIn) : 0.0;
        }

        public double CompressionBlockDepthIn(double asProvIn2PerFt, double fyKsi, double fcKsi, double bIn = 12.0)
        {
            return (fcKsi > 0 && bIn > 0) ? (asProvIn2PerFt * fyKsi) / (0.85 * fcKsi * bIn) : 0.0;
        }

        public double NominalFlexuralStrengthKipFtPerFt(double asProvIn2PerFt, double fyKsi, double dIn, double aIn)
        {
            return (asProvIn2PerFt * fyKsi * (dIn - aIn / 2.0)) / 12.0;
        }

        public double DesignFlexuralStrengthKipFtPerFt(double mnKipFtPerFt, double phi = 0.90) => phi * mnKipFtPerFt;

        // Step 7: One-Way Shear (ACI 318-19 §§13.2.7, 22.5)
        public double OneWayShearAtCriticalSectionDKipPerFt(double quAvgKsf, double muKipFt, double ifFt4, double roFt, double rFoFt, double lcFt, double dFt)
        {
            if (dFt >= lcFt) return 0.0;
            double rCrit = roFt + dFt;
            double uniformTerm = quAvgKsf * (lcFt - dFt);
            double momentTerm = ifFt4 > 0
                ? (muKipFt / ifFt4) * ((rFoFt * rFoFt - rCrit * rCrit) / 2.0)
                : 0.0;
            return Math.Max(0.0, uniformTerm + momentTerm);
        }

        public double OneWayShearAtRingWallFaceKipPerFt(double quAvgKsf, double muKipFt, double ifFt4, double roFt, double rFoFt, double lcFt)
        {
            double uniformTerm = quAvgKsf * lcFt;
            double momentTerm = ifFt4 > 0
                ? (muKipFt / ifFt4) * ((rFoFt * rFoFt - roFt * roFt) / 2.0)
                : 0.0;
            return Math.Max(0.0, uniformTerm + momentTerm);
        }

        public double OneWayNominalShearCapacityKipPerFt(double fcPsi, double dIn, double lambda = 1.0, double bIn = 12.0)
        {
            return (2.0 * lambda * Math.Sqrt(Math.Max(0.0, fcPsi)) * bIn * dIn) / 1000.0;
        }

        public double OneWayDesignShearCapacityKipPerFt(double vcKipPerFt, double phi = 0.75) => phi * vcKipPerFt;

        // Step 8: Two-Way Shear Around Continuous Ringwall (ACI 318-19 §§13.2.7.2, 22.6.2, 22.6.4, 22.6.5)
        public double TwoWayInnerCriticalRadiusFt(double riFt, double rFiFt, double dFt) => Math.Max(rFiFt, riFt - dFt / 2.0);
        public double TwoWayOuterCriticalRadiusFt(double roFt, double rFoFt, double dFt) => Math.Min(rFoFt, roFt + dFt / 2.0);
        public double TwoWayCriticalPerimeterFt(double rCiFt, double rCoFt) => 2.0 * Math.PI * rCiFt + 2.0 * Math.PI * rCoFt;
        public double TwoWayCriticalAreaFt2(double rCiFt, double rCoFt) => Math.PI * (rCoFt * rCoFt - rCiFt * rCiFt);
        public double TwoWaySoilReactionInsideKips(double quAvgKsf, double acFt2) => quAvgKsf * acFt2;
        public double TwoWayFactoredShearKips(double puTotalKips, double pSoilKips) => Math.Max(0.0, puTotalKips - pSoilKips);

        public double TwoWayNominalShearCapacityKips(double fcPsi, double boIn, double dIn, double lambda = 1.0)
        {
            return (2.0 * lambda * Math.Sqrt(Math.Max(0.0, fcPsi)) * boIn * dIn) / 1000.0;
        }

        public double TwoWayDesignShearCapacityKips(double vcTwoWayKips, double phi = 0.75) => phi * vcTwoWayKips;

        // Step 9: Minimum Reinforcement Check (ACI 318-19 §§13.3.2.1, 13.3.3.1, 7.6.1.1, 8.6.1.1)
        public double MinimumRadialSteelPerFtIn2(double hfIn, double bIn = 12.0) => 0.0018 * bIn * hfIn;

        public double MaxRadialSpacingForMinSteelIn(double abIn2, double asMinIn2PerFt)
        {
            return asMinIn2PerFt > 0 ? (abIn2 * 12.0) / asMinIn2PerFt : 0.0;
        }

        public int RequiredRadialBarsAtOuterFace(double roFt, double sMaxIn)
        {
            return sMaxIn > 0 ? (int)Math.Ceiling((2.0 * Math.PI * roFt * 12.0) / sMaxIn) : 0;
        }

        public double DemandCapacityRatio(double demand, double capacity)
        {
            if (capacity <= 0) return 999.0;
            return demand / capacity;
        }

        /// <summary>
        /// Evaluates all 9 Steps of Single-Leg Annular Ring-Wall Footing design per footingsingleleg.pdf (ACI 318-19).
        /// </summary>
        public SingleColumnFootingResult Calculate(
            double puTankKips,
            double muKipFt,
            double vuKips,
            double dConeFt,
            double twFt,
            double hwFt,
            double bfFt,
            double hfFt,
            double fcKsi,
            double fyKsi,
            double gammaCPcf,
            double coverIn,
            double qAllowKsf,
            string barLabel,
            double barAreaIn2,
            int radialBarCountPerFace,
            int hoopBarCountPerLevel)
        {
            double fcPsi = fcKsi > 100 ? fcKsi : fcKsi * 1000.0;
            double fcKsiClean = fcPsi / 1000.0;
            double dbIn = BarDiameterFromLabelIn(barLabel);
            double abIn2 = barAreaIn2 > 0 ? barAreaIn2 : BarAreaFromLabelIn2(barLabel);

            var r = new SingleColumnFootingResult
            {
                PuTankKips = puTankKips,
                MuKipFt = muKipFt,
                VuKips = vuKips,
                DConeFt = dConeFt,
                TwFt = twFt,
                HwFt = hwFt,
                BfFt = bfFt,
                HfFt = hfFt,
                HfIn = hfFt * 12.0,
                FcKsi = fcKsiClean,
                FcPsi = fcPsi,
                FyKsi = fyKsi,
                GammaCPcf = gammaCPcf,
                CoverIn = coverIn,
                QAllowKsf = qAllowKsf,
                BarLabel = string.IsNullOrWhiteSpace(barLabel) ? "#7" : barLabel.Trim(),
                BarDiameterIn = dbIn,
                BarAreaIn2 = abIn2,
                RadialBarCountPerFace = radialBarCountPerFace,
                HoopBarCountPerLevel = hoopBarCountPerLevel
            };

            // Step 1: Footing Geometry
            r.RclFt = CenterlineRadiusFt(dConeFt);
            r.RiFt = RingWallInnerRadiusFt(r.RclFt, twFt);
            r.RoFt = RingWallOuterRadiusFt(r.RclFt, twFt);
            r.DiFt = 2.0 * r.RiFt;
            r.DoFt = 2.0 * r.RoFt;
            r.LfFt = FootingHalfWidthFt(bfFt);
            r.RfiFt = FootingInnerRadiusFt(r.RclFt, bfFt);
            r.RfoFt = FootingOuterRadiusFt(r.RclFt, bfFt);
            r.LcFt = CantileverProjectionFt(bfFt, twFt);
            r.LcIn = r.LcFt * 12.0;
            r.AfFt2 = FootingBearingAreaFt2(r.RfoFt, r.RfiFt);
            r.VfFt3 = FootingVolumeFt3(r.AfFt2, hfFt);

            // Step 2: Factored Vertical Load Transferred to Footing
            r.WRingWallKips = RingWallSelfWeightKips(r.DoFt, r.DiFt, hwFt, gammaCPcf);
            r.FactoredWRingWallKips = FactoredRingWallWeightKips(r.WRingWallKips);
            r.PuTotalKips = TotalFactoredVerticalLoadKips(puTankKips, r.FactoredWRingWallKips);

            // Step 3: Preliminary Soil-Pressure Distribution
            r.IfFt4 = AnnularMomentOfInertiaFt4(r.RfoFt, r.RfiFt);
            r.QuAvgKsf = AverageFactoredSoilPressureKsf(r.PuTotalKips, r.AfFt2);
            r.QmKsf = OverturningSoilPressureComponentKsf(muKipFt, r.RfoFt, r.IfFt4);
            r.QuMaxKsf = MaxFactoredSoilPressureKsf(r.QuAvgKsf, r.QmKsf);
            r.QuMinKsf = MinFactoredSoilPressureKsf(r.QuAvgKsf, r.QmKsf);
            r.FullSoilContact = r.QuMinKsf > 0.0;

            // Step 4: Effective Depth
            r.DIn = EffectiveDepthIn(r.HfIn, coverIn, dbIn);
            r.DFt = EffectiveDepthFt(r.DIn);

            // Step 5: Radial Flexural Demand
            r.MuOuterKipFtPerFt = OuterCantileverMomentKipFtPerFt(r.QuAvgKsf, muKipFt, r.IfFt4, r.RoFt, r.LcFt);
            r.MuInnerKipFtPerFt = InnerCantileverMomentKipFtPerFt(r.QuAvgKsf, muKipFt, r.IfFt4, r.RiFt, r.LcFt);
            r.MuRadialGovKipFtPerFt = GoverningRadialMomentKipFtPerFt(r.MuOuterKipFtPerFt, r.MuInnerKipFtPerFt);

            // Step 6: Radial Flexural Strength
            r.OuterBarSpacingIn = OuterFaceRadialBarSpacingIn(r.RoFt, radialBarCountPerFace);
            r.AsProvIn2PerFt = ProvidedRadialSteelPerFtIn2(abIn2, r.OuterBarSpacingIn);
            r.CompBlockAIn = CompressionBlockDepthIn(r.AsProvIn2PerFt, fyKsi, fcKsiClean, 12.0);
            r.MnKipFtPerFt = NominalFlexuralStrengthKipFtPerFt(r.AsProvIn2PerFt, fyKsi, r.DIn, r.CompBlockAIn);
            r.PhiMnKipFtPerFt = DesignFlexuralStrengthKipFtPerFt(r.MnKipFtPerFt, 0.90);
            r.FlexureDcr = DemandCapacityRatio(r.MuRadialGovKipFtPerFt, r.PhiMnKipFtPerFt);
            r.FlexurePass = r.PhiMnKipFtPerFt >= r.MuRadialGovKipFtPerFt;

            // Step 7: One-Way Shear
            r.CriticalSectionBeyondEdge = r.DFt >= r.LcFt;
            r.VuOneWayAtDKipPerFt = OneWayShearAtCriticalSectionDKipPerFt(r.QuAvgKsf, muKipFt, r.IfFt4, r.RoFt, r.RfoFt, r.LcFt, r.DFt);
            r.VuOneWayFaceKipPerFt = OneWayShearAtRingWallFaceKipPerFt(r.QuAvgKsf, muKipFt, r.IfFt4, r.RoFt, r.RfoFt, r.LcFt);
            r.VcOneWayKipPerFt = OneWayNominalShearCapacityKipPerFt(fcPsi, r.DIn, 1.0, 12.0);
            r.PhiVcOneWayKipPerFt = OneWayDesignShearCapacityKipPerFt(r.VcOneWayKipPerFt, 0.75);
            r.OneWayDcrAtD = DemandCapacityRatio(r.VuOneWayAtDKipPerFt, r.PhiVcOneWayKipPerFt);
            r.OneWayDcrFace = DemandCapacityRatio(r.VuOneWayFaceKipPerFt, r.PhiVcOneWayKipPerFt);
            r.OneWayPass = r.PhiVcOneWayKipPerFt >= r.VuOneWayFaceKipPerFt;

            // Step 8: Two-Way Shear Around Continuous Ringwall
            r.HalfDIn = r.DIn / 2.0;
            r.HalfDFt = r.DFt / 2.0;
            r.RciFt = TwoWayInnerCriticalRadiusFt(r.RiFt, r.RfiFt, r.DFt);
            r.RcoFt = TwoWayOuterCriticalRadiusFt(r.RoFt, r.RfoFt, r.DFt);
            r.BoFt = TwoWayCriticalPerimeterFt(r.RciFt, r.RcoFt);
            r.BoIn = r.BoFt * 12.0;
            r.AcFt2 = TwoWayCriticalAreaFt2(r.RciFt, r.RcoFt);
            r.PSoilInsideKips = TwoWaySoilReactionInsideKips(r.QuAvgKsf, r.AcFt2);
            r.VuTwoWayKips = TwoWayFactoredShearKips(r.PuTotalKips, r.PSoilInsideKips);
            r.VcTwoWayKips = TwoWayNominalShearCapacityKips(fcPsi, r.BoIn, r.DIn, 1.0);
            r.PhiVcTwoWayKips = TwoWayDesignShearCapacityKips(r.VcTwoWayKips, 0.75);
            r.TwoWayDcr = DemandCapacityRatio(r.VuTwoWayKips, r.PhiVcTwoWayKips);
            r.TwoWayPass = r.PhiVcTwoWayKips >= r.VuTwoWayKips;

            // Step 9: Minimum Reinforcement Check (ACI 318-19)
            r.AsMinIn2PerFt = MinimumRadialSteelPerFtIn2(r.HfIn, 12.0);
            r.MinReinfPass = r.AsProvIn2PerFt >= r.AsMinIn2PerFt;
            r.MaxSpacingSmaxIn = MaxRadialSpacingForMinSteelIn(abIn2, r.AsMinIn2PerFt);
            r.RequiredRadialBarsPerFace = RequiredRadialBarsAtOuterFace(r.RoFt, r.MaxSpacingSmaxIn);

            return r;
        }
    }
}

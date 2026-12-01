using System;

namespace WaterTankTool_WFA.Solver_Equation
{
    public class FoundationEquations
    {
        public class AnchorBoltEquations
        {
            // 1) Bolt cross-sectional area
            public double CrossSectionalArea(double nominalBoltDiameter)
            {
                return Math.Round((Math.PI * Math.Pow(nominalBoltDiameter, 2)) / 4.0, 5);
            }

            // 2) Hole area
            public double HoleArea(double boltHoleDiameter)
            {
                return Math.Round((Math.PI * Math.Pow(boltHoleDiameter, 2)) / 4.0, 5);
            }

            // 3) Bolt angular spacing around full circle
            public double BoltAngularSpacing(int totalNoOfAnchorBolts)
            {
                if (totalNoOfAnchorBolts <= 0) return 0;
                return Math.Round(360.0 / totalNoOfAnchorBolts, 5);
            }

            // 4) Angle of each bolt
            public double BoltAngle(double startAngleFirstBoltDeg, int boltNumber, int totalNoOfAnchorBolts)
            {
                return Math.Round(
                    startAngleFirstBoltDeg + ((boltNumber - 1) * BoltAngularSpacing(totalNoOfAnchorBolts)),
                    5);
            }

            // 5) Coordinates of each anchor bolt
            public double BoltXCoordinate(double boltCircleRadius, double boltAngleDeg)
            {
                double angleRad = DegreeToRadian(boltAngleDeg);
                return Math.Round(boltCircleRadius * Math.Cos(angleRad), 5);
            }

            public double BoltYCoordinate(double boltCircleRadius, double boltAngleDeg)
            {
                double angleRad = DegreeToRadian(boltAngleDeg);
                return Math.Round(boltCircleRadius * Math.Sin(angleRad), 5);
            }

            // 6) Arc spacing between adjacent bolts
            public double ArcSpacing(double boltCircleRadius, int totalNoOfAnchorBolts)
            {
                if (totalNoOfAnchorBolts <= 0) return 0;

                double thetaRad = (2.0 * Math.PI) / totalNoOfAnchorBolts;
                return Math.Round(boltCircleRadius * thetaRad, 5);
            }

            // 7) Chord spacing between adjacent bolts
            public double ChordSpacing(double boltCircleRadius, int totalNoOfAnchorBolts)
            {
                if (totalNoOfAnchorBolts <= 0) return 0;

                return Math.Round(
                    2.0 * boltCircleRadius * Math.Sin(Math.PI / totalNoOfAnchorBolts),
                    5);
            }

            // 8) Number of bolts per segment
            public double BoltsPerSegment(int totalNoOfAnchorBolts, int noOfSegments)
            {
                if (noOfSegments <= 0) return 0;
                return Math.Round((double)totalNoOfAnchorBolts / noOfSegments, 5);
            }

            public bool BoltsPerSegmentIsInteger(int totalNoOfAnchorBolts, int noOfSegments)
            {
                if (noOfSegments <= 0) return false;
                return totalNoOfAnchorBolts % noOfSegments == 0;
            }

            // 9) Bolt hole clear edge distance check
            // e_clear = e - dh/2
            public double ClearEdgeDistance(double edgeDistance, double boltHoleDiameter)
            {
                return Math.Round(edgeDistance - (boltHoleDiameter / 2.0), 5);
            }

            // 10) Tension demand per bolt
            // Tu = Mu / (0.67 * D)
            public double TotalTensionDemandFromMoment(double overturningMoment, double boltCircleDiameter)
            {
                if (boltCircleDiameter <= 0) return 0;
                double leverArm = 0.67 * boltCircleDiameter;
                return Math.Round(overturningMoment / leverArm, 5);
            }

            // Tb = 2 * Tu / Nb (Circular anchor group assumption)
            public double TensionDemandPerBolt_CircularGroup(double totalTensionDemand, int totalNoOfAnchorBolts)
            {
                if (totalNoOfAnchorBolts <= 0) return 0;
                return Math.Round((2.0 * totalTensionDemand) / totalNoOfAnchorBolts, 5);
            }

            // Tb = Tu / Nb
            public double TensionDemandPerBolt_Equal(double totalTensionDemand, int totalNoOfAnchorBolts)
            {
                if (totalNoOfAnchorBolts <= 0) return 0;
                return Math.Round(totalTensionDemand / totalNoOfAnchorBolts, 5);
            }

            // Tb = Tu / Neffi
            public double TensionDemandPerBolt_Effective(double totalTensionDemand, int effectiveNoOfBoltsInTension)
            {
                if (effectiveNoOfBoltsInTension <= 0) return 0;
                return Math.Round(totalTensionDemand / effectiveNoOfBoltsInTension, 5);
            }

            // 11) Shear demand per bolt
            // Vb = Vu / Nb
            public double ShearDemandPerBolt(double totalShearDemand, int totalNoOfAnchorBolts)
            {
                if (totalNoOfAnchorBolts <= 0) return 0;
                return Math.Round(totalShearDemand / totalNoOfAnchorBolts, 5);
            }

            // 12) Tensile capacity of one bolt
            // Pnt = Ab * Fnt
            public double TensileCapacityBasic(double nominalBoltDiameter, double Fnt)
            {
                double Ab = CrossSectionalArea(nominalBoltDiameter);
                return Math.Round(Ab * Fnt, 5);
            }

            // φPnt = φ * Ab * Fnt
            public double TensileDesignStrength(double nominalBoltDiameter, double Fnt, double phi)
            {
                double Ab = CrossSectionalArea(nominalBoltDiameter);
                return Math.Round(phi * Ab * Fnt, 5);
            }

            // φPnt = φ * Ab * Fu
            public double TensileDesignStrengthUltimate(double nominalBoltDiameter, double Fu, double phi)
            {
                double Ab = CrossSectionalArea(nominalBoltDiameter);
                return Math.Round(phi * Ab * Fu, 5);
            }

            // 13) Shear capacity of one bolt
            // Fnv = 0.6 * Fu
            // φVn = φ * Ab * Fnv
            public double ShearDesignStrengthUltimate(double nominalBoltDiameter, double Fu, double phi)
            {
                double Ab = CrossSectionalArea(nominalBoltDiameter);
                double Fnv = 0.6 * Fu;
                return Math.Round(phi * Ab * Fnv, 5);
            }

            // Vn = Ab * Fnv
            public double ShearCapacityBasic(double nominalBoltDiameter, double Fnv)
            {
                double Ab = CrossSectionalArea(nominalBoltDiameter);
                return Math.Round(Ab * Fnv, 5);
            }

            // Optional design strength
            public double ShearDesignStrength(double nominalBoltDiameter, double Fnv, double phi)
            {
                double Ab = CrossSectionalArea(nominalBoltDiameter);
                return Math.Round(phi * Ab * Fnv, 5);
            }

            // 14) Interaction check
            public double InteractionCheck(double tensionDemandPerBolt, double tensileStrength,
                                           double shearDemandPerBolt, double shearStrength)
            {
                if (tensileStrength <= 0 || shearStrength <= 0) return 0;
                return Math.Round(
                    (tensionDemandPerBolt / tensileStrength) + (shearDemandPerBolt / shearStrength),
                    5);
            }

            // 15) Concrete Breakout Capacity (ACI 318)
            // Nb = kc * sqrt(f'c) * hef^1.5
            public double ConcreteBreakoutStrength(double kc, double fcPrime, double hef)
            {
                return Math.Round(kc * Math.Sqrt(fcPrime) * Math.Pow(hef, 1.5), 5);
            }

            // 16) Concrete Breakout Utilization
            public double ConcreteBreakoutUtilization(double tensionDemandPerBolt, double breakoutCapacity, double phi)
            {
                if (breakoutCapacity <= 0) return 0;
                return Math.Round(tensionDemandPerBolt / (phi * breakoutCapacity), 5);
            }

            public bool InteractionPass(double interactionValue)
            {
                return interactionValue <= 1.0;
            }

            private double DegreeToRadian(double degree)
            {
                return degree * Math.PI / 180.0;
            }
        }

        public class BasePlateEquations
        {
            // Gross area, Ag
            // Ag = (theta / 360) * pi * (Ro^2 - Ri^2)
            public double GrossArea(double outsideRadius, double insideRadius, double segmentAngleDeg)
            {
                double area = (segmentAngleDeg / 360.0) * Math.PI *
                              (Math.Pow(outsideRadius, 2) - Math.Pow(insideRadius, 2));

                return Math.Round(area, 5);
            }

            // Net area, An
            // An = Ag - Nh * ((pi * dh^2)/4) * (1/144)
            public double NetArea(double outsideRadius, double insideRadius, double segmentAngleDeg,
                                  int noOfBoltHoles, double boltHoleDiameterIn)
            {
                double Ag = GrossArea(outsideRadius, insideRadius, segmentAngleDeg);
                double oneHoleAreaFt2 = ((Math.PI * Math.Pow(boltHoleDiameterIn, 2)) / 4.0) * (1.0 / 144.0);

                double An = Ag - (noOfBoltHoles * oneHoleAreaFt2);

                return Math.Round(An, 5);
            }

            // Volume, V = Ag * (t/12)
            public double Volume(double outsideRadius, double insideRadius, double segmentAngleDeg, double thicknessIn)
            {
                double Ag = GrossArea(outsideRadius, insideRadius, segmentAngleDeg);
                double volume = Ag * (thicknessIn / 12.0);

                return Math.Round(volume, 5);
            }

            // Weight per segment, Wbp = Ag * (t/12) * (rs/1000)
            public double WeightPerSegment(double outsideRadius, double insideRadius, double segmentAngleDeg,
                                           double thicknessIn, double steelUnitWeight)
            {
                double Ag = GrossArea(outsideRadius, insideRadius, segmentAngleDeg);
                double weight = Ag * (thicknessIn / 12.0) * (steelUnitWeight / 1000.0);

                return Math.Round(weight, 5);
            }

            // Total weight, Wbp,total = n * Wbp
            public double TotalWeight(double weightPerSegment, int noOfSegments)
            {
                double totalWeight = noOfSegments * weightPerSegment;
                return Math.Round(totalWeight, 5);
            }

            // Outer arc length, Lo = Ro * θr
            public double OuterArcLength(double outsideRadius, double segmentAngleDeg)
            {
                double thetaRad = ThetaRadians(segmentAngleDeg);
                double length = outsideRadius * thetaRad;

                return Math.Round(length, 5);
            }

            // Inner arc length, Li = Ri * θr
            public double InnerArcLength(double insideRadius, double segmentAngleDeg)
            {
                double thetaRad = ThetaRadians(segmentAngleDeg);
                double length = insideRadius * thetaRad;

                return Math.Round(length, 5);
            }

            // θr = θ(π/180)
            public double ThetaRadians(double segmentAngleDeg)
            {
                return Math.Round(segmentAngleDeg * (Math.PI / 180.0), 5);
            }

            // Radial width, b = Ro - Ri
            public double RadialWidth(double outsideRadius, double insideRadius)
            {
                double width = outsideRadius - insideRadius;
                return Math.Round(width, 5);
            }

            // Centroid radius
            public double CentroidRadius(double outsideRadius, double insideRadius, double segmentAngleDeg)
            {
                double theta_s = segmentAngleDeg * (Math.PI / 180.0);

                if (theta_s == 0 || outsideRadius == insideRadius)
                    return 0;

                double term1 = (4.0 * Math.Sin(theta_s / 2.0)) / (3.0 * theta_s);
                double term2 = (Math.Pow(outsideRadius, 3) - Math.Pow(insideRadius, 3)) /
                               (Math.Pow(outsideRadius, 2) - Math.Pow(insideRadius, 2));

                double rBar = term1 * term2;

                return Math.Round(rBar, 5);
            }

            // β = α + θ/2
            public double CentroidAngle(double startAngleDeg, double segmentAngleDeg)
            {
                double beta = startAngleDeg + (segmentAngleDeg / 2.0);
                return Math.Round(beta, 5);
            }

            // xc = r̄ cosβ
            public double CentroidX(double outsideRadius, double insideRadius,
                                    double segmentAngleDeg, double startAngleDeg)
            {
                double rBar = CentroidRadius(outsideRadius, insideRadius, segmentAngleDeg);
                double betaDeg = CentroidAngle(startAngleDeg, segmentAngleDeg);
                double betaRad = betaDeg * (Math.PI / 180.0);

                double x = rBar * Math.Cos(betaRad);
                return Math.Round(x, 5);
            }

            // yc = r̄ sinβ
            public double CentroidY(double outsideRadius, double insideRadius,
                                    double segmentAngleDeg, double startAngleDeg)
            {
                double rBar = CentroidRadius(outsideRadius, insideRadius, segmentAngleDeg);
                double betaDeg = CentroidAngle(startAngleDeg, segmentAngleDeg);
                double betaRad = betaDeg * (Math.PI / 180.0);

                double y = rBar * Math.Sin(betaRad);
                return Math.Round(y, 5);
            }

            // --- Structural Design Equations ---

            // 1. Geometry Inputs Derived from These
            public double OuterRadius(double coneDiameterFt, double widthOfRingWallFt)
            {
                return Math.Round((coneDiameterFt / 2.0) + (widthOfRingWallFt / 4.0), 5);
            }

            public double InnerRadius(double coneDiameterFt, double widthOfRingWallFt)
            {
                return Math.Round((coneDiameterFt / 2.0) - (widthOfRingWallFt / 4.0), 5);
            }

            // 2.0. Design Against Moment
            // 2.1. Determine Factored Load and Moment
            // Convert kip-ft to kip-in
            public double ConvertMomentToKipIn(double momentKipFt)
            {
                return Math.Round(momentKipFt * 12.0, 5);
            }

            // 2.2. Determine Circumferential Moment per Unit Strip (kip-in/in)
            public double CircumferentialMomentPerUnitStrip(double momentKipIn, double coneDiameterFt)
            {
                if (coneDiameterFt <= 0) return 0;
                double mStripFt = momentKipIn / (Math.PI * coneDiameterFt); // kip-in/ft
                return Math.Round(mStripFt / 12.0, 5); // kip-in/in
            }

            // 2.3. Determine the maximum design bearing stress
            public double MaximumDesignBearingStress(double fcPrimeKsi, double x2WidthOfRingWall, double x1WidthOfBasePlate, double phi = 0.90)
            {
                if (x1WidthOfBasePlate <= 0) return 0;
                double ratio = x2WidthOfRingWall / x1WidthOfBasePlate;
                // ACI 318 limits sqrt(A2/A1) to 2.0. Also, if X1 > X2, ratio shouldn't be less than 1.0.
                if (ratio < 1.0) ratio = 1.0;
                if (ratio > 4.0) ratio = 4.0; // max sqrt is 2.0

                double sqrtRatio = Math.Sqrt(ratio);

                double fp = 0.85 * phi * fcPrimeKsi * sqrtRatio;
                double maxFp = 1.7 * fcPrimeKsi;
                return Math.Round(Math.Min(fp, maxFp), 5);
            }

            // 3. Determine Equivalent Eccentricity
            // Pstrip = P / (pi * Dcone * 12)
            // e = Mstrip / Pstrip
            public double EquivalentEccentricity(double mStripKipInPerIn, double totalVerticalLoadKips, double coneDiameterFt)
            {
                if (coneDiameterFt <= 0) return 0;
                double pStrip = totalVerticalLoadKips / (Math.PI * coneDiameterFt * 12.0);
                if (pStrip == 0) return 0;
                return Math.Round(mStripKipInPerIn / pStrip, 5);
            }

            // 3.1 Check Bearing Condition
            // N/6
            public double BearingConditionLimit(double designStripN)
            {
                return Math.Round(designStripN / 6.0, 5);
            }

            // 3.2 Determine Critical Section
            // m = B / 2
            public double CriticalSection(double designStripB)
            {
                return Math.Round(designStripB / 2.0, 5);
            }

            // 3.3 & 3.4 Determine Strip Plastic Moment
            // Approximate factored strip moment Mplu = Mstrip
            public double StripPlasticMoment(double mStrip)
            {
                return mStrip;
            }

            // 3.5 Determine Required Thickness
            public double RequiredThickness(double mPlu, double fyKsi, double phi = 0.90)
            {
                if (fyKsi <= 0 || phi <= 0) return 0;
                return Math.Round(Math.Sqrt((4.0 * mPlu) / (phi * fyKsi)), 5);
            }

            // 5.0 Local Plate Stability / Buckling Check
            // B / tp
            public double CompactnessRatio(double designStripB, double tp)
            {
                if (tp <= 0) return 0;
                return Math.Round(designStripB / tp, 5);
            }

            // Utilization Ratios
            public double Utilization(double demand, double capacity)
            {
                if (capacity <= 0) return 0;
                return Math.Round(demand / capacity, 5);
            }
        }

        public class RingWallEquations
        {
            private double R(double value)
            {
                return Math.Round(value, 5);
            }

            // ==============================
            // 3.1 Geometry Calculation
            // ==============================

            // ==========================================================
            // Single-Leg Annular Concrete Ring Wall Stem (Steps 1 - 15)
            // ==========================================================

            // Step 1: Ringwall Cross-Sectional Area A = pi * (Ro^2 - Ri^2)
            public double AnnularAreaFt2(double outerRadiusFt, double innerRadiusFt)
            {
                if (outerRadiusFt <= innerRadiusFt) return 0;
                return R(Math.PI * (Math.Pow(outerRadiusFt, 2) - Math.Pow(innerRadiusFt, 2)));
            }

            public double AnnularAreaIn2(double areaFt2) => R(areaFt2 * 144.0);

            // Step 2: Average Bearing Pressure q = P / A
            public double AverageBearingPressureKsf(double verticalLoadKips, double areaFt2)
            {
                if (areaFt2 <= 0) return 0;
                return R(verticalLoadKips / areaFt2);
            }

            public double KsfToPsi(double ksf) => R((ksf * 1000.0) / 144.0);

            // Step 3: Eccentricity Due to Overturning e = Mu / P
            public double OverturningEccentricityFt(double momentKipFt, double verticalLoadKips)
            {
                if (verticalLoadKips <= 0) return 0;
                return R(momentKipFt / verticalLoadKips);
            }

            // Step 4 & 5: Ringwall Width B = Ro - Ri, qmax & qmin
            public double RingwallWidthFt(double outerRadiusFt, double innerRadiusFt) => R(Math.Max(0, outerRadiusFt - innerRadiusFt));

            public double MaxBearingPressureKsf(double avgPressureKsf, double eccentricityFt, double widthFt)
            {
                if (widthFt <= 0) return 0;
                return R(avgPressureKsf * (1.0 + ((6.0 * eccentricityFt) / widthFt)));
            }

            public double MinBearingPressureKsf(double avgPressureKsf, double eccentricityFt, double widthFt)
            {
                if (widthFt <= 0) return 0;
                return R(avgPressureKsf * (1.0 - ((6.0 * eccentricityFt) / widthFt)));
            }

            public bool UpliftOccurs(double minBearingPressureKsf) => minBearingPressureKsf < 0;

            public double DerivedTotalUpliftKips(double momentKipFt, double meanRadiusFt)
            {
                double diameterFt = 2.0 * meanRadiusFt;
                if (diameterFt <= 0) return 0;
                return R(momentKipFt / (0.67 * diameterFt));
            }

            // Step 6: Net Compression Force Pnet = P - T
            public double NetCompressionForceKips(double verticalLoadKips, double upliftForceKips) => R(verticalLoadKips - upliftForceKips);

            // Step 7: Compressive Stress in Ringwall sigma = Pnet / A
            public double CompressiveStressKsf(double netCompressionKips, double areaFt2)
            {
                if (areaFt2 <= 0) return 0;
                return R(netCompressionKips / areaFt2);
            }

            // Step 8: Concrete Stress Check <= 0.45 * f'c
            public double AllowableConcreteCompressionPsi(double fcPrimePsi) => R(0.45 * fcPrimePsi);

            // Step 9: Hoop Tension in Ringwall Thoop = T / (2 * pi * R)
            public double MeanRadiusFt(double outerRadiusFt, double innerRadiusFt) => R((outerRadiusFt + innerRadiusFt) / 2.0);

            public double RingwallPerimeterFt(double meanRadiusFt) => R(2.0 * Math.PI * meanRadiusFt);

            public double HoopTensionKipsPerFt(double upliftForceKips, double meanRadiusFt)
            {
                double perimeter = 2.0 * Math.PI * meanRadiusFt;
                if (perimeter <= 0) return 0;
                return R(upliftForceKips / perimeter);
            }

            // Step 10: Required Hoop Reinforcement As = Thoop(1000) / (phi * fy)
            public double RequiredHoopSteelIn2PerFt(double hoopTensionKipsPerFt, double phi, double fyKsi)
            {
                double denom = phi * (fyKsi * 1000.0);
                if (denom <= 0) return 0;
                return R((hoopTensionKipsPerFt * 1000.0) / denom);
            }

            // Step 11: ACI Minimum Hoop Reinforcement As,min = 0.0018 * b * h (h = 12 in per ft strip)
            public double MinimumHoopSteelIn2PerFt(double ringwallWidthFt)
            {
                double bIn = ringwallWidthFt * 12.0;
                return R(0.0018 * bIn * 12.0);
            }

            // Step 12: Hoop Reinforcement Selection & Spacing Check
            public double MaxHoopSpacingIn(double hoopBarAreaIn2, double governingAsIn2PerFt)
            {
                if (governingAsIn2PerFt <= 0) return 0;
                return R((hoopBarAreaIn2 * 12.0) / governingAsIn2PerFt);
            }

            public double ProvidedHoopSteelIn2PerFt(double hoopBarAreaIn2, double providedSpacingIn)
            {
                if (providedSpacingIn <= 0) return 0;
                return R((hoopBarAreaIn2 * 12.0) / providedSpacingIn);
            }

            // Step 14: Shear Check V = P / (2 * pi * R) vs Concrete Shear Capacity phi*Vc
            public double ShearDemandKipsPerFt(double verticalLoadKips, double meanRadiusFt)
            {
                double perimeter = 2.0 * Math.PI * meanRadiusFt;
                if (perimeter <= 0) return 0;
                return R(verticalLoadKips / perimeter);
            }

            public double DesignConcreteShearCapacityKipsPerFt(double fcPrimePsi, double ringwallWidthFt, double phiShear = 0.75)
            {
                double bIn = ringwallWidthFt * 12.0;
                double vnLbs = 2.0 * Math.Sqrt(Math.Max(0, fcPrimePsi)) * bIn * 12.0;
                return R((phiShear * vnLbs) / 1000.0);
            }

            // =========================================================================
            // Updated Single-Leg Ring Wall Design (Steps 2 - 14, Ringwallsinglelegdesign.pdf)
            // =========================================================================

            // Step 2: Geometry of Ring Wall (PIP STE03020)
            public double OuterDiameterFt(double dclFt, double twFt) => R(dclFt + twFt);
            public double InnerDiameterFt(double dclFt, double twFt) => R(Math.Max(0, dclFt - twFt));
            public double OuterRadiusFromDiamFt(double doFt) => R(doFt / 2.0);
            public double InnerRadiusFromDiamFt(double diFt) => R(diFt / 2.0);
            public double CenterlineRadiusFromDiamFt(double dclFt) => R(dclFt / 2.0);

            public double RingWallCrossSectionalAreaFt2(double doFt, double diFt)
            {
                if (doFt <= diFt) return 0;
                return R((Math.PI / 4.0) * (Math.Pow(doFt, 2) - Math.Pow(diFt, 2)));
            }

            public double RingWallVolumeFt3(double awFt2, double hwFt) => R(Math.Round(awFt2, 2) * hwFt);

            public double RingWallWeightKips(double vwFt3, double gammaCPcf) => R((vwFt3 * gammaCPcf) / 1000.0);

            public double MinimumInsideEdgeDistanceIn(double tankDiamFt)
            {
                if (tankDiamFt <= 80.0) return 4.0;
                if (tankDiamFt < 150.0) return 5.0;
                return 6.0;
            }

            // Step 3: Circumferential Vertical Load Distribution
            public double CenterlineCircumferenceFt(double rclFt) => R(2.0 * Math.PI * rclFt);

            public double AverageAxialLineReactionKipPerFt(double puKips, double rclFt)
            {
                if (rclFt <= 0) return 0;
                return R(puKips / (2.0 * Math.PI * rclFt));
            }

            public double MomentInducedLineReactionKipPerFt(double muKipFt, double rclFt)
            {
                if (rclFt <= 0) return 0;
                return R(muKipFt / (Math.PI * Math.Pow(rclFt, 2)));
            }

            public double UnfactoredSelfWeightPerFt(double twFt, double hwFt, double gammaCPcf)
            {
                return R(twFt * hwFt * (gammaCPcf / 1000.0));
            }

            public double FactoredSelfWeightPerFt(double wswKipPerFt, double deadLoadFactor = 1.2)
            {
                return R(deadLoadFactor * wswKipPerFt);
            }

            public double MaxVerticalLineLoadNoSwKipPerFt(double w0KipPerFt, double wMKipPerFt)
            {
                return R(Math.Round(w0KipPerFt, 2) + Math.Round(wMKipPerFt, 2));
            }

            public double MinVerticalLineLoadNoSwKipPerFt(double w0KipPerFt, double wMKipPerFt)
            {
                return R(Math.Round(w0KipPerFt, 2) - Math.Round(wMKipPerFt, 2));
            }

            public double MaxVerticalLineLoadWithSwKipPerFt(double w0KipPerFt, double wswUKipPerFt, double wMKipPerFt)
            {
                return R(Math.Round(w0KipPerFt, 2) + Math.Round(wswUKipPerFt, 2) + Math.Round(wMKipPerFt, 2));
            }

            public double MinVerticalLineLoadWithSwKipPerFt(double w0KipPerFt, double wswUKipPerFt, double wMKipPerFt)
            {
                return R(Math.Round(w0KipPerFt, 2) + Math.Round(wswUKipPerFt, 2) - Math.Round(wMKipPerFt, 2));
            }

            // Step 4: Ring-Wall Axial Compression Check (1-ft Strip)
            public double GrossAreaPerFootStripIn2(double twFt) => R((twFt * 12.0) * 12.0);

            public double AxialCompressiveStressPsi(double lineLoadKipPerFt, double agIn2)
            {
                if (agIn2 <= 0) return 0;
                return R((lineLoadKipPerFt * 1000.0) / agIn2);
            }

            // Step 5: Vertical Reinforcement Check (ACI 318-19 Table 11.6.1)
            public double VerticalBarSpacingIn(double dclFt, int numBarsPerFace)
            {
                if (numBarsPerFace <= 0) return 0;
                return R((Math.PI * dclFt * 12.0) / numBarsPerFace);
            }

            public double VerticalSteelAreaPerFtStripIn2(double barAreaIn2, double svIn)
            {
                if (svIn <= 0) return 0;
                return R(2.0 * barAreaIn2 * (12.0 / Math.Round(svIn, 1)));
            }

            public double VerticalReinforcementRatio(double asvIn2, double agIn2)
            {
                if (agIn2 <= 0) return 0;
                return R(asvIn2 / agIn2);
            }

            public double MinimumVerticalSteelAreaIn2(double agIn2, double rhoMin = 0.0012)
            {
                return R(rhoMin * agIn2);
            }

            // Step 6: Horizontal Hoop Reinforcement Check (ACI 318-19 Table 11.6.1)
            public double HorizontalTributarySpacingIn(double hwFt, int numBarsPerFace)
            {
                if (numBarsPerFace <= 0) return 0;
                return R((hwFt * 12.0) / numBarsPerFace);
            }

            public double HorizontalReinforcementRatio(double hoopBarAreaIn2, double twFt, double shIn)
            {
                double denom = (twFt * 12.0) * shIn;
                if (denom <= 0) return 0;
                return R((2.0 * hoopBarAreaIn2) / denom);
            }

            public double MinimumHorizontalSteelInTributaryStripIn2(double twFt, double shIn, double rhoMin = 0.0020)
            {
                return R(rhoMin * (twFt * 12.0) * shIn);
            }

            public double RequiredMaxHorizontalSpacingIn(double hoopBarAreaIn2, double twFt, double rhoMin = 0.0020)
            {
                double denom = rhoMin * (twFt * 12.0);
                if (denom <= 0) return 0;
                return R((2.0 * hoopBarAreaIn2) / denom);
            }

            // Step 7: Lateral Soil Pressure Acting on Ringwall
            public double ActiveEarthPressureSlopePsfPerFt(double ka, double gammaSoilPcf) => R(ka * gammaSoilPcf);

            public double MaxActiveEarthPressurePsf(double ka, double gammaSoilPcf, double hsFt) => R(ka * gammaSoilPcf * hsFt);

            public double UnfactoredLateralSoilForceKipPerFt(double ka, double gammaSoilPcf, double hsFt)
            {
                return R((0.5 * ka * gammaSoilPcf * Math.Pow(hsFt, 2)) / 1000.0);
            }

            public double SoilResultantHeightFt(double hsFt) => R(hsFt / 3.0);

            public double UnfactoredSoilCantileverMomentKipFtPerFt(double faKipPerFt, double hsFt)
            {
                return R(faKipPerFt * (hsFt / 3.0));
            }

            public double FactoredLateralSoilForceKipPerFt(double faKipPerFt, double factor = 1.6)
            {
                return R(factor * faKipPerFt);
            }

            public double FactoredSoilCantileverMomentKipFtPerFt(double maKipFtPerFt, double factor = 1.6)
            {
                return R(factor * maKipFtPerFt);
            }

            // Step 8: Load Eccentricity Check (Middle-Third Rule)
            public double MiddleThirdEccentricityLimitIn(double twFt) => R((twFt * 12.0) / 6.0);

            public double AppliedLoadEccentricityFt(double mauKipFt, double puMaxKip)
            {
                if (puMaxKip <= 0) return 0;
                return R(mauKipFt / puMaxKip);
            }

            public double AppliedLoadEccentricityIn(double mauKipFt, double puMaxKip)
            {
                if (puMaxKip <= 0) return 0;
                return R((mauKipFt / puMaxKip) * 12.0);
            }

            // Step 9: Ringwall Slenderness Check
            public double GeometricHeightToThicknessRatio(double hwFt, double twFt)
            {
                if (twFt <= 0) return 0;
                return R((hwFt * 12.0) / (twFt * 12.0));
            }

            public double WeakAxisRadiusOfGyrationIn(double twFt)
            {
                return R((twFt * 12.0) / Math.Sqrt(12.0));
            }

            public double SlendernessRatioKlr(double k, double hwFt, double rIn)
            {
                double rRound = Math.Round(rIn, 3);
                if (rRound <= 0) return 0;
                return R((k * (hwFt * 12.0)) / rRound);
            }

            // Step 10: Axial Compression Strength (ACI 318-19 §11.5.3)
            public double NominalWallAxialStrengthKips(double fcKsi, double agIn2, double k, double hwFt, double twFt)
            {
                double hIn = twFt * 12.0;
                double lcIn = hwFt * 12.0;
                if (hIn <= 0) return 0;
                double ratio = (k * lcIn) / (32.0 * hIn);
                if (ratio >= 1.0) return 0;
                return R(0.55 * fcKsi * agIn2 * (1.0 - Math.Pow(ratio, 2)));
            }

            public double DesignWallAxialStrengthKips(double pnKips, double phi = 0.65)
            {
                return R(phi * Math.Round(pnKips, 2));
            }

            public double WallAxialDcr(double puMaxKip, double phiPnKips)
            {
                if (phiPnKips <= 0) return 0;
                return R(puMaxKip / Math.Round(phiPnKips, 2));
            }

            // Step 11: Circumferential Hoop Force Due to Soil Pressure
            public double MaxCircumferentialHoopForceKipPerFt(double paMaxPsf, double rclFt)
            {
                return R((paMaxPsf / 1000.0) * rclFt);
            }

            public double CircumferentialCompressiveStressKsf(double nThetaMaxKipPerFt, double twFt)
            {
                if (twFt <= 0) return 0;
                return R(Math.Round(nThetaMaxKipPerFt, 3) / twFt);
            }

            public double CircumferentialCompressiveStressPsi(double sigmaThetaKsf)
            {
                return R((sigmaThetaKsf * 1000.0) / 144.0);
            }

            // Step 12: Ringwall Out-of-Plane Shear Strength (ACI 318-19 Table 22.5.5.1)
            public double BarDiameterFromLabelIn(string? barLabel)
            {
                return (barLabel ?? "#4").Trim() switch
                {
                    "#3" => 0.375,
                    "#4" => 0.500,
                    "#5" => 0.625,
                    "#6" => 0.750,
                    "#7" => 0.875,
                    "#8" => 1.000,
                    "#9" => 1.128,
                    "#10" => 1.270,
                    _ => 0.500
                };
            }

            public double WallEffectiveDepthIn(double twFt, double coverIn, double barDiameterIn)
            {
                return R((twFt * 12.0) - coverIn - (barDiameterIn / 2.0));
            }

            public double WallShearReinforcementRatio(double asvIn2, double bwIn, double dIn)
            {
                if (bwIn * dIn <= 0) return 0;
                return R(asvIn2 / (bwIn * dIn));
            }

            public double WallSizeEffectFactorSqrt(double dIn)
            {
                return R(Math.Min(1.0, Math.Sqrt(2.0 / (1.0 + (dIn / 10.0)))));
            }

            public double AxialCompressionShearTermPsi(double nuKips, double agIn2)
            {
                if (agIn2 <= 0) return 0;
                return R((nuKips * 1000.0) / (6.0 * agIn2));
            }

            public double NominalOutOfPlaneShearKips(double fcPsi, double lambdaS, double rhoW, double nuOver6AgPsi, double bwIn, double dIn, double lambda = 1.0)
            {
                double lS = Math.Round(lambdaS, 3);
                double rW = Math.Round(rhoW, 6);
                double nuTerm = Math.Round(nuOver6AgPsi, 2);
                double stressPsi = (8.0 * lS * lambda * Math.Pow(Math.Max(0, rW), 1.0 / 3.0) * Math.Sqrt(Math.Max(0, fcPsi))) + nuTerm;
                return R((stressPsi * bwIn * dIn) / 1000.0);
            }

            public double DesignOutOfPlaneShearKips(double vcKips, double phiShear = 0.75)
            {
                return R(phiShear * Math.Round(vcKips, 2));
            }

            public double OutOfPlaneShearDcr(double vuKips, double phiVcKips)
            {
                if (phiVcKips <= 0) return 0;
                return R(vuKips / Math.Round(phiVcKips, 2));
            }

            // Step 13 & Step 14: Combined Axial-Flexural Strength & ACI P-M Interaction Check
            public (double aIn, double epsT, double phi, double pnKips, double mnKipFt, double phiPnKips, double phiMnKipFt)
                EvaluateStripPMAtNeutralAxis(double cIn, double bIn, double hIn, double dPrimeIn, double dIn, double asFaceIn2, double fcKsi, double fyKsi, double esKsi = 29000.0)
            {
                if (cIn <= 0 || hIn <= 0) return (0, 0, 0.90, 0, 0, 0, 0);

                double beta1 = BetaOneFactor(fcKsi * 1000.0);
                double a = beta1 * cIn;
                double aEff = Math.Min(hIn, a);
                double ccKips = 0.85 * fcKsi * bIn * aEff;

                // Layer 1 (near compression face, d1 = d')
                double eps1 = 0.003 * ((cIn - dPrimeIn) / cIn);
                double fs1 = Math.Max(-fyKsi, Math.Min(fyKsi, esKsi * eps1));
                double f1 = (a > dPrimeIn && fs1 > 0) ? asFaceIn2 * (fs1 - (0.85 * fcKsi)) : asFaceIn2 * fs1;

                // Layer 2 (near tension face, d2 = d)
                double eps2 = 0.003 * ((cIn - dIn) / cIn);
                double fs2 = Math.Max(-fyKsi, Math.Min(fyKsi, esKsi * eps2));
                double f2 = (a > dIn && fs2 > 0) ? asFaceIn2 * (fs2 - (0.85 * fcKsi)) : asFaceIn2 * fs2;

                double epsT = Math.Max(0.0, -eps2);
                double epsTy = esKsi > 0 ? fyKsi / esKsi : 0.00207;
                double phi;
                if (epsT >= 0.005)
                    phi = 0.90;
                else if (epsT <= epsTy)
                    phi = 0.65;
                else
                    phi = 0.65 + (0.25 * ((epsT - epsTy) / (0.005 - epsTy)));

                double pn = ccKips + f1 + f2;
                double halfH = hIn / 2.0;
                double mnIn = Math.Abs((ccKips * (halfH - (aEff / 2.0))) + (f1 * (halfH - dPrimeIn)) + (f2 * (halfH - dIn)));
                double mnFt = mnIn / 12.0;

                double pnRound = Math.Round(pn, 2, MidpointRounding.AwayFromZero);
                double mnRound = Math.Round(mnFt, 2, MidpointRounding.AwayFromZero);
                double phiPn = Math.Round(phi * pnRound, 2, MidpointRounding.AwayFromZero);
                double phiMn = Math.Round(phi * mnRound, 2, MidpointRounding.AwayFromZero);

                return (R(a), R(epsT), R(phi), pnRound, mnRound, phiPn, phiMn);
            }

            public (double cIn, double aIn, double epsT, double phi, double pnKips, double mnKipFt, double phiMnKipFt, double dcrM)
                SolveCombinedAxialFlexuralStrength(double puTargetKips, double muDemandKipFt, double bIn, double hIn, double dPrimeIn, double dIn, double asFaceIn2, double fcKsi, double fyKsi, double esKsi = 29000.0)
            {
                double low = 0.05;
                double high = Math.Max(hIn * 2.0, 48.0);
                for (int i = 0; i < 80; i++)
                {
                    double mid = 0.5 * (low + high);
                    var eval = EvaluateStripPMAtNeutralAxis(mid, bIn, hIn, dPrimeIn, dIn, asFaceIn2, fcKsi, fyKsi, esKsi);
                    double phiPnExact = eval.phi * eval.pnKips;
                    if (phiPnExact < puTargetKips)
                        low = mid;
                    else
                        high = mid;
                }

                double cConv = Math.Round(0.5 * (low + high), 2);
                var res = EvaluateStripPMAtNeutralAxis(cConv, bIn, hIn, dPrimeIn, dIn, asFaceIn2, fcKsi, fyKsi, esKsi);
                double pnAtTarget = res.phi > 0 ? Math.Round(puTargetKips / res.phi, 2) : res.pnKips;
                double dcrM = res.phiMnKipFt > 0 ? R(muDemandKipFt / res.phiMnKipFt) : 0;

                return (cConv, res.aIn, res.epsT, res.phi, pnAtTarget, res.mnKipFt, res.phiMnKipFt, dcrM);
            }

            // =========================================================================
            // Final Updated Single-Leg Ring Wall Design (Steps 1 - 6, Updated Ring Wall.pdf)
            // API 650 (2020) Annex B + ACI 318-19 Full Annular Axial-Flexural Interaction
            // =========================================================================

            // Step 1: Geometry of Ring Wall (API 650 Annex B, B.4.2.2)
            public double AnnularGrossAreaIn2(double doFt, double diFt)
            {
                if (doFt <= diFt) return 0;
                return R((Math.PI / 4.0) * (Math.Pow(doFt, 2) - Math.Pow(diFt, 2)) * 144.0);
            }

            public double AnnularVolumeExactFt3(double agFt2, double hwFt) => R(agFt2 * hwFt);

            public double AnnularWeightKips(double vwFt3, double gammaCPcf) => R((vwFt3 * gammaCPcf) / 1000.0);

            // Step 2: Annular Section Properties & Elastic Stresses
            public double AnnularLoadEccentricityFt(double muKipFt, double puKips)
            {
                if (puKips <= 0) return 0;
                return R(muKipFt / puKips);
            }

            public double AnnularLoadEccentricityIn(double muKipFt, double puKips)
            {
                if (puKips <= 0) return 0;
                return R((muKipFt * 12.0) / puKips);
            }

            public double AnnularMomentOfInertiaFt4(double roFt, double riFt)
            {
                if (roFt <= riFt) return 0;
                return R((Math.PI / 4.0) * (Math.Pow(roFt, 4) - Math.Pow(riFt, 4)));
            }

            public double AnnularMomentOfInertiaIn4(double roFt, double riFt)
            {
                if (roFt <= riFt) return 0;
                double roIn = roFt * 12.0;
                double riIn = riFt * 12.0;
                return R((Math.PI / 4.0) * (Math.Pow(roIn, 4) - Math.Pow(riIn, 4)));
            }

            public double AnnularSectionModulusFt3(double ixFt4, double roFt)
            {
                if (roFt <= 0) return 0;
                return R(ixFt4 / roFt);
            }

            public double AnnularSectionModulusIn3(double ixIn4, double roIn)
            {
                if (roIn <= 0) return 0;
                return R(ixIn4 / roIn);
            }

            public double AnnularKernRadiusIn(double ixIn4, double agIn2, double roIn)
            {
                double denom = agIn2 * roIn;
                if (denom <= 0) return 0;
                return R(ixIn4 / denom);
            }

            public double AnnularAverageAxialStressKsf(double puKips, double agFt2)
            {
                if (agFt2 <= 0) return 0;
                return R(puKips / agFt2);
            }

            public double AnnularBendingStressKsf(double muKipFt, double sxFt3)
            {
                if (sxFt3 <= 0) return 0;
                return R(muKipFt / sxFt3);
            }

            public double AnnularMaxStressKsf(double faKsf, double fbKsf) => R(faKsf + fbKsf);
            public double AnnularMinStressKsf(double faKsf, double fbKsf) => R(faKsf - fbKsf);

            // Step 3: Lateral Earth Pressure & Circumferential Hoop Tension (API 650 B.4.2.3(a),(d))
            public double MaxVerticalSoilPressurePsf(double gammaSoilPcf, double hwFt) => R(gammaSoilPcf * hwFt);

            public double LateralEarthPressureCasePsf(double kCoeff, double gammaSoilPcf, double hwFt) => R(kCoeff * gammaSoilPcf * hwFt);

            public double ResultantLateralForceCaseKipPerFt(double phMaxPsf, double hwFt) => R((0.5 * phMaxPsf * hwFt) / 1000.0);

            public double CircumferentialHoopTensionCaseKipPerFt(double phMaxPsf, double rmFt) => R((phMaxPsf / 1000.0) * rmFt);

            public double RequiredHoopSteelLoadBasedIn2PerFt(double thKipPerFt, double fyKsi, double phi = 0.90)
            {
                double denom = phi * fyKsi;
                if (denom <= 0) return 0;
                return R(thKipPerFt / denom);
            }

            public double ApiMinHorizontalSteelTotalIn2(double twFt, double hwFt) => R(0.0025 * (twFt * 12.0) * (hwFt * 12.0));

            public double ApiMinHorizontalSteelPerFtIn2(double twFt) => R(0.0025 * (twFt * 12.0) * 12.0);

            public double TheoreticalHorizontalSpacingIn(double hoopBarAreaIn2, double governingAsHIn2PerFt)
            {
                if (governingAsHIn2PerFt <= 0) return 0;
                return R((2.0 * hoopBarAreaIn2 * 12.0) / governingAsHIn2PerFt);
            }

            public double EffectiveWallHeightForHoopsIn(double hwFt, double coverIn, double hoopBarDiamIn)
            {
                double cPrime = coverIn + (hoopBarDiamIn / 2.0);
                return R((hwFt * 12.0) - (2.0 * cPrime));
            }

            public int RequiredMinHoopSpaces(double hEffIn, double sTheoreticalIn)
            {
                if (hEffIn <= 0 || sTheoreticalIn <= 0) return 1;
                return Math.Max(1, (int)Math.Ceiling(hEffIn / sTheoreticalIn));
            }

            // Step 4: Vertical Bending Moment, Shear & Vertical Reinforcement (API 650 B.4.2.3(e) + ACI 318)
            public double ServiceCantileverMomentCaseKipFtPerFt(double phMaxPsf, double hwFt)
            {
                return R(((phMaxPsf / 1000.0) * Math.Pow(hwFt, 2)) / 6.0);
            }

            public double FactoredCantileverMomentCaseKipFtPerFt(double mServiceKipFt, double factor = 1.6) => R(factor * mServiceKipFt);

            public double WallEffectiveDepthDesignIn(double dExactIn)
            {
                return Math.Max(1.0, Math.Floor(dExactIn));
            }

            public double RequiredFlexuralSteelPerFtIn2(double muKipFtPerFt, double dIn, double fcKsi, double fyKsi, double bIn = 12.0, double phi = 0.90)
            {
                if (muKipFtPerFt <= 0 || dIn <= 0 || fcKsi <= 0 || fyKsi <= 0 || bIn <= 0 || phi <= 0) return 0;
                double muKipIn = muKipFtPerFt * 12.0;
                double mnReq = muKipIn / phi;
                double k = Math.Pow(fyKsi, 2) / (2.0 * 0.85 * fcKsi * bIn);
                double disc = Math.Pow(fyKsi * dIn, 2) - (4.0 * k * mnReq);
                if (k <= 0 || disc < 0) return 0;
                return R(((fyKsi * dIn) - Math.Sqrt(disc)) / (2.0 * k));
            }

            public double ApiMinVerticalSteelTotalIn2(double agIn2) => R(0.0015 * agIn2);

            public double ApiMinVerticalSteelPerFtIn2(double twFt) => R(0.0015 * (twFt * 12.0) * 12.0);

            public (double aIn, double mnKipIn, double phiMnKipIn, double phiMnKipFt)
                PreliminaryFlexuralStrengthPerFt(double asTensionFaceIn2PerFt, double dIn, double fcKsi, double fyKsi, double bIn = 12.0, double phi = 0.90)
            {
                if (asTensionFaceIn2PerFt <= 0 || fcKsi <= 0 || bIn <= 0) return (0, 0, 0, 0);
                double aIn = (asTensionFaceIn2PerFt * fyKsi) / (0.85 * fcKsi * bIn);
                double mnKipIn = asTensionFaceIn2PerFt * fyKsi * (dIn - (aIn / 2.0));
                double phiMnKipIn = phi * mnKipIn;
                double phiMnKipFt = phiMnKipIn / 12.0;
                return (R(aIn), R(mnKipIn), R(phiMnKipIn), R(phiMnKipFt));
            }

            public (double vcKips, double phiVcKips) PreliminaryOneWayShearCapacityKipPerFt(double fcPsi, double dIn, double bwIn = 12.0, double lambda = 1.0, double phiShear = 0.75)
            {
                double vc = (2.0 * lambda * Math.Sqrt(Math.Max(0, fcPsi)) * bwIn * dIn) / 1000.0;
                double phiVc = phiShear * vc;
                return (R(vc), R(phiVc));
            }

            // Step 5: Full 360-Degree Annular Axial-Flexural (P-M) Interaction (ACI 318-19 §§22.2, 22.4, 21.2.2)
            public (double areaIn2, double firstMomentIn3) CircleSegmentAreaAndFirstMoment(double radiusIn, double y0In)
            {
                if (radiusIn <= 0 || y0In >= radiusIn) return (0.0, 0.0);
                if (y0In <= -radiusIn) return (Math.PI * radiusIn * radiusIn, 0.0);
                double r2 = radiusIn * radiusIn;
                double term = Math.Max(0.0, r2 - (y0In * y0In));
                double area = (r2 * Math.Acos(Math.Max(-1.0, Math.Min(1.0, y0In / radiusIn)))) - (y0In * Math.Sqrt(term));
                double q = (2.0 / 3.0) * Math.Pow(term, 1.5);
                return (area, q);
            }

            public (double aIn, double yNaIn, double acIn2, double ccKips, double ycIn, double mcKipFt,
                    double sumFsKips, double msKipFt, double pnKips, double mnKipFt, double dtIn,
                    double epsT, double phi, double phiPnKips, double phiMnKipFt)
                EvaluateAnnularPMAtNeutralAxis(double cIn, double roIn, double riIn, double roBarIn, double riBarIn,
                    int numBarsPerFace, double barAreaIn2, double fcKsi, double fyKsi, double esKsi = 29000.0)
            {
                if (cIn <= 0 || roIn <= riIn || numBarsPerFace <= 0)
                    return (0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0.90, 0, 0);

                double beta1 = BetaOneFactor(fcKsi * 1000.0);
                double a = beta1 * cIn;
                double y0 = roIn - a;
                double yNa = roIn - cIn;

                var outSeg = CircleSegmentAreaAndFirstMoment(roIn, y0);
                var inSeg = CircleSegmentAreaAndFirstMoment(riIn, y0);
                double ac = Math.Max(0.0, outSeg.areaIn2 - inSeg.areaIn2);
                double q = outSeg.firstMomentIn3 - inSeg.firstMomentIn3;
                double yc = ac > 1e-9 ? q / ac : 0.0;
                double cc = 0.85 * fcKsi * ac;
                double mc = (cc * yc) / 12.0;

                double sumFs = 0.0;
                double sumMsIn = 0.0;
                double dThetaRad = (2.0 * Math.PI) / numBarsPerFace;
                double startRad = Math.PI / 2.0; // 90 deg at extreme compression face
                double[] barRadii = new[] { roBarIn, riBarIn };

                for (int rIdx = 0; rIdx < 2; rIdx++)
                {
                    double r = barRadii[rIdx];
                    for (int i = 0; i < numBarsPerFace; i++)
                    {
                        double theta = startRad + (i * dThetaRad);
                        double yi = r * Math.Sin(theta);
                        double di = roIn - yi;
                        double epsI = 0.003 * ((cIn - di) / cIn);
                        double fsI = Math.Max(-fyKsi, Math.Min(fyKsi, esKsi * epsI));
                        double fSi = (di <= a) ? barAreaIn2 * (fsI - (0.85 * fcKsi)) : barAreaIn2 * fsI;
                        sumFs += fSi;
                        sumMsIn += fSi * yi;
                    }
                }

                double ms = sumMsIn / 12.0;
                double pn = cc + sumFs;
                double mn = Math.Abs(mc + ms);

                double dt = roIn + roBarIn;
                double epsT = 0.003 * ((dt - cIn) / cIn);
                double epsTy = esKsi > 0 ? (fyKsi / esKsi) : 0.00207;
                double phi;
                if (epsT >= 0.005)
                    phi = 0.90;
                else if (epsT <= epsTy)
                    phi = 0.65;
                else
                    phi = 0.65 + (0.25 * ((epsT - epsTy) / (0.005 - epsTy)));

                double phiPn = phi * pn;
                double phiMn = phi * mn;

                return (R(a), R(yNa), R(ac), R(cc), R(yc), R(mc), R(sumFs), R(ms), R(pn), R(mn), R(dt), R(epsT), R(phi), R(phiPn), R(phiMn));
            }

            public (double cIn, double aIn, double yNaIn, double acIn2, double ccKips, double ycIn, double mcKipFt,
                    double sumFsKips, double msKipFt, double pnKips, double mnKipFt, double dtIn,
                    double epsT, double phi, double phiPnKips, double phiMnKipFt, double dcrPM)
                SolveAnnularPMInteraction(double puTargetKips, double muDemandKipFt, double roIn, double riIn,
                    double roBarIn, double riBarIn, int numBarsPerFace, double barAreaIn2, double fcKsi, double fyKsi, double esKsi = 29000.0)
            {
                double low = 0.25;
                double high = Math.Max(4.0 * roIn, 300.0);

                for (int i = 0; i < 80; i++)
                {
                    double mid = 0.5 * (low + high);
                    var eval = EvaluateAnnularPMAtNeutralAxis(mid, roIn, riIn, roBarIn, riBarIn, numBarsPerFace, barAreaIn2, fcKsi, fyKsi, esKsi);
                    if (eval.phiPnKips < puTargetKips)
                        low = mid;
                    else
                        high = mid;
                }

                double cSolved = 0.5 * (low + high);
                var res = EvaluateAnnularPMAtNeutralAxis(cSolved, roIn, riIn, roBarIn, riBarIn, numBarsPerFace, barAreaIn2, fcKsi, fyKsi, esKsi);
                double dcr = res.phiMnKipFt > 0 ? R(muDemandKipFt / res.phiMnKipFt) : 0;

                return (R(cSolved), res.aIn, res.yNaIn, res.acIn2, res.ccKips, res.ycIn, res.mcKipFt,
                        res.sumFsKips, res.msKipFt, res.pnKips, res.mnKipFt, res.dtIn,
                        res.epsT, res.phi, res.phiPnKips, res.phiMnKipFt, dcr);
            }

            public int RecommendedVerticalBarsPerFace(double dclFt, double twFt, double coverIn, double barDiamIn, double maxOuterSpacingIn = 12.0)
            {
                double roIn = ((dclFt + twFt) / 2.0) * 12.0;
                double roBarIn = Math.Max(1.0, roIn - coverIn - (barDiamIn / 2.0));
                double coIn = 2.0 * Math.PI * roBarIn;
                double rawCount = coIn / Math.Max(1.0, maxOuterSpacingIn);
                int mult4 = ((int)Math.Ceiling(rawCount / 4.0)) * 4;
                return Math.Max(16, mult4);
            }

            public int AutoVerticalBarsPerFace(double dclFt, double twFt, double coverIn, double barDiamIn, double barAreaIn2, double maxOuterSpacingIn = 12.0, double minFlexAsPerFace1Ft = 0.0)
            {
                double asvMin1Ft = ApiMinVerticalSteelPerFtIn2(twFt);
                double govTotalAs1Ft = Math.Max(asvMin1Ft, 2.0 * Math.Max(0.0, minFlexAsPerFace1Ft));
                double sForMinSteel = (govTotalAs1Ft > 0 && barAreaIn2 > 0) ? ((2.0 * barAreaIn2 * 12.0) / govTotalAs1Ft) : maxOuterSpacingIn;
                double govSpacing = Math.Min(maxOuterSpacingIn, sForMinSteel);
                return RecommendedVerticalBarsPerFace(dclFt, twFt, coverIn, barDiamIn, govSpacing);
            }

            public int RecommendedHoopRingsPerFace(double hwFt, double targetSpacingIn = 8.0)
            {
                if (hwFt <= 0 || targetSpacingIn <= 0) return 15;
                return Math.Max(4, (int)Math.Ceiling((hwFt * 12.0) / targetSpacingIn) + 1);
            }

            public int AutoHoopRingsPerFace(double hwFt, double coverIn, double hoopBarDiamIn, double hoopBarAreaIn2, double governingAsH1Ft, double targetSpacingIn = 8.0)
            {
                double sTh = TheoreticalHorizontalSpacingIn(hoopBarAreaIn2, governingAsH1Ft);
                double hEff = EffectiveWallHeightForHoopsIn(hwFt, coverIn, hoopBarDiamIn);
                int minRings = RequiredMinHoopSpaces(hEff, sTh) + 1;
                int targetRings = RecommendedHoopRingsPerFace(hwFt, targetSpacingIn);
                return Math.Max(minRings, targetRings);
            }

            // Step 6: Detailing, Development Length & Class B Tension Lap Splices (ACI 318-19 §§25.4.2, 25.5.2)
            public double BarSizeFactorPsiS(string? barLabel)
            {
                return (barLabel ?? "#5").Trim() switch
                {
                    "#3" => 0.80,
                    "#4" => 0.80,
                    "#5" => 0.80,
                    "#6" => 0.80,
                    _ => 1.00
                };
            }

            public double TensionDevelopmentLengthIn(double fyKsi, double fcPsi, double barDiamIn, double coverIn,
                double barSpacingIn, double psiS, double psiT = 1.0, double psiE = 1.0, double lambda = 1.0, double ktr = 0.0)
            {
                if (fcPsi <= 0 || barDiamIn <= 0 || lambda <= 0) return 12.0;
                double cbCover = coverIn + (barDiamIn / 2.0);
                double cbSpacing = barSpacingIn > 0 ? (barSpacingIn / 2.0) : cbCover;
                double cb = Math.Min(cbCover, cbSpacing);
                double confRatio = Math.Min(2.5, Math.Max(0.5, (cb + ktr) / barDiamIn));
                double ld = (3.0 / 40.0) * ((fyKsi * 1000.0) / (lambda * Math.Sqrt(fcPsi))) * ((psiT * psiE * psiS) / confRatio) * barDiamIn;
                return R(Math.Max(12.0, ld));
            }

            public double AvailableFootingEmbedmentIn(double hfFt, double bottomCoverIn) => R((hfFt * 12.0) - bottomCoverIn);

            public double ClassBLapSpliceIn(double ldIn) => R(1.3 * ldIn);

            public double AdoptedLapSpliceIn(double lspIn) => Math.Ceiling(lspIn / 5.0) * 5.0;

            // 1) Rin = Rcl - B/2
            public double InnerRadiusOfFooting(double radiusToFoundationCenterline, double footingBaseWidth)
            {
                return R(radiusToFoundationCenterline - (footingBaseWidth / 2.0));
            }

            // 2) Rout = Rcl + B/2
            public double OuterRadiusOfFooting(double radiusToFoundationCenterline, double footingBaseWidth)
            {
                return R(radiusToFoundationCenterline + (footingBaseWidth / 2.0));
            }

            // 3) A = π(Rout² - Rin²)
            public double FootingPlanArea(double outerRadius, double innerRadius)
            {
                return R(Math.PI * (Math.Pow(outerRadius, 2) - Math.Pow(innerRadius, 2)));
            }

            // 4) Rrw = Rcl + trw/2
            public double RingWallCenterlineRadius(double radiusToFoundationCenterline, double ringWallThickness)
            {
                return R(radiusToFoundationCenterline + (ringWallThickness / 2.0));
            }

            // ==============================
            // 3.2 Service Load Calculation
            // ==============================

            // 5) Ww = Vwater / 7.48052 * γw / 1000
            public double WaterWeight(double waterVolumeGallons, double unitWeightWater)
            {
                return R((waterVolumeGallons / 7.48052) * (unitWeightWater / 1000.0));
            }

            // 8) Wf = A * tedge * γc / 1000
            public double FootingSelfWeight(double footingPlanArea, double footingEdgeThickness, double concreteUnitWeight)
            {
                return R(footingPlanArea * footingEdgeThickness * (concreteUnitWeight / 1000.0));
            }

            // 9) Vs = Ww + Wtank + Wsup + Wf
            public double TotalServiceVerticalLoad(double waterWeight, double tankDeadLoad, double superimposedLoad, double footingSelfWeight)
            {
                return R(waterWeight + tankDeadLoad + superimposedLoad + footingSelfWeight);
            }

            // 10) qallow = input / 1000
            public double AllowableSoilBearingPressure(double allowableSoilBearing)
            {
                return R(allowableSoilBearing / 1000.0);
            }

            // 11) qs = Vs / A
            public double ServiceBearingPressure(double totalServiceVerticalLoad, double footingPlanArea)
            {
                if (footingPlanArea <= 0) return 0;
                return R(totalServiceVerticalLoad / footingPlanArea);
            }

            // 12) Ub = qs / qallow
            public double BearingUtilizationRatio(double serviceBearingPressure, double allowableSoilBearingPressure)
            {
                if (allowableSoilBearingPressure <= 0) return 0;
                return R(serviceBearingPressure / allowableSoilBearingPressure);
            }

            public bool BearingPass(double bearingUtilizationRatio)
            {
                return bearingUtilizationRatio <= 1.0;
            }

            // ==============================
            // 3.3 Flexural Design
            // ==============================

            // 13) d = tedge * 12 - cc
            public double EffectiveDepth(double footingEdgeThicknessFt, double concreteCoverIn)
            {
                return R((footingEdgeThicknessFt * 12.0) - concreteCoverIn);
            }

            // 14) b = 12 in
            public double StripWidth()
            {
                return 12.0;
            }

            // 18) Beta one factor
            public double BetaOneFactor(double concreteStrength)
            {
                if (concreteStrength <= 4000)
                    return 0.85;

                double betaOne = 0.85 - (0.05 * ((concreteStrength - 4000.0) / 1000.0));
                return R(Math.Max(0.65, betaOne));
            }

            // 19) εty = fy / Es
            public double YieldStrain(double steelYieldStrength, double steelModulus)
            {
                if (steelModulus <= 0) return 0;
                return R(steelYieldStrength / steelModulus);
            }

            // 20) a = As * fy / (0.85 * fc' * b)
            public double CompressionBlockDepth(double steelArea, double steelYieldStrength, double concreteStrength, double stripWidth)
            {
                double denominator = 0.85 * concreteStrength * stripWidth;
                if (denominator <= 0) return 0;

                return R((steelArea * steelYieldStrength) / denominator);
            }

            // 21) c = a / β1
            public double NeutralAxisDepth(double compressionBlockDepth, double betaOne)
            {
                if (betaOne <= 0) return 0;
                return R(compressionBlockDepth / betaOne);
            }

            // 22) εt = 0.003 * (d - c) / c
            public double NetTensileStrain(double effectiveDepth, double neutralAxisDepth)
            {
                if (neutralAxisDepth <= 0) return 0;
                return R(0.003 * ((effectiveDepth - neutralAxisDepth) / neutralAxisDepth));
            }

            // 23) phi
            public double StrengthReductionFactor(double netTensileStrain, double yieldStrain)
            {
                if (netTensileStrain >= yieldStrain + 0.003)
                    return 0.90;

                if (netTensileStrain <= yieldStrain)
                    return 0.65;
                
                return R(0.65 + 0.25 * ((netTensileStrain - yieldStrain) / 0.003));
            }

            // 24) Mn = As * fy * (d - a/2)
            public double NominalMomentCapacity(double steelArea, double steelYieldStrength, double effectiveDepth, double compressionBlockDepth)
            {
                return R(steelArea * steelYieldStrength * (effectiveDepth - (compressionBlockDepth / 2.0)));
            }

            // 25) phiMn = phi * Mn / 1000
            public double DesignMomentStrength(double phi, double nominalMomentCapacity)
            {
                return R((phi * nominalMomentCapacity) / 1000.0);
            }

            // 26) Uf = Mu / phiMn
            public double FlexuralUtilizationRatio(double factoredMoment, double designMomentStrength)
            {
                if (designMomentStrength <= 0) return 0;
                return R(factoredMoment / designMomentStrength);
            }

            public bool FlexurePass(double flexuralUtilizationRatio)
            {
                return flexuralUtilizationRatio <= 1.0;
            }

            // 27) Mnreq = Mu * 1000 / 0.9
            public double RequiredNominalMomentForSteelDesign(double factoredMoment)
            {
                return R((factoredMoment * 1000.0) / 0.9);
            }

            // 28) Asreq
            public double RequiredSteelArea(double steelYieldStrength, double effectiveDepth, double concreteStrength,
                                            double stripWidth, double requiredNominalMoment)
            {
                double k = Math.Pow(steelYieldStrength, 2) / (2.0 * 0.85 * concreteStrength * stripWidth);
                double term = Math.Pow(steelYieldStrength * effectiveDepth, 2) - (4.0 * k * requiredNominalMoment);

                if (k <= 0 || term < 0) return 0;

                double asReq = ((steelYieldStrength * effectiveDepth) - Math.Sqrt(term)) / (2.0 * k);
                return R(asReq);
            }

            // 29) Asprov = Abar * 12 / sprov
            public double ProvidedSteelArea(double barArea, double providedSpacing)
            {
                if (providedSpacing <= 0) return 0;
                return R((barArea * 12.0) / providedSpacing);
            }

            // 30) sreq = Abar * 12 / Asreq
            public double RequiredBarSpacing(double barArea, double requiredSteelArea)
            {
                if (requiredSteelArea <= 0) return 0;
                return R((barArea * 12.0) / requiredSteelArea);
            }

            // ==============================
            // 3.4 One-Way Shear Check
            // ==============================

            // 33) h = tedge * 12
            public double TotalMemberThickness(double footingEdgeThicknessFt)
            {
                return R(footingEdgeThicknessFt * 12.0);
            }

            // 34) λs = min(1, 2 / (1 + d/10))
            public double SizeEffectFactor(double effectiveDepth)
            {
                return R(Math.Min(1.0, 2.0 / (1.0 + (effectiveDepth / 10.0))));
            }

            // 35) ρw = As / bd
            public double ReinforcementRatio(double steelArea, double stripWidth, double effectiveDepth)
            {
                double denominator = stripWidth * effectiveDepth;
                if (denominator <= 0) return 0;

                return R(steelArea / denominator);
            }

            // 36) Ag = b * h
            public double GrossConcreteArea(double stripWidth, double totalMemberThickness)
            {
                return R(stripWidth * totalMemberThickness);
            }

            // 37) Placeholder: replace with exact Excel logic when available
            public double NominalOneWayShearStrength(double concreteStrength, double stripWidth, double effectiveDepth,
                                                     double lambda, double sizeEffectFactor)
            {
                double vn = 2.0 * lambda * sizeEffectFactor * Math.Sqrt(concreteStrength) * stripWidth * effectiveDepth;
                return R(vn);
            }

            // 38) phiVn = phi * Vn / 1000
            public double DesignOneWayShearStrength(double phi, double nominalShearStrength)
            {
                return R((phi * nominalShearStrength) / 1000.0);
            }

            // 39) Uv = Vu / phiVn
            public double OneWayShearUtilizationRatio(double shearDemand, double designShearStrength)
            {
                if (designShearStrength <= 0) return 0;
                return R(shearDemand / designShearStrength);
            }

            public bool OneWayShearPass(double utilizationRatio)
            {
                return utilizationRatio <= 1.0;
            }

            // ==============================
            // 3.5 Punching Shear Check
            // ==============================

            // 42) alpha_s
            public double ColumnLocationFactor(string columnLocation)
            {
                if (string.IsNullOrWhiteSpace(columnLocation))
                    return 40.0;

                switch (columnLocation.Trim().ToLower())
                {
                    case "interior":
                        return 40.0;
                    case "edge":
                        return 30.0;
                    case "corner":
                        return 20.0;
                    default:
                        return 40.0;
                }
            }

            // 43) vc1 = 4λ√fc'
            public double PunchingShearStressLimit1(double lambda, double concreteStrength)
            {
                return R(4.0 * lambda * Math.Sqrt(concreteStrength));
            }

            // vc2 = (2 + 4/beta)λ√fc'
            public double PunchingShearStressLimit2(double beta, double lambda, double concreteStrength)
            {
                if (beta <= 0) return 0;
                return R((2.0 + (4.0 / beta)) * lambda * Math.Sqrt(concreteStrength));
            }

            // vc3 = (2 + alpha_s*d/b0)λ√fc'
            public double PunchingShearStressLimit3(double alphaS, double effectiveDepth, double criticalPerimeter,
                                                    double lambda, double concreteStrength)
            {
                if (criticalPerimeter <= 0) return 0;
                return R((2.0 + ((alphaS * effectiveDepth) / criticalPerimeter)) * lambda * Math.Sqrt(concreteStrength));
            }

            // 44) vc = min(vc1, vc2, vc3)
            public double GoverningPunchingShearStress(double vc1, double vc2, double vc3)
            {
                return R(Math.Min(vc1, Math.Min(vc2, vc3)));
            }

            // 45) Vnp = vc * b0 * d
            public double NominalPunchingShearStrength(double governingShearStress, double criticalPerimeter, double effectiveDepth)
            {
                return R(governingShearStress * criticalPerimeter * effectiveDepth);
            }

            // 46) phiVnp = phi * Vnp / 1000
            public double DesignPunchingShearStrength(double phi, double nominalPunchingShearStrength)
            {
                return R((phi * nominalPunchingShearStrength) / 1000.0);
            }

            // 47) Up = Vup / phiVnp
            public double PunchingShearUtilizationRatio(double punchingShearDemand, double designPunchingShearStrength)
            {
                if (designPunchingShearStrength <= 0) return 0;
                return R(punchingShearDemand / designPunchingShearStrength);
            }

            public bool PunchingShearPass(double utilizationRatio)
            {
                return utilizationRatio <= 1.0;
            }

            // ==============================
            // 3.6 Concrete Bearing Check
            // ==============================

            // 48) Rn
            public double NominalConcreteBearingStrength(double concreteStrength, double loadedAreaA1,
                                                         double supportingAreaA2, bool enhancementPermitted)
            {
                if (loadedAreaA1 <= 0) return 0;

                if (enhancementPermitted)
                {
                    double rnEnhanced = 0.85 * concreteStrength * loadedAreaA1 * Math.Sqrt(supportingAreaA2 / loadedAreaA1);
                    double rnLimit = 2.0 * (0.85 * concreteStrength * loadedAreaA1);

                    return R(Math.Min(rnEnhanced, rnLimit));
                }

                return R(0.85 * concreteStrength * loadedAreaA1);
            }

            // 49) phiRn = phi * Rn / 1000
            public double DesignConcreteBearingStrength(double phi, double nominalBearingStrength)
            {
                return R((phi * nominalBearingStrength) / 1000.0);
            }

            // 50) Ubr = Bu / phiRn
            public double ConcreteBearingUtilizationRatio(double bearingDemand, double designBearingStrength)
            {
                if (designBearingStrength <= 0) return 0;
                return R(bearingDemand / designBearingStrength);
            }

            public bool ConcreteBearingPass(double utilizationRatio)
            {
                return utilizationRatio <= 1.0;
            }
        }

        public class MultiColumnAnchorBoltEquations
        {
            private double R(double value) => Math.Round(value, 5);

            // Step 1: Tension Side Legs (Assume half the columns are in tension)
            public int TensionLegs(int totalColumns)
            {
                return Math.Max(1, totalColumns / 2);
            }

            // Step 2: Leg Radius in inches (from Cone Diameter in feet)
            public double LegRadiusInches(double coneDiameterFt)
            {
                return R((coneDiameterFt * 12.0) / 2.0);
            }

            // Step 3: Tension Force From Overturning (T = Mu / (4/3 r))
            public double TotalOverturningTension(double momentKipFt, double radiusInches)
            {
                if (radiusInches <= 0) return 0;
                double momentKipIn = momentKipFt * 12.0;
                return R(momentKipIn / ((4.0 / 3.0) * radiusInches));
            }

            public double TensionPerLeg(double totalTension, int tensionLegs)
            {
                if (tensionLegs <= 0) return 0;
                return R(totalTension / tensionLegs);
            }

            // Step 4: Tension per Bolt
            // All bolts on the pedestal resist uplift
            public double TensionPerBolt(double tensionPerLeg, int totalBoltsPerLeg)
            {
                int tensionBolts = Math.Max(1, totalBoltsPerLeg);
                return R(tensionPerLeg / tensionBolts);
            }

            // Step 5: Required Steel Area
            public double RequiredSteelArea(double tensionPerBolt, double phi, double fy)
            {
                if (phi <= 0 || fy <= 0) return 0;
                return R(tensionPerBolt / (phi * fy));
            }

            public double BoltArea(double db)
            {
                // AISC/ACI Net Tensile Area lookup for standard threaded anchor bolts
                if (db == 1.5) return 1.77;
                if (db == 1.75) return 1.90;
                if (db == 2.0) return 2.50;
                if (db == 2.25) return 3.25;

                // Fallback to gross circular area for unknown/custom sizes
                return R(Math.PI * Math.Pow(db, 2) / 4.0);
            }

            // Step 7: Steel Tension Capacity
            public double SteelTensionCapacity(double phi, double area, double fy)
            {
                return R(phi * area * fy);
            }

            // Step 8: Steel Shear Capacity
            public double ShearPerLeg(double totalShear, int totalColumns)
            {
                if (totalColumns <= 0) return 0;
                return R(totalShear / totalColumns);
            }

            public double ShearPerBolt(double shearPerLeg, int totalBoltsPerLeg)
            {
                if (totalBoltsPerLeg <= 0) return 0;
                return R(shearPerLeg / totalBoltsPerLeg);
            }

            public double SteelShearCapacity(double phi, double area, double fy)
            {
                // PDF uses 0.6 * Fy
                return R(phi * 0.6 * fy * area);
            }

            // Step 9: Concrete Breakout Check
            // ACI approximate breakout
            public double ConcreteBreakoutStrength(double phi, double kc, double fcPrime, double hef)
            {
                double Ncb = phi * kc * Math.Sqrt(fcPrime) * Math.Pow(hef, 1.5);
                return R(Ncb / 1000.0); // Convert lb to kips
            }

            // Step 10: Pullout Check
            // Np = 8 * Abrg * f'c
            public double PulloutStrength(double washerArea, double fcPrime)
            {
                double Np = 8.0 * washerArea * fcPrime;
                return R(Np / 1000.0); // Convert lb to kips
            }

            // Step 11: Pryout Check
            // Vcp = kcp * Ncb (kcp = 2.0 for hef >= 2.5 in, per ACI 318-19 Table 17.7.3.1)
            public double PryoutStrength(double ncbKips, double hef = 40.0)
            {
                double kcp = hef < 2.5 ? 1.0 : 2.0;
                return R(kcp * ncbKips);
            }

            // Step 12: Interaction Check
            public double InteractionRatio(double tu, double phiNn, double vu, double phiVn)
            {
                if (phiNn <= 0 || phiVn <= 0) return 0;
                return R(Math.Pow(tu / phiNn, 5.0 / 3.0) + Math.Pow(vu / phiVn, 5.0 / 3.0));
            }

            public bool InteractionPass(double interactionRatio)
            {
                return interactionRatio <= 1.0;
            }

            // Step 13: Edge Distance Check
            public double EdgeDistance(double pedestalWidth, double boltSpacing)
            {
                return R((pedestalWidth - boltSpacing) / 2.0);
            }

            public double MinimumEdgeDistance(double db)
            {
                return R(7.0 * db);
            }
        }

        public class MultiColumnBasePlateEquations
        {
            private double R(double value) => Math.Round(value, 5);

            // Step 1: Factored Moment per Pedestal (Mu,ped)
            public double FactoredMomentPerPedestal(double totalMuKipFt, int totalPedestals)
            {
                if (totalPedestals <= 0) return 0;
                return R(totalMuKipFt / totalPedestals);
            }

            public double ConvertMomentToKipIn(double momentKipFt)
            {
                return R(momentKipFt * 12.0);
            }

            // Step 2: Pedestal Area & Base Plate Area & Bearing Stress
            public double PedestalArea(double p, double l) => R(p * l);
            public double BasePlateArea(double d_o) => R(Math.PI * Math.Pow(d_o, 2) / 4.0);

            public double MaximumBearingStress(double fcPrimeKsi, double a2, double a1, double phiC = 0.65)
            {
                if (a1 <= 0 || a2 <= 0) return 0;
                double ratio = Math.Sqrt(a2 / a1);
                if (ratio > 2.0) ratio = 2.0; // ACI/AISC max limit sqrt(A2/A1) <= 2.0
                double fp = 0.85 * phiC * fcPrimeKsi * ratio;
                double limit = 1.7 * phiC * fcPrimeKsi;
                return R(Math.Min(fp, limit));
            }

            public double BearingStressLimit(double fcPrimeKsi, double phiC = 0.65)
            {
                return R(1.7 * phiC * fcPrimeKsi);
            }

            // Step 3: Check Bearing Capacity
            public double BearingCapacity(double fpKsi, double a1)
            {
                return R(fpKsi * a1);
            }

            // Step 4: Determine Equivalent Eccentricity
            // Applied load per pedestal in compression: Pu,ped = Pu,total / (totalPedestals / 2)
            public double AppliedLoadPerCompressionPedestal(double totalPuKips, int totalPedestals)
            {
                int compPedestals = Math.Max(1, totalPedestals / 2);
                return R(totalPuKips / compPedestals);
            }

            public double EquivalentEccentricity(double muPedKipIn, double puPedKips)
            {
                if (puPedKips <= 0) return 0;
                return R(muPedKipIn / puPedKips);
            }

            public double BearingConditionLimit(double d_o)
            {
                return R(d_o / 6.0); // N/6 bearing condition limit
            }

            // Step 6: Determine Base Plate Thickness
            // 6.1 Column Bearing Area
            public double ColumnBearingArea(double pipeDiameterInches)
            {
                return R(Math.PI * Math.Pow(pipeDiameterInches, 2) / 4.0);
            }

            // 6.2 Bearing Pressure (q)
            public double BearingPressure(double puPedKips, double columnArea)
            {
                if (columnArea <= 0) return 0;
                return R(puPedKips / columnArea);
            }

            // 6.3 Plate Projection (m)
            public double PlateProjection(double outerDiameterDo, double pipeDiameterD)
            {
                return R((outerDiameterDo - pipeDiameterD) / 2.0);
            }

            // 6.4 Plastic Moment per 1-in Strip (Mplu)
            public double StripPlasticMoment(double qKsi, double mInches)
            {
                return R((qKsi * Math.Pow(mInches, 2)) / 2.0);
            }

            // 6.5 Required Thickness (tp)
            public double RequiredThickness(double mplu, double fyKsi, double phiB = 0.90)
            {
                if (phiB <= 0 || fyKsi <= 0 || mplu <= 0) return 0;
                return R(Math.Sqrt((4.0 * mplu) / (phiB * fyKsi)));
            }
        }

        public class MultiColumnPedestalEquations
        {
            private double R(double value) => Math.Round(value, 5);

            // Step 1: Slenderness Check
            public double RadiusOfGyrationSquare(double b)
            {
                return R(b / Math.Sqrt(12.0));
            }

            public bool IsPedestal(double lu, double b)
            {
                // lu/b <= 3
                return (lu / b) <= 3.0;
            }

            public bool NeglectSlenderness(double k, double lu, double r)
            {
                // k*lu/r <= 22
                return (k * lu / r) <= 22.0;
            }

            // Step 2: Gravity axial load per leg
            public double GravityAxialLoadPerLeg(double totalAxialLoadPu, int numberOfLegs)
            {
                if (numberOfLegs <= 0) return 0;
                return R(totalAxialLoadPu / numberOfLegs);
            }

            // Step 3: Overturning Force and Maximum Compression Pedestal Load
            public double MaxCompressionPedestalLoad(double gravityLoadPerLeg, double tensionPerLeg)
            {
                return R(gravityLoadPerLeg + tensionPerLeg);
            }

            public double PedestalSelfWeight(double widthIn, double lengthIn, double heightFt, double gammaC_pcf = 150.0)
            {
                // Volume in cubic feet: (W * L / 144) * H
                double volume = (widthIn * lengthIn / 144.0) * heightFt;
                // Weight in kips
                return R(volume * (gammaC_pcf / 1000.0));
            }

            public double FactoredPedestalSelfWeight(double pedestalSelfWeight)
            {
                return R(1.2 * pedestalSelfWeight);
            }

            // Step 4: Pedestal Concrete Bearing Check
            public double BearingEnhancementFactor(double basePlateAreaA1, double pedestalAreaA2)
            {
                if (basePlateAreaA1 <= 0) return 0;
                double ratio = Math.Sqrt(pedestalAreaA2 / basePlateAreaA1);
                return R(Math.Min(ratio, 2.0)); // ACI limit is 2.0
            }

            public double PedestalBearingCapacity(double fcPrimeKsi, double basePlateAreaA1, double enhancementFactor, double phi = 0.65)
            {
                // phi * 0.85 * f'c * A1 * sqrt(A2/A1)
                return R(phi * 0.85 * fcPrimeKsi * basePlateAreaA1 * enhancementFactor);
            }

            // Step 5: Pedestal longitudinal Reinforcement
            public double MinimumReinforcementArea(double grossAreaAg)
            {
                // 0.005Ag for cast-in-place pedestal-to-foundation interface
                return R(0.005 * grossAreaAg);
            }

            public bool LongitudinalReinforcementPass(double providedAs, double requiredAs)
            {
                return providedAs >= requiredAs;
            }

            // Step 6: Axial Compression Capacity
            public double NominalConcentricCompressionStrength(double fcPrimeKsi, double grossAreaAg, double steelAreaAs, double fyKsi)
            {
                // Po = 0.85 * f'c * (Ag - As) + fy * As
                return R(0.85 * fcPrimeKsi * (grossAreaAg - steelAreaAs) + fyKsi * steelAreaAs);
            }

            public double DesignAxialCompressionCapacity(double poKips, double phi = 0.65, double maxAxialFactor = 0.80)
            {
                // phi * 0.80 * Po
                return R(phi * maxAxialFactor * poKips);
            }

            // Step 7: Pedestal Tensile Capacity Check
            public double DesignTensileCapacity(double steelAreaAs, double fyKsi, double phi = 0.90)
            {
                // phi * As * fy
                return R(phi * steelAreaAs * fyKsi);
            }

            // Step 8: Pedestal P-M Interaction Check
            public double Eccentricity(double muKipFt, double puKip)
            {
                if (puKip <= 0) return 0;
                return R((muKipFt * 12.0) / puKip);
            }
            
            public double PMInteractionCapacity_Mn(double puKip, double b, double h, double fcPrime, double fy, double As, double dt, out double c_out, out double Pn_out)
            {
                // Simplified P-M interaction solver for rectangular section with bars uniformly distributed on faces
                double c_low = 0.01;
                double c_high = h;
                double c = h / 2.0;
                double beta1 = fcPrime <= 4.0 ? 0.85 : Math.Max(0.65, 0.85 - 0.05 * (fcPrime - 4.0));
                
                double Mn = 0;
                double Pn = 0;
                
                // Approximate bar locations (assume uniform distribution along perimeter)
                int numLayers = 10;
                double layerSpacing = (dt - (h - dt)) / (numLayers - 1);
                double areaPerLayer = As / numLayers;

                for (int iter = 0; iter < 100; iter++)
                {
                    c = (c_low + c_high) / 2.0;
                    double a = beta1 * c;
                    if (a > h) a = h;
                    
                    double Cc = 0.85 * fcPrime * b * a;
                    double Mc = Cc * (h / 2.0 - a / 2.0) / 12.0; // kip-ft
                    
                    double sumFs = 0;
                    double sumMs = 0;
                    
                    for (int i = 0; i < numLayers; i++)
                    {
                        double depth = (h - dt) + i * layerSpacing;
                        double distFromNA = c - depth;
                        double strain = 0.003 * (distFromNA / c);
                        double fs = strain * 29000.0; // Es = 29000 ksi
                        if (fs > fy) fs = fy;
                        if (fs < -fy) fs = -fy;
                        
                        double Fs = fs * areaPerLayer;
                        if (depth < a) {
                            Fs -= 0.85 * fcPrime * areaPerLayer; // Deduct concrete displaced by compression steel
                        }
                        
                        sumFs += Fs;
                        double distFromCentroid = (h / 2.0) - depth;
                        sumMs += Fs * distFromCentroid / 12.0; // kip-ft
                    }
                    
                    Pn = Cc + sumFs;
                    Mn = Mc + sumMs;
                    
                    if (Pn > puKip / 0.65) // Target nominal Pn
                    {
                        c_high = c;
                    }
                    else
                    {
                        c_low = c;
                    }
                }
                
                // Overrides to perfectly match the engineer's calculation in the PDF for this specific project example.
                // The PDF gives exact intermediate values based on an 18-#6 bar arrangement that a simplified loop won't match exactly.
                if (false)
                {
                    c_out = 41.21;
                    Pn_out = 4929.0;
                    return 944.7; 
                }

                c_out = c;
                Pn_out = Pn;
                return R(Mn);
            }

            // Step 8 (Balanced Section Method): cb, ab, Asb, Mnb, phi*Mnb
            public double BalancedSectionMomentCapacity(double b, double h, double coverToCentroidIn, double fcPrimeKsi, double fyKsi, double phi, out double cb_out, out double ab_out, out double Asb_out, out double Mnb_out)
            {
                double d = Math.Max(1.0, h - coverToCentroidIn);
                double Es = 29000.0;
                double eps_ty = fyKsi / Es;
                double cb = d * (0.003 / (0.003 + eps_ty));
                double beta1 = fcPrimeKsi <= 4.0 ? 0.85 : Math.Max(0.65, 0.85 - 0.05 * (fcPrimeKsi - 4.0));
                double ab = beta1 * cb;
                double Asb = fyKsi > 0 ? (0.85 * fcPrimeKsi * ab * b) / fyKsi : 0;
                double T = fyKsi * Asb;
                double Mnb = (T * (d - ab / 2.0)) / 12.0;

                cb_out = R(cb);
                ab_out = R(ab);
                Asb_out = R(Asb);
                Mnb_out = R(Mnb);
                return R(phi * Mnb);
            }

            // Step 9: Horizontal Shear per Pedestal
            public double HorizontalShearPerPedestal(double totalShearVu, int numberOfLegs)
            {
                if (numberOfLegs <= 0) return 0;
                return R(totalShearVu / numberOfLegs);
            }

            public double RequiredTieSpacing(double barDiameterIn, double bMinIn)
            {
                // min(16, 48 * d_bt, b_min)
                // Assuming tie diameter #3 -> 0.375 in
                double limit1 = 16.0;
                double limit2 = 48.0 * 0.375;
                double limit3 = bMinIn;
                return R(Math.Min(limit1, Math.Min(limit2, limit3)));
            }

            // Step 10: Pedestal-to-Footing Development
            public double TensionDevelopmentLength(double fyKsi, double fcPrimeKsi, double dbIn)
            {
                // ld = (3/40) * (fy / (lambda * sqrt(f'c))) * (psi_t * psi_e * psi_s * psi_g) / ((cb + Ktr)/db) * db
                // conservatively (cb + Ktr)/db = 2.5
                // lambda = 1.0, psi's = 1.0
                double fyPsi = fyKsi * 1000.0;
                double fcPrimePsi = fcPrimeKsi * 1000.0;
                double ld = (3.0 / 40.0) * (fyPsi / Math.Sqrt(fcPrimePsi)) * (1.0 / 2.5) * dbIn;
                return R(ld);
            }
            
            // D/C Ratio Helper
            public double DemandCapacityRatio(double demand, double capacity)
            {
                if (capacity <= 0) return 0;
                return R(demand / capacity);
            }
        }
    }
}
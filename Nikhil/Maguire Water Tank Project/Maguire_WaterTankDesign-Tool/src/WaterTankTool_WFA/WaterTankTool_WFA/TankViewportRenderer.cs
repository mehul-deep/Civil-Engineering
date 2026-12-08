using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using WaterTankTool_WFA.Entity;

namespace WaterTankTool_WFA
{
    internal enum ViewportDiagramMode
    {
        TankElevation = 0,
        FoundationPlan = 1,
        FoundationSection = 2,
        LoadAndDcrCharts = 3
    }

    internal sealed class DcrChartBar
    {
        public string Label { get; set; } = "";
        public double Ratio { get; set; }        // e.g. 0.23 for 23%
        public string Detail { get; set; } = "";
        public bool IsWarningOnly { get; set; } = false;
    }

    /// <summary>
    /// Cached snapshot of the tank model, loads, foundation geometry, and DCR summary so the
    /// 60fps viewport renderer NEVER hits SQLite during Paint frames.
    /// </summary>
    internal sealed class TankViewportSnapshot
    {
        public TankType TankType { get; set; }
        public int NumColumns { get; set; } = 4;
        public string Capacity { get; set; } = "";
        public string TotalWeight { get; set; } = "";
        public string ProjectedArea { get; set; } = "";
        public string MaterialName { get; set; } = "None";
        public List<SegmentProperties> Segments { get; set; } = new List<SegmentProperties>();

        // Applied load flags & values
        public bool HasWind { get; set; }
        public double WindShearKips { get; set; }
        public double WindMomentKipFt { get; set; }
        public bool HasSeismic { get; set; }
        public double SeismicShearKips { get; set; }
        public bool HasSnow { get; set; }
        public bool HasLive { get; set; }
        public double GoverningPu { get; set; }
        public double GoverningMu { get; set; }
        public double GoverningVu { get; set; }

        // Anchor Bolt & Base Plate preview dimensions
        public double DconeFt { get; set; } = 21.0;
        public int NumBolts { get; set; } = 20;
        public double BoltDiamIn { get; set; } = 1.5;
        public double BoltCircleRadiusFt { get; set; } = 10.75;
        public double BoltEmbedHefIn { get; set; } = 30.0;
        public double BasePlateThickIn { get; set; } = 1.5;

        // Single-Column Ring Wall & Footing preview dimensions
        public double RingWallHwFt { get; set; } = 9.0;
        public double RingWallTwIn { get; set; } = 24.0;
        public double RingWallCoverIn { get; set; } = 3.0;
        public string RingWallVertBar { get; set; } = "#5";
        public string RingWallHoopBar { get; set; } = "#5";
        public double FootingBfFt { get; set; } = 6.5;
        public double FootingHfFt { get; set; } = 3.0;
        public string FootingBarLabel { get; set; } = "#7";
        public double ScQuMinKsf { get; set; } = 2.81;
        public double ScQuMaxKsf { get; set; } = 5.89;

        // Multi-Column Pedestal & Footing preview dimensions
        public double MultiPedBIn { get; set; } = 39.0;
        public double MultiPedLIn { get; set; } = 39.0;
        public double MultiPedHpFt { get; set; } = 5.5;
        public double MultiFootBFt { get; set; } = 13.5;
        public double MultiFootLFt { get; set; } = 13.5;
        public double MultiFootHIn { get; set; } = 30.0;
        public double MultiSoilQuKsf { get; set; } = 2.40;
        public double MultiSoilQallowKsf { get; set; } = 3.00;

        // Live DCR bars for Load & Design Overview view
        public List<DcrChartBar> DcrBars { get; set; } = new List<DcrChartBar>();
    }

    internal sealed class SegmentHitRegion
    {
        public SegmentProperties? Segment { get; set; }
        public string? CustomTitle { get; set; }
        public string? CustomDetail { get; set; }
        public RectangleF ShapeBounds { get; set; }
        public RectangleF LabelBounds { get; set; }
        public int HighlightKey { get; set; } = -1;
    }

    /// <summary>
    /// Fast, crisp, shaded vector engineering renderer supporting 4 interactive views:
    /// 1) Tank Elevation, 2) Foundation Plan, 3) Foundation Section, 4) Load & Design Overview.
    /// </summary>
    internal static class TankViewportRenderer
    {
        public static List<SegmentHitRegion> Render(
            Graphics g,
            Rectangle viewport,
            TankViewportSnapshot model,
            ViewportDiagramMode mode,
            float zoomFactor,
            PointF panOffset,
            bool showCallouts,
            bool showLoadVectors,
            int hoveredKey,
            bool drawBackgroundGrid = true)
        {
            var hits = new List<SegmentHitRegion>();
            if (viewport.Width <= 10 || viewport.Height <= 10) return hits;

            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            if (drawBackgroundGrid)
            {
                g.Clear(Color.FromArgb(247, 250, 253));
                DrawEngineeringGrid(g, viewport, panOffset);
            }
            else
            {
                g.Clear(Color.White);
            }

            switch (mode)
            {
                case ViewportDiagramMode.FoundationPlan:
                    RenderFoundationPlan(g, viewport, model, zoomFactor, panOffset, hoveredKey, hits);
                    break;
                case ViewportDiagramMode.FoundationSection:
                    RenderFoundationSection(g, viewport, model, zoomFactor, panOffset, showLoadVectors);
                    break;
                case ViewportDiagramMode.LoadAndDcrCharts:
                    RenderLoadAndDcrDashboard(g, viewport, model, zoomFactor, panOffset);
                    break;
                case ViewportDiagramMode.TankElevation:
                default:
                    RenderTankElevation(g, viewport, model, zoomFactor, panOffset, showCallouts, showLoadVectors, hoveredKey, drawBackgroundGrid, hits);
                    break;
            }

            return hits;
        }

        // =========================================================================
        // VIEW 1: SHADED 3D-STYLE TANK ELEVATION
        // =========================================================================
        private static void RenderTankElevation(
            Graphics g,
            Rectangle viewport,
            TankViewportSnapshot model,
            float zoomFactor,
            PointF panOffset,
            bool showCallouts,
            bool showLoadVectors,
            int hoveredSegmentIndex,
            bool drawBackgroundGrid,
            List<SegmentHitRegion> hits)
        {
            if (model.Segments == null || model.Segments.Count == 0)
            {
                DrawEmptyViewportGuide(g, viewport);
                return;
            }

            var ordered = model.Segments.OrderBy(s => s.HeightInitial).ToList();
            double totalHeightFt = Math.Max(20.0, ordered.Max(s => s.HeightFinal));
            double maxDiamFt = ordered.Max(s => Math.Max(s.Diameter, Math.Max(s.DiameterInitial ?? 0, s.DiameterFinal ?? 0)));
            if (maxDiamFt < 10.0) maxDiamFt = 30.0;

            float basePixelsPerFt = (float)(Math.Min(430.0 / totalHeightFt, 260.0 / maxDiamFt));
            float pxPerFt = basePixelsPerFt * zoomFactor;

            float centerX = viewport.Width * 0.5f + panOffset.X;
            float tankPxH = (float)(totalHeightFt * pxPerFt);
            float foundationPxH = Math.Max(34f, Math.Min(72f, 44f * zoomFactor));
            float totalDrawingH = tankPxH + foundationPxH;

            float gradeY = (viewport.Height + totalDrawingH) * 0.5f - foundationPxH + panOffset.Y;
            float topY = gradeY - tankPxH;
            float maxHalfW = (float)(maxDiamFt * 0.5 * pxPerFt);

            DrawGradeAndSoil(g, centerX, gradeY, maxHalfW, foundationPxH, zoomFactor);

            if (model.TankType == TankType.SingleColumn)
            {
                var baseSeg = ordered.FirstOrDefault(s => s.SegmentType == "Base") ?? ordered.First();
                double baseDiamFt = Math.Max(baseSeg.Diameter, Math.Max(baseSeg.DiameterInitial ?? 0, baseSeg.DiameterFinal ?? 0));
                if (baseDiamFt <= 0) baseDiamFt = 21.0;
                DrawSingleColumnFoundation(g, centerX, gradeY, (float)(baseDiamFt * pxPerFt), foundationPxH, model, zoomFactor);
            }
            else
            {
                var tankSeg = ordered.FirstOrDefault(s => s.SegmentType == "Tanks");
                float spanW = Math.Max(maxHalfW * 1.45f, 110f * zoomFactor);
                if (tankSeg != null && tankSeg.Diameter > 0)
                    spanW = (float)(tankSeg.Diameter * 0.88 * pxPerFt);
                DrawMultiColumnFoundation(g, centerX, gradeY, spanW, foundationPxH, model, zoomFactor);
            }

            var segRects = new List<(SegmentProperties seg, RectangleF bounds, int index)>();
            if (model.TankType == TankType.MultiColumn)
                DrawMultiColumnSuperstructure(g, ordered, centerX, gradeY, pxPerFt, model, hoveredSegmentIndex, segRects);
            else
                DrawSingleColumnSuperstructure(g, ordered, centerX, gradeY, pxPerFt, model, hoveredSegmentIndex, segRects);

            float dimX = centerX - maxHalfW - Math.Max(46f, 52f * zoomFactor);
            DrawOverallHeightDimension(g, dimX, topY, gradeY, totalHeightFt);

            if (showLoadVectors)
                DrawLoadVectors(g, centerX, topY, gradeY, maxHalfW, dimX, model, zoomFactor);

            float calloutAnchorX = centerX + maxHalfW + Math.Max(22f, 26f * zoomFactor);
            if (showCallouts)
            {
                DrawSegmentCallouts(g, segRects, calloutAnchorX, topY, gradeY, hoveredSegmentIndex, hits);
            }
            else
            {
                foreach (var item in segRects)
                {
                    hits.Add(new SegmentHitRegion
                    {
                        Segment = item.seg,
                        ShapeBounds = item.bounds,
                        LabelBounds = RectangleF.Empty,
                        HighlightKey = item.index
                    });
                }
            }

            if (drawBackgroundGrid)
                DrawColorLegend(g, viewport);
        }

        // =========================================================================
        // VIEW 2: LIVE INTERACTIVE FOUNDATION PLAN (TOP-DOWN)
        // =========================================================================
        private static void RenderFoundationPlan(
            Graphics g,
            Rectangle viewport,
            TankViewportSnapshot model,
            float zoomFactor,
            PointF panOffset,
            int hoveredKey,
            List<SegmentHitRegion> hits)
        {
            float cx = viewport.Width * 0.5f + panOffset.X;
            float cy = viewport.Height * 0.52f + panOffset.Y;

            // Title badge
            DrawViewTitleBanner(g, viewport,
                model.TankType == TankType.SingleColumn
                    ? "FOUNDATION PLAN VIEW — ANNULAR RING WALL, FOOTING & ANCHOR BOLTS"
                    : $"FOUNDATION PLAN VIEW — {model.NumColumns}-LEG PEDESTALS & SPREAD FOOTINGS",
                "Hover or click any anchor bolt / leg to inspect coordinates");

            if (model.TankType == TankType.SingleColumn)
            {
                double dCl = model.DconeFt > 0 ? model.DconeFt : 21.0;
                double twFt = (model.RingWallTwIn > 0 ? model.RingWallTwIn : 24.0) / 12.0;
                double bfFt = model.FootingBfFt > 0 ? model.FootingBfFt : 6.5;

                double rCl = dCl / 2.0;
                double rFi = Math.Max(1.0, rCl - bfFt / 2.0);
                double rFo = rCl + bfFt / 2.0;
                double rI = Math.Max(1.0, rCl - twFt / 2.0);
                double rO = rCl + twFt / 2.0;
                double rBolt = model.BoltCircleRadiusFt > 0 ? model.BoltCircleRadiusFt : (rCl + 0.25);

                float pxPerFt = (float)(195.0 / Math.Max(rFo, 10.0)) * zoomFactor;

                // Subtle X/Y engineering axes
                float axisExt = (float)(rFo * pxPerFt) + 46f;
                using (var axisPen = new Pen(Color.FromArgb(148, 163, 184), 1f) { DashStyle = DashStyle.DashDot })
                {
                    g.DrawLine(axisPen, cx - axisExt, cy, cx + axisExt, cy);
                    g.DrawLine(axisPen, cx, cy - axisExt, cx, cy + axisExt);
                }

                // 1. Annular Footing outer-to-inner ring
                DrawAnnulus(g, cx, cy, (float)(rFo * pxPerFt), (float)(rFi * pxPerFt),
                    Color.FromArgb(224, 232, 242), Color.FromArgb(100, 116, 139), 1.6f, hatched: true);

                // 2. Annular Ring Wall outer-to-inner ring
                DrawAnnulus(g, cx, cy, (float)(rO * pxPerFt), (float)(rI * pxPerFt),
                    Color.FromArgb(176, 194, 214), Color.FromArgb(51, 65, 85), 1.8f, hatched: false);

                // 3. Tank Shell / Centerline dashed circle (D_CL)
                float rClPx = (float)(rCl * pxPerFt);
                using (var clPen = new Pen(Color.FromArgb(27, 94, 138), 1.8f) { DashStyle = DashStyle.Dash })
                    g.DrawEllipse(clPen, cx - rClPx, cy - rClPx, rClPx * 2f, rClPx * 2f);

                // 4. Interactive Anchor Bolts arranged around bolt circle
                int nb = Math.Max(4, model.NumBolts);
                float rBoltPx = (float)(rBolt * pxPerFt);
                float boltDotR = Math.Max(4.2f, Math.Min(7.5f, 5.2f * zoomFactor));

                for (int i = 0; i < nb; i++)
                {
                    double deg = i * (360.0 / nb);
                    double rad = deg * Math.PI / 180.0;
                    float bx = cx + (float)(rBoltPx * Math.Cos(rad));
                    float by = cy - (float)(rBoltPx * Math.Sin(rad));
                    RectangleF bRect = new RectangleF(bx - boltDotR - 2f, by - boltDotR - 2f, (boltDotR + 2f) * 2f, (boltDotR + 2f) * 2f);
                    bool isHov = (hoveredKey == i);

                    using var fill = new SolidBrush(isHov ? Color.FromArgb(220, 38, 38) : Color.FromArgb(2, 132, 199));
                    using var ring = new Pen(isHov ? Color.FromArgb(127, 29, 29) : Color.White, isHov ? 2f : 1.3f);
                    float drawR = isHov ? boltDotR * 1.4f : boltDotR;
                    g.FillEllipse(fill, bx - drawR, by - drawR, drawR * 2f, drawR * 2f);
                    g.DrawEllipse(ring, bx - drawR, by - drawR, drawR * 2f, drawR * 2f);

                    double xFt = rBolt * Math.Cos(rad);
                    double yFt = rBolt * Math.Sin(rad);
                    hits.Add(new SegmentHitRegion
                    {
                        HighlightKey = i,
                        ShapeBounds = bRect,
                        CustomTitle = $"Anchor Bolt #{i + 1} of {nb}",
                        CustomDetail = $"Angle θ: {deg:F2}°\nX Coordinate: {xFt:F3} ft\nY Coordinate: {yFt:F3} ft\nBolt Circle Radius Rb: {rBolt:F2} ft\nDiameter: Ø{model.BoltDiamIn:0.###} in | Embedment hef: {model.BoltEmbedHefIn:0.#} in"
                    });

                    if (isHov)
                    {
                        DrawFloatingTooltip(g, $"Bolt #{i + 1}  ({deg:F1}°  |  X={xFt:F2}', Y={yFt:F2}')", bx + 12f, by - 14f);
                    }
                }

                // 5. Center Dimension Callouts
                using var cFont = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold);
                using var subFont = new Font("Segoe UI", 8.5F, FontStyle.Regular);
                using var cBrush = new SolidBrush(Color.FromArgb(22, 43, 68));
                using var sBrush = new SolidBrush(Color.FromArgb(71, 85, 105));
                using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

                g.DrawString($"D_CL = {dCl:0.##} ft", cFont, cBrush, cx, cy - 22f, sf);
                g.DrawString($"Ring Wall: Do = {2 * rO:0.##}' / Di = {2 * rI:0.##}' (tw = {model.RingWallTwIn:0.#}\")", subFont, sBrush, cx, cy, sf);
                g.DrawString($"Footing: Rfo = {rFo:0.##}' / Rfi = {rFi:0.##}' (Bf = {bfFt:0.##}')", subFont, sBrush, cx, cy + 18f, sf);
                g.DrawString($"Anchor Bolts: {nb} × Ø{model.BoltDiamIn:0.###}\" @ Rb = {rBolt:0.##}'", subFont, new SolidBrush(Color.FromArgb(2, 132, 199)), cx, cy + 36f, sf);
            }
            else
            {
                // Multi-Column Top-Down Foundation Plan
                int nLegs = Math.Max(3, model.NumColumns);
                double dCone = model.DconeFt > 10 ? model.DconeFt : 38.0;
                double rLeg = dCone / 2.0;
                double footB = model.MultiFootBFt > 0 ? model.MultiFootBFt : 13.5;
                double footL = model.MultiFootLFt > 0 ? model.MultiFootLFt : footB;
                double pedB = (model.MultiPedBIn > 0 ? model.MultiPedBIn : 39.0) / 12.0;
                double pedL = (model.MultiPedLIn > 0 ? model.MultiPedLIn : 39.0) / 12.0;

                float pxPerFt = (float)(175.0 / Math.Max(rLeg + footB * 0.65, 14.0)) * zoomFactor;
                float rLegPx = (float)(rLeg * pxPerFt);

                // Bolt/column circle & axes
                float axisExt = rLegPx + (float)(footB * pxPerFt * 0.7f) + 32f;
                using (var axisPen = new Pen(Color.FromArgb(148, 163, 184), 1f) { DashStyle = DashStyle.DashDot })
                {
                    g.DrawLine(axisPen, cx - axisExt, cy, cx + axisExt, cy);
                    g.DrawLine(axisPen, cx, cy - axisExt, cx, cy + axisExt);
                }
                using (var circlePen = new Pen(Color.FromArgb(27, 94, 138), 1.6f) { DashStyle = DashStyle.Dash })
                    g.DrawEllipse(circlePen, cx - rLegPx, cy - rLegPx, rLegPx * 2f, rLegPx * 2f);

                // Central wet riser footing
                float riserR = Math.Max(14f, 22f * zoomFactor);
                using (var rFill = new SolidBrush(Color.FromArgb(204, 222, 238)))
                using (var rPen = new Pen(Color.FromArgb(51, 65, 85), 1.5f))
                {
                    g.FillEllipse(rFill, cx - riserR, cy - riserR, riserR * 2f, riserR * 2f);
                    g.DrawEllipse(rPen, cx - riserR, cy - riserR, riserR * 2f, riserR * 2f);
                }
                using (var rf = new Font("Segoe UI", 7.5F, FontStyle.Bold))
                using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    g.DrawString("RISER", rf, new SolidBrush(Color.FromArgb(22, 43, 68)), cx, cy, sf);

                // Each Leg Spread Footing + Pedestal + Anchor Bolts
                float fW = Math.Max(28f, (float)(footB * pxPerFt));
                float fH = Math.Max(28f, (float)(footL * pxPerFt));
                float pW = Math.Max(12f, (float)(pedB * pxPerFt));
                float pH = Math.Max(12f, (float)(pedL * pxPerFt));

                for (int i = 0; i < nLegs; i++)
                {
                    double deg = i * (360.0 / nLegs);
                    double rad = deg * Math.PI / 180.0;
                    float lx = cx + (float)(rLegPx * Math.Cos(rad));
                    float ly = cy - (float)(rLegPx * Math.Sin(rad));
                    bool isHov = (hoveredKey == i);

                    RectangleF footRect = new RectangleF(lx - fW / 2f, ly - fH / 2f, fW, fH);
                    RectangleF pedRect = new RectangleF(lx - pW / 2f, ly - pH / 2f, pW, pH);

                    using (var fFill = new SolidBrush(isHov ? Color.FromArgb(219, 234, 254) : Color.FromArgb(224, 232, 242)))
                    using (var fHatch = new HatchBrush(HatchStyle.Percent20, Color.FromArgb(70, 100, 116, 139), Color.Transparent))
                    using (var fPen = new Pen(isHov ? Color.FromArgb(2, 132, 199) : Color.FromArgb(71, 85, 105), isHov ? 2.2f : 1.4f))
                    {
                        g.FillRectangle(fFill, footRect);
                        g.FillRectangle(fHatch, footRect);
                        g.DrawRectangle(fPen, footRect.X, footRect.Y, footRect.Width, footRect.Height);
                    }

                    using (var pFill = new SolidBrush(isHov ? Color.FromArgb(56, 189, 248) : Color.FromArgb(148, 172, 198)))
                    using (var pPen = new Pen(Color.FromArgb(30, 58, 92), 1.4f))
                    {
                        g.FillRectangle(pFill, pedRect);
                        g.DrawRectangle(pPen, pedRect.X, pedRect.Y, pedRect.Width, pedRect.Height);
                    }

                    // Corner anchor bolts on pedestal
                    using (var bBrush = new SolidBrush(Color.FromArgb(15, 42, 74)))
                    {
                        float off = pW * 0.30f;
                        g.FillEllipse(bBrush, lx - off - 2f, ly - off - 2f, 4f, 4f);
                        g.FillEllipse(bBrush, lx + off - 2f, ly - off - 2f, 4f, 4f);
                        g.FillEllipse(bBrush, lx - off - 2f, ly + off - 2f, 4f, 4f);
                        g.FillEllipse(bBrush, lx + off - 2f, ly + off - 2f, 4f, 4f);
                    }

                    using (var lFont = new Font("Segoe UI", 8F, FontStyle.Bold))
                    using (var sf = new StringFormat { Alignment = StringAlignment.Center })
                        g.DrawString($"Leg {i + 1}", lFont, new SolidBrush(Color.FromArgb(22, 43, 68)), lx, footRect.Bottom + 3f, sf);

                    double xFt = rLeg * Math.Cos(rad);
                    double yFt = rLeg * Math.Sin(rad);
                    hits.Add(new SegmentHitRegion
                    {
                        HighlightKey = i,
                        ShapeBounds = footRect,
                        CustomTitle = $"Column Leg #{i + 1} of {nLegs}",
                        CustomDetail = $"Angle: {deg:F1}°  |  Center: ({xFt:F2} ft, {yFt:F2} ft)\nPedestal: {model.MultiPedBIn:0.#}\" × {model.MultiPedLIn:0.#}\" (Hp = {model.MultiPedHpFt:0.##}')\nFooting: {footB:0.##}' × {footL:0.##}' × {model.MultiFootHIn:0.#}\"\nBolts/Leg: {model.NumBolts} × Ø{model.BoltDiamIn:0.###}\""
                    });

                    if (isHov)
                        DrawFloatingTooltip(g, $"Leg #{i + 1} ({deg:F0}°) — Footing {footB:0.#}'×{footL:0.#}'", lx + fW / 2f + 8f, ly - 12f);
                }
            }
        }

        // =========================================================================
        // VIEW 3: DETAILED FOUNDATION CROSS-SECTION (WITH REBAR & SOIL PRESSURE)
        // =========================================================================
        private static void RenderFoundationSection(
            Graphics g,
            Rectangle viewport,
            TankViewportSnapshot model,
            float zoomFactor,
            PointF panOffset,
            bool showLoadVectors)
        {
            DrawViewTitleBanner(g, viewport,
                model.TankType == TankType.SingleColumn
                    ? "FOUNDATION CROSS-SECTION — RING WALL, FOOTING REBAR & SOIL PRESSURE"
                    : "FOUNDATION CROSS-SECTION — PEDESTAL, SPREAD FOOTING & SOIL BEARING",
                "Scaled engineering section with reinforcement layout and bearing pressure distribution");

            float cx = viewport.Width * 0.5f + panOffset.X;
            float cy = viewport.Height * 0.50f + panOffset.Y;
            float sc = zoomFactor;

            if (model.TankType == TankType.SingleColumn)
            {
                // 100% proportionally scaled to real project dimensions (ft)
                double twFt = Math.Max(1.0, model.RingWallTwIn / 12.0);
                double hwFt = Math.Max(2.0, model.RingWallHwFt);
                double bfFt = Math.Max(twFt + 1.0, model.FootingBfFt);
                double hfFt = Math.Max(1.0, model.FootingHfFt);
                double hefFt = Math.Min(hwFt * 0.85, Math.Max(0.5, model.BoltEmbedHefIn / 12.0));

                float pxPerFt = (float)(275.0 / Math.Max(hwFt + hfFt, bfFt * 1.15)) * sc;
                float wallW = Math.Max(28f * sc, (float)(twFt * pxPerFt));
                float wallH = Math.Max(60f * sc, (float)(hwFt * pxPerFt));
                float footW = Math.Max(wallW + 40f * sc, (float)(bfFt * pxPerFt));
                float footH = Math.Max(28f * sc, (float)(hfFt * pxPerFt));

                float totalSecH = wallH + footH;
                float wallTopY = cy - totalSecH * 0.52f;
                float gradeY = wallTopY + Math.Min(wallH * 0.22f, (float)(1.0 * pxPerFt));
                float footTopY = wallTopY + wallH;

                // Soil background
                RectangleF soilL = new RectangleF(cx - footW * 0.95f, gradeY, footW * 1.9f, footTopY - gradeY + footH + 14f * sc);
                using (var sb = new SolidBrush(Color.FromArgb(238, 232, 220)))
                    g.FillRectangle(sb, soilL);
                using (var gradePen = new Pen(Color.FromArgb(64, 128, 86), 2.2f))
                    g.DrawLine(gradePen, soilL.Left, gradeY, soilL.Right, gradeY);
                using (var gf = new Font("Segoe UI", 8F, FontStyle.Bold))
                    g.DrawString("EL. 0'-0\" FINISHED GRADE", gf, new SolidBrush(Color.FromArgb(52, 108, 72)), soilL.Left + 6f, gradeY - 16f);

                // Tank cone skirt + steel base plate atop ring wall
                PointF[] cone = new PointF[]
                {
                    new PointF(cx - 10f * sc, wallTopY - 64f * sc),
                    new PointF(cx + 10f * sc, wallTopY - 64f * sc),
                    new PointF(cx + 14f * sc, wallTopY - 10f * sc),
                    new PointF(cx - 14f * sc, wallTopY - 10f * sc)
                };
                using (var cBrush = new SolidBrush(Color.FromArgb(170, 194, 218)))
                using (var cPen = new Pen(Color.FromArgb(30, 58, 92), 1.6f))
                {
                    g.FillPolygon(cBrush, cone);
                    g.DrawPolygon(cPen, cone);
                }
                RectangleF bpRect = new RectangleF(cx - wallW * 0.44f, wallTopY - 10f * sc, wallW * 0.88f, 10f * sc);
                using (var bpFill = new SolidBrush(Color.FromArgb(51, 65, 85)))
                    g.FillRectangle(bpFill, bpRect);

                // Ring wall & footing concrete body (exact real proportion!)
                RectangleF wallRect = new RectangleF(cx - wallW / 2f, wallTopY, wallW, wallH);
                RectangleF footRect = new RectangleF(cx - footW / 2f, footTopY, footW, footH);
                using (var concFill = new SolidBrush(Color.FromArgb(208, 218, 230)))
                using (var concHatch = new HatchBrush(HatchStyle.Percent20, Color.FromArgb(90, 100, 116, 139), Color.Transparent))
                using (var concPen = new Pen(Color.FromArgb(51, 65, 85), 1.8f))
                {
                    g.FillRectangle(concFill, wallRect);
                    g.FillRectangle(concHatch, wallRect);
                    g.DrawRectangle(concPen, wallRect.X, wallRect.Y, wallRect.Width, wallRect.Height);

                    g.FillRectangle(concFill, footRect);
                    g.FillRectangle(concHatch, footRect);
                    g.DrawRectangle(concPen, footRect.X, footRect.Y, footRect.Width, footRect.Height);
                }

                // Embedded Anchor Bolt scaled proportionally to real hef!
                using (var boltPen = new Pen(Color.FromArgb(2, 132, 199), 3.0f))
                {
                    float boltBotY = wallTopY + Math.Max(22f * sc, (float)(hefFt * pxPerFt));
                    g.DrawLine(boltPen, cx, wallTopY - 22f * sc, cx, boltBotY);
                    g.DrawLine(boltPen, cx - 9f * sc, boltBotY, cx + 9f * sc, boltBotY);
                }

                // Vertical & Hoop Rebar in crimson steel
                float cov = Math.Max(5f, Math.Min(wallW * 0.22f, (float)((model.RingWallCoverIn / 12.0) * pxPerFt)));
                using (var rebarPen = new Pen(Color.FromArgb(185, 28, 28), 2.0f))
                using (var dotBrush = new SolidBrush(Color.FromArgb(185, 28, 28)))
                {
                    g.DrawLine(rebarPen, wallRect.Left + cov, wallRect.Top + cov, wallRect.Left + cov, footRect.Bottom - cov);
                    g.DrawLine(rebarPen, wallRect.Left + cov, footRect.Bottom - cov, wallRect.Left - Math.Min(26f * sc, (footW - wallW) * 0.35f), footRect.Bottom - cov);
                    g.DrawLine(rebarPen, wallRect.Right - cov, wallRect.Top + cov, wallRect.Right - cov, footRect.Bottom - cov);
                    g.DrawLine(rebarPen, wallRect.Right - cov, footRect.Bottom - cov, wallRect.Right + Math.Min(26f * sc, (footW - wallW) * 0.35f), footRect.Bottom - cov);

                    int hoops = Math.Max(4, Math.Min(12, (int)Math.Round(hwFt)));
                    for (int i = 0; i < hoops; i++)
                    {
                        float hy = wallRect.Top + cov + 6f + i * ((wallH - 2 * cov - 12f) / Math.Max(1, hoops - 1));
                        g.FillEllipse(dotBrush, wallRect.Left + cov + 2f, hy - 2.5f, 5f, 5f);
                        g.FillEllipse(dotBrush, wallRect.Right - cov - 7f, hy - 2.5f, 5f, 5f);
                    }

                    g.DrawLine(rebarPen, footRect.Left + cov, footRect.Top + cov, footRect.Right - cov, footRect.Top + cov);
                    g.DrawLine(rebarPen, footRect.Left + cov, footRect.Bottom - cov, footRect.Right - cov, footRect.Bottom - cov);

                    int fHoops = 6;
                    for (int i = 0; i < fHoops; i++)
                    {
                        float fx = footRect.Left + cov + 8f + i * ((footW - 2 * cov - 16f) / (fHoops - 1));
                        g.FillEllipse(dotBrush, fx - 2.5f, footRect.Top + cov + 2f, 5f, 5f);
                        g.FillEllipse(dotBrush, fx - 2.5f, footRect.Bottom - cov - 7f, 5f, 5f);
                    }
                }

                // Trapezoidal Factored Soil Pressure Diagram scaled proportionally to real qu,min / qu,max!
                if (showLoadVectors)
                {
                    if (model.ScQuMaxKsf > 0 || model.ScQuMinKsf > 0)
                    {
                        float maxPressH = 44f * sc;
                        double qMaxAbs = Math.Max(0.1, Math.Abs(model.ScQuMaxKsf));
                        float hRight = maxPressH;
                        float hLeft = (float)(Math.Max(0.05, Math.Min(1.0, model.ScQuMinKsf / qMaxAbs)) * maxPressH);
                        float qBaseY = footRect.Bottom + maxPressH + 14f * sc;
                        PointF[] qPoly = new PointF[]
                        {
                            new PointF(footRect.Left, qBaseY),
                            new PointF(footRect.Right, qBaseY),
                            new PointF(footRect.Right, qBaseY - hRight),
                            new PointF(footRect.Left, qBaseY - hLeft)
                        };
                        using (var qBrush = new LinearGradientBrush(new RectangleF(footRect.Left, qBaseY - hRight, footW, Math.Max(2f, hRight)),
                            Color.FromArgb(120, 14, 165, 233), Color.FromArgb(155, 220, 38, 38), LinearGradientMode.Horizontal))
                        using (var qPen = new Pen(Color.FromArgb(30, 58, 92), 1.4f))
                        {
                            g.FillPolygon(qBrush, qPoly);
                            g.DrawPolygon(qPen, qPoly);
                        }
                        using var qFont = new Font("Segoe UI", 8.25F, FontStyle.Bold);
                        g.DrawString($"qu,min = {model.ScQuMinKsf:F2} ksf", qFont, new SolidBrush(Color.FromArgb(3, 105, 161)), footRect.Left, qBaseY + 4f);
                        using var sfR = new StringFormat { Alignment = StringAlignment.Far };
                        g.DrawString($"qu,max = {model.ScQuMaxKsf:F2} ksf", qFont, new SolidBrush(Color.FromArgb(185, 28, 28)), footRect.Right, qBaseY + 4f, sfR);
                    }
                    else
                    {
                        using var qFont = new Font("Segoe UI", 8.25F, FontStyle.Italic);
                        using var sfC = new StringFormat { Alignment = StringAlignment.Center };
                        g.DrawString("Define tank loads & footing to compute factored soil bearing pressure",
                            qFont, new SolidBrush(Color.FromArgb(100, 116, 139)), cx, footRect.Bottom + 16f * sc, sfC);
                    }
                }

                // Crisp engineering callout annotations on right
                using var annFont = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold);
                using var annBrush = new SolidBrush(Color.FromArgb(22, 43, 68));
                float rx = footRect.Right + 24f * sc;
                g.DrawString($"• Base Plate: t = {model.BasePlateThickIn:0.##}\" | Bolt Ø{model.BoltDiamIn:0.###}\" (hef = {model.BoltEmbedHefIn:0.#}\")", annFont, new SolidBrush(Color.FromArgb(2, 132, 199)), rx, wallTopY - 12f * sc);
                g.DrawString($"• Ring Wall: Hw = {model.RingWallHwFt:0.##} ft | tw = {model.RingWallTwIn:0.#} in | cc = {model.RingWallCoverIn:0.#}\"", annFont, annBrush, rx, wallTopY + wallH * 0.35f);
                g.DrawString($"• Wall Steel: {model.RingWallVertBar} Vert. EF & {model.RingWallHoopBar} Hoops EF", annFont, new SolidBrush(Color.FromArgb(185, 28, 28)), rx, wallTopY + wallH * 0.55f);
                g.DrawString($"• Annular Footing: Bf = {model.FootingBfFt:0.##} ft × hf = {model.FootingHfFt:0.##} ft ({model.FootingBarLabel} T&B)", annFont, annBrush, rx, footTopY + footH * 0.35f);
            }
            else
            {
                // Multi-Column Pedestal + Spread Footing Cross-Section — 100% proportionally scaled to real project dimensions!
                double pedBFt = Math.Max(1.5, model.MultiPedBIn / 12.0);
                double pedHpFt = Math.Max(2.0, model.MultiPedHpFt);
                double footBFt = Math.Max(pedBFt + 2.0, model.MultiFootBFt);
                double footHFt = Math.Max(1.0, model.MultiFootHIn / 12.0);

                float pxPerFt = (float)(265.0 / Math.Max(pedHpFt + footHFt, footBFt * 0.95)) * sc;
                float pedW = Math.Max(36f * sc, (float)(pedBFt * pxPerFt));
                float pedH = Math.Max(68f * sc, (float)(pedHpFt * pxPerFt));
                float footW = Math.Max(pedW + 60f * sc, (float)(footBFt * pxPerFt));
                float footH = Math.Max(28f * sc, (float)(footHFt * pxPerFt));

                float totalSecH = pedH + footH;
                float pedTopY = cy - totalSecH * 0.52f;
                float gradeY = pedTopY + Math.Min(pedH * 0.25f, (float)(1.0 * pxPerFt));
                float footTopY = pedTopY + pedH;

                RectangleF soil = new RectangleF(cx - footW * 0.90f, gradeY, footW * 1.8f, footTopY - gradeY + footH + 14f * sc);
                using (var sb = new SolidBrush(Color.FromArgb(238, 232, 220)))
                    g.FillRectangle(sb, soil);
                using (var gradePen = new Pen(Color.FromArgb(64, 128, 86), 2.2f))
                    g.DrawLine(gradePen, soil.Left, gradeY, soil.Right, gradeY);
                using (var gf = new Font("Segoe UI", 8F, FontStyle.Bold))
                    g.DrawString("EL. 0'-0\" FINISHED GRADE", gf, new SolidBrush(Color.FromArgb(52, 108, 72)), soil.Left + 6f, gradeY - 16f);

                // Steel column leg + base plate
                RectangleF colRect = new RectangleF(cx - pedW * 0.28f, pedTopY - 66f * sc, pedW * 0.56f, 56f * sc);
                using (var cBrush = CreateMetallicSteelBrush(colRect, false, false))
                using (var cPen = new Pen(Color.FromArgb(30, 58, 92), 1.6f))
                {
                    g.FillRectangle(cBrush, colRect);
                    g.DrawRectangle(cPen, colRect.X, colRect.Y, colRect.Width, colRect.Height);
                }
                using (var bpFill = new SolidBrush(Color.FromArgb(51, 65, 85)))
                    g.FillRectangle(bpFill, cx - pedW * 0.42f, pedTopY - 10f * sc, pedW * 0.84f, 10f * sc);

                // Pedestal & spread footing concrete
                RectangleF pedRect = new RectangleF(cx - pedW / 2f, pedTopY, pedW, pedH);
                RectangleF footRect = new RectangleF(cx - footW / 2f, footTopY, footW, footH);
                using (var concFill = new SolidBrush(Color.FromArgb(208, 218, 230)))
                using (var concHatch = new HatchBrush(HatchStyle.Percent20, Color.FromArgb(90, 100, 116, 139), Color.Transparent))
                using (var concPen = new Pen(Color.FromArgb(51, 65, 85), 1.8f))
                {
                    g.FillRectangle(concFill, pedRect);
                    g.FillRectangle(concHatch, pedRect);
                    g.DrawRectangle(concPen, pedRect.X, pedRect.Y, pedRect.Width, pedRect.Height);

                    g.FillRectangle(concFill, footRect);
                    g.FillRectangle(concHatch, footRect);
                    g.DrawRectangle(concPen, footRect.X, footRect.Y, footRect.Width, footRect.Height);
                }

                // Pedestal rebar + ties + bottom footing rebar mat
                float cov = Math.Max(5f, Math.Min(pedW * 0.18f, 9f * sc));
                using (var rebarPen = new Pen(Color.FromArgb(185, 28, 28), 2.0f))
                using (var tiePen = new Pen(Color.FromArgb(185, 28, 28), 1.2f))
                {
                    g.DrawLine(rebarPen, pedRect.Left + cov, pedRect.Top + cov, pedRect.Left + cov, footRect.Bottom - cov);
                    g.DrawLine(rebarPen, pedRect.Right - cov, pedRect.Top + cov, pedRect.Right - cov, footRect.Bottom - cov);
                    int ties = Math.Max(4, Math.Min(10, (int)Math.Round(pedHpFt)));
                    for (int i = 1; i <= ties; i++)
                    {
                        float ty = pedRect.Top + i * (pedH / (ties + 1f));
                        g.DrawLine(tiePen, pedRect.Left + cov, ty, pedRect.Right - cov, ty);
                    }
                    g.DrawLine(rebarPen, footRect.Left + cov, footRect.Bottom - cov, footRect.Right - cov, footRect.Bottom - cov);
                }

                if (showLoadVectors)
                {
                    if (model.MultiSoilQuKsf > 0)
                    {
                        float qH = (float)Math.Max(14f * sc, Math.Min(38f * sc, (model.MultiSoilQuKsf / Math.Max(0.5, model.MultiSoilQallowKsf)) * 32f * sc));
                        float qBaseY = footRect.Bottom + qH + 16f * sc;
                        RectangleF qRect = new RectangleF(footRect.Left, qBaseY - qH, footW, qH);
                        using (var qFill = new SolidBrush(Color.FromArgb(130, 14, 165, 233)))
                        using (var qPen = new Pen(Color.FromArgb(3, 105, 161), 1.4f))
                        {
                            g.FillRectangle(qFill, qRect);
                            g.DrawRectangle(qPen, qRect.X, qRect.Y, qRect.Width, qRect.Height);
                        }
                        using var qFont = new Font("Segoe UI", 8.25F, FontStyle.Bold);
                        using var sf = new StringFormat { Alignment = StringAlignment.Center };
                        g.DrawString($"Uniform Bearing q_u = {model.MultiSoilQuKsf:F3} ksf  (q_allow = {model.MultiSoilQallowKsf:F2} ksf)",
                            qFont, new SolidBrush(Color.FromArgb(3, 105, 161)), cx, qBaseY + 4f, sf);
                    }
                    else
                    {
                        using var qFont = new Font("Segoe UI", 8.25F, FontStyle.Italic);
                        using var sfC = new StringFormat { Alignment = StringAlignment.Center };
                        g.DrawString("Define tank loads & footing to compute soil bearing pressure",
                            qFont, new SolidBrush(Color.FromArgb(100, 116, 139)), cx, footRect.Bottom + 16f * sc, sfC);
                    }
                }

                using var annFont = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold);
                float rx = footRect.Right + 22f * sc;
                g.DrawString($"• Base Plate: t = {model.BasePlateThickIn:0.##}\" | {model.NumBolts} Bolts Ø{model.BoltDiamIn:0.###}\"", annFont, new SolidBrush(Color.FromArgb(2, 132, 199)), rx, pedTopY - 8f * sc);
                g.DrawString($"• Concrete Pedestal: {model.MultiPedBIn:0.#}\" × {model.MultiPedLIn:0.#}\" (Hp = {model.MultiPedHpFt:0.##}')", annFont, new SolidBrush(Color.FromArgb(22, 43, 68)), rx, pedTopY + pedH * 0.45f);
                g.DrawString($"• Spread Footing: {model.MultiFootBFt:0.##}' × {model.MultiFootLFt:0.##}' × {model.MultiFootHIn:0.#}\"", annFont, new SolidBrush(Color.FromArgb(22, 43, 68)), rx, footTopY + footH * 0.35f);
            }
        }

        // =========================================================================
        // VIEW 4: LOAD & FOUNDATION DESIGN UTILIZATION (DCR) DASHBOARD
        // =========================================================================
        private static void RenderLoadAndDcrDashboard(
            Graphics g,
            Rectangle viewport,
            TankViewportSnapshot model,
            float zoomFactor,
            PointF panOffset)
        {
            DrawViewTitleBanner(g, viewport,
                "LOAD & DESIGN UTILIZATION (DCR) OVERVIEW",
                "Real-time graphical comparison of governing loads and foundation capacity ratios (Green ≤ 80%, Amber 80–100%, Red > 100%)");

            int marginX = 28;
            int topY = 98;
            int availW = Math.Max(600, viewport.Width - marginX * 2);
            int availH = Math.Max(320, viewport.Height - topY - 72);

            int leftW = (int)(availW * 0.44f);
            int rightW = availW - leftW - 20;

            Rectangle leftCard = new Rectangle(marginX, topY, leftW, availH);
            Rectangle rightCard = new Rectangle(marginX + leftW + 20, topY, rightW, availH);

            DrawDashboardCard(g, leftCard, "GOVERNING APPLIED LOADS");
            DrawDashboardCard(g, rightCard, "FOUNDATION DESIGN UTILIZATION (DCR)");

            // Left Card: Governing Load Bars
            var loadBars = new List<(string Name, double Val, string Unit, Color BarColor)>
            {
                ("Factored Axial Pu", model.GoverningPu, "kip", Color.FromArgb(27, 94, 138)),
                ("Overturning Moment Mu", model.GoverningMu, "kip-ft", Color.FromArgb(79, 141, 149)),
                ("Governing Shear Vu", model.GoverningVu, "kip", Color.FromArgb(220, 38, 38)),
                ("Wind Base Shear Vw", model.WindShearKips, "kip", Color.FromArgb(2, 132, 199)),
                ("Seismic Base Shear Vs", model.SeismicShearKips, "kip", Color.FromArgb(234, 88, 12))
            };

            int ly = leftCard.Top + 48;
            using var lblFont = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
            using var valFont = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            foreach (var lb in loadBars)
            {
                if (ly + 52 > leftCard.Bottom) break;
                g.DrawString(lb.Name, lblFont, new SolidBrush(Color.FromArgb(30, 41, 59)), leftCard.Left + 18, ly);
                string vTxt = lb.Val > 0 ? $"{lb.Val:N2} {lb.Unit}" : "Not Defined";
                using var sfR = new StringFormat { Alignment = StringAlignment.Far };
                g.DrawString(vTxt, valFont, new SolidBrush(lb.BarColor), leftCard.Right - 18, ly, sfR);

                Rectangle track = new Rectangle(leftCard.Left + 18, ly + 22, leftCard.Width - 36, 14);
                using (var trBg = new SolidBrush(Color.FromArgb(236, 241, 247)))
                    g.FillRectangle(trBg, track);

                double refMax = lb.Unit == "kip-ft"
                    ? Math.Max(3000.0, model.GoverningMu * 1.15)
                    : (lb.Name.Contains("Axial") ? Math.Max(2000.0, model.GoverningPu * 1.15) : Math.Max(80.0, Math.Max(model.GoverningVu, Math.Max(model.WindShearKips, model.SeismicShearKips)) * 1.2));
                float fillPct = lb.Val > 0 ? (float)Math.Min(1.0, lb.Val / refMax) : 0f;
                if (fillPct > 0)
                {
                    using var fBrush = new SolidBrush(lb.BarColor);
                    g.FillRectangle(fBrush, track.X, track.Y, Math.Max(6, (int)(track.Width * fillPct)), track.Height);
                }
                ly += 52;
            }

            // Right Card: Live DCR Utilization Progress Bars
            int ry = rightCard.Top + 46;
            if (model.DcrBars == null || model.DcrBars.Count == 0)
            {
                using var ef = new Font("Segoe UI", 9.5F, FontStyle.Italic);
                g.DrawString("Complete foundation inputs to populate live DCR utilization bars.", ef,
                    new SolidBrush(Color.FromArgb(100, 116, 139)), rightCard.Left + 18, ry + 10);
                return;
            }

            int rowPitch = Math.Max(34, Math.Min(48, (rightCard.Height - 62) / Math.Max(1, model.DcrBars.Count)));
            foreach (var bar in model.DcrBars)
            {
                if (ry + 28 > rightCard.Bottom) break;
                double pct = bar.Ratio * 100.0;
                Color c = bar.IsWarningOnly
                    ? Color.FromArgb(217, 119, 6)
                    : (bar.Ratio <= 0.80 ? Color.FromArgb(22, 163, 74) : (bar.Ratio <= 1.0 ? Color.FromArgb(217, 119, 6) : Color.FromArgb(220, 38, 38)));

                g.DrawString(bar.Label, lblFont, new SolidBrush(Color.FromArgb(30, 41, 59)), rightCard.Left + 18, ry);
                using var sfR = new StringFormat { Alignment = StringAlignment.Far };
                string statusStr = string.IsNullOrWhiteSpace(bar.Detail)
                    ? $"{pct:F1}%  ({(bar.Ratio <= 1.0 ? "PASS" : "CHECK")})"
                    : bar.Detail;
                g.DrawString(statusStr, valFont, new SolidBrush(c), rightCard.Right - 18, ry, sfR);

                Rectangle track = new Rectangle(rightCard.Left + 18, ry + 19, rightCard.Width - 36, 11);
                using (var trBg = new SolidBrush(Color.FromArgb(236, 241, 247)))
                    g.FillRectangle(trBg, track);

                float fillW = (float)Math.Min(1.0, Math.Max(0.02, bar.Ratio)) * track.Width;
                using (var fBrush = new SolidBrush(c))
                    g.FillRectangle(fBrush, track.X, track.Y, fillW, track.Height);

                ry += rowPitch;
            }
        }

        private static void DrawDashboardCard(Graphics g, Rectangle rect, string headerTitle)
        {
            using (var bg = new SolidBrush(Color.White))
            using (var border = new Pen(Color.FromArgb(203, 213, 225), 1))
            {
                g.FillRectangle(bg, rect);
                g.DrawRectangle(border, rect);
            }
            Rectangle hdr = new Rectangle(rect.X, rect.Y, rect.Width, 34);
            using (var hBg = new SolidBrush(Color.FromArgb(236, 241, 248)))
            using (var hFont = new Font("Segoe UI", 9F, FontStyle.Bold))
            using (var hBrush = new SolidBrush(Color.FromArgb(22, 43, 68)))
            {
                g.FillRectangle(hBg, hdr);
                g.DrawString(headerTitle, hFont, hBrush, rect.X + 16, rect.Y + 9);
            }
        }

        private static void DrawAnnulus(Graphics g, float cx, float cy, float rOut, float rIn, Color fillColor, Color borderColor, float borderWidth, bool hatched)
        {
            using var path = new GraphicsPath();
            path.AddEllipse(cx - rOut, cy - rOut, rOut * 2f, rOut * 2f);
            path.AddEllipse(cx - rIn, cy - rIn, rIn * 2f, rIn * 2f);

            using (var fill = new SolidBrush(fillColor))
                g.FillPath(fill, path);

            if (hatched)
            {
                using var hatch = new HatchBrush(HatchStyle.Percent20, Color.FromArgb(75, 100, 116, 139), Color.Transparent);
                g.FillPath(hatch, path);
            }

            using (var pen = new Pen(borderColor, borderWidth))
            {
                g.DrawEllipse(pen, cx - rOut, cy - rOut, rOut * 2f, rOut * 2f);
                g.DrawEllipse(pen, cx - rIn, cy - rIn, rIn * 2f, rIn * 2f);
            }
        }

        private static void DrawViewTitleBanner(Graphics g, Rectangle viewport, string title, string subtitle)
        {
            using var tFont = new Font("Segoe UI Semibold", 10.5F, FontStyle.Bold);
            using var sFont = new Font("Segoe UI", 8.25F, FontStyle.Regular);
            g.DrawString(title, tFont, new SolidBrush(Color.FromArgb(22, 43, 68)), 16, 54);
            g.DrawString(subtitle, sFont, new SolidBrush(Color.FromArgb(100, 116, 139)), 16, 73);
        }

        private static void DrawFloatingTooltip(Graphics g, string text, float x, float y)
        {
            using var font = new Font("Segoe UI Semibold", 8.25F, FontStyle.Bold);
            SizeF sz = g.MeasureString(text, font);
            RectangleF rect = new RectangleF(x, y, sz.Width + 14f, sz.Height + 8f);
            using var bg = new SolidBrush(Color.FromArgb(235, 22, 43, 68));
            using var border = new Pen(Color.FromArgb(56, 189, 248), 1.2f);
            g.FillRectangle(bg, rect);
            g.DrawRectangle(border, rect.X, rect.Y, rect.Width, rect.Height);
            g.DrawString(text, font, Brushes.White, rect.X + 7f, rect.Y + 4f);
        }

        // =========================================================================
        // SHARED DRAWING HELPERS
        // =========================================================================
        private static void DrawEngineeringGrid(Graphics g, Rectangle bounds, PointF panOffset)
        {
            const int minorStep = 24;
            const int majorStep = 96;
            int ox = (int)Math.Round(panOffset.X);
            int oy = (int)Math.Round(panOffset.Y);

            int startXMinor = ((ox % minorStep) + minorStep) % minorStep;
            int startYMinor = ((oy % minorStep) + minorStep) % minorStep;
            int startXMajor = ((ox % majorStep) + majorStep) % majorStep;
            int startYMajor = ((oy % majorStep) + majorStep) % majorStep;

            using (var minorPen = new Pen(Color.FromArgb(236, 241, 247), 1))
            {
                for (int x = startXMinor; x < bounds.Width; x += minorStep)
                    g.DrawLine(minorPen, x, 0, x, bounds.Height);
                for (int y = startYMinor; y < bounds.Height; y += minorStep)
                    g.DrawLine(minorPen, 0, y, bounds.Width, y);
            }

            using (var majorPen = new Pen(Color.FromArgb(222, 231, 241), 1))
            {
                for (int x = startXMajor; x < bounds.Width; x += majorStep)
                    g.DrawLine(majorPen, x, 0, x, bounds.Height);
                for (int y = startYMajor; y < bounds.Height; y += majorStep)
                    g.DrawLine(majorPen, 0, y, bounds.Width, y);
            }
        }

        private static void DrawGradeAndSoil(Graphics g, float centerX, float gradeY, float maxHalfW, float foundationPxH, float zoom)
        {
            float halfGround = Math.Max(maxHalfW + 80f * zoom, 190f);
            RectangleF soilRect = new RectangleF(centerX - halfGround, gradeY, halfGround * 2f, foundationPxH + 18f);

            using (var soilGrad = new LinearGradientBrush(
                soilRect,
                Color.FromArgb(232, 224, 210),
                Color.FromArgb(247, 250, 253),
                LinearGradientMode.Vertical))
            {
                g.FillRectangle(soilGrad, soilRect);
            }

            using (var hatch = new HatchBrush(HatchStyle.BackwardDiagonal, Color.FromArgb(65, 138, 118, 92), Color.Transparent))
            {
                g.FillRectangle(hatch, new RectangleF(soilRect.X, gradeY, soilRect.Width, Math.Min(16f, foundationPxH * 0.45f)));
            }

            using (var gradePen = new Pen(Color.FromArgb(64, 128, 86), 2.2f))
            {
                g.DrawLine(gradePen, centerX - halfGround, gradeY, centerX + halfGround, gradeY);
            }

            using (var font = new Font("Segoe UI", 7.75F, FontStyle.Bold))
            using (var brush = new SolidBrush(Color.FromArgb(52, 108, 72)))
            {
                g.DrawString("EL. 0'-0\" GRADE", font, brush, centerX - halfGround + 4f, gradeY - 15f);
            }
        }

        private static void DrawSingleColumnFoundation(Graphics g, float centerX, float gradeY, float baseDiamPx, float foundH, TankViewportSnapshot model, float zoom)
        {
            float rwW = Math.Max(baseDiamPx, 48f);
            float wallThickPx = Math.Max(7f, rwW * 0.11f);
            float rwH = foundH * 0.62f;
            float footH = foundH * 0.34f;
            float footW = rwW + wallThickPx * 2.4f;

            RectangleF leftWall = new RectangleF(centerX - rwW / 2f - wallThickPx / 2f, gradeY, wallThickPx, rwH);
            RectangleF rightWall = new RectangleF(centerX + rwW / 2f - wallThickPx / 2f, gradeY, wallThickPx, rwH);
            RectangleF interiorSoil = new RectangleF(leftWall.Right, gradeY + 2f, Math.Max(4f, rightWall.Left - leftWall.Right), rwH - 2f);
            RectangleF footingRect = new RectangleF(centerX - footW / 2f, gradeY + rwH, footW, footH);

            using (var fillBrush = new SolidBrush(Color.FromArgb(222, 214, 198)))
                g.FillRectangle(fillBrush, interiorSoil);

            using (var concFill = new SolidBrush(Color.FromArgb(182, 194, 208)))
            using (var concHatch = new HatchBrush(HatchStyle.Percent25, Color.FromArgb(120, 100, 116, 139), Color.Transparent))
            using (var concPen = new Pen(Color.FromArgb(71, 85, 105), 1.5f))
            {
                g.FillRectangle(concFill, leftWall);
                g.FillRectangle(concHatch, leftWall);
                g.DrawRectangle(concPen, leftWall.X, leftWall.Y, leftWall.Width, leftWall.Height);

                g.FillRectangle(concFill, rightWall);
                g.FillRectangle(concHatch, rightWall);
                g.DrawRectangle(concPen, rightWall.X, rightWall.Y, rightWall.Width, rightWall.Height);

                g.FillRectangle(concFill, footingRect);
                g.FillRectangle(concHatch, footingRect);
                g.DrawRectangle(concPen, footingRect.X, footingRect.Y, footingRect.Width, footingRect.Height);
            }

            using (var rebarBrush = new SolidBrush(Color.FromArgb(180, 62, 54)))
            {
                int dots = 8;
                for (int i = 0; i < dots; i++)
                {
                    float rx = footingRect.Left + 6f + i * ((footingRect.Width - 12f) / (dots - 1));
                    g.FillEllipse(rebarBrush, rx - 1.5f, footingRect.Bottom - 5f, 3f, 3f);
                }
            }

            using (var fFont = new Font("Segoe UI", 8F, FontStyle.Bold))
            using (var fBrush = new SolidBrush(Color.FromArgb(51, 65, 85)))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center })
            {
                string fText = $"Annular Ring Wall (Hw = {model.RingWallHwFt:0.#}', tw = {model.RingWallTwIn:0.#}\")  &  Footing (Bf = {model.FootingBfFt:0.##}' × hf = {model.FootingHfFt:0.##}')";
                g.DrawString(fText, fFont, fBrush, centerX, footingRect.Bottom + 5f, sf);
            }
        }

        private static void DrawMultiColumnFoundation(Graphics g, float centerX, float gradeY, float spanW, float foundH, TankViewportSnapshot model, float zoom)
        {
            float pedH = foundH * 0.56f;
            float footH = foundH * 0.36f;
            float pedW = Math.Max(14f, 18f * zoom);
            float footW = Math.Max(34f, 44f * zoom);

            float[] legXs = new float[] { centerX - spanW / 2f, centerX, centerX + spanW / 2f };

            using (var concFill = new SolidBrush(Color.FromArgb(182, 194, 208)))
            using (var concHatch = new HatchBrush(HatchStyle.Percent25, Color.FromArgb(120, 100, 116, 139), Color.Transparent))
            using (var concPen = new Pen(Color.FromArgb(71, 85, 105), 1.4f))
            {
                foreach (float lx in legXs)
                {
                    RectangleF ped = new RectangleF(lx - pedW / 2f, gradeY, pedW, pedH);
                    RectangleF ft = new RectangleF(lx - footW / 2f, gradeY + pedH, footW, footH);
                    g.FillRectangle(concFill, ped);
                    g.FillRectangle(concHatch, ped);
                    g.DrawRectangle(concPen, ped.X, ped.Y, ped.Width, ped.Height);

                    g.FillRectangle(concFill, ft);
                    g.FillRectangle(concHatch, ft);
                    g.DrawRectangle(concPen, ft.X, ft.Y, ft.Width, ft.Height);
                }
            }

            using (var fFont = new Font("Segoe UI", 8F, FontStyle.Bold))
            using (var fBrush = new SolidBrush(Color.FromArgb(51, 65, 85)))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center })
            {
                string fText = $"{model.NumColumns}-Leg Pedestals (Hp = {model.MultiPedHpFt:0.##}')  &  Spread Footings ({model.MultiFootBFt:0.##}' × {model.MultiFootLFt:0.##}' × {model.MultiFootHIn:0.#}\")";
                g.DrawString(fText, fFont, fBrush, centerX, gradeY + pedH + footH + 5f, sf);
            }
        }

        private static void DrawSingleColumnSuperstructure(
            Graphics g,
            List<SegmentProperties> ordered,
            float centerX,
            float gradeY,
            float pxPerFt,
            TankViewportSnapshot model,
            int hoveredIdx,
            List<(SegmentProperties seg, RectangleF bounds, int index)> segRects)
        {
            for (int i = 0; i < ordered.Count; i++)
            {
                var seg = ordered[i];
                bool isHovered = (i == hoveredIdx);
                float yBot = gradeY - (float)(seg.HeightInitial * pxPerFt);
                float yTop = gradeY - (float)(seg.HeightFinal * pxPerFt);
                float segH = Math.Max(6f, yBot - yTop);

                if (seg.SegmentType == "Base")
                {
                    double d1 = seg.DiameterInitial ?? seg.Diameter;
                    double d2 = seg.DiameterFinal ?? seg.Diameter;
                    float wBot = (float)(Math.Max(d1, d2) * pxPerFt);
                    float wTop = (float)(Math.Min(d1, d2) * pxPerFt);
                    if (wBot < 16f) wBot = 24f;
                    if (wTop < 12f) wTop = wBot * 0.65f;

                    PointF[] trap = new PointF[]
                    {
                        new PointF(centerX - wBot / 2f, yBot),
                        new PointF(centerX + wBot / 2f, yBot),
                        new PointF(centerX + wTop / 2f, yTop),
                        new PointF(centerX - wTop / 2f, yTop)
                    };
                    RectangleF bounds = new RectangleF(centerX - wBot / 2f, yTop, wBot, segH);

                    using (var brush = CreateMetallicSteelBrush(bounds, isHovered, isBowl: false))
                        g.FillPolygon(brush, trap);

                    using (var pen = new Pen(isHovered ? Color.FromArgb(14, 165, 233) : Color.FromArgb(45, 70, 98), isHovered ? 2.5f : 1.4f))
                        g.DrawPolygon(pen, trap);

                    using (var flangeBrush = new SolidBrush(Color.FromArgb(51, 65, 85)))
                        g.FillRectangle(flangeBrush, centerX - wBot / 2f - 4f, yBot - 4f, wBot + 8f, 4f);

                    if (segH > 26f && wBot > 36f)
                    {
                        float doorW = Math.Min(11f, wTop * 0.25f);
                        float doorH = Math.Min(18f, segH * 0.45f);
                        using var doorFill = new SolidBrush(Color.FromArgb(70, 92, 118));
                        using var doorPen = new Pen(Color.FromArgb(30, 48, 70), 1f);
                        g.FillRectangle(doorFill, centerX - doorW / 2f, yBot - doorH - 4f, doorW, doorH);
                        g.DrawRectangle(doorPen, centerX - doorW / 2f, yBot - doorH - 4f, doorW, doorH);
                    }

                    segRects.Add((seg, bounds, i));
                }
                else if (seg.SegmentType == "Tanks")
                {
                    float w = Math.Max(40f, (float)(seg.Diameter * pxPerFt));
                    RectangleF bowlRect = new RectangleF(centerX - w / 2f, yTop, w, segH);

                    using (GraphicsPath bowlPath = CreateSpheroidPath(bowlRect))
                    {
                        using (var shellBrush = CreateMetallicSteelBrush(bowlRect, isHovered, isBowl: true))
                            g.FillPath(shellBrush, bowlPath);

                        var prevClip = g.Clip;
                        g.SetClip(bowlPath, CombineMode.Intersect);
                        float waterTopY = bowlRect.Top + bowlRect.Height * 0.24f;
                        float waterBotY = bowlRect.Bottom - bowlRect.Height * 0.08f;
                        RectangleF waterRect = new RectangleF(bowlRect.Left, waterTopY, bowlRect.Width, Math.Max(4f, waterBotY - waterTopY));
                        using (var waterBrush = new LinearGradientBrush(
                            waterRect,
                            Color.FromArgb(135, 56, 189, 248),
                            Color.FromArgb(185, 14, 116, 185),
                            LinearGradientMode.Vertical))
                        {
                            g.FillRectangle(waterBrush, waterRect);
                        }

                        using (var hwlPen = new Pen(Color.FromArgb(220, 3, 105, 161), 1.4f) { DashStyle = DashStyle.Dash })
                            g.DrawLine(hwlPen, bowlRect.Left, waterTopY, bowlRect.Right, waterTopY);
                        using (var wlFont = new Font("Segoe UI", 7.25F, FontStyle.Bold))
                        using (var wlBrush = new SolidBrush(Color.FromArgb(12, 74, 110)))
                            g.DrawString("HWL", wlFont, wlBrush, bowlRect.Left + bowlRect.Width * 0.14f, waterTopY - 12f);

                        using (var hiBrush = new SolidBrush(Color.FromArgb(55, 255, 255, 255)))
                            g.FillEllipse(hiBrush, bowlRect.Left + bowlRect.Width * 0.15f, bowlRect.Top + bowlRect.Height * 0.12f,
                                bowlRect.Width * 0.18f, bowlRect.Height * 0.55f);
                        g.Clip = prevClip;

                        using (var outlinePen = new Pen(isHovered ? Color.FromArgb(14, 165, 233) : Color.FromArgb(30, 58, 92), isHovered ? 2.8f : 1.8f))
                            g.DrawPath(outlinePen, bowlPath);
                    }

                    using (var roofPen = new Pen(Color.FromArgb(45, 70, 98), 1.4f))
                    {
                        float railW = w * 0.24f;
                        g.DrawLine(roofPen, centerX - railW / 2f, yTop - 6f, centerX + railW / 2f, yTop - 6f);
                        g.DrawLine(roofPen, centerX - railW / 2f, yTop - 6f, centerX - railW / 2f, yTop + 1f);
                        g.DrawLine(roofPen, centerX + railW / 2f, yTop - 6f, centerX + railW / 2f, yTop + 1f);
                        g.DrawLine(roofPen, centerX, yTop - 12f, centerX, yTop);
                    }

                    if (!string.IsNullOrWhiteSpace(model.Capacity) && bowlRect.Width > 72f)
                    {
                        using var capFont = new Font("Segoe UI Semibold", Math.Max(7.5f, Math.Min(10.5f, bowlRect.Width * 0.085f)), FontStyle.Bold);
                        using var capBrush = new SolidBrush(Color.White);
                        using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                        g.DrawString(model.Capacity.ToUpperInvariant(), capFont, capBrush,
                            new RectangleF(bowlRect.X, bowlRect.Y + bowlRect.Height * 0.42f, bowlRect.Width, bowlRect.Height * 0.28f), sf);
                    }

                    segRects.Add((seg, bowlRect, i));
                }
                else
                {
                    float w = Math.Max(14f, (float)(seg.Diameter * pxPerFt));
                    RectangleF cylRect = new RectangleF(centerX - w / 2f, yTop, w, segH);

                    using (var brush = CreateMetallicSteelBrush(cylRect, isHovered, isBowl: false))
                        g.FillRectangle(brush, cylRect);
                    using (var pen = new Pen(isHovered ? Color.FromArgb(14, 165, 233) : Color.FromArgb(45, 70, 98), isHovered ? 2.5f : 1.3f))
                        g.DrawRectangle(pen, cylRect.X, cylRect.Y, cylRect.Width, cylRect.Height);

                    segRects.Add((seg, cylRect, i));
                }
            }
        }

        private static void DrawMultiColumnSuperstructure(
            Graphics g,
            List<SegmentProperties> ordered,
            float centerX,
            float gradeY,
            float pxPerFt,
            TankViewportSnapshot model,
            int hoveredIdx,
            List<(SegmentProperties seg, RectangleF bounds, int index)> segRects)
        {
            var tankEntry = ordered.Select((s, idx) => (s, idx)).FirstOrDefault(x => x.s.SegmentType == "Tanks");
            var tankSeg = tankEntry.s;
            float spanW = tankSeg != null && tankSeg.Diameter > 0 ? (float)(tankSeg.Diameter * 0.88 * pxPerFt) : 130f;

            // Precompute tank bowl geometry so legs & central riser always connect cleanly into the bowl underside
            bool hasBowl = tankSeg != null;
            float bowlBottomY = hasBowl ? gradeY - (float)(tankSeg!.HeightInitial * pxPerFt) : gradeY;
            float bowlTopY = hasBowl ? gradeY - (float)(tankSeg!.HeightFinal * pxPerFt) : gradeY;
            float bowlH = hasBowl ? Math.Max(10f, bowlBottomY - bowlTopY) : 0f;

            // 1. Draw outer legs (Cylinder segments) & cross-bracing BEHIND the tank bowl
            var cylSegs = ordered.Select((s, idx) => (s, idx)).Where(x => x.s.SegmentType == "Cylinder").ToList();
            if (cylSegs.Count > 0)
            {
                float legBottomY = gradeY - (float)(cylSegs.Min(x => x.s.HeightInitial) * pxPerFt);
                float rawLegTopY = gradeY - (float)(cylSegs.Max(x => x.s.HeightFinal) * pxPerFt);
                // Tuck top of columns cleanly behind the curved torospherical bowl knuckle
                float legVisualTopY = hasBowl
                    ? Math.Min(rawLegTopY, bowlBottomY - bowlH * 0.24f)
                    : rawLegTopY;

                double legDiamFt = cylSegs[0].s.Diameter > 8.0 ? cylSegs[0].s.Diameter / 12.0 : cylSegs[0].s.Diameter;
                float legW = Math.Max(5.5f, Math.Min(18f, (float)(legDiamFt * pxPerFt)));
                float topSpan = spanW * 0.90f;

                int tiers = Math.Max(2, Math.Min(4, cylSegs.Count));
                float braceTopY = hasBowl ? Math.Max(rawLegTopY, bowlBottomY) : rawLegTopY;
                float tierH = Math.Max(8f, (legBottomY - braceTopY) / tiers);

                using (var bracePen = new Pen(Color.FromArgb(100, 122, 148), 1.3f))
                using (var strutPen = new Pen(Color.FromArgb(51, 75, 102), 2.2f))
                {
                    for (int t = 0; t < tiers; t++)
                    {
                        float y1 = braceTopY + t * tierH;
                        float y2 = braceTopY + (t + 1) * tierH;
                        float f1 = (legBottomY - legVisualTopY) > 1f ? (y1 - legVisualTopY) / (legBottomY - legVisualTopY) : 0f;
                        float f2 = (legBottomY - legVisualTopY) > 1f ? (y2 - legVisualTopY) / (legBottomY - legVisualTopY) : 1f;
                        float xL1 = centerX - (topSpan + (spanW - topSpan) * f1) / 2f;
                        float xR1 = centerX + (topSpan + (spanW - topSpan) * f1) / 2f;
                        float xL2 = centerX - (topSpan + (spanW - topSpan) * f2) / 2f;
                        float xR2 = centerX + (topSpan + (spanW - topSpan) * f2) / 2f;

                        g.DrawLine(bracePen, xL1, y1, xR2, y2);
                        g.DrawLine(bracePen, xR1, y1, xL2, y2);
                        if (t > 0)
                            g.DrawLine(strutPen, xL1, y1, xR1, y1);
                    }
                }

                double maxCylH = cylSegs.Max(x => x.s.HeightFinal);
                foreach (var (seg, idx) in cylSegs)
                {
                    bool isHovered = (idx == hoveredIdx);
                    float yBot = gradeY - (float)(seg.HeightInitial * pxPerFt);
                    float yTop = gradeY - (float)(seg.HeightFinal * pxPerFt);
                    float drawTopY = (hasBowl && Math.Abs(seg.HeightFinal - maxCylH) < 1e-3) ? legVisualTopY : yTop;

                    float fTop = (legBottomY - legVisualTopY) > 1f ? (drawTopY - legVisualTopY) / (legBottomY - legVisualTopY) : 0f;
                    float fBot = (legBottomY - legVisualTopY) > 1f ? (yBot - legVisualTopY) / (legBottomY - legVisualTopY) : 1f;
                    float halfTop = (topSpan + (spanW - topSpan) * fTop) / 2f;
                    float halfBot = (topSpan + (spanW - topSpan) * fBot) / 2f;

                    using (var legPen = new Pen(isHovered ? Color.FromArgb(14, 165, 233) : Color.FromArgb(62, 88, 118), Math.Max(5f, legW)))
                    {
                        g.DrawLine(legPen, centerX - halfTop, drawTopY, centerX - halfBot, yBot);
                        g.DrawLine(legPen, centerX + halfTop, drawTopY, centerX + halfBot, yBot);
                    }
                    using (var hiPen = new Pen(Color.FromArgb(140, 226, 238, 250), Math.Max(1.5f, legW * 0.25f)))
                    {
                        g.DrawLine(hiPen, centerX - halfTop - 1f, drawTopY, centerX - halfBot - 1f, yBot);
                        g.DrawLine(hiPen, centerX + halfTop - 1f, drawTopY, centerX + halfBot - 1f, yBot);
                    }

                    RectangleF bounds = new RectangleF(centerX - halfBot - legW / 2f, yTop, halfBot * 2f + legW, Math.Max(6f, yBot - yTop));
                    segRects.Add((seg, bounds, idx));
                }
            }

            // 2. Draw central Riser segments BEFORE the tank bowl, ensuring the top-most riser
            //    connects continuously all the way up into the underside of the tank bowl (fixes 400K/500K gap!)
            var riserSegs = ordered.Select((s, idx) => (s, idx))
                .Where(x => x.s.SegmentType != "Cylinder" && x.s.SegmentType != "Tanks")
                .OrderBy(x => x.s.HeightInitial)
                .ToList();

            if (riserSegs.Count > 0)
            {
                double maxRiserFinal = riserSegs.Max(x => x.s.HeightFinal);
                // Connect smoothly into the bottom of the tank bowl (or top of columns if bowl not added yet)
                float riserTargetTopY = hasBowl
                    ? bowlBottomY - Math.Min(bowlH * 0.14f, 10f)
                    : (cylSegs.Count > 0 ? gradeY - (float)(cylSegs.Max(x => x.s.HeightFinal) * pxPerFt) : gradeY);

                for (int r = 0; r < riserSegs.Count; r++)
                {
                    var (seg, idx) = riserSegs[r];
                    bool isHovered = (idx == hoveredIdx);
                    bool isTopRiser = (r == riserSegs.Count - 1) || Math.Abs(seg.HeightFinal - maxRiserFinal) < 1e-3;

                    float yBot = gradeY - (float)(seg.HeightInitial * pxPerFt);
                    float yTop = gradeY - (float)(seg.HeightFinal * pxPerFt);
                    float drawTopY = (isTopRiser && (hasBowl || cylSegs.Count > 0))
                        ? Math.Min(yTop, riserTargetTopY)
                        : yTop;

                    // Also close any tiny visual seam to the next riser segment above
                    if (!isTopRiser && r + 1 < riserSegs.Count)
                    {
                        float nextBotY = gradeY - (float)(riserSegs[r + 1].s.HeightInitial * pxPerFt);
                        if (drawTopY > nextBotY) drawTopY = nextBotY;
                    }

                    float drawH = Math.Max(6f, yBot - drawTopY);
                    double riserDiamFt = seg.Diameter > 12.0 ? seg.Diameter / 12.0 : seg.Diameter;
                    float w = Math.Max(10f, Math.Min(spanW * 0.28f, (float)(riserDiamFt * pxPerFt)));
                    RectangleF rRect = new RectangleF(centerX - w / 2f, drawTopY, w, drawH);

                    using (var brush = CreateMetallicSteelBrush(rRect, isHovered, isBowl: false))
                        g.FillRectangle(brush, rRect);
                    using (var pen = new Pen(isHovered ? Color.FromArgb(14, 165, 233) : Color.FromArgb(45, 70, 98), isHovered ? 2.4f : 1.3f))
                        g.DrawRectangle(pen, rRect.X, rRect.Y, rRect.Width, rRect.Height);

                    // Hit region uses the actual segment elevation range for accurate hover callouts
                    RectangleF hitRect = new RectangleF(centerX - w / 2f, yTop, w, Math.Max(6f, yBot - yTop));
                    segRects.Add((seg, hitRect, idx));
                }
            }

            // 3. Draw the Tank Bowl LAST so its crisp shell overlaps the riser collar & column knuckles cleanly
            for (int i = 0; i < ordered.Count; i++)
            {
                var seg = ordered[i];
                if (seg.SegmentType != "Tanks") continue;

                bool isHovered = (i == hoveredIdx);
                float yBot = gradeY - (float)(seg.HeightInitial * pxPerFt);
                float yTop = gradeY - (float)(seg.HeightFinal * pxPerFt);
                float segH = Math.Max(6f, yBot - yTop);

                float w = Math.Max(56f, (float)(seg.Diameter * pxPerFt));
                RectangleF bowlRect = new RectangleF(centerX - w / 2f, yTop, w, segH);

                using (GraphicsPath bowlPath = CreateMultiLegBowlPath(bowlRect))
                {
                    using (var shellBrush = CreateMetallicSteelBrush(bowlRect, isHovered, isBowl: true))
                        g.FillPath(shellBrush, bowlPath);

                    var prevClip = g.Clip;
                    g.SetClip(bowlPath, CombineMode.Intersect);
                    float waterTopY = bowlRect.Top + bowlRect.Height * 0.22f;
                    RectangleF waterRect = new RectangleF(bowlRect.Left, waterTopY, bowlRect.Width, Math.Max(4f, bowlRect.Bottom - waterTopY));
                    using (var waterBrush = new LinearGradientBrush(
                        waterRect,
                        Color.FromArgb(135, 56, 189, 248),
                        Color.FromArgb(185, 14, 116, 185),
                        LinearGradientMode.Vertical))
                    {
                        g.FillRectangle(waterBrush, waterRect);
                    }
                    using (var hwlPen = new Pen(Color.FromArgb(220, 3, 105, 161), 1.4f) { DashStyle = DashStyle.Dash })
                        g.DrawLine(hwlPen, bowlRect.Left, waterTopY, bowlRect.Right, waterTopY);
                    g.Clip = prevClip;

                    using (var outlinePen = new Pen(isHovered ? Color.FromArgb(14, 165, 233) : Color.FromArgb(30, 58, 92), isHovered ? 2.8f : 1.8f))
                        g.DrawPath(outlinePen, bowlPath);
                }

                using (var walkPen = new Pen(Color.FromArgb(51, 65, 85), 2.2f))
                    g.DrawLine(walkPen, bowlRect.Left - 8f, bowlRect.Top + bowlRect.Height * 0.72f, bowlRect.Right + 8f, bowlRect.Top + bowlRect.Height * 0.72f);

                if (!string.IsNullOrWhiteSpace(model.Capacity) && bowlRect.Width > 72f)
                {
                    using var capFont = new Font("Segoe UI Semibold", Math.Max(7.5f, Math.Min(10.5f, bowlRect.Width * 0.085f)), FontStyle.Bold);
                    using var capBrush = new SolidBrush(Color.White);
                    using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    g.DrawString(model.Capacity.ToUpperInvariant(), capFont, capBrush,
                        new RectangleF(bowlRect.X, bowlRect.Y + bowlRect.Height * 0.36f, bowlRect.Width, bowlRect.Height * 0.30f), sf);
                }

                segRects.Add((seg, bowlRect, i));
            }

            segRects.Sort((a, b) => a.index.CompareTo(b.index));
        }

        private static LinearGradientBrush CreateMetallicSteelBrush(RectangleF rect, bool isHovered, bool isBowl)
        {
            RectangleF safeRect = new RectangleF(rect.X, rect.Y, Math.Max(2f, rect.Width), Math.Max(2f, rect.Height));
            var brush = new LinearGradientBrush(safeRect, Color.White, Color.Gray, LinearGradientMode.Horizontal);
            ColorBlend cb = new ColorBlend();
            cb.Positions = new float[] { 0.0f, 0.24f, 0.55f, 0.85f, 1.0f };
            if (isHovered)
            {
                cb.Colors = new Color[]
                {
                    Color.FromArgb(186, 230, 253),
                    Color.FromArgb(240, 249, 255),
                    Color.FromArgb(147, 197, 253),
                    Color.FromArgb(96, 165, 250),
                    Color.FromArgb(59, 130, 246)
                };
            }
            else if (isBowl)
            {
                cb.Colors = new Color[]
                {
                    Color.FromArgb(204, 222, 238),
                    Color.FromArgb(248, 252, 255),
                    Color.FromArgb(215, 230, 244),
                    Color.FromArgb(164, 192, 218),
                    Color.FromArgb(132, 164, 194)
                };
            }
            else
            {
                cb.Colors = new Color[]
                {
                    Color.FromArgb(186, 202, 218),
                    Color.FromArgb(240, 245, 250),
                    Color.FromArgb(196, 210, 224),
                    Color.FromArgb(148, 168, 190),
                    Color.FromArgb(118, 140, 164)
                };
            }
            brush.InterpolationColors = cb;
            return brush;
        }

        private static GraphicsPath CreateSpheroidPath(RectangleF r)
        {
            var path = new GraphicsPath();
            float rx = r.Width * 0.48f;
            float ry = r.Height * 0.48f;
            float d = Math.Min(rx, ry);
            path.AddArc(r.Left, r.Top, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Top, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static GraphicsPath CreateMultiLegBowlPath(RectangleF r)
        {
            var path = new GraphicsPath();
            float roofH = r.Height * 0.28f;
            float botH = r.Height * 0.28f;
            path.AddArc(r.Left, r.Top, r.Width, roofH * 2f, 180, 180);
            path.AddLine(r.Right, r.Top + roofH, r.Right, r.Bottom - botH);
            path.AddArc(r.Left, r.Bottom - botH * 2f, r.Width, botH * 2f, 0, 180);
            path.CloseFigure();
            return path;
        }

        private static void DrawOverallHeightDimension(Graphics g, float dimX, float topY, float gradeY, double totalHeightFt)
        {
            using (var pen = new Pen(Color.FromArgb(51, 65, 85), 1.3f))
            using (var tickPen = new Pen(Color.FromArgb(148, 163, 184), 1f) { DashStyle = DashStyle.Dot })
            {
                g.DrawLine(tickPen, dimX - 6f, topY, dimX + 36f, topY);
                g.DrawLine(tickPen, dimX - 6f, gradeY, dimX + 36f, gradeY);

                AdjustableArrowCap cap = new AdjustableArrowCap(4, 5);
                pen.CustomStartCap = cap;
                pen.CustomEndCap = cap;
                g.DrawLine(pen, dimX, topY + 2f, dimX, gradeY - 2f);
            }

            string text = $"H = {totalHeightFt:0.##} ft";
            using (var font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold))
            {
                SizeF sz = g.MeasureString(text, font);
                float midY = (topY + gradeY) / 2f;
                RectangleF pill = new RectangleF(dimX - sz.Width / 2f - 6f, midY - sz.Height / 2f - 3f, sz.Width + 12f, sz.Height + 6f);
                using var bg = new SolidBrush(Color.White);
                using var border = new Pen(Color.FromArgb(148, 163, 184), 1f);
                using var txt = new SolidBrush(Color.FromArgb(30, 41, 59));
                g.FillRectangle(bg, pill);
                g.DrawRectangle(border, pill.X, pill.Y, pill.Width, pill.Height);
                g.DrawString(text, font, txt, pill.X + 6f, pill.Y + 3f);
            }
        }

        private static void DrawLoadVectors(Graphics g, float centerX, float topY, float gradeY, float maxHalfW, float dimX, TankViewportSnapshot model, float zoom)
        {
            if (model.HasWind)
            {
                float arrowRight = dimX - 18f;
                float arrowLen = Math.Max(28f, 36f * zoom);
                using var windPen = new Pen(Color.FromArgb(2, 132, 199), 2.0f);
                windPen.CustomEndCap = new AdjustableArrowCap(4, 5);
                using var wFont = new Font("Segoe UI", 7.75F, FontStyle.Bold);
                using var wBrush = new SolidBrush(Color.FromArgb(3, 105, 161));

                int count = 4;
                for (int i = 0; i < count; i++)
                {
                    float y = topY + (gradeY - topY) * (0.12f + i * 0.24f);
                    g.DrawLine(windPen, arrowRight - arrowLen, y, arrowRight, y);
                }
                string wLbl = model.WindShearKips > 0 ? $"WIND\n{model.WindShearKips:0.#} k" : "WIND LOAD";
                g.DrawString(wLbl, wFont, wBrush, arrowRight - arrowLen - 4f, topY + (gradeY - topY) * 0.02f);
            }

            if (model.HasSnow || model.HasLive)
            {
                using var snowPen = new Pen(Color.FromArgb(13, 148, 136), 1.8f);
                snowPen.CustomEndCap = new AdjustableArrowCap(3.5f, 4.5f);
                using var sFont = new Font("Segoe UI", 7.5F, FontStyle.Bold);
                using var sBrush = new SolidBrush(Color.FromArgb(15, 118, 110));
                using var sf = new StringFormat { Alignment = StringAlignment.Center };

                float yStart = topY - 34f;
                float yEnd = topY - 12f;
                float spread = Math.Min(maxHalfW * 0.65f, 56f);
                for (int i = -1; i <= 1; i++)
                {
                    float x = centerX + i * spread * 0.65f;
                    g.DrawLine(snowPen, x, yStart, x, yEnd);
                }
                string sLbl = (model.HasSnow && model.HasLive) ? "SNOW + ROOF LIVE" : (model.HasSnow ? "SNOW LOAD" : "ROOF LIVE");
                g.DrawString(sLbl, sFont, sBrush, centerX, yStart - 14f, sf);
            }

            if (model.HasSeismic || model.GoverningVu > 0)
            {
                float arrowRight = dimX - 18f;
                float arrowLen = Math.Max(34f, 42f * zoom);
                using var seisPen = new Pen(Color.FromArgb(220, 38, 38), 2.3f);
                seisPen.CustomEndCap = new AdjustableArrowCap(4.5f, 5.5f);
                using var sFont = new Font("Segoe UI", 7.75F, FontStyle.Bold);
                using var sBrush = new SolidBrush(Color.FromArgb(185, 28, 28));

                g.DrawLine(seisPen, arrowRight - arrowLen, gradeY - 8f, arrowRight, gradeY - 8f);
                string vLbl = model.GoverningVu > 0 ? $"Vu = {model.GoverningVu:0.#} k" : "SEISMIC";
                g.DrawString(vLbl, sFont, sBrush, arrowRight - arrowLen - 4f, gradeY - 24f);
            }
        }

        private static void DrawSegmentCallouts(
            Graphics g,
            List<(SegmentProperties seg, RectangleF bounds, int index)> segRects,
            float calloutAnchorX,
            float topY,
            float gradeY,
            int hoveredIdx,
            List<SegmentHitRegion> hits)
        {
            float leaderKneeX = calloutAnchorX + 16f;
            float pillX = calloutAnchorX + 34f;
            var placedRects = new List<RectangleF>();

            var topDown = segRects.OrderBy(item => item.bounds.Top + item.bounds.Height / 2f).ToList();

            foreach (var item in topDown)
            {
                var seg = item.seg;
                bool isHovered = (item.index == hoveredIdx);
                float segMidY = item.bounds.Top + item.bounds.Height / 2f;
                float pillCenterY = Math.Max(topY + 12f, segMidY);

                while (placedRects.Any(r => Math.Abs((r.Top + r.Height / 2f) - pillCenterY) < 27f))
                {
                    pillCenterY += 28f;
                }

                double segH = Math.Round(seg.HeightFinal - seg.HeightInitial, 2);
                double segD = Math.Round(seg.DiameterFinal ?? seg.Diameter, 2);
                string labelText = $"{seg.SegmentName} ({seg.SegmentType})  |  H={segH:0.##}'  D={segD:0.##}'  t={seg.Thickness:0.###}\"";

                Color typeAccent = seg.SegmentType == "Tanks"
                    ? Color.FromArgb(2, 132, 199)
                    : (seg.SegmentType == "Base" ? Color.FromArgb(79, 141, 149) : Color.FromArgb(71, 85, 105));

                using var font = new Font("Segoe UI", 8.4F, isHovered ? FontStyle.Bold : FontStyle.Regular);
                SizeF textSize = g.MeasureString(labelText, font);
                RectangleF pillRect = new RectangleF(pillX, pillCenterY - textSize.Height / 2f - 4f, textSize.Width + 20f, textSize.Height + 8f);

                float startX = item.bounds.Right + 4f;
                using (var leaderPen = new Pen(isHovered ? Color.FromArgb(14, 165, 233) : Color.FromArgb(148, 163, 184), isHovered ? 2.0f : 1.15f))
                {
                    g.DrawLine(leaderPen, startX, segMidY, leaderKneeX, segMidY);
                    g.DrawLine(leaderPen, leaderKneeX, segMidY, pillX, pillCenterY);
                }
                using (var dotBrush = new SolidBrush(isHovered ? Color.FromArgb(14, 165, 233) : typeAccent))
                {
                    g.FillEllipse(dotBrush, startX - 3f, segMidY - 3f, 6f, 6f);
                }

                Color pillBg = isHovered ? Color.FromArgb(22, 78, 122) : Color.White;
                Color pillBorder = isHovered ? Color.FromArgb(14, 165, 233) : Color.FromArgb(203, 213, 225);
                Color pillText = isHovered ? Color.White : Color.FromArgb(30, 41, 59);

                using (var bgBrush = new SolidBrush(pillBg))
                using (var accentBrush = new SolidBrush(isHovered ? Color.FromArgb(56, 189, 248) : typeAccent))
                using (var borderPen = new Pen(pillBorder, isHovered ? 1.6f : 1f))
                using (var txtBrush = new SolidBrush(pillText))
                {
                    g.FillRectangle(bgBrush, pillRect);
                    g.FillRectangle(accentBrush, pillRect.X, pillRect.Y, 4f, pillRect.Height);
                    g.DrawRectangle(borderPen, pillRect.X, pillRect.Y, pillRect.Width, pillRect.Height);
                    g.DrawString(labelText, font, txtBrush, pillRect.X + 10f, pillRect.Y + 4f);
                }

                placedRects.Add(pillRect);
                hits.Add(new SegmentHitRegion
                {
                    Segment = seg,
                    ShapeBounds = item.bounds,
                    LabelBounds = pillRect,
                    HighlightKey = item.index
                });
            }
        }

        private static void DrawColorLegend(Graphics g, Rectangle viewport)
        {
            int x = 16;
            int y = viewport.Height - 54;
            if (y < 20) return;

            var items = new (Color c, string label)[]
            {
                (Color.FromArgb(170, 194, 218), "Steel Shell"),
                (Color.FromArgb(56, 189, 248), "Water Storage"),
                (Color.FromArgb(160, 174, 192), "Concrete Found."),
                (Color.FromArgb(2, 132, 199), "Wind"),
                (Color.FromArgb(220, 38, 38), "Base Shear")
            };

            using var font = new Font("Segoe UI", 7.75F, FontStyle.Regular);
            using var txtBrush = new SolidBrush(Color.FromArgb(71, 85, 105));
            foreach (var it in items)
            {
                using var sw = new SolidBrush(it.c);
                using var border = new Pen(Color.FromArgb(100, 116, 139), 0.8f);
                g.FillRectangle(sw, x, y + 2, 11, 11);
                g.DrawRectangle(border, x, y + 2, 11, 11);
                g.DrawString(it.label, font, txtBrush, x + 15, y);
                x += (int)g.MeasureString(it.label, font).Width + 28;
            }
        }

        private static void DrawEmptyViewportGuide(Graphics g, Rectangle bounds)
        {
            int cardW = 460;
            int cardH = 150;
            int cx = (bounds.Width - cardW) / 2;
            int cy = (bounds.Height - cardH) / 2;
            Rectangle card = new Rectangle(cx, cy, cardW, cardH);

            using (var bg = new SolidBrush(Color.White))
            using (var border = new Pen(Color.FromArgb(203, 213, 225), 1.5f) { DashStyle = DashStyle.Dash })
            {
                g.FillRectangle(bg, card);
                g.DrawRectangle(border, card);
            }

            using var titleFont = new Font("Segoe UI Semibold", 13.5F, FontStyle.Bold);
            using var bodyFont = new Font("Segoe UI", 9.5F, FontStyle.Regular);
            using var titleBrush = new SolidBrush(Color.FromArgb(22, 43, 68));
            using var bodyBrush = new SolidBrush(Color.FromArgb(95, 110, 128));
            using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

            g.DrawString("No Tank Model Loaded Yet", titleFont, titleBrush, new RectangleF(cx, cy + 28, cardW, 34), sf);
            g.DrawString("Click 'Define Segments' in the left Workflow Navigator\nto build your shaded tank model and interactive elevation.",
                bodyFont, bodyBrush, new RectangleF(cx + 20, cy + 68, cardW - 40, 56), sf);
        }
    }
}

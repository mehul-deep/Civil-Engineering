using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace WaterTankTool_WFA
{
    public partial class TankTypeSelectionForm : Form
    {
        public TankType SelectedTankType { get; private set; } = TankType.None;

        private readonly System.Windows.Forms.Timer _animTimer;
        private Bitmap? _singleImgCache;
        private Bitmap? _multiImgCache;

        // Animation state (all driven smoothly at 60fps, zero idle lag)
        private float _entranceTime = 0f;     // seconds since Shown
        private bool _entranceDone = false;
        private float _ambientPulse = 0f;

        private float _hoverSingle = 0f;
        private float _hoverMulti = 0f;
        private int _hoveredIndex = -1;       // -1 = none, 0 = Single, 1 = Multi
        private int _pressedIndex = -1;
        private int _keyboardFocusIndex = -1; // arrow-key selection support

        private RectangleF _cardSingleRect;
        private RectangleF _cardMultiRect;

        public TankTypeSelectionForm()
        {
            InitializeComponent();

            this.Text = "Maguire Water Tank Design Tool — Select Configuration";
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.ClientSize = new Size(960, 610);
            this.BackColor = Color.FromArgb(10, 25, 47);
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.ShowIcon = false;
            this.Font = new Font("Segoe UI", 10F);
            this.KeyPreview = true;
            this.Opacity = 0.0;

            this.SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            this.UpdateStyles();

            PrepareCachedImages();
            ComputeCardRects();

            _animTimer = new System.Windows.Forms.Timer { Interval = 16 };
            _animTimer.Tick += AnimTimer_Tick;

            this.Shown += (_, _) =>
            {
                _entranceTime = 0f;
                _entranceDone = false;
                _animTimer.Start();
            };

            this.MouseMove += TankTypeSelectionForm_MouseMove;
            this.MouseLeave += (_, _) =>
            {
                _hoveredIndex = -1;
                _pressedIndex = -1;
                this.Cursor = Cursors.Default;
            };
            this.MouseDown += TankTypeSelectionForm_MouseDown;
            this.MouseUp += TankTypeSelectionForm_MouseUp;
            this.KeyDown += TankTypeSelectionForm_KeyDown;

            this.FormClosed += (_, _) =>
            {
                _animTimer.Stop();
                _animTimer.Dispose();
                _singleImgCache?.Dispose();
                _multiImgCache?.Dispose();
            };
        }

        private void PrepareCachedImages()
        {
            // Pre-crop high-resolution resources ONCE into crisp 840x500 bitmaps so 60fps hover zoom is <1ms/frame!
            _singleImgCache = CreateCoverCroppedCache(Properties.Resources.Sheldon_IA_New_Tank_Paint_2, 840, 500, verticalBias: 0.35f);
            _multiImgCache = CreateCoverCroppedCache(Properties.Resources.Katy, 840, 500, verticalBias: 0.42f);
        }

        private static Bitmap? CreateCoverCroppedCache(Image? src, int targetW, int targetH, float verticalBias)
        {
            if (src == null) return null;
            var bmp = new Bitmap(targetW, targetH);
            using (var g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;

                float srcRatio = (float)src.Width / Math.Max(1, src.Height);
                float dstRatio = (float)targetW / targetH;
                RectangleF srcRect;
                if (srcRatio > dstRatio)
                {
                    float cropW = src.Height * dstRatio;
                    srcRect = new RectangleF((src.Width - cropW) * 0.5f, 0, cropW, src.Height);
                }
                else
                {
                    float cropH = src.Width / dstRatio;
                    float cropY = Math.Max(0, Math.Min(src.Height - cropH, (src.Height - cropH) * verticalBias));
                    srcRect = new RectangleF(0, cropY, src.Width, cropH);
                }

                g.DrawImage(src, new RectangleF(0, 0, targetW, targetH), srcRect, GraphicsUnit.Pixel);
            }
            return bmp;
        }

        private void ComputeCardRects()
        {
            int marginX = 46;
            int gap = 28;
            int cardW = (ClientSize.Width - marginX * 2 - gap) / 2;
            int cardTop = 148;
            int cardH = ClientSize.Height - cardTop - 58;

            _cardSingleRect = new RectangleF(marginX, cardTop, cardW, cardH);
            _cardMultiRect = new RectangleF(marginX + cardW + gap, cardTop, cardW, cardH);
        }

        private void AnimTimer_Tick(object? sender, EventArgs e)
        {
            const float dt = 0.016f;
            _ambientPulse += dt * 2.2f;

            if (!_entranceDone)
            {
                _entranceTime += dt;
                float fadeT = Math.Clamp(_entranceTime / 0.22f, 0f, 1f);
                this.Opacity = EaseOutCubic(fadeT);

                if (_entranceTime >= 0.65f)
                {
                    this.Opacity = 1.0;
                    _entranceDone = true;
                }
            }

            float targetSingle = (_hoveredIndex == 0 || _keyboardFocusIndex == 0) ? 1f : 0f;
            float targetMulti = (_hoveredIndex == 1 || _keyboardFocusIndex == 1) ? 1f : 0f;

            _hoverSingle += (targetSingle - _hoverSingle) * 0.22f;
            _hoverMulti += (targetMulti - _hoverMulti) * 0.22f;
            if (Math.Abs(_hoverSingle - targetSingle) < 0.005f) _hoverSingle = targetSingle;
            if (Math.Abs(_hoverMulti - targetMulti) < 0.005f) _hoverMulti = targetMulti;

            this.Invalidate();
        }

        private void TankTypeSelectionForm_MouseMove(object? sender, MouseEventArgs e)
        {
            int hit = HitTestCard(e.Location);
            if (hit != _hoveredIndex)
            {
                _hoveredIndex = hit;
                if (hit >= 0) _keyboardFocusIndex = -1;
                this.Cursor = hit >= 0 ? Cursors.Hand : Cursors.Default;
            }
        }

        private void TankTypeSelectionForm_MouseDown(object? sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            _pressedIndex = HitTestCard(e.Location);
            if (_pressedIndex >= 0) this.Invalidate();
        }

        private void TankTypeSelectionForm_MouseUp(object? sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            int hit = HitTestCard(e.Location);
            int pressed = _pressedIndex;
            _pressedIndex = -1;

            if (hit >= 0 && hit == pressed)
            {
                SelectConfiguration(hit == 0 ? TankType.SingleColumn : TankType.MultiColumn);
            }
            else
            {
                this.Invalidate();
            }
        }

        private void TankTypeSelectionForm_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                this.DialogResult = DialogResult.Cancel;
            }
            else if (e.KeyCode == Keys.D1 || e.KeyCode == Keys.NumPad1)
            {
                SelectConfiguration(TankType.SingleColumn);
            }
            else if (e.KeyCode == Keys.D2 || e.KeyCode == Keys.NumPad2)
            {
                SelectConfiguration(TankType.MultiColumn);
            }
            else if (e.KeyCode == Keys.Left)
            {
                _keyboardFocusIndex = 0;
                _hoveredIndex = -1;
            }
            else if (e.KeyCode == Keys.Right)
            {
                _keyboardFocusIndex = 1;
                _hoveredIndex = -1;
            }
            else if (e.KeyCode == Keys.Enter && _keyboardFocusIndex >= 0)
            {
                SelectConfiguration(_keyboardFocusIndex == 0 ? TankType.SingleColumn : TankType.MultiColumn);
            }
        }

        private int HitTestCard(Point pt)
        {
            if (_cardSingleRect.Contains(pt)) return 0;
            if (_cardMultiRect.Contains(pt)) return 1;
            return -1;
        }

        private void SelectConfiguration(TankType tankType)
        {
            AppState.CurrentTankType = tankType;
            if (tankType == TankType.MultiColumn && AppState.NoOfColumns <= 1)
            {
                AppState.NoOfColumns = 4;
            }
            SelectedTankType = tankType;
            this.DialogResult = DialogResult.OK;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.InterpolationMode = InterpolationMode.HighQualityBilinear;

            Rectangle cr = ClientRectangle;
            if (cr.Width <= 0 || cr.Height <= 0) return;

            // 1. Rich dark-navy executive gradient backdrop
            using (var bg = new LinearGradientBrush(cr, Color.FromArgb(8, 22, 42), Color.FromArgb(17, 43, 76), LinearGradientMode.ForwardDiagonal))
                g.FillRectangle(bg, cr);

            // 2. Subtle architectural engineering blueprint grid
            using (var gridPen = new Pen(Color.FromArgb(14, 148, 198, 255), 1f))
            {
                for (int x = 0; x < cr.Width; x += 32)
                    g.DrawLine(gridPen, x, 0, x, cr.Height);
                for (int y = 0; y < cr.Height; y += 32)
                    g.DrawLine(gridPen, 0, y, cr.Width, y);
            }

            // 3. Soft dynamic ambient radial glow behind hovered card
            DrawAmbientGlow(g, _cardSingleRect, Color.FromArgb(14, 165, 233), 0.14f + 0.22f * _hoverSingle);
            DrawAmbientGlow(g, _cardMultiRect, Color.FromArgb(16, 185, 129), 0.14f + 0.22f * _hoverMulti);

            // 4. Top Accent Bar (animated shimmer sweep)
            float headerT = EaseOutCubic(Math.Clamp(_entranceTime / 0.45f, 0f, 1f));
            float barW = cr.Width * Math.Max(0.05f, headerT);
            using (var topBar = new LinearGradientBrush(
                new RectangleF(0, 0, Math.Max(10f, barW), 4f),
                Color.FromArgb(14, 165, 233), Color.FromArgb(16, 185, 129), LinearGradientMode.Horizontal))
            {
                g.FillRectangle(topBar, (cr.Width - barW) * 0.5f, 0, barW, 4f);
            }

            // 5. Branded Executive Header
            DrawHeader(g, cr, headerT);

            // 6. Two Animated Hero Selection Cards (with staggered entrance glide-up!)
            float c1Enter = EaseOutCubic(Math.Clamp((_entranceTime - 0.06f) / 0.36f, 0f, 1f));
            float c2Enter = EaseOutCubic(Math.Clamp((_entranceTime - 0.16f) / 0.36f, 0f, 1f));

            DrawSelectionCard(
                g,
                _cardSingleRect,
                _singleImgCache,
                badgeText: "SINGLE-LEG  •  PEDESTAL / SPHEROID",
                title: "Single-Leg Column",
                description: "Pedestal & spheroid elevated tanks with circular base plate, annular ring-wall & ring-wall footing design.",
                tags: new[] { "50K – 500K Gal", "Annular Ring-Wall", "API 650 / ACI 318" },
                ctaText: "Launch Single-Leg Workspace",
                accent: Color.FromArgb(14, 165, 233),
                accentBright: Color.FromArgb(56, 189, 248),
                hoverT: _hoverSingle,
                enterT: c1Enter,
                isPressed: _pressedIndex == 0);

            DrawSelectionCard(
                g,
                _cardMultiRect,
                _multiImgCache,
                badgeText: "MULTI-LEG  •  TUBULAR COLUMNS",
                title: "Multi-Leg Column",
                description: "Torospherical & double-ellipsoidal multi-leg tanks with central riser, concrete pedestals & spread footings.",
                tags: new[] { "50K – 500K Gal", "4+ Braced Legs", "Pedestals & Footings" },
                ctaText: "Launch Multi-Leg Workspace",
                accent: Color.FromArgb(16, 185, 129),
                accentBright: Color.FromArgb(52, 211, 153),
                hoverT: _hoverMulti,
                enterT: c2Enter,
                isPressed: _pressedIndex == 1);

            // 7. Executive Footer Bar
            DrawFooter(g, cr);
        }

        private void DrawAmbientGlow(Graphics g, RectangleF cardRect, Color color, float intensity)
        {
            if (intensity <= 0.01f) return;
            RectangleF glowRect = RectangleF.Inflate(cardRect, 90f, 70f);
            using var path = new GraphicsPath();
            path.AddEllipse(glowRect);
            using var pgb = new PathGradientBrush(path)
            {
                CenterColor = Color.FromArgb((int)(Math.Clamp(intensity, 0f, 0.55f) * 255), color),
                SurroundColors = new[] { Color.FromArgb(0, color) }
            };
            g.FillEllipse(pgb, glowRect);
        }

        private void DrawHeader(Graphics g, Rectangle cr, float enterT)
        {
            float cx = cr.Width * 0.5f;
            float slideY = (1f - enterT) * -10f;

            // Brand eyebrow pill with gently pulsing dot
            string brand = "MAGUIRE IRON   •   STRUCTURAL ENGINEERING SUITE";
            using (var bFont = new Font("Segoe UI Semibold", 8F, FontStyle.Bold))
            {
                SizeF bSz = g.MeasureString(brand, bFont);
                float pw = bSz.Width + 32f;
                RectangleF pill = new RectangleF(cx - pw / 2f, 22f + slideY, pw, 24f);
                using (var pp = CreateRoundedRect(pill, 12f))
                using (var pBg = new SolidBrush(Color.FromArgb(30, 56, 189, 248)))
                using (var pPen = new Pen(Color.FromArgb(90, 56, 189, 248), 1f))
                {
                    g.FillPath(pBg, pp);
                    g.DrawPath(pPen, pp);
                }

                float pulseAlpha = 160f + 95f * (float)(0.5 + 0.5 * Math.Sin(_ambientPulse));
                using (var dotB = new SolidBrush(Color.FromArgb((int)pulseAlpha, 56, 189, 248)))
                    g.FillEllipse(dotB, pill.X + 10f, pill.Y + 8.5f, 7f, 7f);

                using (var txtB = new SolidBrush(Color.FromArgb(208, 232, 255)))
                    g.DrawString(brand, bFont, txtB, pill.X + 22f, pill.Y + 4.5f);
            }

            // Main Title
            using (var tFont = new Font("Segoe UI Semibold", 21F, FontStyle.Bold))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center })
            using (var tBrush = new SolidBrush(Color.White))
            {
                g.DrawString("Select Water Tank Configuration", tFont, tBrush, new RectangleF(20, 54f + slideY, cr.Width - 40, 38f), sf);
            }

            // Subtitle
            using (var sFont = new Font("Segoe UI", 9.75F, FontStyle.Regular))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center })
            using (var sBrush = new SolidBrush(Color.FromArgb(164, 192, 220)))
            {
                g.DrawString("Choose your structural system to launch the workspace, load solver & ACI 318 foundation suite",
                    sFont, sBrush, new RectangleF(20, 95f + slideY, cr.Width - 40, 24f), sf);
            }

            // Subtle animated divider accent below subtitle
            float divW = 140f * enterT;
            using var divBrush = new LinearGradientBrush(
                new RectangleF(cx - Math.Max(4f, divW / 2f), 125f, Math.Max(8f, divW), 2.5f),
                Color.FromArgb(14, 165, 233), Color.FromArgb(16, 185, 129), LinearGradientMode.Horizontal);
            g.FillRectangle(divBrush, cx - divW / 2f, 125f, divW, 2.5f);
        }

        private void DrawSelectionCard(
            Graphics g,
            RectangleF baseRect,
            Bitmap? photo,
            string badgeText,
            string title,
            string description,
            string[] tags,
            string ctaText,
            Color accent,
            Color accentBright,
            float hoverT,
            float enterT,
            bool isPressed)
        {
            if (enterT <= 0.01f) return;

            float liftY = (1f - enterT) * 28f - hoverT * 6.5f + (isPressed ? 2.5f : 0f);
            RectangleF r = new RectangleF(baseRect.X, baseRect.Y + liftY, baseRect.Width, baseRect.Height);

            // Multi-layer soft elevation shadow
            for (int s = 3; s >= 1; s--)
            {
                float spread = s * (3.5f + hoverT * 2.5f);
                RectangleF sr = new RectangleF(r.X - spread * 0.35f, r.Y + s * (3.5f + hoverT * 1.5f), r.Width + spread * 0.7f, r.Height + spread * 0.45f);
                using var sp = CreateRoundedRect(sr, 16f);
                using var sb = new SolidBrush(Color.FromArgb((int)((24 + hoverT * 18) * enterT), 2, 8, 18));
                g.FillPath(sb, sp);
            }

            using var cardPath = CreateRoundedRect(r, 14f);

            // Clip card interior
            var prevClip = g.Clip;
            g.SetClip(cardPath, CombineMode.Intersect);

            // Card dark glass body background
            Color bodyTop = LerpColor(Color.FromArgb(15, 36, 62), Color.FromArgb(20, 48, 82), hoverT);
            Color bodyBot = LerpColor(Color.FromArgb(11, 27, 48), Color.FromArgb(15, 38, 66), hoverT);
            using (var cardBg = new LinearGradientBrush(r, bodyTop, bodyBot, LinearGradientMode.Vertical))
                g.FillRectangle(cardBg, r);

            // Top Photo Hero Zone (55% of card height) with silky 60fps zoom on hover!
            float photoH = r.Height * 0.54f;
            RectangleF photoArea = new RectangleF(r.X, r.Y, r.Width, photoH);
            if (photo != null)
            {
                var photoClip = g.Clip;
                g.SetClip(photoArea, CombineMode.Intersect);

                float zoom = 1.0f + 0.075f * hoverT;
                float zw = photoArea.Width * zoom;
                float zh = photoArea.Height * zoom;
                RectangleF zoomRect = new RectangleF(
                    photoArea.X - (zw - photoArea.Width) * 0.5f,
                    photoArea.Y - (zh - photoArea.Height) * 0.5f,
                    zw, zh);
                g.DrawImage(photo, zoomRect);

                // Subtle diagonal glass highlight sweep across image on hover
                if (hoverT > 0.02f)
                {
                    float sheenX = photoArea.Left - 80f + (photoArea.Width + 160f) * hoverT;
                    PointF[] sheenPoly =
                    {
                        new PointF(sheenX, photoArea.Top),
                        new PointF(sheenX + 52f, photoArea.Top),
                        new PointF(sheenX - 18f, photoArea.Bottom),
                        new PointF(sheenX - 70f, photoArea.Bottom)
                    };
                    using var sheenBrush = new SolidBrush(Color.FromArgb((int)(28 * Math.Sin(hoverT * Math.PI)), 255, 255, 255));
                    g.FillPolygon(sheenBrush, sheenPoly);
                }

                // Bottom gradient scrim blending photo smoothly into card body
                RectangleF scrimRect = new RectangleF(photoArea.X, photoArea.Bottom - 74f, photoArea.Width, 76f);
                using (var scrim = new LinearGradientBrush(scrimRect, Color.FromArgb(0, bodyTop), bodyTop, LinearGradientMode.Vertical))
                    g.FillRectangle(scrim, scrimRect);

                // Subtle top scrim for badge contrast
                RectangleF topScrim = new RectangleF(photoArea.X, photoArea.Top, photoArea.Width, 44f);
                using (var tsc = new LinearGradientBrush(topScrim, Color.FromArgb(145, 8, 22, 42), Color.FromArgb(0, 8, 22, 42), LinearGradientMode.Vertical))
                    g.FillRectangle(tsc, topScrim);

                g.Clip = photoClip;
            }

            // Floating Category Badge Pill at top-left of photo
            using (var badgeFont = new Font("Segoe UI Semibold", 7.5F, FontStyle.Bold))
            {
                SizeF bSz = g.MeasureString(badgeText, badgeFont);
                RectangleF badgeRect = new RectangleF(r.X + 14f, r.Y + 13f, bSz.Width + 22f, 22f);
                using (var bp = CreateRoundedRect(badgeRect, 11f))
                using (var bFill = new SolidBrush(Color.FromArgb(205, 9, 24, 44)))
                using (var bPen = new Pen(Color.FromArgb(180, accentBright), 1.1f))
                {
                    g.FillPath(bFill, bp);
                    g.DrawPath(bPen, bp);
                }
                using (var dotB = new SolidBrush(accentBright))
                    g.FillEllipse(dotB, badgeRect.X + 8f, badgeRect.Y + 7.5f, 6.5f, 6.5f);
                using (var btB = new SolidBrush(Color.White))
                    g.DrawString(badgeText, badgeFont, btB, badgeRect.X + 18f, badgeRect.Y + 4f);
            }

            // Card Content Body
            float contentY = photoArea.Bottom + 4f;
            float padX = 20f;

            // Title
            using (var titleFont = new Font("Segoe UI Semibold", 15F, FontStyle.Bold))
            using (var titleBrush = new SolidBrush(Color.White))
            {
                g.DrawString(title, titleFont, titleBrush, r.X + padX, contentY);
            }

            // Spec Tag Pills
            float tagX = r.X + padX;
            float tagY = contentY + 32f;
            using (var tagFont = new Font("Segoe UI Semibold", 7.5F, FontStyle.Bold))
            {
                foreach (string tag in tags)
                {
                    SizeF tsz = g.MeasureString(tag, tagFont);
                    float tw = tsz.Width + 14f;
                    if (tagX + tw > r.Right - padX) break;

                    RectangleF tr = new RectangleF(tagX, tagY, tw, 20f);
                    using (var tp = CreateRoundedRect(tr, 6f))
                    using (var tBg = new SolidBrush(Color.FromArgb(38, accent)))
                    using (var tPen = new Pen(Color.FromArgb(95, accentBright), 1f))
                    {
                        g.FillPath(tBg, tp);
                        g.DrawPath(tPen, tp);
                    }
                    using (var ttB = new SolidBrush(Color.FromArgb(218, 238, 255)))
                        g.DrawString(tag, tagFont, ttB, tr.X + 7f, tr.Y + 3.5f);

                    tagX += tw + 7f;
                }
            }

            // Description text
            RectangleF descRect = new RectangleF(r.X + padX, tagY + 28f, r.Width - padX * 2f, 42f);
            using (var descFont = new Font("Segoe UI", 8.75F, FontStyle.Regular))
            using (var descBrush = new SolidBrush(Color.FromArgb(176, 198, 222)))
            {
                g.DrawString(description, descFont, descBrush, descRect);
            }

            // Bottom Animated CTA Button inside card
            RectangleF ctaRect = new RectangleF(r.X + padX, r.Bottom - 50f, r.Width - padX * 2f, 36f);
            Color ctaBg = LerpColor(Color.FromArgb(24, 52, 86), accent, hoverT);
            Color ctaBorder = LerpColor(Color.FromArgb(72, 110, 152), accentBright, hoverT);
            using (var ctaPath = CreateRoundedRect(ctaRect, 8f))
            using (var ctaFill = new SolidBrush(ctaBg))
            using (var ctaPen = new Pen(ctaBorder, 1.2f))
            {
                g.FillPath(ctaFill, ctaPath);
                g.DrawPath(ctaPen, ctaPath);
            }

            using (var ctaFont = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold))
            using (var ctaBrush = new SolidBrush(Color.White))
            {
                SizeF csz = g.MeasureString(ctaText, ctaFont);
                float totalW = csz.Width + 22f;
                float startX = ctaRect.X + (ctaRect.Width - totalW) * 0.5f;
                float textY = ctaRect.Y + (ctaRect.Height - csz.Height) * 0.5f;
                g.DrawString(ctaText, ctaFont, ctaBrush, startX, textY);

                // Sliding arrow glides +5px forward on hover
                float arrowX = startX + csz.Width + 6f + hoverT * 5f;
                g.DrawString("→", ctaFont, ctaBrush, arrowX, textY);
            }

            g.Clip = prevClip;

            // Crisp glowing outer card border
            Color borderColor = LerpColor(Color.FromArgb(65, 110, 158), accentBright, hoverT);
            float borderW = 1.3f + 1.4f * hoverT;
            using (var borderPen = new Pen(borderColor, borderW))
            {
                g.DrawPath(borderPen, cardPath);
            }
        }

        private static void DrawFooter(Graphics g, Rectangle cr)
        {
            float y = cr.Height - 40f;
            using (var divPen = new Pen(Color.FromArgb(36, 148, 198, 255), 1f))
                g.DrawLine(divPen, 46f, y, cr.Width - 46f, y);

            using var fFont = new Font("Segoe UI", 8.5F, FontStyle.Regular);
            using var leftBrush = new SolidBrush(Color.FromArgb(148, 178, 208));
            using var rightBrush = new SolidBrush(Color.FromArgb(124, 156, 190));

            g.DrawString("© Maguire Iron  •  SDSU  •  Water Tank Design Tool", fFont, leftBrush, 46f, y + 11f);

            using var sfR = new StringFormat { Alignment = StringAlignment.Far };
            g.DrawString("Click a card or press  1 / 2  to launch   •   ESC to exit", fFont, rightBrush, cr.Width - 46f, y + 11f, sfR);
        }

        private static float EaseOutCubic(float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return 1f - (float)Math.Pow(1f - t, 3);
        }

        private static Color LerpColor(Color a, Color b, float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return Color.FromArgb(
                (int)(a.A + (b.A - a.A) * t),
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        private static GraphicsPath CreateRoundedRect(RectangleF r, float radius)
        {
            float d = radius * 2f;
            var path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}

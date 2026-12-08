using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;
using WaterTankTool_WFA.Entity;

namespace WaterTankTool_WFA
{
    public enum TankType { None, SingleColumn, MultiColumn }

    public class ProjectMetadata
    {
        public string ProjectName { get; set; }
        public TankType Type { get; set; }
        public string ProjectFilePath { get; set; }
    }

    public class DoubleBufferedFlowLayoutPanel : FlowLayoutPanel
    {
        public DoubleBufferedFlowLayoutPanel()
        {
            this.DoubleBuffered = true;
            this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            this.UpdateStyles();
        }
    }

    /// <summary>
    /// Full-bleed aspect-ratio-preserving ("cover") hero background panel with a subtle dark
    /// gradient scrim and pre-rendered bitmap cache so maximized startup & resizing render in <1ms with zero lag.
    /// </summary>
    public class HeroCoverPanel : Panel
    {
        private Image? _heroImage;
        private Bitmap? _cachedSurface;
        private Size _cachedSize = Size.Empty;

        public Image? HeroImage
        {
            get => _heroImage;
            set
            {
                if (ReferenceEquals(_heroImage, value)) return;
                _heroImage = value;
                InvalidateCache();
                Invalidate();
            }
        }

        public HeroCoverPanel()
        {
            this.DoubleBuffered = true;
            this.ResizeRedraw = true;
            this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            this.UpdateStyles();
        }

        public void EnsureCacheReady()
        {
            if (this.ClientSize.Width <= 0 || this.ClientSize.Height <= 0) return;
            if (_cachedSurface != null && _cachedSize == this.ClientSize) return;

            _cachedSurface?.Dispose();
            _cachedSize = this.ClientSize;
            _cachedSurface = new Bitmap(_cachedSize.Width, _cachedSize.Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);

            using (var g = Graphics.FromImage(_cachedSurface))
            {
                g.Clear(Color.FromArgb(20, 34, 52));

                if (_heroImage != null)
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;

                    // Aspect-ratio-preserving cover crop (zero stretching!)
                    float panelW = _cachedSize.Width;
                    float panelH = _cachedSize.Height;
                    float imgW = _heroImage.Width;
                    float imgH = _heroImage.Height;

                    float scale = Math.Max(panelW / imgW, panelH / imgH);
                    float drawW = imgW * scale;
                    float drawH = imgH * scale;
                    float drawX = (panelW - drawW) / 2f;
                    float drawY = (panelH - drawH) / 2f;

                    g.DrawImage(_heroImage, drawX, drawY, drawW, drawH);
                }

                // Smooth dark slate-navy gradient scrim for rich contrast and polish
                Rectangle rect = new Rectangle(0, 0, _cachedSize.Width, _cachedSize.Height);
                using var scrim = new LinearGradientBrush(
                    rect,
                    Color.FromArgb(190, 15, 30, 48),
                    Color.FromArgb(165, 22, 46, 68),
                    LinearGradientMode.ForwardDiagonal);
                g.FillRectangle(scrim, rect);
            }
        }

        private void InvalidateCache()
        {
            _cachedSurface?.Dispose();
            _cachedSurface = null;
            _cachedSize = Size.Empty;
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (_cachedSize != this.ClientSize)
            {
                InvalidateCache();
            }
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (this.ClientSize.Width <= 0 || this.ClientSize.Height <= 0)
            {
                e.Graphics.Clear(Color.FromArgb(20, 34, 52));
                return;
            }

            EnsureCacheReady();
            if (_cachedSurface != null)
            {
                e.Graphics.DrawImageUnscaled(_cachedSurface, 0, 0);
            }
            else
            {
                e.Graphics.Clear(Color.FromArgb(20, 34, 52));
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                InvalidateCache();
            }
            base.Dispose(disposing);
        }
    }

    public partial class StartupForm : Form
    {
        private readonly DIContainer _diContainer;
        private List<ProjectMetadata> recentProjects = new List<ProjectMetadata>();
        private TankType _selectedTankType = TankType.None;

        private Panel tankTypeSelectionPanel;
        private HeroCoverPanel mainStartupPanel;
        private DoubleBufferedFlowLayoutPanel recentProjectsPanel;
        private Panel buttonPanel;
        private Label lblModeBadge = null!;
        private Label lblRecentTitle = null!;
        private PictureBox picActiveTankPreview = null!;
        private Label lblActiveTankCaption = null!;

        private Image backGroundImageRight;
        private Image backGroundImageLeft;
        private Bitmap? _previewThumbnailCache;
        private System.Windows.Forms.Timer? _fadeInTimer;
        private float _fadeT = 0f;

        // Composite the entire maximized startup tree off-screen before revealing — eliminates all white-box flicker!
        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x02000000; // WS_EX_COMPOSITED
                return cp;
            }
        }

        public StartupForm(DIContainer diContainer)
        {
            InitializeComponent();
            _diContainer = diContainer;
            _selectedTankType = AppState.CurrentTankType;

            this.SuspendLayout();

            // --- Main window setup (startup panel for projects) ---
            this.WindowState = FormWindowState.Maximized;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.ShowIcon = false;
            this.BackColor = Color.FromArgb(20, 34, 52);
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MinimumSize = new Size(1024, 640);
            this.AutoScaleMode = AutoScaleMode.None;
            this.AutoScaleDimensions = new SizeF(96F, 96F);
            this.Font = new Font("Segoe UI", 10);
            this.DoubleBuffered = true;
            this.Opacity = 0.0;

            mainStartupPanel = CreateMainStartupPanel();
            this.Controls.Add(mainStartupPanel);
            mainStartupPanel.Dock = DockStyle.Fill;
            mainStartupPanel.Visible = true;

            // Immediately load and bind recent projects + pre-cached background before showing
            LoadRecentProjects();
            UpdateBackgroundImages();
            DisplayRecentProjects(recentProjectsPanel);

            this.ResumeLayout(true);

            // Pre-render the maximized hero surface ONCE before first visible frame, then glide smoothly in
            this.Shown += (_, _) =>
            {
                mainStartupPanel.EnsureCacheReady();
                ResizeRecentProjectCards();
                _fadeT = 0f;
                _fadeInTimer = new System.Windows.Forms.Timer { Interval = 16 };
                _fadeInTimer.Tick += (_, _) =>
                {
                    _fadeT = Math.Min(1f, _fadeT + 0.11f);
                    float ease = 1f - (float)Math.Pow(1f - _fadeT, 3);
                    this.Opacity = Math.Clamp(ease, 0.05, 1.0);
                    if (_fadeT >= 1f)
                    {
                        this.Opacity = 1.0;
                        _fadeInTimer?.Stop();
                        _fadeInTimer?.Dispose();
                        _fadeInTimer = null;
                    }
                };
                _fadeInTimer.Start();
            };

            this.FormClosed += (_, _) =>
            {
                _fadeInTimer?.Stop();
                _fadeInTimer?.Dispose();
                _previewThumbnailCache?.Dispose();
            };
        }

        #region Tank Type Selection UI

        private Panel CreateTankTypeSelectionPanel()
        {
            // Set 1.5x larger base dimensions for visibility
            int width = (int)(900 );   // ~1350px
            int height = (int)(400);  // ~600px

            var panel = new Panel
            {
                Size = new Size(width, height),
                BackColor = ColorTranslator.FromHtml("#292C36"),
                Anchor = AnchorStyles.None,
                Dock = DockStyle.None,
                Location = new Point(
                    (Screen.PrimaryScreen.WorkingArea.Width - width) / 2,
                    (Screen.PrimaryScreen.WorkingArea.Height - height) / 2
                )
            };

            // Use TableLayoutPanel for vertical centering and separation
            var outerLayout = new TableLayoutPanel
            {
                RowCount = 3,
                ColumnCount = 1,
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent,
                Padding = new Padding(40, 30, 40, 30)
            };
            outerLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 30F));
            outerLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 40F));
            outerLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 30F));
            panel.Controls.Add(outerLayout);

            // --- Title ---
            var title = new Label
            {
                Text = "Select Tank Type",
                Font = new Font("Segoe UI", 38, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 0, 0)
            };
            outerLayout.Controls.Add(title, 0, 0);

            // --- Button Layout ---
            var btnLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 1,
                ColumnCount = 2,
                BackColor = Color.Transparent,
                Padding = new Padding(30, 0, 30, 0)
            };
            btnLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            btnLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            outerLayout.Controls.Add(btnLayout, 0, 1);

            // --- Single Pedestal Button ---
            var btnSingle = new Button
            {
                Text = "Single Column\n\n🗼",
                Font = new Font("Segoe UI", 24, FontStyle.Bold),
                Size = new Size(260, 220),
                BackColor = Color.FromArgb(75, 156, 211),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                TextAlign = ContentAlignment.MiddleCenter,
                Margin = new Padding(10, 20, 10, 20),
                Anchor = AnchorStyles.None
            };
            btnSingle.FlatAppearance.BorderSize = 0;
            btnSingle.Click += (s, e) => { OnTankTypeSelected(TankType.SingleColumn); };
            btnLayout.Controls.Add(btnSingle, 0, 0);

            // --- Multi Column Button ---
            var btnMulti = new Button
            {
                Text = "Multi-Leg\n\n🏗️",
                Font = new Font("Segoe UI", 24, FontStyle.Bold),
                Size = new Size(260, 220),
                BackColor = Color.FromArgb(120, 89, 184),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                TextAlign = ContentAlignment.MiddleCenter,
                Margin = new Padding(10, 20, 10, 20),
                Anchor = AnchorStyles.None
            };
            btnMulti.FlatAppearance.BorderSize = 0;
            btnMulti.Click += (s, e) => { OnTankTypeSelected(TankType.MultiColumn); };
            btnLayout.Controls.Add(btnMulti, 1, 0);

            // Optional footer (can be empty, or copyright etc)
            var footer = new Label
            {
                Text = "© 2024 SDSU - Iron Maguire. All Rights Reserved.",
                Font = new Font("Segoe UI", 11, FontStyle.Regular),
                ForeColor = Color.White,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 0, 0)
            };
            outerLayout.Controls.Add(footer, 0, 2);

            // Center the panel on form startup
            panel.Left = (this.ClientSize.Width - panel.Width) / 2;
            panel.Top = (this.ClientSize.Height - panel.Height) / 2;

            return panel;
        }


        private void OnTankTypeSelected(TankType type)
        {
            _selectedTankType = type;
            AppState.CurrentTankType = type;
            if (type == TankType.MultiColumn && AppState.NoOfColumns <= 1)
                AppState.NoOfColumns = 4;
            // Load projects for this type
            LoadRecentProjects();
            DisplayRecentProjects(recentProjectsPanel);
            // Show main panel, hide selection panel
            tankTypeSelectionPanel.Visible = false;
            mainStartupPanel.Visible = true;
            mainStartupPanel.BringToFront();
        }

        #endregion

        #region Main Startup Panel UI




        private HeroCoverPanel CreateMainStartupPanel()
        {
            var mainPanel = new HeroCoverPanel
            {
                Dock = DockStyle.Fill
            };

            // Outer vertical layout: Header (88px) | Main Cards (100%) | Footer (40px)
            var rootLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                BackColor = Color.Transparent,
                Padding = new Padding(44, 24, 44, 14)
            };
            rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 84F));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            mainPanel.Controls.Add(rootLayout);

            // --- TOP HEADER BAR ---
            Panel headerPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent
            };

            Label lblAppTitle = new Label
            {
                Text = "Maguire Water Tank Design-Analysis Tool",
                Font = new Font("Segoe UI Semibold", 22F, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(2, 6),
                BackColor = Color.Transparent
            };
            headerPanel.Controls.Add(lblAppTitle);

            Label lblAppSub = new Label
            {
                Text = "Structural Tank & Foundation Engineering Workspace",
                Font = new Font("Segoe UI", 10.5F, FontStyle.Regular),
                ForeColor = Color.FromArgb(215, 228, 242),
                AutoSize = true,
                Location = new Point(4, 48),
                BackColor = Color.Transparent
            };
            headerPanel.Controls.Add(lblAppSub);

            lblModeBadge = new Label
            {
                Text = "SINGLE COLUMN MODE",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(45, 140, 150),
                AutoSize = true,
                Padding = new Padding(14, 7, 14, 7),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            headerPanel.Controls.Add(lblModeBadge);
            headerPanel.SizeChanged += (s, e) =>
            {
                lblModeBadge.Location = new Point(
                    Math.Max(0, headerPanel.Width - lblModeBadge.Width - 4),
                    18);
            };
            rootLayout.Controls.Add(headerPanel, 0, 0);

            // --- MAIN CONTENT: 2 BALANCED HIGH-CONTRAST CARDS ---
            var contentLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 10, 0, 10)
            };
            contentLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58F));
            contentLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42F));
            contentLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            rootLayout.Controls.Add(contentLayout, 0, 1);

            // === LEFT CARD: RECENT PROJECTS ===
            Panel leftCard = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(248, 250, 253),
                Margin = new Padding(0, 0, 16, 0),
                Padding = new Padding(0)
            };
            leftCard.Paint += (s, e) =>
            {
                using Pen borderPen = new Pen(Color.FromArgb(205, 217, 232), 1);
                e.Graphics.DrawRectangle(borderPen, 0, 0, leftCard.Width - 1, leftCard.Height - 1);
            };

            Panel leftTopAccent = new Panel
            {
                Dock = DockStyle.Top,
                Height = 4,
                BackColor = Color.FromArgb(31, 94, 138)
            };

            Panel leftHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 76,
                BackColor = Color.White,
                Padding = new Padding(24, 14, 24, 10)
            };
            leftHeader.Paint += (s, e) =>
            {
                using Pen divider = new Pen(Color.FromArgb(226, 232, 240), 1);
                e.Graphics.DrawLine(divider, 0, leftHeader.Height - 1, leftHeader.Width, leftHeader.Height - 1);
            };

            lblRecentTitle = new Label
            {
                Text = "Recent Projects",
                Font = new Font("Segoe UI Semibold", 15F, FontStyle.Bold),
                ForeColor = Color.FromArgb(22, 43, 68),
                AutoSize = true,
                Location = new Point(24, 14)
            };
            Label lblRecentSub = new Label
            {
                Text = "Select an existing workspace to resume your structural design",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Regular),
                ForeColor = Color.FromArgb(95, 110, 128),
                AutoSize = true,
                Location = new Point(25, 45)
            };
            leftHeader.Controls.Add(lblRecentTitle);
            leftHeader.Controls.Add(lblRecentSub);

            recentProjectsPanel = new DoubleBufferedFlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(20, 16, 20, 16),
                AutoScroll = true,
                FlowDirection = FlowDirection.TopDown,
                BackColor = Color.FromArgb(248, 250, 253),
                WrapContents = false
            };
            recentProjectsPanel.SizeChanged += (s, e) => ResizeRecentProjectCards();

            leftCard.Controls.Add(recentProjectsPanel);
            leftCard.Controls.Add(leftHeader);
            leftCard.Controls.Add(leftTopAccent);
            contentLayout.Controls.Add(leftCard, 0, 0);

            // === RIGHT CARD: GET STARTED ACTIONS + TANK PREVIEW ===
            buttonPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(248, 250, 253),
                Margin = new Padding(16, 0, 0, 0),
                Padding = new Padding(0)
            };
            buttonPanel.Paint += (s, e) =>
            {
                using Pen borderPen = new Pen(Color.FromArgb(205, 217, 232), 1);
                e.Graphics.DrawRectangle(borderPen, 0, 0, buttonPanel.Width - 1, buttonPanel.Height - 1);
            };

            Panel rightTopAccent = new Panel
            {
                Dock = DockStyle.Top,
                Height = 4,
                BackColor = Color.FromArgb(79, 141, 149)
            };

            Panel rightHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 76,
                BackColor = Color.White,
                Padding = new Padding(24, 14, 24, 10)
            };
            rightHeader.Paint += (s, e) =>
            {
                using Pen divider = new Pen(Color.FromArgb(226, 232, 240), 1);
                e.Graphics.DrawLine(divider, 0, rightHeader.Height - 1, rightHeader.Width, rightHeader.Height - 1);
            };

            Label headerLabel = new Label
            {
                Text = "Get Started",
                Font = new Font("Segoe UI Semibold", 15F, FontStyle.Bold),
                ForeColor = Color.FromArgb(22, 43, 68),
                AutoSize = true,
                Location = new Point(24, 14)
            };
            Label headerSub = new Label
            {
                Text = "Create a new workspace, open a project, or switch tank type",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Regular),
                ForeColor = Color.FromArgb(95, 110, 128),
                AutoSize = true,
                Location = new Point(25, 45)
            };
            rightHeader.Controls.Add(headerLabel);
            rightHeader.Controls.Add(headerSub);

            // Inner layout for right card: Buttons on top, non-stretched Tank Preview card below
            Panel rightBody = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(248, 250, 253),
                Padding = new Padding(24, 20, 24, 20)
            };

            Panel actionStack = new Panel
            {
                Dock = DockStyle.Top,
                Height = 200,
                BackColor = Color.Transparent
            };

            Button newProjectButton = CreateActionButton(
                "+   Create New Project",
                Color.FromArgb(27, 94, 138),
                Color.FromArgb(20, 72, 108),
                Color.White,
                Color.FromArgb(27, 94, 138));
            newProjectButton.Location = new Point(0, 0);
            newProjectButton.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            newProjectButton.Click += NewProjectButton_Click;

            Button openProjectButton = CreateActionButton(
                "Open Existing Project",
                Color.White,
                Color.FromArgb(234, 242, 250),
                Color.FromArgb(22, 43, 68),
                Color.FromArgb(196, 210, 226));
            openProjectButton.Location = new Point(0, 64);
            openProjectButton.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            openProjectButton.Click += OpenProjectButton_Click;

            Button backBtn = CreateActionButton(
                "←   Change Tank Type",
                Color.FromArgb(241, 245, 249),
                Color.FromArgb(226, 234, 244),
                Color.FromArgb(51, 65, 85),
                Color.FromArgb(203, 213, 225));
            backBtn.Location = new Point(0, 128);
            backBtn.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            backBtn.Click += ChangeTankType_Click;

            actionStack.Controls.Add(newProjectButton);
            actionStack.Controls.Add(openProjectButton);
            actionStack.Controls.Add(backBtn);
            actionStack.SizeChanged += (s, e) =>
            {
                int w = Math.Max(200, actionStack.ClientSize.Width);
                newProjectButton.Width = w;
                openProjectButton.Width = w;
                backBtn.Width = w;
            };

            // Active Configuration Tank Preview Box (Zoom preserves aspect ratio — ZERO stretching!)
            Panel previewBox = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(12)
            };
            previewBox.Paint += (s, e) =>
            {
                using Pen p = new Pen(Color.FromArgb(220, 228, 238), 1);
                e.Graphics.DrawRectangle(p, 0, 0, previewBox.Width - 1, previewBox.Height - 1);
            };

            lblActiveTankCaption = new Label
            {
                Text = "Active Configuration: Single Column Water Tank",
                Dock = DockStyle.Bottom,
                Height = 28,
                Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 58, 92),
                TextAlign = ContentAlignment.MiddleCenter
            };

            picActiveTankPreview = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom, // Preserves exact aspect ratio — never stretched!
                BackColor = Color.FromArgb(245, 248, 252)
            };

            previewBox.Controls.Add(picActiveTankPreview);
            previewBox.Controls.Add(lblActiveTankCaption);

            rightBody.Controls.Add(previewBox);
            rightBody.Controls.Add(actionStack);

            buttonPanel.Controls.Add(rightBody);
            buttonPanel.Controls.Add(rightHeader);
            buttonPanel.Controls.Add(rightTopAccent);
            contentLayout.Controls.Add(buttonPanel, 1, 0);

            // --- FOOTER BAR ---
            Label copyrightText = new Label
            {
                Text = "© 2024 SDSU  •  Maguire Iron  •  Water Tank Design-Analysis Tool. All Rights Reserved.",
                Font = new Font("Segoe UI", 9F, FontStyle.Regular),
                ForeColor = Color.FromArgb(215, 226, 238),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent
            };
            rootLayout.Controls.Add(copyrightText, 0, 2);

            return mainPanel;
        }

        private Button CreateActionButton(string text, Color normalBg, Color hoverBg, Color foreColor, Color borderColor)
        {
            Button btn = new Button
            {
                Text = text,
                Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold),
                Height = 50,
                Width = 360,
                BackColor = normalBg,
                ForeColor = foreColor,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                TextAlign = ContentAlignment.MiddleCenter
            };
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = borderColor;
            btn.FlatAppearance.MouseOverBackColor = hoverBg;
            btn.FlatAppearance.MouseDownBackColor = hoverBg;
            return btn;
        }

        // Opens the modal selector again and refreshes the UI
        private void ChangeTankType_Click(object sender, EventArgs e)
        {
            using (var dlg = new TankTypeSelectionForm())
            {
                // if user picked something and AppState was updated inside the dialog
                if (dlg.ShowDialog() == DialogResult.OK &&
                    AppState.CurrentTankType != TankType.None)
                {
                    _selectedTankType = AppState.CurrentTankType;

                    // reload recent list + background images
                    LoadRecentProjects();
                    UpdateBackgroundImages();
                    DisplayRecentProjects(recentProjectsPanel);
                }
            }
        }

        private void UpdateBackgroundImages()
        {
            bool isMulti = _selectedTankType == TankType.MultiColumn;

            if (isMulti)
            {
                backGroundImageLeft = Properties.Resources.SIRWA_New_Tank_No;
                backGroundImageRight = Properties.Resources.Katy;
            }
            else
            {
                backGroundImageLeft = Properties.Resources.Tea__SD_9;
                backGroundImageRight = Properties.Resources.Sheldon_IA_New_Tank_Paint_2;
            }

            if (mainStartupPanel != null)
            {
                mainStartupPanel.HeroImage = backGroundImageLeft;
            }
            if (picActiveTankPreview != null)
            {
                var prevThumb = _previewThumbnailCache;
                _previewThumbnailCache = CreateScaledPreviewThumbnail(backGroundImageRight, 480, 260);
                picActiveTankPreview.Image = _previewThumbnailCache ?? backGroundImageRight;
                prevThumb?.Dispose();
            }
            if (lblModeBadge != null)
            {
                lblModeBadge.Text = isMulti ? "MULTI-COLUMN MODE" : "SINGLE COLUMN MODE";
                lblModeBadge.BackColor = isMulti
                    ? Color.FromArgb(43, 108, 176)
                    : Color.FromArgb(45, 140, 150);
                if (lblModeBadge.Parent != null)
                {
                    lblModeBadge.Location = new Point(
                        Math.Max(0, lblModeBadge.Parent.Width - lblModeBadge.Width - 4),
                        18);
                }
            }
            if (lblRecentTitle != null)
            {
                lblRecentTitle.Text = isMulti
                    ? "Recent Projects — Multi-Column"
                    : "Recent Projects — Single Column";
            }
            if (lblActiveTankCaption != null)
            {
                lblActiveTankCaption.Text = isMulti
                    ? "Active Configuration: Multi-Column Elevated Tank"
                    : "Active Configuration: Single Column Water Tank";
            }
        }

        private static Bitmap? CreateScaledPreviewThumbnail(Image? src, int maxW, int maxH)
        {
            if (src == null) return null;
            float scale = Math.Min((float)maxW / Math.Max(1, src.Width), (float)maxH / Math.Max(1, src.Height));
            int w = Math.Max(1, (int)Math.Round(src.Width * scale));
            int h = Math.Max(1, (int)Math.Round(src.Height * scale));
            var bmp = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.DrawImage(src, 0, 0, w, h);
            }
            return bmp;
        }

        #endregion

        #region Recent Projects Filtering & Display

        private void LoadRecentProjects()
        {
            string recentProjectsFile = "recent_projects.json";
            if (File.Exists(recentProjectsFile))
            {
                try
                {
                    string json = File.ReadAllText(recentProjectsFile);
                    recentProjects = JsonSerializer.Deserialize<List<ProjectMetadata>>(json) ?? new List<ProjectMetadata>();
                }
                catch
                {
                    recentProjects = new List<ProjectMetadata>();
                }
            }
        }

        private void DisplayRecentProjects(FlowLayoutPanel panel)
        {
            panel.SuspendLayout();
            panel.Controls.Clear();

            var validProjects = recentProjects
                .Where(p => p.Type == _selectedTankType && !string.IsNullOrWhiteSpace(p.ProjectFilePath) && File.Exists(p.ProjectFilePath))
                .ToList();

            int cardWidth = Math.Max(320, panel.ClientSize.Width - panel.Padding.Horizontal - 22);

            if (validProjects.Count == 0)
            {
                Panel emptyCard = new Panel
                {
                    Width = cardWidth,
                    Height = 110,
                    BackColor = Color.White,
                    Margin = new Padding(0, 4, 0, 8),
                    Padding = new Padding(20)
                };
                emptyCard.Paint += (s, e) =>
                {
                    using Pen p = new Pen(Color.FromArgb(215, 224, 236), 1) { DashStyle = DashStyle.Dash };
                    e.Graphics.DrawRectangle(p, 0, 0, emptyCard.Width - 1, emptyCard.Height - 1);
                };

                Label lblEmptyTitle = new Label
                {
                    Text = "No recent projects found",
                    Font = new Font("Segoe UI Semibold", 11.5F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(45, 62, 84),
                    AutoSize = true,
                    Location = new Point(20, 24)
                };
                Label lblEmptyHint = new Label
                {
                    Text = "Click 'Create New Project' or 'Open Existing Project' on the right to begin.",
                    Font = new Font("Segoe UI", 9.5F, FontStyle.Regular),
                    ForeColor = Color.FromArgb(100, 116, 139),
                    AutoSize = true,
                    Location = new Point(20, 54)
                };
                emptyCard.Controls.Add(lblEmptyTitle);
                emptyCard.Controls.Add(lblEmptyHint);
                panel.Controls.Add(emptyCard);
                panel.ResumeLayout();
                return;
            }

            foreach (var proj in validProjects)
            {
                string projName = Path.GetFileNameWithoutExtension(proj.ProjectFilePath);
                string projDir = Path.GetDirectoryName(proj.ProjectFilePath) ?? proj.ProjectFilePath;

                Panel card = new Panel
                {
                    Width = cardWidth,
                    Height = 68,
                    BackColor = Color.White,
                    Margin = new Padding(0, 0, 0, 10),
                    Cursor = Cursors.Hand,
                    Tag = proj
                };

                Panel accentBar = new Panel
                {
                    Dock = DockStyle.Left,
                    Width = 4,
                    BackColor = Color.FromArgb(203, 213, 225)
                };

                Label lblName = new Label
                {
                    Text = projName,
                    Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(22, 43, 68),
                    AutoSize = false,
                    Location = new Point(18, 10),
                    Size = new Size(Math.Max(180, cardWidth - 115), 24),
                    AutoEllipsis = true,
                    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
                };

                Label lblPath = new Label
                {
                    Text = projDir,
                    Font = new Font("Segoe UI", 8.5F, FontStyle.Regular),
                    ForeColor = Color.FromArgb(100, 116, 139),
                    AutoSize = false,
                    Location = new Point(18, 36),
                    Size = new Size(Math.Max(180, cardWidth - 115), 20),
                    AutoEllipsis = true,
                    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
                };

                Label lblOpen = new Label
                {
                    Text = "Open  →",
                    Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(27, 94, 138),
                    AutoSize = true,
                    Location = new Point(cardWidth - 82, 23),
                    Anchor = AnchorStyles.Top | AnchorStyles.Right
                };

                card.Paint += (s, e) =>
                {
                    using Pen borderPen = new Pen(Color.FromArgb(218, 226, 236), 1);
                    e.Graphics.DrawRectangle(borderPen, 0, 0, card.Width - 1, card.Height - 1);
                };

                EventHandler onEnter = (s, e) =>
                {
                    card.BackColor = Color.FromArgb(236, 244, 253);
                    accentBar.BackColor = Color.FromArgb(27, 94, 138);
                };
                EventHandler onLeave = (s, e) =>
                {
                    Point pt = card.PointToClient(Cursor.Position);
                    if (!card.ClientRectangle.Contains(pt))
                    {
                        card.BackColor = Color.White;
                        accentBar.BackColor = Color.FromArgb(203, 213, 225);
                    }
                };
                EventHandler onClick = async (s, e) =>
                {
                    await OpenProject(proj.ProjectFilePath, proj.Type);
                };

                card.Controls.Add(lblOpen);
                card.Controls.Add(lblPath);
                card.Controls.Add(lblName);
                card.Controls.Add(accentBar);

                card.MouseEnter += onEnter;
                card.MouseLeave += onLeave;
                card.Click += onClick;
                foreach (Control child in card.Controls)
                {
                    child.Cursor = Cursors.Hand;
                    child.MouseEnter += onEnter;
                    child.MouseLeave += onLeave;
                    child.Click += onClick;
                }

                panel.Controls.Add(card);
            }

            panel.ResumeLayout();
        }

        private void ResizeRecentProjectCards()
        {
            if (recentProjectsPanel == null) return;
            int cardWidth = Math.Max(320, recentProjectsPanel.ClientSize.Width - recentProjectsPanel.Padding.Horizontal - 22);
            foreach (Control ctrl in recentProjectsPanel.Controls)
            {
                ctrl.Width = cardWidth;
            }
        }

        #endregion

        private Button CreateStyledButton(string text)
        {
            return CreateActionButton(
                text,
                Color.White,
                Color.FromArgb(234, 242, 250),
                Color.FromArgb(22, 43, 68),
                Color.FromArgb(196, 210, 226));
        }

        #region Project Open/Create

        private void OpenProjectButton_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog openFileDialog = new OpenFileDialog())
            {
                openFileDialog.Filter = "Project Files (*.proj)|*.proj";
                openFileDialog.Title = "Open Existing Project";
                if (openFileDialog.ShowDialog() == DialogResult.OK)
                {
                    string projectPath = openFileDialog.FileName;
                    // Check metadata for type
                    TankType fileType = GetProjectTypeFromMetadata(projectPath);
                    if (fileType != _selectedTankType)
                    {
                        MessageBox.Show("Selected project does not match chosen tank type.", "Type Mismatch", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    _ = OpenProject(projectPath, fileType);
                }
            }
        }

        private void NewProjectButton_Click(object sender, EventArgs e)
        {
            CreateNewProject();
        }

        private void CreateNewProject()
        {
            using (FolderBrowserDialog folderDialog = new FolderBrowserDialog())
            {
                if (folderDialog.ShowDialog() == DialogResult.OK)
                {
                    string selectedFolderPath = folderDialog.SelectedPath;

                    if (Directory.Exists(selectedFolderPath) && Directory.EnumerateFileSystemEntries(selectedFolderPath).Any())
                    {
                        MessageBox.Show("The selected folder is not empty. Choose an empty folder.",
                                        "Invalid Folder", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    string projectName = Prompt.ShowDialog("Enter Workspace Folder Name", "Create New Project");
                    if (string.IsNullOrEmpty(projectName))
                    {
                        MessageBox.Show("Project name cannot be empty.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }

                    string projectFolderPath = Path.Combine(selectedFolderPath, projectName);
                    Directory.CreateDirectory(projectFolderPath);

                    string projectFilePath = Path.Combine(projectFolderPath, $"{projectName}.proj");
                    File.WriteAllText(projectFilePath, "Default project content.");

                    // -- Save metadata --
                    var metadata = new ProjectMetadata
                    {
                        ProjectName = projectName,
                        Type = _selectedTankType,
                        ProjectFilePath = projectFilePath
                    };
                    string metaPath = Path.Combine(projectFolderPath, "project.json");
                    File.WriteAllText(metaPath, JsonSerializer.Serialize(metadata, new JsonSerializerOptions { WriteIndented = true }));

                    InitializeProjectDatabase(projectFolderPath);
                    AddToRecentProjects(metadata);

                    _ = OpenProject(projectFilePath, _selectedTankType); // Automatically open after creation
                }
            }
        }

        private void AddToRecentProjects(ProjectMetadata metadata)
        {
            if (!recentProjects.Any(p => p.ProjectFilePath == metadata.ProjectFilePath))
            {
                recentProjects.Insert(0, metadata);
                string json = JsonSerializer.Serialize(recentProjects, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText("recent_projects.json", json);
            }
        }

        private TankType GetProjectTypeFromMetadata(string projectPath)
        {
            string metaPath = Path.Combine(Path.GetDirectoryName(projectPath), "project.json");
            if (!File.Exists(metaPath)) return TankType.None;
            try
            {
                var md = JsonSerializer.Deserialize<ProjectMetadata>(File.ReadAllText(metaPath));
                return md?.Type ?? TankType.None;
            }
            catch { return TankType.None; }
        }

        public async Task OpenProject(string projectPath, TankType tankType)
        {
            using (LoadingWindow loading = new LoadingWindow())
            {
                loading.Show();
                Application.DoEvents();

                try
                {
                    await Task.Run(() =>
                    {
                        string dbFilePath = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(projectPath), "project_data.db");
                        string connectionString = $"Data Source={dbFilePath};";
                        //EnsureDatabaseSchema(dbFilePath);
                        var dbContext = new WaterTankDbContext(connectionString);
                        dbContext.EnsureDatabaseCreated();
                        _diContainer.Register<WaterTankDbContext>(dbContext);
                    });
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error opening project: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                finally
                {
                    loading.Close();
                }
            }

            // Open main window based on type
            this.Hide();
            var mainForm = new WaterTank(this); // tankType is either SingleColumn or MultiColumn
            mainForm.Show();
        }

        #endregion

        // ---- DB setup and Prompt unchanged below ----

        private void InitializeProjectDatabase(string projectFolderPath)
        {
            string dbFilePath = Path.Combine(projectFolderPath, "project_data.db");
            if (File.Exists(dbFilePath)) File.Delete(dbFilePath);
            using (var connection = new System.Data.SQLite.SQLiteConnection($"Data Source={dbFilePath};Version=3;"))
            {
                connection.Open();
                string createTableSQL = @"
                    CREATE TABLE IF NOT EXISTS SegmentProperties (
                        SegmentNumber INTEGER PRIMARY KEY AUTOINCREMENT,
                        SegmentName TEXT NOT NULL,
                        SegmentType TEXT NOT NULL,
                        Diameter REAL CHECK(Diameter >= 0),
                        Thickness REAL CHECK(Thickness >= 0),
                        HeightInitial REAL CHECK(HeightInitial >= 0),
                        HeightFinal REAL CHECK(HeightFinal >= 0),
                        DiameterInitial REAL CHECK(DiameterInitial >= 0),
                        DiameterFinal REAL CHECK(DiameterFinal >= 0)
                    );
                    CREATE TABLE IF NOT EXISTS MaterialProperties (
                        MaterialNumber INTEGER PRIMARY KEY AUTOINCREMENT,
                        MaterialName TEXT NOT NULL,
                        MaterialType TEXT NOT NULL,
                        Density INTEGER NOT NULL CHECK(Density >= 0),
                        ModulusOfElasticity INTEGER NOT NULL CHECK(ModulusOfElasticity >= 0),
                        TensileYieldStress INTEGER NOT NULL CHECK(TensileYieldStress >= 0),
                        TensileUltimateStress INTEGER NOT NULL CHECK(TensileUltimateStress >= 0)
                    );
                    CREATE TABLE IF NOT EXISTS TankProperties (
                        TankNumber INTEGER PRIMARY KEY AUTOINCREMENT,
                        Capacity TEXT,
                        WeightOfWater TEXT,
                        WeightOfSteel TEXT,
                        TotalWeight TEXT,
                        ProjectedArea TEXT,
                        Centroid TEXT
                    );
                    CREATE TABLE IF NOT EXISTS WindLoadEntity (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        Exposure TEXT NOT NULL,
                        Kzt REAL NOT NULL CHECK(Kzt >= 0),
                        Ke REAL NOT NULL CHECK(Ke >= 0),
                        Kd REAL NOT NULL CHECK(Kd >= 0),
                        G REAL NOT NULL CHECK(G >= 0),
                        I REAL NOT NULL CHECK(I >= 0),
                        V REAL NOT NULL CHECK(V >= 0),
                        Zg REAL NOT NULL CHECK(Zg >= 0),
                        alpha REAL NOT NULL CHECK(alpha >= 0),
                        lambda REAL NOT NULL CHECK(lambda >= 0),
                        Cf REAL NOT NULL CHECK(Cf >= 0),
                        Q REAL NOT NULL CHECK(Q >= 0),
                        WindShear REAL,
                        WindMoment REAL
                    );
                    CREATE TABLE IF NOT EXISTS SeismicLoadEntity (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        Ss REAL NOT NULL CHECK(Ss >= 0),
                        S1 REAL NOT NULL CHECK(S1 >= 0),
                        SiteClass TEXT NOT NULL,
                        Fa REAL NOT NULL CHECK(Fa >= 0),
                        Fv REAL NOT NULL CHECK(Fv >= 0),
                        Sds REAL NOT NULL CHECK(Sds >= 0),
                        Sd1 REAL NOT NULL CHECK(Sd1 >= 0),
                        Ri REAL NOT NULL CHECK(Ri >= 0),
                        Ie REAL NOT NULL CHECK(Ie >= 0),
                        Tl REAL NOT NULL CHECK(Tl >= 0),
                        Ti REAL NOT NULL CHECK(Ti >= 0),
                        Ts REAL NOT NULL CHECK(Ts >= 0),
                        Sa REAL NOT NULL CHECK(Sa >= 0),
                        Lambda REAL NOT NULL CHECK(Lambda >= 0),
                        Ai REAL NOT NULL CHECK(Ai >= 0),
                        V REAL NOT NULL CHECK(V >= 0)

                    );
                    CREATE TABLE IF NOT EXISTS LiveLoadEntity (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        Live_Load REAL NOT NULL CHECK(Live_Load >= 0),
                        Roof_Live_Load REAL NOT NULL CHECK(Roof_Live_Load >= 0),
                        Design_Roof_Live_Load REAL NOT NULL CHECK(Design_Roof_Live_Load >= 0)

                    );
                   CREATE TABLE IF NOT EXISTS DeadLoadEntity (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        Miscellaneous_Load REAL NOT NULL CHECK(Miscellaneous_Load >= 0)

                    );
                    CREATE TABLE IF NOT EXISTS SnowLoadEntity (
                        Id                  INTEGER PRIMARY KEY AUTOINCREMENT,
                        HeightToConsider    REAL    NOT NULL CHECK(HeightToConsider    >= 0),
                        GroundSnowLoad      REAL    NOT NULL CHECK(GroundSnowLoad      >= 0),
                        RiskCategory        TEXT    NOT NULL,
                        ImportanceFactor    REAL    NOT NULL CHECK(ImportanceFactor    >= 0),
                        Exposure            TEXT    NOT NULL,
                        ExposureFactor      REAL    NOT NULL CHECK(ExposureFactor      >= 0),
                        AreaSubjectedToSnow REAL    NOT NULL CHECK(AreaSubjectedToSnow >= 0),
                        TotalSnowLoad       REAL    NOT NULL CHECK(TotalSnowLoad       >= 0)
                    );
                    
                    CREATE TABLE IF NOT EXISTS AnchorBoltEntity (
                        Id      INTEGER PRIMARY KEY AUTOINCREMENT,
                        Nb      INTEGER NOT NULL CHECK(Nb >= 0),
                        Db      REAL    NOT NULL CHECK(Db >= 0),
                        Dh      REAL    NOT NULL CHECK(Dh >= 0),
                        Rb      REAL    NOT NULL CHECK(Rb >= 0),
                        Ab      REAL    NOT NULL,
                        ThetaSeg REAL,
                        Ns      INTEGER,
                        Tbp     REAL    NOT NULL CHECK(Tbp >= 0),
                        Fy      REAL,
                        Fu      REAL,
                        Tu      REAL    NOT NULL CHECK(Tu >= 0),
                        Vu      REAL    NOT NULL CHECK(Vu >= 0),
                        Mu      REAL,
                        FcPrime REAL,
                        Hef     REAL,
                        Phi     REAL,
                        E       REAL,
                        S       REAL,
                        Nbs     INTEGER,
                        DistributionMethod TEXT,
                        PedestalSize REAL,
                        BoltSpacing REAL,
                        WasherSize REAL,
                        Dcone REAL,
                        Pu REAL
                    );

                    CREATE TABLE IF NOT EXISTS BasePlateEntity (
                        Id      INTEGER PRIMARY KEY AUTOINCREMENT,
                        Dbp     REAL    NOT NULL CHECK(Dbp >= 0),
                        Ro      REAL    NOT NULL CHECK(Ro >= 0),
                        Ri      REAL    NOT NULL CHECK(Ri >= 0),
                        Theta   REAL    NOT NULL,
                        T       REAL    NOT NULL CHECK(T >= 0),
                        N       INTEGER NOT NULL CHECK(N >= 0),
                        Rs      REAL    NOT NULL CHECK(Rs >= 0),
                        Nh      INTEGER NOT NULL CHECK(Nh >= 0),
                        Dh      REAL    NOT NULL CHECK(Dh >= 0),
                        A       REAL,
                        Rb      REAL
                    );
                ";

                using (var command = new System.Data.SQLite.SQLiteCommand(createTableSQL, connection))
                {
                    command.ExecuteNonQuery();
                }
                connection.Close();
            }
        }
      
        public static class Prompt
        {
            public static string ShowDialog(string text, string caption)
            {
                Form prompt = new Form()
                {
                    Width = 400,
                    Height = 220,
                    FormBorderStyle = FormBorderStyle.FixedDialog,
                    Text = caption,
                    StartPosition = FormStartPosition.CenterScreen,
                    BackColor = ColorTranslator.FromHtml("#F9F9F9"),
                    Font = new Font("Segoe UI", 10)
                };
                Label textLabel = new Label()
                {
                    Left = 20,
                    Top = 20,
                    Text = text,
                    AutoSize = true,
                    ForeColor = ColorTranslator.FromHtml("#383D46")
                };
                TextBox inputBox = new TextBox()
                {
                    Left = 20,
                    Top = 60,
                    Width = 340,
                    Font = new Font("Segoe UI", 10),
                    BackColor = ColorTranslator.FromHtml("#E5E5E5"),
                    ForeColor = ColorTranslator.FromHtml("#383D46"),
                    BorderStyle = BorderStyle.FixedSingle
                };
                Button confirmation = new Button()
                {
                    Text = "OK",
                    Left = 280,
                    Width = 90,
                    Height = 40,
                    Top = 110,
                    DialogResult = DialogResult.OK,
                    BackColor = ColorTranslator.FromHtml("#2A2D34"),
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat
                };
                confirmation.FlatAppearance.BorderSize = 0;
                confirmation.Click += (sender, e) => { prompt.Close(); };
                prompt.Controls.Add(textLabel);
                prompt.Controls.Add(inputBox);
                prompt.Controls.Add(confirmation);
                prompt.AcceptButton = confirmation;
                return prompt.ShowDialog() == DialogResult.OK ? inputBox.Text : "";
            }
        }

        private void StartupForm_Load(object sender, EventArgs e) { }
        private void StartupForm_FormClosing(object sender, FormClosingEventArgs e) { }
    }
}

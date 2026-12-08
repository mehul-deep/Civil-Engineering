using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using WaterTankTool_WFA.Entity;
using WaterTankTool_WFA.Solver_Equation;

namespace WaterTankTool_WFA.Foundation_Design
{
    public partial class RingWallFoundation : Form
    {
        private readonly WaterTankDbContext _context;
        private RingWallEntity? _existingEntity;

        // Multi-Column controls (UNTOUCHED)
        private TextBox txtFcPrime = null!, txtFy = null!, txtPhi = null!, txtHef = null!, txtHp = null!, txtGammaC = null!, txtPedestalB = null!, txtPedestalL = null!, txtPedestalAs = null!, txtFootingAs = null!;
        private ComboBox cmbTransverse = null!;
        private TextBox? txtNumLegs, txtPu, txtMu, txtVu;
        private GroupBox? groupBoxLoads;

        // Single-Column controls (Updated to Final Updated Ring Wall.pdf — API 650 Annex B + ACI 318-19)
        private GroupBox? grpScLoads;
        private TextBox txtScP = null!, txtScMu = null!, txtScVu = null!, txtScDcone = null!, txtScQa = null!, txtScGammaSoil = null!, txtScKa = null!;
        private TextBox txtScHw = null!, txtScFc = null!, txtScFy = null!, txtScGammaC = null!, txtScCover = null!;
        private ComboBox cmbScKaOption = null!;
        private PictureBox? picScPlan, picScSection;
        private Bitmap? _planBaseBmp, _sectionBaseBmp;
        private Button btnScVertBar = null!, btnScHoopBar = null!;
        private int _selectedVertBarIdx = 2; // Default #5
        private int _selectedHoopBarIdx = 2; // Default #5
        private double _inheritedScTw = 2.0; // Inherited from Base Plate Wrw (default 2.0 ft)
        private int _inheritedScNb = 20;     // Inherited from Anchor Bolt / Base Plate Nb (default 20)

        private static readonly (string Label, string DiameterDesc, double Area, string TypicalUse)[] RebarOptions = new[]
        {
            ("#3", "3/8\" (0.375 in)", 0.11, "Light ties / temperature steel"),
            ("#4", "4/8\" (0.500 in)", 0.20, "Light-to-medium wall reinforcement"),
            ("#5", "5/8\" (0.625 in)", 0.31, "Standard ringwall vertical & hoop bars (Default / PDF)"),
            ("#6", "6/8\" (0.750 in)", 0.44, "Heavy wall / pedestal vertical bars"),
            ("#7", "7/8\" (0.875 in)", 0.60, "Heavy foundation reinforcement"),
            ("#8", "8/8\" (1.000 in)", 0.79, "Large foundation / mat reinforcement")
        };

        public RingWallFoundation()
        {
            InitializeComponent();
            _context = WaterTankDbContext.GetInstance();
            this.Load += RingWallFoundation_Load;
            button1.Click += Button1_Click;
            ModernInputFormTheme.Attach(
                this,
                AppState.CurrentTankType == TankType.MultiColumn
                    ? "Multi-Leg Concrete Pedestal Design"
                    : "Annular Ring-Wall Foundation Design",
                AppState.CurrentTankType == TankType.MultiColumn
                    ? "ACI 318-19 pedestal dimensions, reinforcement & concrete properties"
                    : "API 650 Annex B & ACI 318-19 ring-wall geometry, earth pressure & rebar",
                InputFormCategory.Foundation);
        }

        private void RingWallFoundation_Load(object? sender, EventArgs e)
        {
            if (AppState.CurrentTankType == TankType.MultiColumn)
            {
                SetupMultiColumnUI();
            }
            else
            {
                SetupSingleColumnUI();
            }
            LoadExistingData();
        }

        private void SetupMultiColumnUI()
        {
            if (AppState.CurrentTankType == TankType.MultiColumn)
            {
                this.Text = "Multi-Leg Pedestal Foundation";
                this.Size = new Size(712, 455);
                this.FormBorderStyle = FormBorderStyle.FixedDialog;
                this.MaximizeBox = false;

                // --- GroupBox 1: Governing Loads & ACI Factors ---
                groupBoxLoads = new GroupBox
                {
                    Text = "Governing Loads & ACI Factors",
                    Location = new Point(12, 12),
                    Size = new Size(305, 355)
                };
                this.Controls.Add(groupBoxLoads);

                int yLoad = 30;
                txtNumLegs = AddFieldToGroup(groupBoxLoads, "Number of Legs:", yLoad, true, 165);
                txtPu = AddFieldToGroup(groupBoxLoads, "Axial Pu (kips):", yLoad + 28, true, 165);
                txtMu = AddFieldToGroup(groupBoxLoads, "Moment Mu (k-ft):", yLoad + 56, true, 165);
                txtVu = AddFieldToGroup(groupBoxLoads, "Shear Vu (kips):", yLoad + 84, true, 165);

                Label lblNote = new Label
                {
                    Text = "Note: Loads and leg count are automatically\ninherited from Tank Analysis & Anchor Bolt.",
                    Location = new Point(12, yLoad + 118),
                    Size = new Size(280, 38),
                    ForeColor = Color.DimGray
                };
                groupBoxLoads.Controls.Add(lblNote);

                Label lblPhiTableHeader = new Label
                {
                    Text = "ACI 318 Transverse Reinf. Table (φ):",
                    Location = new Point(12, yLoad + 165),
                    AutoSize = true,
                    Font = new Font(this.Font, FontStyle.Bold)
                };
                groupBoxLoads.Controls.Add(lblPhiTableHeader);

                Label lblPhiTable = new Label
                {
                    Text = "No.   Shape          φ       Max Axial\n" +
                           "1.     Spirals      0.75       0.85 Po\n" +
                           "2.     Tied          0.65       0.80 Po",
                    Location = new Point(12, yLoad + 188),
                    Size = new Size(278, 62),
                    BorderStyle = BorderStyle.FixedSingle,
                    BackColor = Color.FromArgb(248, 249, 250),
                    Padding = new Padding(6, 4, 6, 4)
                };
                groupBoxLoads.Controls.Add(lblPhiTable);

                // --- GroupBox 2: Pedestal Geometry & Material ---
                groupBox2.Text = "Pedestal Geometry & Material";
                groupBox2.Location = new Point(328, 12);
                groupBox2.Size = new Size(354, 355);

                label1.Visible = textBox1.Visible = false;
                label2.Visible = textBox2.Visible = false;
                label3.Visible = textBox3.Visible = false;
                label4.Visible = textBox4.Visible = false;
                label5.Visible = textBox5.Visible = false;
                label6.Visible = textBox6.Visible = false;
                label7.Visible = textBox7.Visible = false;
                label8.Visible = textBox8.Visible = false;
                label9.Visible = textBox9.Visible = false;
                label10.Visible = textBox10.Visible = false;

                int startY = 26;
                int gapY = 31;

                txtFcPrime = AddFieldToGroup(groupBox2, "Concrete f'c (ksi):", startY, false, 198);
                txtFy = AddFieldToGroup(groupBox2, "Steel fy (ksi):", startY + gapY * 1, false, 198);

                // Transverse Reinforcement Shape Selector + Auto-populated φ box
                Label lblTrans = new Label { Text = "Transverse Reinf. (φ):", Location = new Point(12, startY + gapY * 2 + 3), AutoSize = true };
                cmbTransverse = new ComboBox
                {
                    Location = new Point(198, startY + gapY * 2),
                    Size = new Size(88, 23),
                    DropDownStyle = ComboBoxStyle.DropDownList
                };
                cmbTransverse.Items.AddRange(new object[] { "1. Spirals", "2. Tied" });
                txtPhi = new TextBox
                {
                    Location = new Point(292, startY + gapY * 2),
                    Size = new Size(46, 23),
                    ReadOnly = true,
                    BackColor = Color.FromArgb(240, 240, 240),
                    TextAlign = HorizontalAlignment.Center
                };
                cmbTransverse.SelectedIndexChanged += (s, e) =>
                {
                    txtPhi.Text = cmbTransverse.SelectedIndex == 0 ? "0.75" : "0.65";
                };
                cmbTransverse.SelectedIndex = 1; // Default: 2. Tied (0.65)
                groupBox2.Controls.Add(lblTrans);
                groupBox2.Controls.Add(cmbTransverse);
                groupBox2.Controls.Add(txtPhi);

                txtHef = AddFieldToGroup(groupBox2, "Embedment Depth hef (in):", startY + gapY * 3, false, 198);
                txtHp = AddFieldToGroup(groupBox2, "Pedestal Clear Height Hp (ft):", startY + gapY * 4, false, 198);
                txtGammaC = AddFieldToGroup(groupBox2, "Concrete Unit Wt (pcf):", startY + gapY * 5, false, 198);
                txtPedestalB = AddFieldToGroup(groupBox2, "Pedestal Size B (in):", startY + gapY * 6, false, 198);
                txtPedestalL = AddFieldToGroup(groupBox2, "Pedestal Size L (in):", startY + gapY * 7, false, 198);
                txtPedestalAs = AddFieldToGroup(groupBox2, "Provided Pedestal As (in²):", startY + gapY * 8, false, 198);
                txtFootingAs = AddFieldToGroup(groupBox2, "Provided Dev. Length (in):", startY + gapY * 9, false, 198);

                button1.Location = new Point(255, 380);
                button2.Location = new Point(355, 380);
            }
        }

        private void SetupSingleColumnUI()
        {
            this.Text = "Ring Wall Parameters";
            this.Size = new Size(808, 676);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;

            label1.Visible = textBox1.Visible = false;
            label2.Visible = textBox2.Visible = false;
            label3.Visible = textBox3.Visible = false;
            label4.Visible = textBox4.Visible = false;
            label5.Visible = textBox5.Visible = false;
            label6.Visible = textBox6.Visible = false;
            label7.Visible = textBox7.Visible = false;
            label8.Visible = textBox8.Visible = false;
            label9.Visible = textBox9.Visible = false;
            label10.Visible = textBox10.Visible = false;

            // --- Left Group: Predefined Tank Loads & Geotechnical Report Inputs ---
            grpScLoads = new GroupBox
            {
                Text = "Predefined Tank Loads & Foundation Inputs",
                Location = new Point(12, 12),
                Size = new Size(380, 308)
            };
            this.Controls.Add(grpScLoads);

            int yL = 24;
            int gap = 30;
            txtScP = AddScField(grpScLoads, "Factored Axial Load Pu:", yL + gap * 0, false, 174, 126, "(kip)");
            txtScMu = AddScField(grpScLoads, "Factored Moment Mu:", yL + gap * 1, false, 174, 126, "(kip-ft)");
            txtScVu = AddScField(grpScLoads, "Factored Shear Vu:", yL + gap * 2, false, 174, 126, "(kip)");
            txtScDcone = AddScField(grpScLoads, "Tank Cone Diameter Dcone:", yL + gap * 3, true, 174, 126, "(ft)");

            // Heading: Geotechnical Report Inputs + source note
            int yGeoHeader = yL + gap * 4 + 6;
            Label lblGeotechHeader = new Label
            {
                Text = "Geotechnical Report Inputs",
                Location = new Point(12, yGeoHeader),
                AutoSize = true,
                Font = new Font(this.Font, FontStyle.Bold)
            };
            grpScLoads.Controls.Add(lblGeotechHeader);

            Label lblGeotechSub = new Label
            {
                Text = "These inputs are directly coming from Geotechnical Reports.",
                Location = new Point(12, yGeoHeader + 18),
                Size = new Size(354, 18),
                ForeColor = Color.DimGray,
                Font = new Font("Segoe UI", 8F, FontStyle.Italic)
            };
            grpScLoads.Controls.Add(lblGeotechSub);

            int yGeo = yGeoHeader + 40;
            txtScQa = AddScField(grpScLoads, "Allow. Soil Bearing qa:", yGeo + gap * 0, false, 174, 126, "(ksf)");
            txtScGammaSoil = AddScField(grpScLoads, "Soil Unit Weight γs:", yGeo + gap * 1, false, 174, 126, "(pcf)");

            // Active Earth Coeff. Ka with 3-option dropdown + value box
            int yKa = yGeo + gap * 2;
            Label lblKa = new Label { Text = "Active Earth Coeff. Ka:", Location = new Point(12, yKa + 3), AutoSize = true };
            cmbScKaOption = new ComboBox
            {
                Location = new Point(174, yKa),
                Size = new Size(134, 23),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            cmbScKaOption.Items.AddRange(new object[]
            {
                "0.30 (Common)",
                "0.50 (Common)",
                "Custom Value"
            });
            txtScKa = new TextBox
            {
                Location = new Point(314, yKa),
                Size = new Size(54, 23),
                TextAlign = HorizontalAlignment.Center,
                ReadOnly = true,
                BackColor = Color.FromArgb(240, 240, 240),
                Text = "0.30"
            };
            cmbScKaOption.SelectedIndexChanged += CmbScKaOption_SelectedIndexChanged;
            cmbScKaOption.SelectedIndex = 0;
            grpScLoads.Controls.Add(lblKa);
            grpScLoads.Controls.Add(cmbScKaOption);
            grpScLoads.Controls.Add(txtScKa);
            txtScKa.BringToFront();

            // --- Right Group: Ring-Wall Geometry, Material & Reinforcement ---
            groupBox2.Text = "Ring-Wall Geometry, Material & Reinforcement";
            groupBox2.Location = new Point(402, 12);
            groupBox2.Size = new Size(380, 308);

            int yR = 24;
            int gapR = 38;
            txtScHw = AddScField(groupBox2, "Ring-Wall Height Hw:", yR + gapR * 0, false, 174, 126, "(ft)");
            txtScFc = AddScField(groupBox2, "Concrete Strength f'c:", yR + gapR * 1, false, 174, 126, "(ksi)");
            txtScFy = AddScField(groupBox2, "Reinforcing Steel Fy:", yR + gapR * 2, false, 174, 126, "(ksi)");
            txtScGammaC = AddScField(groupBox2, "Concrete Unit Wt γc:", yR + gapR * 3, false, 174, 126, "(pcf)");
            txtScCover = AddScField(groupBox2, "Concrete Clear Cover cc:", yR + gapR * 4, false, 174, 126, "(in)");

            // Vertical Reinforcement Bar Size (count auto-calculated in Results)
            Label lblVert = new Label { Text = "Vertical Bar Size:", Location = new Point(12, yR + gapR * 5 + 3), AutoSize = true };
            btnScVertBar = new Button
            {
                Location = new Point(174, yR + gapR * 5 - 1),
                Size = new Size(192, 25),
                Text = "#5 (Selected)",
                BackColor = Color.FromArgb(235, 243, 254),
                FlatStyle = FlatStyle.Standard,
                Cursor = Cursors.Hand
            };
            btnScVertBar.Click += (s, e) => OpenRebarSelectionDialog(true);
            groupBox2.Controls.Add(lblVert);
            groupBox2.Controls.Add(btnScVertBar);

            // Horizontal Hoop Reinforcement Bar Size (ring count auto-calculated in Results)
            Label lblHoop = new Label { Text = "Horizontal Hoop Bar:", Location = new Point(12, yR + gapR * 6 + 3), AutoSize = true };
            btnScHoopBar = new Button
            {
                Location = new Point(174, yR + gapR * 6 - 1),
                Size = new Size(192, 25),
                Text = "#5 (Selected)",
                BackColor = Color.FromArgb(235, 243, 254),
                FlatStyle = FlatStyle.Standard,
                Cursor = Cursors.Hand
            };
            btnScHoopBar.Click += (s, e) => OpenRebarSelectionDialog(false);
            groupBox2.Controls.Add(lblHoop);
            groupBox2.Controls.Add(btnScHoopBar);

            // --- Bottom Left Diagram: Circular Ringwall Plan (below Geotechnical side) ---
            picScPlan = new PictureBox
            {
                Location = new Point(12, 328),
                Size = new Size(380, 260),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            this.Controls.Add(picScPlan);

            // --- Bottom Right Diagram: Circular Ringwall Section ---
            picScSection = new PictureBox
            {
                Location = new Point(402, 328),
                Size = new Size(380, 260),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            this.Controls.Add(picScSection);

            LoadBaseDiagramBitmaps();
            txtScDcone.TextChanged += (s, e) => UpdateSingleColumnDiagrams();
            txtScHw.TextChanged += (s, e) => UpdateSingleColumnDiagrams();
            this.FormClosed += (s, e) =>
            {
                picScPlan?.Image?.Dispose();
                picScSection?.Image?.Dispose();
                _planBaseBmp?.Dispose();
                _sectionBaseBmp?.Dispose();
            };

            button1.Location = new Point(304, 600);
            button2.Location = new Point(404, 600);
            this.CenterToScreen();
        }

        private string? ResolveDiagramPath(string fileName)
        {
            string[] candidates = new[]
            {
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", fileName),
                Path.Combine(Application.StartupPath, "Images", fileName),
                Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "Images", fileName)),
                Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "..", "..", fileName))
            };
            return candidates.FirstOrDefault(File.Exists);
        }

        private void LoadBaseDiagramBitmaps()
        {
            try
            {
                string? planPath = ResolveDiagramPath("Circular Ringwall Plan.png");
                if (planPath != null)
                {
                    using var temp = new Bitmap(planPath);
                    _planBaseBmp = new Bitmap(temp);
                    StripOriginalBlueBolts(_planBaseBmp);
                }
                string? sectionPath = ResolveDiagramPath("Circular Ringwall Section.png");
                if (sectionPath != null)
                {
                    using var temp = new Bitmap(sectionPath);
                    _sectionBaseBmp = new Bitmap(temp);
                }
            }
            catch { }
        }

        private static string FormatFeetInches(double feet)
        {
            if (feet <= 0) return "0'-0\"";
            int wholeFeet = (int)Math.Floor(feet);
            double remInches = Math.Round((feet - wholeFeet) * 12.0, 2);
            if (remInches >= 12.0)
            {
                wholeFeet += 1;
                remInches -= 12.0;
            }
            string inchStr = Math.Abs(remInches - Math.Round(remInches)) < 0.01
                ? ((int)Math.Round(remInches)).ToString(CultureInfo.InvariantCulture)
                : remInches.ToString("0.##", CultureInfo.InvariantCulture);
            return $"{wholeFeet}'-{inchStr}\"";
        }

        private static void DrawSubscriptDclLabel(Graphics g, string valueStr, RectangleF box, float baseFontPx, Color bgColor)
        {
            using var bgBrush = new SolidBrush(bgColor);
            g.FillRectangle(bgBrush, box);

            string suffix = $" = {valueStr}";
            float fontSize = baseFontPx;
            Font mainFont, subFont;
            SizeF dSize, clSize, sufSize;
            float totalW;

            while (true)
            {
                mainFont = new Font("Arial", fontSize, FontStyle.Bold, GraphicsUnit.Pixel);
                subFont = new Font("Arial", fontSize * 0.62f, FontStyle.Bold, GraphicsUnit.Pixel);
                dSize = g.MeasureString("D", mainFont, PointF.Empty, StringFormat.GenericTypographic);
                clSize = g.MeasureString("CL", subFont, PointF.Empty, StringFormat.GenericTypographic);
                sufSize = g.MeasureString(suffix, mainFont, PointF.Empty, StringFormat.GenericTypographic);
                totalW = dSize.Width + clSize.Width + sufSize.Width;

                if (totalW <= box.Width - 6f || fontSize <= 14f)
                    break;

                mainFont.Dispose();
                subFont.Dispose();
                fontSize -= 2f;
            }

            using (mainFont)
            using (subFont)
            using (var textBrush = new SolidBrush(Color.Black))
            {
                float startX = box.X + (box.Width - totalW) / 2f;
                float mainY = box.Y + (box.Height - dSize.Height) / 2f;
                float subY = mainY + dSize.Height - clSize.Height + (fontSize * 0.06f);

                g.DrawString("D", mainFont, textBrush, startX, mainY, StringFormat.GenericTypographic);
                g.DrawString("CL", subFont, textBrush, startX + dSize.Width - (fontSize * 0.03f), subY, StringFormat.GenericTypographic);
                g.DrawString(suffix, mainFont, textBrush, startX + dSize.Width + clSize.Width, mainY, StringFormat.GenericTypographic);
            }
        }

        private static void DrawCenteredLabel(Graphics g, string text, RectangleF box, float baseFontPx, Color bgColor)
        {
            using var bgBrush = new SolidBrush(bgColor);
            g.FillRectangle(bgBrush, box);

            float fontSize = baseFontPx;
            Font font;
            SizeF textSize;
            while (true)
            {
                font = new Font("Arial", fontSize, FontStyle.Bold, GraphicsUnit.Pixel);
                textSize = g.MeasureString(text, font, PointF.Empty, StringFormat.GenericTypographic);
                if (textSize.Width <= box.Width - 6f || fontSize <= 14f)
                    break;
                font.Dispose();
                fontSize -= 2f;
            }

            using (font)
            using (var textBrush = new SolidBrush(Color.Black))
            {
                float x = box.X + (box.Width - textSize.Width) / 2f;
                float y = box.Y + (box.Height - textSize.Height) / 2f;
                g.DrawString(text, font, textBrush, x, y, StringFormat.GenericTypographic);
            }
        }

        private static void StripOriginalBlueBolts(Bitmap bmp)
        {
            Color bg = bmp.GetPixel(10, 10);
            int maxY = Math.Min(bmp.Height, 1120);
            for (int y = 25; y < maxY; y++)
            {
                for (int x = 60; x < bmp.Width - 60; x++)
                {
                    Color p = bmp.GetPixel(x, y);
                    // Original baked-in bolts are blue-tinted while ring lines/speckles are neutral gray/black
                    if ((p.B - p.R) > 12 || (p.B - p.G) > 12)
                    {
                        bmp.SetPixel(x, y, bg);
                    }
                }
            }
        }

        private static void DrawDynamicAnchorBolts(Graphics g, int boltCount, Color bgColor)
        {
            if (boltCount <= 0) return;

            const float cx = 603.5f;
            const float cy = 560.0f;
            const float rx = 482.0f;
            const float ry = 490.5f;

            // Compute perimeter spacing so nuts auto-scale cleanly for very high bolt counts
            double approxCircumference = Math.PI * (rx + ry);
            double spacing = approxCircumference / boltCount;
            float outerR = (float)Math.Min(17.5, Math.Max(7.5, spacing * 0.34));
            float innerR = outerR * 0.50f;
            float outerPenW = Math.Max(2.2f, outerR * 0.25f);
            float innerPenW = Math.Max(1.8f, outerR * 0.19f);

            Color boltBlue = Color.FromArgb(14, 34, 196);
            using var fillBrush = new SolidBrush(bgColor);
            using var outerPen = new Pen(boltBlue, outerPenW) { LineJoin = LineJoin.Miter };
            using var innerPen = new Pen(boltBlue, innerPenW);

            PointF[] oct = new PointF[8];
            for (int i = 0; i < boltCount; i++)
            {
                double angle = (-Math.PI / 2.0) + (2.0 * Math.PI * i / boltCount);
                float bx = cx + (float)(rx * Math.Cos(angle));
                float by = cy + (float)(ry * Math.Sin(angle));

                for (int k = 0; k < 8; k++)
                {
                    double aOct = (Math.PI / 8.0) + (k * Math.PI / 4.0);
                    oct[k] = new PointF(bx + (float)(outerR * Math.Cos(aOct)), by + (float)(outerR * Math.Sin(aOct)));
                }

                g.FillPolygon(fillBrush, oct);
                g.DrawPolygon(outerPen, oct);
                g.DrawEllipse(innerPen, bx - innerR, by - innerR, innerR * 2f, innerR * 2f);
            }
        }

        private void UpdateSingleColumnDiagrams()
        {
            if (AppState.CurrentTankType == TankType.MultiColumn) return;

            double dcone = 21.0;
            if (txtScDcone != null && double.TryParse(txtScDcone.Text.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out double dParsed) && dParsed > 0)
                dcone = dParsed;

            double hw = 9.0;
            if (txtScHw != null && double.TryParse(txtScHw.Text.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out double hParsed) && hParsed > 0)
                hw = hParsed;

            string dclText = FormatFeetInches(dcone);
            string hwText = FormatFeetInches(hw);

            if (_planBaseBmp != null && picScPlan != null)
            {
                var bmp = new Bitmap(_planBaseBmp);
                using (var g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.HighQuality;
                    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    Color bg = bmp.GetPixel(10, 10);
                    // Draw exact Nb anchor bolts inherited from Anchor Bolt / Base Plate
                    DrawDynamicAnchorBolts(g, _inheritedScNb, bg);
                    // Erase original bottom "D_CL = 21'-0"" between dimension lines (x=420..795, y=1180..1258)
                    DrawSubscriptDclLabel(g, dclText, new RectangleF(420f, 1180f, 375f, 78f), 54f, bg);
                }
                var old = picScPlan.Image;
                picScPlan.Image = bmp;
                old?.Dispose();
            }

            if (_sectionBaseBmp != null && picScSection != null)
            {
                var bmp = new Bitmap(_sectionBaseBmp);
                using (var g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.HighQuality;
                    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    Color bg = bmp.GetPixel(10, 10);
                    // 1. Top "D_CL = 21'-0"" above top arrow line (y=32..79)
                    DrawSubscriptDclLabel(g, dclText, new RectangleF(600f, 32f, 340f, 47f), 38f, bg);
                    // 2. Middle "D = 21'-0" (CL)" below "TANK BASE (CONE)" and above red centerline (y=235..278)
                    DrawCenteredLabel(g, $"D = {dclText} (CL)", new RectangleF(580f, 235f, 380f, 43f), 35f, bg);
                    // 3. Right "h = 9'-0"" between vertical arrows (x=1270..1525, y=536..586)
                    DrawCenteredLabel(g, $"h = {hwText}", new RectangleF(1270f, 536f, 255f, 50f), 34f, bg);
                }
                var old = picScSection.Image;
                picScSection.Image = bmp;
                old?.Dispose();
            }
        }

        private void CmbScKaOption_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (cmbScKaOption == null || txtScKa == null) return;
            if (cmbScKaOption.SelectedIndex == 0)
            {
                txtScKa.Text = "0.30";
                txtScKa.ReadOnly = true;
                txtScKa.BackColor = Color.FromArgb(240, 240, 240);
            }
            else if (cmbScKaOption.SelectedIndex == 1)
            {
                txtScKa.Text = "0.50";
                txtScKa.ReadOnly = true;
                txtScKa.BackColor = Color.FromArgb(240, 240, 240);
            }
            else
            {
                txtScKa.ReadOnly = false;
                txtScKa.BackColor = Color.White;
                txtScKa.Focus();
                txtScKa.SelectAll();
            }
        }

        private TextBox AddScField(GroupBox grp, string labelText, int yPos, bool isReadOnly, int txtX, int txtW, string? unitText = null)
        {
            Label lbl = new Label { Text = labelText, Location = new Point(12, yPos + 3), AutoSize = true };
            TextBox txt = new TextBox
            {
                Location = new Point(txtX, yPos),
                Size = new Size(txtW, 23),
                ReadOnly = isReadOnly,
                BackColor = isReadOnly ? Color.FromArgb(240, 240, 240) : Color.White
            };
            grp.Controls.Add(lbl);
            grp.Controls.Add(txt);
            if (!string.IsNullOrWhiteSpace(unitText))
            {
                Label lblUnit = new Label
                {
                    Text = unitText,
                    Location = new Point(txtX + txtW + 6, yPos + 3),
                    AutoSize = true,
                    ForeColor = Color.FromArgb(60, 60, 60)
                };
                grp.Controls.Add(lblUnit);
            }
            txt.BringToFront();
            return txt;
        }

        private TextBox AddFieldToGroup(GroupBox grp, string labelText, int yPos, bool isReadOnly, int txtX = 155)
        {
            Label lbl = new Label { Text = labelText, Location = new Point(12, yPos + 3), AutoSize = true };
            TextBox txt = new TextBox
            {
                Location = new Point(txtX, yPos),
                Size = new Size(133, 23),
                ReadOnly = isReadOnly,
                BackColor = isReadOnly ? Color.FromArgb(240, 240, 240) : Color.White
            };
            grp.Controls.Add(lbl);
            grp.Controls.Add(txt);
            txt.BringToFront();
            return txt;
        }

        private void LoadExistingData()
        {
            AnchorBoltEntity? anchorBolt = null;
            if (AppState.CurrentTankType == TankType.MultiColumn)
            {
                AppState.Load();
                anchorBolt = _context.AnchorBoltEntity?.FirstOrDefault();
                var basePlate = _context.BasePlateEntity?.FirstOrDefault();
                var loadService = new Services.LoadService();
                var (puGov, muGov, vuGov) = loadService.GetGoverningLoads();

                int numLegs = AppState.NoOfColumns > 1
                    ? AppState.NoOfColumns
                    : ((anchorBolt?.Ns.HasValue == true && anchorBolt.Ns.Value > 0) ? anchorBolt.Ns.Value : 4);

                double pu = (anchorBolt?.Pu.HasValue == true && anchorBolt.Pu.Value > 0) ? anchorBolt.Pu.Value : puGov;
                double mu = (basePlate?.OverturningMoment.HasValue == true && basePlate.OverturningMoment.Value > 0)
                            ? basePlate.OverturningMoment.Value
                            : ((anchorBolt?.Mu.HasValue == true && anchorBolt.Mu.Value > 0) ? anchorBolt.Mu.Value : muGov);
                double vu = (anchorBolt != null && anchorBolt.Vu > 0) ? anchorBolt.Vu : vuGov;

                if (txtNumLegs != null) txtNumLegs.Text = numLegs.ToString(CultureInfo.InvariantCulture);
                if (txtPu != null) txtPu.Text = pu.ToString("F4", CultureInfo.InvariantCulture);
                if (txtMu != null) txtMu.Text = mu.ToString("F4", CultureInfo.InvariantCulture);
                if (txtVu != null) txtVu.Text = vu.ToString("F4", CultureInfo.InvariantCulture);
            }
            else
            {
                LoadSingleColumnData();
                return;
            }

            _existingEntity = _context.Set<RingWallEntity>().FirstOrDefault();
            if (_existingEntity == null)
            {
                if (AppState.CurrentTankType == TankType.MultiColumn)
                {
                    double autoB = (anchorBolt?.PedestalSize.HasValue == true && anchorBolt.PedestalSize.Value > 0) ? anchorBolt.PedestalSize.Value : 39.0;
                    double autoL = (anchorBolt?.PedestalLength.HasValue == true && anchorBolt.PedestalLength.Value > 0) ? anchorBolt.PedestalLength.Value : autoB;
                    double autoHef = (anchorBolt?.Hef.HasValue == true && anchorBolt.Hef.Value > 0) ? anchorBolt.Hef.Value : 35.0;

                    txtFcPrime.Text = "4.0";
                    txtFy.Text = "60";
                    cmbTransverse.SelectedIndex = 1; // 2. Tied (0.65)
                    txtHef.Text = autoHef.ToString(CultureInfo.InvariantCulture);
                    txtHp.Text = "7.417";
                    txtGammaC.Text = "150";
                    txtPedestalB.Text = autoB.ToString(CultureInfo.InvariantCulture);
                    txtPedestalL.Text = autoL.ToString(CultureInfo.InvariantCulture);
                    txtPedestalAs.Text = "7.92"; // 18-#6 bars
                    txtFootingAs.Text = "30";    // 30 in provided development length
                }
                return;
            }

            if (AppState.CurrentTankType == TankType.MultiColumn)
            {
                double autoB = (anchorBolt?.PedestalSize.HasValue == true && anchorBolt.PedestalSize.Value > 0) ? anchorBolt.PedestalSize.Value : 39.0;
                double autoL = (anchorBolt?.PedestalLength.HasValue == true && anchorBolt.PedestalLength.Value > 0) ? anchorBolt.PedestalLength.Value : autoB;
                double autoHef = (anchorBolt?.Hef.HasValue == true && anchorBolt.Hef.Value > 0) ? anchorBolt.Hef.Value : 35.0;

                txtFcPrime.Text = (_existingEntity.FcPrime ?? 4.0).ToString(CultureInfo.InvariantCulture);
                txtFy.Text = (_existingEntity.Fy ?? 60.0).ToString(CultureInfo.InvariantCulture);

                double phiSaved = _existingEntity.PhiCompression ?? 0.65;
                cmbTransverse.SelectedIndex = Math.Abs(phiSaved - 0.75) < 0.01 ? 0 : 1;
                txtPhi.Text = cmbTransverse.SelectedIndex == 0 ? "0.75" : "0.65";

                txtHef.Text = (_existingEntity.Hef ?? autoHef).ToString(CultureInfo.InvariantCulture);
                txtHp.Text = (_existingEntity.Hp ?? 7.417).ToString(CultureInfo.InvariantCulture);
                txtGammaC.Text = (_existingEntity.GammaC ?? 150.0).ToString(CultureInfo.InvariantCulture);
                txtPedestalB.Text = (_existingEntity.PedestalSizeB ?? autoB).ToString(CultureInfo.InvariantCulture);
                txtPedestalL.Text = (_existingEntity.PedestalSizeL ?? autoL).ToString(CultureInfo.InvariantCulture);
                txtPedestalAs.Text = (_existingEntity.PedestalAsProv ?? 7.92).ToString(CultureInfo.InvariantCulture);

                double savedLprov = _existingEntity.FootingAsProv ?? 30.0;
                if (Math.Abs(savedLprov - 5.28) < 0.01) savedLprov = 30.0; // Upgrade legacy default
                txtFootingAs.Text = savedLprov.ToString(CultureInfo.InvariantCulture);
            }
        }

        private void LoadSingleColumnData()
        {
            var anchorBolt = _context.AnchorBoltEntity?.FirstOrDefault();
            var basePlate = _context.BasePlateEntity?.FirstOrDefault();
            var loadService = new Services.LoadService();
            var (puGov, muGov, vuGov) = loadService.GetGoverningLoads();

            _existingEntity = _context.Set<RingWallEntity>().FirstOrDefault();

            // Governing Pu, Mu, Vu (live LoadService first, matching BasePlate/AnchorBolt)
            double pVal = puGov > 0
                ? puGov
                : ((_existingEntity?.ScPu.HasValue == true && _existingEntity.ScPu.Value > 0)
                    ? _existingEntity.ScPu.Value
                    : (basePlate?.Pu ?? 1653.556));
            double muVal = muGov > 0
                ? muGov
                : ((_existingEntity?.ScMu.HasValue == true && _existingEntity.ScMu.Value > 0)
                    ? _existingEntity.ScMu.Value
                    : (basePlate?.OverturningMoment ?? anchorBolt?.Mu ?? 2903.3789));
            double vuVal = vuGov > 0
                ? vuGov
                : ((_existingEntity?.ScVu.HasValue == true && _existingEntity.ScVu.Value > 0)
                    ? _existingEntity.ScVu.Value
                    : ((anchorBolt != null && anchorBolt.Vu > 0) ? anchorBolt.Vu : 53.43));

            // Tank Cone Diameter Dcone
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

            // Ringwall thickness tw inherited from Base Plate Wrw (default 2.0 ft)
            _inheritedScTw = (basePlate?.Wrw.HasValue == true && basePlate.Wrw.Value >= 1.0)
                ? basePlate.Wrw.Value
                : ((_existingEntity != null && _existingEntity.Trw >= 1.0) ? _existingEntity.Trw : 2.0);

            // Number of anchor bolts Nb inherited from Anchor Bolt / Base Plate (default 20)
            _inheritedScNb = (anchorBolt != null && anchorBolt.Nb > 0)
                ? anchorBolt.Nb
                : ((basePlate?.Nb.HasValue == true && basePlate.Nb.Value > 0) ? basePlate.Nb.Value : 20);

            txtScP.Text = pVal.ToString("F4", CultureInfo.InvariantCulture);
            txtScMu.Text = muVal.ToString("F4", CultureInfo.InvariantCulture);
            txtScVu.Text = vuVal.ToString("F4", CultureInfo.InvariantCulture);
            txtScDcone.Text = coneDiamFt.ToString("F2", CultureInfo.InvariantCulture);

            // Check if entity was already saved under Final Schema v3 (Updated Ring Wall.pdf)
            bool isFinalSchema = _existingEntity != null && (_existingEntity.ScSchemaVersion ?? 0) >= 3;
            if (!isFinalSchema)
            {
                txtScQa.Text = "4.0";
                txtScGammaSoil.Text = "125";
                cmbScKaOption.SelectedIndex = 0; // 0.30 (Common)
                txtScKa.Text = "0.30";

                txtScHw.Text = "9";
                txtScFc.Text = "4.0";
                txtScFy.Text = "60";
                txtScGammaC.Text = "150";
                txtScCover.Text = "3.0";

                _selectedVertBarIdx = 2; // #5
                _selectedHoopBarIdx = 2; // #5
                UpdateRebarButtonLabels();
                UpdateSingleColumnDiagrams();
                return;
            }

            double hw = (_existingEntity!.Hw.HasValue && _existingEntity.Hw.Value > 0) ? _existingEntity.Hw.Value : 9.0;
            double coverSaved = _existingEntity.Cc > 0 ? _existingEntity.Cc : 3.0;

            double fcKsi = _existingEntity.ScFcPrime ?? 4.0;
            if (fcKsi > 100) fcKsi /= 1000.0;

            txtScQa.Text = (_existingEntity.ScQa ?? 4.0).ToString("0.##", CultureInfo.InvariantCulture);
            txtScGammaSoil.Text = (_existingEntity.ScGammaSoil ?? 125.0).ToString("0.#", CultureInfo.InvariantCulture);

            double savedKa = _existingEntity.ScKa ?? 0.30;
            if (Math.Abs(savedKa - 0.30) < 0.0001)
            {
                cmbScKaOption.SelectedIndex = 0;
                txtScKa.Text = "0.30";
            }
            else if (Math.Abs(savedKa - 0.50) < 0.0001)
            {
                cmbScKaOption.SelectedIndex = 1;
                txtScKa.Text = "0.50";
            }
            else
            {
                cmbScKaOption.SelectedIndex = 2;
                txtScKa.Text = savedKa.ToString("0.####", CultureInfo.InvariantCulture);
            }

            txtScHw.Text = hw.ToString("0.##", CultureInfo.InvariantCulture);
            txtScFc.Text = fcKsi.ToString("0.##", CultureInfo.InvariantCulture);
            txtScFy.Text = (_existingEntity.ScFy ?? 60.0).ToString("0.##", CultureInfo.InvariantCulture);
            txtScGammaC.Text = (_existingEntity.ScGammaC ?? 150.0).ToString("0.#", CultureInfo.InvariantCulture);
            txtScCover.Text = coverSaved.ToString("0.##", CultureInfo.InvariantCulture);

            string savedVertBar = _existingEntity.VertBarLabel ?? "#5";
            int vIdx = Array.FindIndex(RebarOptions, b => b.Label == savedVertBar);
            _selectedVertBarIdx = vIdx >= 0 ? vIdx : 2;

            string savedHoopBar = _existingEntity.HoopBarLabel ?? "#5";
            int hIdx = Array.FindIndex(RebarOptions, b => b.Label == savedHoopBar);
            _selectedHoopBarIdx = hIdx >= 0 ? hIdx : 2;
            UpdateRebarButtonLabels();
            UpdateSingleColumnDiagrams();
        }

        private void Button1_Click(object? sender, EventArgs e)
        {
            if (_existingEntity == null)
            {
                _existingEntity = new RingWallEntity();
                _context.Set<RingWallEntity>().Add(_existingEntity);
            }

            if (AppState.CurrentTankType == TankType.MultiColumn)
            {
                double.TryParse(txtFcPrime.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out double fc); _existingEntity.FcPrime = fc;
                double.TryParse(txtFy.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out double fy); _existingEntity.Fy = fy;
                _existingEntity.PhiCompression = cmbTransverse.SelectedIndex == 0 ? 0.75 : 0.65;
                double.TryParse(txtHef.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out double hef); _existingEntity.Hef = hef;
                double.TryParse(txtHp.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out double hp); _existingEntity.Hp = hp;
                double.TryParse(txtGammaC.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out double gc); _existingEntity.GammaC = gc;
                double.TryParse(txtPedestalB.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out double b); _existingEntity.PedestalSizeB = b;
                double.TryParse(txtPedestalL.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out double l); _existingEntity.PedestalSizeL = l;
                double.TryParse(txtPedestalAs.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out double asProv); _existingEntity.PedestalAsProv = asProv;
                double.TryParse(txtFootingAs.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out double fAsProv); _existingEntity.FootingAsProv = fAsProv;
            }
            else
            {
                double.TryParse(txtScDcone.Text.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out double dcl);
                if (dcl <= 0) dcl = _existingEntity.ScDcl ?? 21.0;
                double tw = _inheritedScTw >= 1.0 ? _inheritedScTw : 2.0;

                double doFt = dcl + tw;
                double diFt = dcl - tw;
                double ro = doFt / 2.0;
                double ri = diFt / 2.0;
                double rcl = dcl / 2.0;
                var eq = new FoundationEquations.RingWallEquations();

                double.TryParse(txtScP.Text.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out double scPu);
                double.TryParse(txtScMu.Text.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out double scMu);
                double.TryParse(txtScVu.Text.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out double scVu);
                double.TryParse(txtScHw.Text.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out double hw);
                double.TryParse(txtScFc.Text.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out double fcInput);
                double.TryParse(txtScFy.Text.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out double fyKsi);
                double.TryParse(txtScGammaC.Text.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out double gammaC);
                double.TryParse(txtScCover.Text.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out double coverIn);
                double.TryParse(txtScQa.Text.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out double qaKsf);
                double.TryParse(txtScGammaSoil.Text.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out double gammaSoil);
                double.TryParse(txtScKa.Text.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out double ka);

                double fcPsi = fcInput > 100 ? fcInput : (fcInput > 0 ? fcInput * 1000.0 : 4000.0);
                if (fcPsi < 3000.0)
                {
                    MessageBox.Show("Minimum concrete compressive strength f'c must be ≥ 3.0 ksi (3,000 psi) per API 650 Figure B.1.", "Invalid Concrete Strength", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    this.DialogResult = DialogResult.None;
                    return;
                }

                if (hw > 0 && hw < 2.0)
                {
                    MessageBox.Show("Minimum ringwall height / founding depth Hw must be ≥ 2.0 ft per API 650 Annex B, B.4.2.2.", "Invalid Ring-Wall Height", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    this.DialogResult = DialogResult.None;
                    return;
                }

                double bf = (_existingEntity.ScBf.HasValue && _existingEntity.ScBf.Value > 0) ? _existingEntity.ScBf.Value : 6.5;
                var footing = _context.FootingEntity?.FirstOrDefault();
                double hf = (footing?.FootingThickness.HasValue == true && footing.FootingThickness.Value > 0)
                    ? (footing.FootingThickness.Value / 12.0)
                    : ((_existingEntity.ScHf.HasValue && _existingEntity.ScHf.Value > 0) ? _existingEntity.ScHf.Value : 3.0);

                double coverFinal = coverIn > 0 ? coverIn : 3.0;
                double hwFinal = hw > 0 ? hw : 9.0;
                double fyFinal = fyKsi > 0 ? fyKsi : 60.0;
                double fcKsiFinal = fcPsi / 1000.0;
                double gammaSoilFinal = gammaSoil > 0 ? gammaSoil : 125.0;
                double kaFinal = cmbScKaOption.SelectedIndex == 0 ? 0.30 : (cmbScKaOption.SelectedIndex == 1 ? 0.50 : ka);
                if (kaFinal <= 0 || kaFinal > 2.0)
                {
                    MessageBox.Show("Please enter a valid Active Earth Pressure Coefficient Ka (greater than 0 and ≤ 2.0).", "Invalid Ka Value", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    this.DialogResult = DialogResult.None;
                    return;
                }

                double phActive = eq.LateralEarthPressureCasePsf(kaFinal, gammaSoilFinal, hwFinal);
                double muFlexActive = eq.FactoredCantileverMomentCaseKipFtPerFt(eq.ServiceCantileverMomentCaseKipFtPerFt(phActive, hwFinal), 1.6);

                int vIdx = (_selectedVertBarIdx >= 0 && _selectedVertBarIdx < RebarOptions.Length) ? _selectedVertBarIdx : 2;
                var vOpt = RebarOptions[vIdx];
                double vDb = eq.BarDiameterFromLabelIn(vOpt.Label);
                double dDesVert = eq.WallEffectiveDepthDesignIn(eq.WallEffectiveDepthIn(tw, coverFinal, vDb));
                double asReqFlexGov = eq.RequiredFlexuralSteelPerFtIn2(muFlexActive, dDesVert, fcKsiFinal, fyFinal, 12.0, 0.90);
                int vertCount = eq.AutoVerticalBarsPerFace(dcl, tw, coverFinal, vDb, vOpt.Area, 12.0, asReqFlexGov);

                int hIdx = (_selectedHoopBarIdx >= 0 && _selectedHoopBarIdx < RebarOptions.Length) ? _selectedHoopBarIdx : 2;
                var hOpt = RebarOptions[hIdx];
                double hDb = eq.BarDiameterFromLabelIn(hOpt.Label);
                double ashLoadActive = eq.RequiredHoopSteelLoadBasedIn2PerFt(eq.CircumferentialHoopTensionCaseKipPerFt(phActive, rcl), fyFinal, 0.90);
                double ashGov1Ft = Math.Max(eq.ApiMinHorizontalSteelPerFtIn2(tw), ashLoadActive);
                int hoopCount = eq.AutoHoopRingsPerFace(hwFinal, coverFinal, hDb, hOpt.Area, ashGov1Ft, 8.0);

                double hEffIn = eq.EffectiveWallHeightForHoopsIn(hwFinal, coverFinal, hDb);
                double shActualIn = hoopCount > 1 ? Math.Round(hEffIn / (hoopCount - 1), 4) : hEffIn;

                _existingEntity.ScDcl = dcl;
                _existingEntity.Rin = ri;
                _existingEntity.Rout = ro;
                _existingEntity.Trw = tw;
                _existingEntity.B = bf > 0 ? bf : 6.5;
                _existingEntity.Tedge = hf > 0 ? hf : 3.0;
                _existingEntity.Rcl = rcl;
                _existingEntity.Rrw = rcl;
                _existingEntity.Cc = coverFinal;
                _existingEntity.A = eq.RingWallCrossSectionalAreaFt2(doFt, diFt);

                _existingEntity.ScPu = scPu;
                _existingEntity.ScMu = scMu;
                _existingEntity.ScVu = scVu;
                _existingEntity.Hw = hwFinal;
                _existingEntity.ScBf = bf > 0 ? bf : 6.5;
                _existingEntity.ScHf = hf > 0 ? hf : 3.0;
                _existingEntity.ScFcPrime = fcPsi;
                _existingEntity.ScFy = fyKsi > 0 ? fyKsi : 60.0;
                _existingEntity.ScGammaC = gammaC > 0 ? gammaC : 150.0;
                _existingEntity.ScQa = qaKsf > 0 ? qaKsf : 4.0;
                _existingEntity.ScGammaSoil = gammaSoil > 0 ? gammaSoil : 125.0;
                _existingEntity.ScKa = kaFinal;

                _existingEntity.VertBarLabel = vOpt.Label;
                _existingEntity.VertBarArea = vOpt.Area;
                _existingEntity.VertBarCountPerFace = vertCount;
                _existingEntity.VertRebarCallout = $"{vertCount} {vOpt.Label} EF";

                _existingEntity.HoopBarLabel = hOpt.Label;
                _existingEntity.HoopBarArea = hOpt.Area;
                _existingEntity.HoopBarCountPerFace = hoopCount;
                _existingEntity.HoopSpacingProv = shActualIn;
                _existingEntity.ScSchemaVersion = 3;
                _existingEntity.ScSoilCaseMode = 1; // Driven directly by selected Ka (0.30, 0.50, or custom)
            }
            _context.SaveChanges();
            if (AppState.CurrentTankType != TankType.MultiColumn)
            {
                MessageBox.Show("Ring wall foundation data saved successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void UpdateRebarButtonLabels()
        {
            if (btnScVertBar != null && _selectedVertBarIdx >= 0 && _selectedVertBarIdx < RebarOptions.Length)
            {
                var opt = RebarOptions[_selectedVertBarIdx];
                btnScVertBar.Text = $"{opt.Label} (Selected)";
            }
            if (btnScHoopBar != null && _selectedHoopBarIdx >= 0 && _selectedHoopBarIdx < RebarOptions.Length)
            {
                var opt = RebarOptions[_selectedHoopBarIdx];
                btnScHoopBar.Text = $"{opt.Label} (Selected)";
            }
        }

        private void OpenRebarSelectionDialog(bool isVertical)
        {
            int currentIdx = isVertical ? _selectedVertBarIdx : _selectedHoopBarIdx;
            string roleTitle = isVertical ? "Vertical Bars (Each Face)" : "Horizontal Hoop Bars (Each Face)";

            using (Form dlg = new Form())
            {
                dlg.Text = $"Select Reinforcing Bar Size — {roleTitle}";
                dlg.Size = new Size(680, 390);
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.BackColor = Color.White;
                dlg.Font = new Font("Segoe UI", 9F, FontStyle.Regular);

                Label lblHeader = new Label
                {
                    Text = $"ACI 318 / ASTM A615 Standard Reinforcing Bar Table — {roleTitle}",
                    Location = new Point(14, 12),
                    AutoSize = true,
                    Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(25, 55, 109)
                };
                dlg.Controls.Add(lblHeader);

                Label lblSub = new Label
                {
                    Text = "Bar numbers represent bar diameter in eighths of an inch (1/8 in). Select a row and click 'Select Bar' (or double-click):",
                    Location = new Point(14, 34),
                    AutoSize = true,
                    ForeColor = Color.DimGray
                };
                dlg.Controls.Add(lblSub);

                DataGridView dgv = new DataGridView
                {
                    Location = new Point(14, 58),
                    Size = new Size(636, 178),
                    ReadOnly = true,
                    AllowUserToAddRows = false,
                    AllowUserToDeleteRows = false,
                    AllowUserToResizeRows = false,
                    RowHeadersVisible = false,
                    SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                    MultiSelect = false,
                    BackgroundColor = Color.White,
                    BorderStyle = BorderStyle.FixedSingle,
                    AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                    ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                    ColumnHeadersHeight = 28,
                    RowTemplate = { Height = 24 },
                    Font = new Font("Segoe UI", 9F, FontStyle.Regular)
                };
                dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.75F, FontStyle.Bold);
                dgv.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(236, 240, 245);
                dgv.DefaultCellStyle.SelectionBackColor = Color.FromArgb(204, 228, 247);
                dgv.DefaultCellStyle.SelectionForeColor = Color.Black;
                dgv.EnableHeadersVisualStyles = false;

                dgv.Columns.Add("BarSize", "Dropdown Selection");
                dgv.Columns.Add("BarDiam", "Bar Diameter (in)");
                dgv.Columns.Add("BarArea", "Cross-Sectional Area Ab (in²)");
                dgv.Columns.Add("TypicalUse", "Typical Use");

                dgv.Columns[0].FillWeight = 18;
                dgv.Columns[1].FillWeight = 22;
                dgv.Columns[2].FillWeight = 25;
                dgv.Columns[3].FillWeight = 35;

                for (int i = 0; i < RebarOptions.Length; i++)
                {
                    var opt = RebarOptions[i];
                    string labelDisplay = i == 2 ? $"{opt.Label} (Default)" : opt.Label;
                    dgv.Rows.Add(labelDisplay, opt.DiameterDesc, $"{opt.Area:0.00} in²", opt.TypicalUse);
                }

                if (currentIdx >= 0 && currentIdx < dgv.Rows.Count)
                {
                    dgv.ClearSelection();
                    dgv.Rows[currentIdx].Selected = true;
                    dgv.CurrentCell = dgv.Rows[currentIdx].Cells[0];
                }

                dlg.Controls.Add(dgv);

                Label lblGuide = new Label
                {
                    Text = isVertical
                        ? "Selection Guide (Vertical Bars — API 650 B.4.2.3(e)): Minimum vertical steel As,v,min = 0.0015 × Ach (0.432 in²/ft for 24-in wall).\nStandard layout: #5 bars @ ≤12 in. O.C. on outer face, both faces (e.g. 72 #5 EF = 144 bars total for D_CL = 21 ft, 3-in. cover)."
                        : "Selection Guide (Horizontal Hoop Rings — API 650 B.4.2.3(d)): Minimum horizontal steel As,h,min = 0.0025 × Acv (0.720 in²/ft for 24-in wall).\nStandard layout: #5 bars @ ~7.24–8.0 in. O.C. each face (e.g. 15 #5 rings EF = 30 rings total for Hw = 9 ft, 3-in. cover).",
                    Location = new Point(14, 244),
                    Size = new Size(636, 52),
                    BorderStyle = BorderStyle.FixedSingle,
                    BackColor = Color.FromArgb(248, 250, 252),
                    Padding = new Padding(8, 6, 8, 6),
                    Font = new Font("Segoe UI", 8.25F, FontStyle.Regular)
                };
                dlg.Controls.Add(lblGuide);

                Button btnSelect = new Button
                {
                    Text = "Select Bar",
                    Location = new Point(460, 306),
                    Size = new Size(90, 30),
                    BackColor = Color.FromArgb(25, 118, 210),
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat
                };
                btnSelect.Click += (s, e) =>
                {
                    if (dgv.SelectedRows.Count > 0)
                    {
                        int chosen = dgv.SelectedRows[0].Index;
                        if (isVertical) _selectedVertBarIdx = chosen;
                        else _selectedHoopBarIdx = chosen;
                        UpdateRebarButtonLabels();
                    }
                    dlg.DialogResult = DialogResult.OK;
                    dlg.Close();
                };

                Button btnCancel = new Button
                {
                    Text = "Cancel",
                    Location = new Point(560, 306),
                    Size = new Size(90, 30)
                };
                btnCancel.Click += (s, e) =>
                {
                    dlg.DialogResult = DialogResult.Cancel;
                    dlg.Close();
                };

                dgv.CellDoubleClick += (s, e) =>
                {
                    if (e.RowIndex >= 0 && e.RowIndex < RebarOptions.Length)
                    {
                        if (isVertical) _selectedVertBarIdx = e.RowIndex;
                        else _selectedHoopBarIdx = e.RowIndex;
                        UpdateRebarButtonLabels();
                        dlg.DialogResult = DialogResult.OK;
                        dlg.Close();
                    }
                };

                dlg.Controls.Add(btnSelect);
                dlg.Controls.Add(btnCancel);
                dlg.AcceptButton = btnSelect;
                dlg.CancelButton = btnCancel;
                ModernInputFormTheme.Attach(dlg, "Select Reinforcing Bar Size", "ASTM A615 / ACI 318 standard rebar sizes", InputFormCategory.Foundation, addHeader: false);
                dlg.ShowDialog(this);
            }
        }
    }
}

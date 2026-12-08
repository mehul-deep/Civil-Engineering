using System;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using WaterTankTool_WFA.Entity;
using WaterTankTool_WFA.Services;
using WaterTankTool_WFA.Solver_Equation;

namespace WaterTankTool_WFA.Foundation_Design
{
    public class FootingParameters : Form
    {
        private readonly WaterTankDbContext _context;

        // Governing Load & Pedestal display fields (Read-only)
        private TextBox txtNumLegs = null!;
        private TextBox txtPu = null!;
        private TextBox txtMu = null!;
        private TextBox txtVu = null!;
        private TextBox txtPedSize = null!;

        // Editable Material / Pedestal / Location fields (Left panel bottom)
        private TextBox txtHp = null!;
        private TextBox txtFcPrime = null!;
        private TextBox txtFy = null!;
        private ComboBox cmbLocation = null!;

        // Footing Geometry, Soil & Rebar input fields (Right panel)
        private TextBox txtB = null!;
        private TextBox txtL = null!;
        private TextBox txtH = null!;
        private TextBox txtCover = null!;
        private TextBox txtQallow = null!;
        private TextBox txtFriction = null!;
        private TextBox txtBotAs = null!;
        private TextBox txtDb = null!;
        private TextBox txtTopAs = null!;
        private TextBox txtDowelDb = null!;

        private Button btnAccept = null!;
        private Button btnCancel = null!;

        // --- Single-Leg Annular Footing Controls (footingsingleleg.pdf) ---
        private TextBox txtScPu = null!, txtScMu = null!, txtScVu = null!;
        private TextBox txtScDcone = null!, txtScTwIn = null!, txtScHw = null!, txtScWrw = null!, txtScQallow = null!;
        private TextBox txtScBf = null!, txtScHfFt = null!, txtScFc = null!, txtScFy = null!, txtScGammaC = null!, txtScCover = null!;
        private TextBox txtScRadialBars = null!, txtScHoopBars = null!;
        private Button btnScBarSize = null!;
        private int _selectedScBarIdx = 4; // Default #7 (0.875 in, 0.60 in2)
        private double _scInheritedDconeFt = 21.0;
        private double _scInheritedTwFt = 2.0;
        private double _scInheritedHwFt = 9.0;

        private static readonly (string Label, string DiameterDesc, double DiameterIn, double Area, string TypicalUse)[] ScRebarOptions = new[]
        {
            ("#3", "3/8\" (0.375 in)", 0.375, 0.11, "Light ties / temperature steel"),
            ("#4", "4/8\" (0.500 in)", 0.500, 0.20, "Light wall / slab reinforcement"),
            ("#5", "5/8\" (0.625 in)", 0.625, 0.31, "Standard wall / light footing reinforcement"),
            ("#6", "6/8\" (0.750 in)", 0.750, 0.44, "Medium footing / pedestal reinforcement"),
            ("#7", "7/8\" (0.875 in)", 0.875, 0.60, "Standard annular footing radial & hoop bars (Default / PDF)"),
            ("#8", "8/8\" (1.000 in)", 1.000, 0.79, "Heavy footing / mat reinforcement"),
            ("#9", "1.128 in", 1.128, 1.00, "Extra-heavy footing reinforcement"),
            ("#10", "1.270 in", 1.270, 1.27, "Heavy foundation reinforcement"),
            ("#11", "1.410 in", 1.410, 1.56, "Large mat / deep footing reinforcement")
        };

        public FootingParameters()
        {
            AppState.Load();
            _context = WaterTankDbContext.GetInstance();

            if (AppState.CurrentTankType == TankType.MultiColumn)
            {
                this.Text = "Multi-Leg Footing Parameters";
                this.Size = new Size(726, 465);
                this.StartPosition = FormStartPosition.CenterScreen;
                this.FormBorderStyle = FormBorderStyle.FixedDialog;
                this.MaximizeBox = false;

                SetupUI();
                LoadData();
            }
            else
            {
                SetupSingleColumnUI();
                LoadSingleColumnData();
            }

            ModernInputFormTheme.Attach(
                this,
                AppState.CurrentTankType == TankType.MultiColumn
                    ? "Multi-Leg Spread Footing Parameters"
                    : "Single-Leg Annular Footing Parameters",
                AppState.CurrentTankType == TankType.MultiColumn
                    ? "ACI 318-19 isolated spread footing geometry, soil bearing & reinforcement"
                    : "ACI 318-19 annular ring-wall footing width, depth, bearing & radial/hoop rebar",
                InputFormCategory.Foundation);
        }

        private void SetupUI()
        {
            // --- GroupBox 1: Governing Loads & Pedestal Properties ---
            GroupBox grpLoads = new GroupBox
            {
                Text = "Governing Loads & Pedestal Properties",
                Location = new Point(12, 12),
                Size = new Size(328, 360)
            };
            this.Controls.Add(grpLoads);

            int yLoad = 26;
            txtNumLegs = AddRowToGroup(grpLoads, "Number of Legs:", ref yLoad, true, 184);
            txtPu = AddRowToGroup(grpLoads, "Axial Pu (kips):", ref yLoad, true, 184);
            txtMu = AddRowToGroup(grpLoads, "Moment Mu (k-ft):", ref yLoad, true, 184);
            txtVu = AddRowToGroup(grpLoads, "Shear Vu (kips):", ref yLoad, true, 184);
            txtPedSize = AddRowToGroup(grpLoads, "Pedestal Bp x Lp (in):", ref yLoad, true, 184);

            yLoad += 6;
            txtHp = AddRowToGroup(grpLoads, "Pedestal Height Hp (ft):", ref yLoad, false, 184);
            txtFcPrime = AddRowToGroup(grpLoads, "Concrete f'c (ksi):", ref yLoad, false, 184);
            txtFy = AddRowToGroup(grpLoads, "Steel fy (ksi):", ref yLoad, false, 184);

            Label lblLoc = new Label { Text = "Pedestal Location (αs):", Location = new Point(12, yLoad + 3), AutoSize = true };
            cmbLocation = new ComboBox
            {
                Location = new Point(184, yLoad),
                Size = new Size(130, 23),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            cmbLocation.Items.AddRange(new object[] { "Interior (αs = 40)", "Edge (αs = 30)", "Corner (αs = 20)" });
            cmbLocation.SelectedIndex = 0;
            grpLoads.Controls.Add(lblLoc);
            grpLoads.Controls.Add(cmbLocation);

            // --- GroupBox 2: Footing Geometry, Soil & Rebar ---
            GroupBox grpGeom = new GroupBox
            {
                Text = "Footing Geometry, Soil & Reinforcement",
                Location = new Point(352, 12),
                Size = new Size(346, 360)
            };
            this.Controls.Add(grpGeom);

            int yGeom = 26;
            txtB = AddRowToGroup(grpGeom, "Footing Size B (ft):", ref yGeom, false, 202);
            txtL = AddRowToGroup(grpGeom, "Footing Size L (ft):", ref yGeom, false, 202);
            txtH = AddRowToGroup(grpGeom, "Footing Thickness h (in):", ref yGeom, false, 202);
            txtCover = AddRowToGroup(grpGeom, "Concrete Cover cc (in):", ref yGeom, false, 202);
            txtQallow = AddRowToGroup(grpGeom, "Allowable Soil q_allow (ksf):", ref yGeom, false, 202);
            txtFriction = AddRowToGroup(grpGeom, "Friction Coefficient:", ref yGeom, false, 202);
            txtBotAs = AddRowToGroup(grpGeom, "Bottom Rebar As (in²/ft):", ref yGeom, false, 202);
            txtDb = AddRowToGroup(grpGeom, "Bottom Bar Diam db (in):", ref yGeom, false, 202);
            txtTopAs = AddRowToGroup(grpGeom, "Provided Dowel As (in²):", ref yGeom, false, 202);
            txtDowelDb = AddRowToGroup(grpGeom, "Dowel Bar Diam (in):", ref yGeom, false, 202);

            // --- Action Buttons ---
            btnAccept = new Button { Text = "Accept", Location = new Point(260, 385), Size = new Size(92, 28) };
            btnAccept.Click += BtnAccept_Click;
            this.Controls.Add(btnAccept);

            btnCancel = new Button { Text = "Cancel", Location = new Point(365, 385), Size = new Size(92, 28) };
            btnCancel.Click += (s, e) => this.Close();
            this.Controls.Add(btnCancel);
        }

        private TextBox AddRowToGroup(GroupBox grp, string labelText, ref int y, bool isReadOnly, int txtX = 172)
        {
            Label lbl = new Label { Text = labelText, Location = new Point(12, y + 3), AutoSize = true };
            grp.Controls.Add(lbl);

            TextBox txt = new TextBox
            {
                Location = new Point(txtX, y),
                Width = 128,
                ReadOnly = isReadOnly,
                BackColor = isReadOnly ? Color.FromArgb(240, 240, 240) : Color.White
            };
            grp.Controls.Add(txt);
            txt.BringToFront();

            y += 32;
            return txt;
        }

        private void LoadData()
        {
            AppState.Load();
            var anchorBolt = _context.AnchorBoltEntity?.FirstOrDefault();
            var basePlate = _context.BasePlateEntity?.FirstOrDefault();
            var ringWall = _context.RingWallEntity?.FirstOrDefault();
            var loadService = new LoadService();
            var (puGov, muGov, vuGov) = loadService.GetGoverningLoads();

            int numLegs = AppState.NoOfColumns > 1
                ? AppState.NoOfColumns
                : ((anchorBolt?.Ns.HasValue == true && anchorBolt.Ns.Value > 0) ? anchorBolt.Ns.Value : 4);

            double pu = (anchorBolt?.Pu.HasValue == true && anchorBolt.Pu.Value > 0) ? anchorBolt.Pu.Value : puGov;
            double mu = (basePlate?.OverturningMoment.HasValue == true && basePlate.OverturningMoment.Value > 0)
                        ? basePlate.OverturningMoment.Value
                        : ((anchorBolt?.Mu.HasValue == true && anchorBolt.Mu.Value > 0) ? anchorBolt.Mu.Value : muGov);
            double vu = (anchorBolt != null && anchorBolt.Vu > 0) ? anchorBolt.Vu : vuGov;

            double bp = (ringWall?.PedestalSizeB.HasValue == true && ringWall.PedestalSizeB.Value > 0)
                ? ringWall.PedestalSizeB.Value
                : ((anchorBolt?.PedestalSize.HasValue == true && anchorBolt.PedestalSize.Value > 0) ? anchorBolt.PedestalSize.Value : 39.0);
            double lp = (ringWall?.PedestalSizeL.HasValue == true && ringWall.PedestalSizeL.Value > 0)
                ? ringWall.PedestalSizeL.Value
                : ((anchorBolt?.PedestalLength.HasValue == true && anchorBolt.PedestalLength.Value > 0) ? anchorBolt.PedestalLength.Value : bp);

            txtNumLegs.Text = numLegs.ToString(CultureInfo.InvariantCulture);
            txtPu.Text = pu.ToString("F4", CultureInfo.InvariantCulture);
            txtMu.Text = mu.ToString("F4", CultureInfo.InvariantCulture);
            txtVu.Text = vu.ToString("F4", CultureInfo.InvariantCulture);
            txtPedSize.Text = $"{bp.ToString(CultureInfo.InvariantCulture)} x {lp.ToString(CultureInfo.InvariantCulture)}";

            double autoHp = (ringWall?.Hp.HasValue == true && ringWall.Hp.Value > 0) ? ringWall.Hp.Value : 5.5;
            double autoFc = (ringWall?.FcPrime.HasValue == true && ringWall.FcPrime.Value > 0) ? ringWall.FcPrime.Value : 4.0;
            double autoFy = (ringWall?.Fy.HasValue == true && ringWall.Fy.Value > 0) ? ringWall.Fy.Value : 60.0;
            double autoDowelAs = (ringWall?.PedestalAsProv.HasValue == true && ringWall.PedestalAsProv.Value > 0) ? ringWall.PedestalAsProv.Value : 7.92;

            var entity = _context.FootingEntity?.FirstOrDefault();
            if (entity != null)
            {
                txtHp.Text = (entity.PedestalHeightHp ?? autoHp).ToString(CultureInfo.InvariantCulture);
                txtFcPrime.Text = (entity.FcPrime ?? autoFc).ToString(CultureInfo.InvariantCulture);
                txtFy.Text = (entity.Fy ?? autoFy).ToString(CultureInfo.InvariantCulture);

                double alphaSaved = entity.AlphaS ?? 40.0;
                cmbLocation.SelectedIndex = Math.Abs(alphaSaved - 30.0) < 0.1 ? 1 : (Math.Abs(alphaSaved - 20.0) < 0.1 ? 2 : 0);

                txtB.Text = (entity.FootingSizeB ?? 13.5).ToString(CultureInfo.InvariantCulture);
                txtL.Text = (entity.FootingSizeL ?? 13.5).ToString(CultureInfo.InvariantCulture);
                txtH.Text = (entity.FootingThickness ?? 30.0).ToString(CultureInfo.InvariantCulture);
                txtCover.Text = (entity.ConcreteCover ?? 3.0).ToString(CultureInfo.InvariantCulture);
                txtQallow.Text = (entity.Qallow ?? 3.0).ToString(CultureInfo.InvariantCulture);
                txtFriction.Text = (entity.FrictionCoeff ?? 0.50).ToString(CultureInfo.InvariantCulture);
                txtBotAs.Text = (entity.BottomRebarArea ?? 0.677).ToString(CultureInfo.InvariantCulture);
                txtDb.Text = (entity.RebarDiameter ?? 1.0).ToString(CultureInfo.InvariantCulture);
                txtTopAs.Text = (entity.TopRebarArea ?? autoDowelAs).ToString(CultureInfo.InvariantCulture);
                txtDowelDb.Text = (entity.DowelDiameter ?? 0.75).ToString(CultureInfo.InvariantCulture);
            }
            else
            {
                txtHp.Text = autoHp.ToString(CultureInfo.InvariantCulture);
                txtFcPrime.Text = autoFc.ToString(CultureInfo.InvariantCulture);
                txtFy.Text = autoFy.ToString(CultureInfo.InvariantCulture);
                cmbLocation.SelectedIndex = 0;

                txtB.Text = "13.5";
                txtL.Text = "13.5";
                txtH.Text = "30.0";
                txtCover.Text = "3.0";
                txtQallow.Text = "3.0";
                txtFriction.Text = "0.50";
                txtBotAs.Text = "0.677"; // #8 @ 14" o.c. each way
                txtDb.Text = "1.0";      // #8 bar
                txtTopAs.Text = autoDowelAs.ToString(CultureInfo.InvariantCulture);
                txtDowelDb.Text = "0.75"; // #6 dowel
            }
        }

        private void BtnAccept_Click(object? sender, EventArgs e)
        {
            var entity = _context.FootingEntity?.FirstOrDefault();
            if (entity == null)
            {
                entity = new FootingEntity();
                _context.FootingEntity!.Add(entity);
            }

            double.TryParse(txtHp.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out double hp); entity.PedestalHeightHp = hp;
            double.TryParse(txtFcPrime.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out double fc); entity.FcPrime = fc;
            double.TryParse(txtFy.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out double fy); entity.Fy = fy;
            entity.AlphaS = cmbLocation.SelectedIndex == 1 ? 30.0 : (cmbLocation.SelectedIndex == 2 ? 20.0 : 40.0);

            double.TryParse(txtB.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out double b); entity.FootingSizeB = b;
            double.TryParse(txtL.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out double l); entity.FootingSizeL = l;
            double.TryParse(txtH.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out double h); entity.FootingThickness = h;
            double.TryParse(txtCover.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out double cover); entity.ConcreteCover = cover;
            double.TryParse(txtQallow.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out double q); entity.Qallow = q;
            double.TryParse(txtFriction.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out double fric); entity.FrictionCoeff = fric;
            double.TryParse(txtBotAs.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out double bot); entity.BottomRebarArea = bot;
            double.TryParse(txtDb.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out double db); entity.RebarDiameter = db;
            double.TryParse(txtTopAs.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out double top); entity.TopRebarArea = top;
            double.TryParse(txtDowelDb.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out double dowelDb); entity.DowelDiameter = dowelDb;

            _context.SaveChanges();
            MessageBox.Show("Footing parameters saved successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        // =========================================================================
        // SINGLE-LEG ANNULAR RING-WALL FOOTING INPUT UI & DATA (footingsingleleg.pdf)
        // =========================================================================
        private void SetupSingleColumnUI()
        {
            this.Text = "Footing Parameters";
            this.Size = new Size(760, 445);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.Font = new Font("Segoe UI", 9F, FontStyle.Regular);

            // --- Left GroupBox: Predefined Tank Loads & Ring-Wall Properties ---
            GroupBox grpScLoads = new GroupBox
            {
                Text = "Predefined Tank Loads & Ring-Wall Properties",
                Location = new Point(14, 12),
                Size = new Size(350, 340),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            };
            this.Controls.Add(grpScLoads);

            int yL = 28;
            txtScPu = AddScRow(grpScLoads, "Factored Axial Pu:", "(kip)", ref yL, false, 185, 95);
            txtScMu = AddScRow(grpScLoads, "Factored Moment Mu:", "(kip-ft)", ref yL, false, 185, 95);
            txtScVu = AddScRow(grpScLoads, "Factored Shear Vu:", "(kip)", ref yL, false, 185, 95);

            yL += 6;
            txtScDcone = AddScRow(grpScLoads, "Tank Cone Diam. Dcone:", "(ft)", ref yL, true, 185, 95);
            txtScTwIn = AddScRow(grpScLoads, "Ring-Wall Thickness tw:", "(in)", ref yL, true, 185, 95);
            txtScHw = AddScRow(grpScLoads, "Ring-Wall Height Hw:", "(ft)", ref yL, true, 185, 95);
            txtScWrw = AddScRow(grpScLoads, "Ring-Wall Self-Wt W_rw:", "(kip)", ref yL, true, 185, 95);

            yL += 6;
            txtScQallow = AddScRow(grpScLoads, "Allowable Soil q_allow:", "(ksf)", ref yL, false, 185, 95);

            Label lblGeotechNote = new Label
            {
                Text = "Ring-wall dimensions are inherited from Ring Wall / Base Plate.",
                Location = new Point(12, yL + 4),
                Size = new Size(326, 30),
                Font = new Font("Segoe UI", 8F, FontStyle.Italic),
                ForeColor = Color.DimGray
            };
            grpScLoads.Controls.Add(lblGeotechNote);

            // --- Right GroupBox: Annular Footing Geometry, Material & Reinforcement ---
            GroupBox grpScGeom = new GroupBox
            {
                Text = "Annular Footing Geometry, Material & Reinforcement",
                Location = new Point(378, 12),
                Size = new Size(354, 340),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            };
            this.Controls.Add(grpScGeom);

            int yR = 28;
            txtScBf = AddScRow(grpScGeom, "Footing Radial Width Bf:", "(ft)", ref yR, false, 185, 95);
            txtScHfFt = AddScRow(grpScGeom, "Footing Thickness hf:", "(ft)", ref yR, false, 185, 95);
            txtScFc = AddScRow(grpScGeom, "Concrete Strength f'c:", "(ksi)", ref yR, false, 185, 95);
            txtScFy = AddScRow(grpScGeom, "Reinforcing Steel fy:", "(ksi)", ref yR, false, 185, 95);
            txtScGammaC = AddScRow(grpScGeom, "Concrete Unit Wt γc:", "(pcf)", ref yR, false, 185, 95);
            txtScCover = AddScRow(grpScGeom, "Concrete Cover cc:", "(in)", ref yR, false, 185, 95);

            txtScGammaC.TextChanged += (s, e) => UpdateScRingWallWeightPreview();

            // Rebar Size selector button (matches Ring Wall Foundation selector style)
            Label lblBar = new Label
            {
                Text = "Radial & Hoop Bar Size:",
                Location = new Point(12, yR + 4),
                AutoSize = true,
                Font = new Font("Segoe UI", 9F, FontStyle.Regular)
            };
            grpScGeom.Controls.Add(lblBar);

            btnScBarSize = new Button
            {
                Text = "#7 (Selected)",
                Location = new Point(185, yR),
                Size = new Size(138, 25),
                Font = new Font("Segoe UI", 8.75F, FontStyle.Regular),
                BackColor = Color.FromArgb(240, 244, 250),
                FlatStyle = FlatStyle.Standard
            };
            btnScBarSize.Click += (s, e) => OpenScRebarSelectionDialog();
            grpScGeom.Controls.Add(btnScBarSize);
            yR += 33;

            txtScRadialBars = AddScRow(grpScGeom, "Radial Bars (Each Face):", "(bars)", ref yR, false, 185, 95);
            txtScHoopBars = AddScRow(grpScGeom, "Hoop Bars (Each Level):", "(bars)", ref yR, false, 185, 95);

            // --- Action Buttons ---
            btnAccept = new Button
            {
                Text = "Accept",
                Location = new Point(275, 366),
                Size = new Size(95, 30),
                Font = new Font("Segoe UI", 9F, FontStyle.Regular)
            };
            btnAccept.Click += BtnScAccept_Click;
            this.Controls.Add(btnAccept);

            btnCancel = new Button
            {
                Text = "Cancel",
                Location = new Point(385, 366),
                Size = new Size(95, 30),
                Font = new Font("Segoe UI", 9F, FontStyle.Regular)
            };
            btnCancel.Click += (s, e) => this.Close();
            this.Controls.Add(btnCancel);

            this.AcceptButton = btnAccept;
            this.CancelButton = btnCancel;
        }

        private TextBox AddScRow(GroupBox grp, string labelText, string unitText, ref int y, bool isReadOnly, int txtX, int txtWidth)
        {
            Label lbl = new Label
            {
                Text = labelText,
                Location = new Point(12, y + 3),
                AutoSize = true,
                Font = new Font("Segoe UI", 9F, FontStyle.Regular)
            };
            grp.Controls.Add(lbl);

            TextBox txt = new TextBox
            {
                Location = new Point(txtX, y),
                Width = txtWidth,
                ReadOnly = isReadOnly,
                Font = new Font("Segoe UI", 9F, FontStyle.Regular),
                BackColor = isReadOnly ? Color.FromArgb(240, 240, 240) : Color.White
            };
            grp.Controls.Add(txt);
            txt.BringToFront();

            if (!string.IsNullOrWhiteSpace(unitText))
            {
                Label lblUnit = new Label
                {
                    Text = unitText,
                    Location = new Point(txtX + txtWidth + 6, y + 3),
                    AutoSize = true,
                    Font = new Font("Segoe UI", 8.5F, FontStyle.Regular),
                    ForeColor = Color.FromArgb(70, 70, 70)
                };
                grp.Controls.Add(lblUnit);
            }

            y += 32;
            return txt;
        }

        private void UpdateScRingWallWeightPreview()
        {
            if (txtScWrw == null) return;
            double.TryParse(txtScGammaC?.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out double gammaC);
            if (gammaC <= 0) gammaC = 150.0;

            var eq = new SingleColumnFootingEquations();
            double rCl = eq.CenterlineRadiusFt(_scInheritedDconeFt);
            double dOut = 2.0 * eq.RingWallOuterRadiusFt(rCl, _scInheritedTwFt);
            double dIn = 2.0 * eq.RingWallInnerRadiusFt(rCl, _scInheritedTwFt);
            double wRw = eq.RingWallSelfWeightKips(dOut, dIn, _scInheritedHwFt, gammaC);
            txtScWrw.Text = wRw.ToString("F2", CultureInfo.InvariantCulture);
        }

        private void LoadSingleColumnData()
        {
            var anchorBolt = _context.AnchorBoltEntity?.FirstOrDefault();
            var basePlate = _context.BasePlateEntity?.FirstOrDefault();
            var ringWall = _context.RingWallEntity?.FirstOrDefault();
            var entity = _context.FootingEntity?.FirstOrDefault();
            var loadService = new LoadService();
            var (puGov, muGov, vuGov) = loadService.GetGoverningLoads();
            var eq = new SingleColumnFootingEquations();

            // Inherit cone diameter D_cone (ft) from Base Plate / Tank Geometry / Ring Wall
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

            // Inherit ring-wall thickness tw (ft) and height Hw (ft)
            double twFt = (ringWall != null && ringWall.Trw >= 1.0)
                ? ringWall.Trw
                : ((basePlate?.Wrw.HasValue == true && basePlate.Wrw.Value >= 1.0) ? basePlate.Wrw.Value : 2.0);
            double hwFt = (ringWall?.Hw.HasValue == true && ringWall.Hw.Value > 0) ? ringWall.Hw.Value : 9.0;

            _scInheritedDconeFt = dConeFt;
            _scInheritedTwFt = twFt;
            _scInheritedHwFt = hwFt;

            txtScDcone.Text = dConeFt.ToString("0.##", CultureInfo.InvariantCulture);
            txtScTwIn.Text = (twFt * 12.0).ToString("0.##", CultureInfo.InvariantCulture);
            txtScHw.Text = hwFt.ToString("0.##", CultureInfo.InvariantCulture);

            // Live governing loads (fall back to Ring Wall / Base Plate / Anchor Bolt / PDF defaults)
            double autoPu = puGov > 0 ? puGov : (ringWall?.ScPu ?? basePlate?.Pu ?? anchorBolt?.Pu ?? 1650.556);
            double autoMu = muGov > 0 ? muGov : (ringWall?.ScMu ?? basePlate?.OverturningMoment ?? anchorBolt?.Mu ?? 2903.379);
            double autoVu = vuGov > 0 ? vuGov : (ringWall?.ScVu ?? ((anchorBolt != null && anchorBolt.Vu > 0) ? anchorBolt.Vu : 53.4327));

            // Material defaults inherited from Ring Wall if available
            double rwFcKsi = 4.0;
            if (ringWall?.ScFcPrime.HasValue == true && ringWall.ScFcPrime.Value > 0)
                rwFcKsi = ringWall.ScFcPrime.Value > 100 ? ringWall.ScFcPrime.Value / 1000.0 : ringWall.ScFcPrime.Value;
            double rwFyKsi = (ringWall?.ScFy.HasValue == true && ringWall.ScFy.Value > 0) ? ringWall.ScFy.Value : 60.0;
            double rwGammaC = (ringWall?.ScGammaC.HasValue == true && ringWall.ScGammaC.Value > 0) ? ringWall.ScGammaC.Value : 150.0;
            double rwCover = (ringWall != null && ringWall.Cc > 0) ? ringWall.Cc : 3.0;
            double rwBf = (ringWall?.ScBf.HasValue == true && ringWall.ScBf.Value > 0) ? ringWall.ScBf.Value : 6.5;
            double rwHf = (ringWall?.ScHf.HasValue == true && ringWall.ScHf.Value > 0) ? ringWall.ScHf.Value : 3.0;

            bool hasScFooting = entity != null && entity.ScSchemaVersion >= 1;
            int defaultRadBars = eq.DefaultRadialBarCountPerFace(dConeFt);

            if (hasScFooting)
            {
                txtScPu.Text = (entity!.ScPu.HasValue && entity.ScPu.Value > 0 ? entity.ScPu.Value : autoPu).ToString("0.###", CultureInfo.InvariantCulture);
                txtScMu.Text = (entity.ScMu.HasValue && entity.ScMu.Value > 0 ? entity.ScMu.Value : autoMu).ToString("0.###", CultureInfo.InvariantCulture);
                txtScVu.Text = (entity.ScVu.HasValue && entity.ScVu.Value > 0 ? entity.ScVu.Value : autoVu).ToString("0.####", CultureInfo.InvariantCulture);
                txtScQallow.Text = (entity.Qallow.HasValue && entity.Qallow.Value > 0 ? entity.Qallow.Value : 3.0).ToString("0.##", CultureInfo.InvariantCulture);

                txtScBf.Text = (entity.ScRadialWidthBf ?? rwBf).ToString("0.##", CultureInfo.InvariantCulture);
                txtScHfFt.Text = (entity.ScThicknessHfFt ?? rwHf).ToString("0.##", CultureInfo.InvariantCulture);
                txtScFc.Text = (entity.FcPrime ?? rwFcKsi).ToString("0.##", CultureInfo.InvariantCulture);
                txtScFy.Text = (entity.Fy ?? rwFyKsi).ToString("0.##", CultureInfo.InvariantCulture);
                txtScGammaC.Text = (entity.ScGammaC ?? rwGammaC).ToString("0.#", CultureInfo.InvariantCulture);
                txtScCover.Text = (entity.ConcreteCover ?? rwCover).ToString("0.##", CultureInfo.InvariantCulture);

                string savedLbl = entity.ScRadialBarLabel ?? "#7";
                int idx = Array.FindIndex(ScRebarOptions, b => b.Label.Equals(savedLbl, StringComparison.OrdinalIgnoreCase));
                _selectedScBarIdx = idx >= 0 ? idx : 4;

                txtScRadialBars.Text = (entity.ScRadialBarCount ?? defaultRadBars).ToString(CultureInfo.InvariantCulture);
                txtScHoopBars.Text = (entity.ScHoopBarCount ?? 6).ToString(CultureInfo.InvariantCulture);
            }
            else
            {
                txtScPu.Text = autoPu.ToString("0.###", CultureInfo.InvariantCulture);
                txtScMu.Text = autoMu.ToString("0.###", CultureInfo.InvariantCulture);
                txtScVu.Text = autoVu.ToString("0.####", CultureInfo.InvariantCulture);
                txtScQallow.Text = "3.0";

                txtScBf.Text = rwBf.ToString("0.##", CultureInfo.InvariantCulture);
                txtScHfFt.Text = rwHf.ToString("0.##", CultureInfo.InvariantCulture);
                txtScFc.Text = rwFcKsi.ToString("0.##", CultureInfo.InvariantCulture);
                txtScFy.Text = rwFyKsi.ToString("0.##", CultureInfo.InvariantCulture);
                txtScGammaC.Text = rwGammaC.ToString("0.#", CultureInfo.InvariantCulture);
                txtScCover.Text = rwCover.ToString("0.##", CultureInfo.InvariantCulture);

                _selectedScBarIdx = 4; // #7 default per footingsingleleg.pdf
                txtScRadialBars.Text = defaultRadBars.ToString(CultureInfo.InvariantCulture);
                txtScHoopBars.Text = "6";
            }

            UpdateScBarButtonLabel();
            UpdateScRingWallWeightPreview();
        }

        private void UpdateScBarButtonLabel()
        {
            if (btnScBarSize != null && _selectedScBarIdx >= 0 && _selectedScBarIdx < ScRebarOptions.Length)
            {
                btnScBarSize.Text = $"{ScRebarOptions[_selectedScBarIdx].Label} (Selected)";
            }
        }

        private void OpenScRebarSelectionDialog()
        {
            using (Form dlg = new Form())
            {
                dlg.Text = "Select Reinforcing Bar Size — Footing Radial & Hoop Bars";
                dlg.Size = new Size(680, 420);
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.BackColor = Color.White;
                dlg.Font = new Font("Segoe UI", 9F, FontStyle.Regular);

                Label lblHeader = new Label
                {
                    Text = "ACI 318 / ASTM A615 Standard Reinforcing Bar Table — Footing Bars (Top & Bottom)",
                    Location = new Point(14, 12),
                    AutoSize = true,
                    Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(25, 55, 109)
                };
                dlg.Controls.Add(lblHeader);

                Label lblSub = new Label
                {
                    Text = "Select a reinforcing bar size and click 'Select Bar' (or double-click a row):",
                    Location = new Point(14, 34),
                    AutoSize = true,
                    ForeColor = Color.DimGray
                };
                dlg.Controls.Add(lblSub);

                DataGridView dgv = new DataGridView
                {
                    Location = new Point(14, 58),
                    Size = new Size(636, 218),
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
                    RowTemplate = { Height = 22 },
                    Font = new Font("Segoe UI", 9F, FontStyle.Regular)
                };
                dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.75F, FontStyle.Bold);
                dgv.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(236, 240, 245);
                dgv.DefaultCellStyle.SelectionBackColor = Color.FromArgb(204, 228, 247);
                dgv.DefaultCellStyle.SelectionForeColor = Color.Black;
                dgv.EnableHeadersVisualStyles = false;

                dgv.Columns.Add("BarSize", "Bar Size");
                dgv.Columns.Add("BarDiam", "Bar Diameter (in)");
                dgv.Columns.Add("BarArea", "Cross-Sectional Area Ab (in²)");
                dgv.Columns.Add("TypicalUse", "Typical Use");

                dgv.Columns[0].FillWeight = 18;
                dgv.Columns[1].FillWeight = 22;
                dgv.Columns[2].FillWeight = 25;
                dgv.Columns[3].FillWeight = 35;

                for (int i = 0; i < ScRebarOptions.Length; i++)
                {
                    var opt = ScRebarOptions[i];
                    string labelDisplay = i == 4 ? $"{opt.Label} (Default)" : opt.Label;
                    dgv.Rows.Add(labelDisplay, opt.DiameterDesc, $"{opt.Area:0.00} in²", opt.TypicalUse);
                }

                if (_selectedScBarIdx >= 0 && _selectedScBarIdx < dgv.Rows.Count)
                {
                    dgv.ClearSelection();
                    dgv.Rows[_selectedScBarIdx].Selected = true;
                    dgv.CurrentCell = dgv.Rows[_selectedScBarIdx].Cells[0];
                }

                dlg.Controls.Add(dgv);

                Label lblGuide = new Label
                {
                    Text = "ACI 318-19 Footing Minimum Reinforcement Guide: As,min = 0.0018 × 12 × hf.\n" +
                           "For hf = 3.0 ft (36 in), As,min = 0.778 in²/ft. Default #7 bars (Ab = 0.60 in²) provide s_max = 9.26 in.",
                    Location = new Point(14, 284),
                    Size = new Size(636, 46),
                    BorderStyle = BorderStyle.FixedSingle,
                    BackColor = Color.FromArgb(248, 250, 252),
                    Padding = new Padding(8, 6, 8, 6),
                    Font = new Font("Segoe UI", 8.25F, FontStyle.Regular)
                };
                dlg.Controls.Add(lblGuide);

                Button btnSelect = new Button
                {
                    Text = "Select Bar",
                    Location = new Point(460, 340),
                    Size = new Size(90, 30),
                    BackColor = Color.FromArgb(25, 118, 210),
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat
                };
                btnSelect.Click += (s, e) =>
                {
                    if (dgv.SelectedRows.Count > 0)
                    {
                        _selectedScBarIdx = dgv.SelectedRows[0].Index;
                        UpdateScBarButtonLabel();
                    }
                    dlg.DialogResult = DialogResult.OK;
                    dlg.Close();
                };

                Button btnCancelDlg = new Button
                {
                    Text = "Cancel",
                    Location = new Point(560, 340),
                    Size = new Size(90, 30)
                };
                btnCancelDlg.Click += (s, e) =>
                {
                    dlg.DialogResult = DialogResult.Cancel;
                    dlg.Close();
                };

                dgv.CellDoubleClick += (s, e) =>
                {
                    if (e.RowIndex >= 0 && e.RowIndex < ScRebarOptions.Length)
                    {
                        _selectedScBarIdx = e.RowIndex;
                        UpdateScBarButtonLabel();
                        dlg.DialogResult = DialogResult.OK;
                        dlg.Close();
                    }
                };

                dlg.Controls.Add(btnSelect);
                dlg.Controls.Add(btnCancelDlg);
                dlg.AcceptButton = btnSelect;
                dlg.CancelButton = btnCancelDlg;
                ModernInputFormTheme.Attach(dlg, "Select Reinforcing Bar Size", "ASTM A615 / ACI 318 standard rebar sizes", InputFormCategory.Foundation, addHeader: false);
                dlg.ShowDialog(this);
            }
        }

        private void BtnScAccept_Click(object? sender, EventArgs e)
        {
            double.TryParse(txtScPu.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out double pu);
            double.TryParse(txtScMu.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out double mu);
            double.TryParse(txtScVu.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out double vu);
            double.TryParse(txtScQallow.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out double qAllow);
            double.TryParse(txtScBf.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out double bf);
            double.TryParse(txtScHfFt.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out double hfFt);
            double.TryParse(txtScFc.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out double fc);
            double.TryParse(txtScFy.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out double fy);
            double.TryParse(txtScGammaC.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out double gammaC);
            double.TryParse(txtScCover.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out double cover);
            int.TryParse(txtScRadialBars.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int radBars);
            int.TryParse(txtScHoopBars.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int hoopBars);

            var barOpt = ScRebarOptions[_selectedScBarIdx >= 0 && _selectedScBarIdx < ScRebarOptions.Length ? _selectedScBarIdx : 4];
            double dEffIn = (hfFt * 12.0) - cover - (barOpt.DiameterIn / 2.0);

            if (bf <= _scInheritedTwFt)
            {
                MessageBox.Show($"Footing radial width Bf ({bf:F2} ft) must be greater than ring-wall thickness tw ({_scInheritedTwFt:F2} ft).",
                    "Invalid Footing Width", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (hfFt <= 0 || dEffIn <= 0)
            {
                MessageBox.Show("Footing thickness hf must be positive and large enough to provide a positive effective depth d.",
                    "Invalid Footing Thickness", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (fc <= 0 || fy <= 0 || gammaC <= 0)
            {
                MessageBox.Show("Concrete strength f'c, steel yield strength fy, and concrete unit weight γc must be greater than zero.",
                    "Invalid Material Properties", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (radBars <= 0 || hoopBars <= 0)
            {
                MessageBox.Show("Radial bar count and hoop bar count must be positive integers.",
                    "Invalid Reinforcement Count", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var entity = _context.FootingEntity?.FirstOrDefault();
            if (entity == null)
            {
                entity = new FootingEntity();
                _context.FootingEntity!.Add(entity);
            }

            entity.ScPu = pu;
            entity.ScMu = mu;
            entity.ScVu = vu;
            entity.ScRadialWidthBf = bf;
            entity.ScThicknessHfFt = hfFt;
            entity.ScGammaC = gammaC;
            entity.ScRadialBarLabel = barOpt.Label;
            entity.ScRadialBarArea = barOpt.Area;
            entity.ScRadialBarCount = radBars;
            entity.ScHoopBarCount = hoopBars;
            entity.ScSchemaVersion = 1;

            // Keep shared base properties synchronized (e.g. Ring Wall Step 6.6 anchorage reads FootingThickness in inches)
            entity.FootingThickness = hfFt * 12.0;
            entity.ConcreteCover = cover;
            entity.Qallow = qAllow > 0 ? qAllow : 3.0;
            entity.FcPrime = fc;
            entity.Fy = fy;
            entity.RebarDiameter = barOpt.DiameterIn;

            _context.SaveChanges();
            MessageBox.Show("Footing parameters saved successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            this.DialogResult = DialogResult.OK;
            this.Close();
        }
    }
}

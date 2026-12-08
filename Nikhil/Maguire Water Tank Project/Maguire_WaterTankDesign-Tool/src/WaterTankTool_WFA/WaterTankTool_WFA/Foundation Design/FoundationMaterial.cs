using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WaterTankTool_WFA.Foundation_Design
{
    public partial class FoundationMaterial : Form
    {
        public FoundationMaterial()
        {
            InitializeComponent();
            ModernInputFormTheme.Attach(
                this,
                "Foundation Material Properties",
                "Concrete compressive strength (f'c) and reinforcing steel yield strength (fy)",
                InputFormCategory.Material);
        }
    }
}

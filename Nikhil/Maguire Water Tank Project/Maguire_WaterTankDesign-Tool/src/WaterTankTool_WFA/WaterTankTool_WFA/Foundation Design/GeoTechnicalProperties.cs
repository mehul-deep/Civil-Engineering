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
    public partial class GeoTechnicalProperties : Form
    {
        public GeoTechnicalProperties()
        {
            InitializeComponent();
            ModernInputFormTheme.Attach(
                this,
                "Geotechnical & Soil Properties",
                "Allowable soil bearing capacity, unit weight & lateral earth pressure inputs",
                InputFormCategory.Foundation);
        }
    }
}

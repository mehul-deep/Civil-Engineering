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
    public partial class FoundationLoad : Form
    {
        public FoundationLoad()
        {
            InitializeComponent();
            ModernInputFormTheme.Attach(
                this,
                "Foundation Applied Loads",
                "Review and configure governing factored foundation reactions",
                InputFormCategory.Foundation);
        }
    }
}

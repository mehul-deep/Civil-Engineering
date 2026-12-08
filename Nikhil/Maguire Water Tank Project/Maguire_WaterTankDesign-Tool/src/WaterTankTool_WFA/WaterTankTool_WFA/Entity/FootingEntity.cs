using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WaterTankTool_WFA.Entity
{
    public class FootingEntity
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        public double? FootingSizeB { get; set; } // ft
        public double? FootingSizeL { get; set; } // ft
        public double? FootingThickness { get; set; } // in
        public double? ConcreteCover { get; set; } // in
        public double? Qallow { get; set; } // ksf
        public double? FrictionCoeff { get; set; }
        public double? BottomRebarArea { get; set; } // in2/ft
        public double? TopRebarArea { get; set; } // Provided Dowel As (in2)
        public double? RebarDiameter { get; set; } // Bottom bar diameter in (e.g. 1.0 for #8)

        public double? PedestalHeightHp { get; set; } // ft
        public double? FcPrime { get; set; } // ksi
        public double? Fy { get; set; } // ksi
        public double? AlphaS { get; set; } // 40 (Interior), 30 (Edge), 20 (Corner)
        public double? DowelDiameter { get; set; } // in (e.g. 0.75 for #6, 1.0 for #8)

        // --- Single-Leg Annular Ring-Wall Footing Properties (DO NOT TOUCH FOR MULTI-LEG) ---
        public double? ScPu { get; set; }            // Factored axial load Pu (kips)
        public double? ScMu { get; set; }            // Factored overturning moment Mu (kip-ft)
        public double? ScVu { get; set; }            // Factored shear Vu (kips)
        public double? ScRadialWidthBf { get; set; } // Footing radial width Bf (ft), e.g. 6.5
        public double? ScThicknessHfFt { get; set; } // Footing thickness hf (ft), e.g. 3.0
        public double? ScGammaC { get; set; }        // Concrete unit weight (pcf), e.g. 150
        public string? ScRadialBarLabel { get; set; }// Bar size label, e.g. "#7"
        public double? ScRadialBarArea { get; set; } // Single bar area Ab (in2), e.g. 0.60
        public int? ScRadialBarCount { get; set; }   // Radial bars per face (top & bottom), e.g. 66
        public int? ScHoopBarCount { get; set; }     // Hoop bars per level, e.g. 6
        public int? ScSchemaVersion { get; set; }    // 1 = Single-Leg Annular Footing (footingsingleleg.pdf)
    }
}

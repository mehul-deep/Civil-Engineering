using Microsoft.EntityFrameworkCore;
using WaterTankTool_WFA.Entity;
using System;
using System.Data;
using System.Linq;

public class WaterTankDbContext : DbContext
{
    private static WaterTankDbContext _instance;
    private static readonly object _lock = new object();
    //private static string _defaultConnectionString = "Data Source=default_project_path\\project_data.db"; // Set this to a default path

    private static string _defaultConnectionString;

    public DbSet<SegmentProperties> SegmentProperties { get; set; }
    public DbSet<MaterialProperties> MaterialProperties { get; set; }
    public DbSet<TankProperties> TankProperties { get; set; }

    public DbSet<WindLoadEntity> WindLoadEntity {  get; set; }

    public DbSet<LiveLoadEntity> LiveLoadEntity { get; set; }
    public DbSet<SnowLoadEntity> SnowLoadEntity { get; set; }
    public DbSet<SeismicLoadEntity> SeismicLoadEntity { get; set; }   

    public DbSet<DeadLoadEntity> DeadLoadEntity { get; set; }


    //Foundations
    public DbSet<AnchorBoltEntity> AnchorBoltEntity { get; set; }
    public DbSet<BasePlateEntity> BasePlateEntity { get; set; }
    public DbSet<RingWallEntity> RingWallEntity { get; set; }
    public DbSet<FootingEntity> FootingEntity { get; set; }

    // Spheroid Tank Components
    public DbSet<TransitionsEntity> TransitionsEntity { get; set; }
    public DbSet<KnuckleEntity> KnuckleEntity { get; set; }
    public DbSet<RoofFingerEntity> RoofFingerEntity { get; set; }
    public DbSet<ReducerConeEntity> ReducerConeEntity { get; set; }
    public DbSet<DrywellEntity> DrywellEntity { get; set; }


    // Private constructor to previ have ent direct instantiation

    public WaterTankDbContext() : base() { }
    public WaterTankDbContext(string connectionString)
    {
        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            if (_defaultConnectionString != connectionString)
            {
                _instance = null;
            }
            _defaultConnectionString = connectionString;
            SyncProjectAppState(connectionString);
        }
    }

    private static void SyncProjectAppState(string connectionString)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(connectionString))
            {
                var prefix = "Data Source=";
                int idx = connectionString.IndexOf(prefix, StringComparison.OrdinalIgnoreCase);
                if (idx >= 0)
                {
                    string dbPath = connectionString.Substring(idx + prefix.Length).Split(';')[0].Trim();
                    string dir = System.IO.Path.GetDirectoryName(dbPath);
                    if (!string.IsNullOrWhiteSpace(dir))
                    {
                        WaterTankTool_WFA.AppState.CurrentProjectDir = dir;
                        WaterTankTool_WFA.AppState.Load();
                    }
                }
            }
        }
        catch { }
    }


    public static WaterTankDbContext GetInstance()
    {
        if (_instance == null)
        {
            lock (_lock)
            {
                if (_instance == null)
                {
                    _instance = new WaterTankDbContext(_defaultConnectionString);
                }
            }
        }
        return _instance;
    }

    public static void SetConnectionString(string connectionString)
    {
        lock (_lock)
        {
            _defaultConnectionString = connectionString;
            _instance = null; // Reset the instance so it uses the new connection string on the next call
            SyncProjectAppState(connectionString);
        }
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            optionsBuilder.UseSqlite(_defaultConnectionString);
        }
    }

    public void EnsureDatabaseCreated()
    {
        try
        {
            Database.EnsureCreated();
            UpdateBasePlateSchema();
            UpdateAnchorBoltSchema();
            UpdateSpheroidSchema();
            UpdateRingWallSchema();
            UpdateFootingSchema();
            UpdateWindLoadSchema();
            EnsureProjectAppStateFromGeometry();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error ensuring database is created: {ex.Message}");
        }
    }

    private void EnsureProjectAppStateFromGeometry()
    {
        try
        {
            if (WaterTankTool_WFA.AppState.CurrentTankType != WaterTankTool_WFA.TankType.MultiColumn)
                return;

            string dir = WaterTankTool_WFA.AppState.CurrentProjectDir;
            if (string.IsNullOrWhiteSpace(dir))
                return;

            string projectStatePath = System.IO.Path.Combine(dir, "appstate.json");
            if (System.IO.File.Exists(projectStatePath))
            {
                WaterTankTool_WFA.AppState.Load();
                return;
            }

            var tankSeg = SegmentProperties.FirstOrDefault(s => s.SegmentType == "Tanks");
            var cylCount = SegmentProperties.Count(s => s.SegmentType == "Cylinder");
            if (tankSeg != null)
            {
                string cap = tankSeg.SegmentName ?? "";
                if (cap.StartsWith("400K", StringComparison.OrdinalIgnoreCase) ||
                    cap.StartsWith("500K", StringComparison.OrdinalIgnoreCase))
                {
                    WaterTankTool_WFA.AppState.NoOfColumns = 6;
                }
                else if (cap.StartsWith("50K", StringComparison.OrdinalIgnoreCase) ||
                         cap.StartsWith("100K", StringComparison.OrdinalIgnoreCase) ||
                         cap.StartsWith("200K", StringComparison.OrdinalIgnoreCase) ||
                         cap.StartsWith("250K", StringComparison.OrdinalIgnoreCase) ||
                         cap.StartsWith("300K", StringComparison.OrdinalIgnoreCase))
                {
                    WaterTankTool_WFA.AppState.NoOfColumns = 4;
                }
                if (cylCount > 0)
                {
                    WaterTankTool_WFA.AppState.NoOfSegment = cylCount;
                }
                WaterTankTool_WFA.AppState.Save();
            }
        }
        catch { }
    }

    private void UpdateSpheroidSchema()
    {
        try
        {
            var connection = Database.GetDbConnection();
            if (connection.State != System.Data.ConnectionState.Open)
                connection.Open();

            using (var command = connection.CreateCommand())
            {
                string[] commands = new string[]
                {
                    "CREATE TABLE IF NOT EXISTS TransitionsEntity (Id INTEGER PRIMARY KEY AUTOINCREMENT, TransitionNumber INTEGER NOT NULL, OutsideRadius REAL NOT NULL, LowerRadius REAL NOT NULL, UpperRadius REAL NOT NULL, Height REAL NOT NULL, Thickness REAL NOT NULL, SegmentDegree REAL NOT NULL, Quantity INTEGER NOT NULL);",
                    "CREATE TABLE IF NOT EXISTS KnuckleEntity (Id INTEGER PRIMARY KEY AUTOINCREMENT, KnuckleType TEXT NULL, Thickness REAL NOT NULL, LowerRadius REAL NOT NULL, CenterHeight REAL NOT NULL, UpperStartRadius REAL NOT NULL, UpperExtendRadius REAL NOT NULL, ExtendRadius REAL NOT NULL, StartDegree REAL NOT NULL, EndDegree REAL NOT NULL, SectionRadius REAL NOT NULL, Quantity INTEGER NOT NULL, ExtraDimension REAL NOT NULL, Diameter REAL NOT NULL);",
                    "CREATE TABLE IF NOT EXISTS RoofFingerEntity (Id INTEGER PRIMARY KEY AUTOINCREMENT, Thickness REAL NOT NULL, Radius REAL NOT NULL, Quantity INTEGER NOT NULL, SegmentDegree REAL NOT NULL, EndDegree REAL NOT NULL, ExtraDimension REAL NOT NULL, Diameter REAL NOT NULL);",
                    "CREATE TABLE IF NOT EXISTS ReducerConeEntity (Id INTEGER PRIMARY KEY AUTOINCREMENT, LowerRadius REAL NOT NULL, UpperRadius REAL NOT NULL, Height REAL NOT NULL, Thickness REAL NOT NULL, Quantity INTEGER NOT NULL, BottomRingInsideRadius REAL NOT NULL, BottomRingOutsideRadius REAL NOT NULL, BottomRingThickness REAL NOT NULL, BottomRingDegree REAL NOT NULL, BottomRingQuantity INTEGER NOT NULL, TopRingInsideRadius REAL NOT NULL, TopRingOutsideRadius REAL NOT NULL, TopRingThickness REAL NOT NULL);",
                    "CREATE TABLE IF NOT EXISTS DrywellEntity (Id INTEGER PRIMARY KEY AUTOINCREMENT, LowerDiameter REAL NOT NULL, LowerHeight REAL NOT NULL, LowerThickness REAL NOT NULL, UpperDiameter REAL NOT NULL, UpperHeight REAL NOT NULL, UpperThickness REAL NOT NULL, StiffenerOutsideRadius REAL NOT NULL, StiffenerInsideRadius REAL NOT NULL, StiffenerThickness REAL NOT NULL, StiffenerQuantity INTEGER NOT NULL);"
                };

                foreach (var cmd in commands)
                {
                    try
                    {
                        command.CommandText = cmd;
                        command.ExecuteNonQuery();
                    }
                    catch { /* Table might already exist or other harmless error */ }
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error updating Spheroid schema: {ex.Message}");
        }
    }

    private void UpdateAnchorBoltSchema()
    {
        try
        {
            var connection = Database.GetDbConnection();
            if (connection.State != System.Data.ConnectionState.Open)
                connection.Open();

            using (var command = connection.CreateCommand())
            {
                string[] columns = new string[]
                {
                    "PedestalSize", "PedestalLength", "BoltSpacing", "BoltSpacingLength", "WasherSize", "Dcone", "Pu"
                };

                foreach (var col in columns)
                {
                    try
                    {
                        command.CommandText = $"ALTER TABLE AnchorBoltEntity ADD COLUMN {col} REAL NULL;";
                        command.ExecuteNonQuery();
                    }
                    catch { /* Column probably already exists */ }
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error updating AnchorBoltEntity schema: {ex.Message}");
        }
    }

    private void UpdateBasePlateSchema()
    {
        try
        {
            var connection = Database.GetDbConnection();
            if (connection.State != System.Data.ConnectionState.Open)
                connection.Open();

            using (var command = connection.CreateCommand())
            {
                // List of columns to add if they don't exist
                string[] columns = new string[]
                {
                    "Fy", "Fc_prime", "A2", "Pu", "ShellRadius", "OverturningMoment",
                    "Fp", "Phi_Pp", "BearingUtilization",
                    "L", "Mu", "T_req", "ThicknessUtilization", "Wrw"
                };

                foreach (var col in columns)
                {
                    try
                    {
                        command.CommandText = $"ALTER TABLE BasePlateEntity ADD COLUMN {col} REAL NULL;";
                        command.ExecuteNonQuery();
                    }
                    catch { /* Column probably already exists */ }
                }

                try
                {
                    command.CommandText = "ALTER TABLE BasePlateEntity ADD COLUMN Nb INTEGER NULL;";
                    command.ExecuteNonQuery();
                }
                catch { /* Column probably already exists */ }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error updating BasePlateEntity schema: {ex.Message}");
        }
    }

    private void UpdateRingWallSchema()
    {
        try
        {
            var connection = Database.GetDbConnection();
            if (connection.State != System.Data.ConnectionState.Open)
                connection.Open();

            using (var command = connection.CreateCommand())
            {
                // Create table if missing (e.g. older EF databases)
                command.CommandText = @"CREATE TABLE IF NOT EXISTS RingWallEntity (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Trw REAL NOT NULL, B REAL NOT NULL, Rcl REAL NOT NULL, TCE REAL NOT NULL, 
                    Tedge REAL NOT NULL, Cc REAL NOT NULL, Rin REAL NOT NULL, Rout REAL NOT NULL, 
                    A REAL NOT NULL, Rrw REAL NOT NULL
                );";
                try { command.ExecuteNonQuery(); } catch { }

                string[] footingCols = new string[]
                {
                    "PedestalHeightHp", "FcPrime", "Fy", "AlphaS", "DowelDiameter",
                    "ScPu", "ScMu", "ScVu", "ScRadialWidthBf", "ScThicknessHfFt", "ScGammaC",
                    "ScRadialBarLabel", "ScRadialBarArea", "ScRadialBarCount", "ScHoopBarCount", "ScSchemaVersion"
                };
                foreach (var col in footingCols)
                {
                    try
                    {
                        string sqlType = (col == "ScRadialBarLabel")
                            ? "TEXT"
                            : ((col == "ScRadialBarCount" || col == "ScHoopBarCount" || col == "ScSchemaVersion") ? "INTEGER" : "REAL");
                        command.CommandText = $"ALTER TABLE FootingEntity ADD COLUMN {col} {sqlType} NULL;";
                        command.ExecuteNonQuery();
                    }
                    catch { }
                }

                string[] columns = new string[]
                {
                    "FcPrime", "Fy", "Hef", "Hp", "GammaC", "PedestalSizeB", "PedestalSizeL", "PedestalAsProv", "FootingAsProv", "PhiCompression",
                    "ScPu", "ScMu", "ScVu", "ScDcl", "Hw", "ScBf", "ScHf", "TotalUpliftT", "ScFcPrime", "ScFy", "ScPhi", "ScGammaC", "ScGammaS",
                    "ScQa", "ScGammaSoil", "ScKa", "VertBarLabel", "VertBarArea", "VertBarCountPerFace",
                    "HoopBarArea", "HoopSpacingProv", "HoopBarLabel", "HoopBarCountPerFace", "VertRebarCallout", "SlendernessK", "ScSchemaVersion", "ScSoilCaseMode"
                };

                foreach (var col in columns)
                {
                    try
                    {
                        string sqlType = (col == "HoopBarLabel" || col == "VertRebarCallout" || col == "VertBarLabel")
                            ? "TEXT"
                            : ((col == "VertBarCountPerFace" || col == "HoopBarCountPerFace" || col == "ScSchemaVersion" || col == "ScSoilCaseMode") ? "INTEGER" : "REAL");
                        command.CommandText = $"ALTER TABLE RingWallEntity ADD COLUMN {col} {sqlType} NULL;";
                        command.ExecuteNonQuery();
                    }
                    catch { /* Column probably already exists */ }
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error updating RingWallEntity schema: {ex.Message}");
        }
    }

    private void UpdateFootingSchema()
    {
        try
        {
            var connection = Database.GetDbConnection();
            if (connection.State != System.Data.ConnectionState.Open)
                connection.Open();

            using (var command = connection.CreateCommand())
            {
                command.CommandText = @"CREATE TABLE IF NOT EXISTS FootingEntity (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    FootingSizeB REAL NULL, FootingSizeL REAL NULL, FootingThickness REAL NULL,
                    ConcreteCover REAL NULL, Qallow REAL NULL, FrictionCoeff REAL NULL,
                    BottomRebarArea REAL NULL, TopRebarArea REAL NULL, RebarDiameter REAL NULL
                );";
                try { command.ExecuteNonQuery(); } catch { }

                string[] footingCols = new string[]
                {
                    "PedestalHeightHp", "FcPrime", "Fy", "AlphaS", "DowelDiameter",
                    "ScPu", "ScMu", "ScVu", "ScRadialWidthBf", "ScThicknessHfFt", "ScGammaC",
                    "ScRadialBarLabel", "ScRadialBarArea", "ScRadialBarCount", "ScHoopBarCount", "ScSchemaVersion"
                };
                foreach (var col in footingCols)
                {
                    try
                    {
                        string sqlType = (col == "ScRadialBarLabel")
                            ? "TEXT"
                            : ((col == "ScRadialBarCount" || col == "ScHoopBarCount" || col == "ScSchemaVersion") ? "INTEGER" : "REAL");
                        command.CommandText = $"ALTER TABLE FootingEntity ADD COLUMN {col} {sqlType} NULL;";
                        command.ExecuteNonQuery();
                    }
                    catch { }
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error updating FootingEntity schema: {ex.Message}");
        }
    }

    private void UpdateWindLoadSchema()
    {
        try
        {
            var connection = Database.GetDbConnection();
            if (connection.State != System.Data.ConnectionState.Open)
                connection.Open();

            using (var command = connection.CreateCommand())
            {
                try
                {
                    command.CommandText = "ALTER TABLE WindLoadEntity ADD COLUMN WindShear REAL NULL;";
                    command.ExecuteNonQuery();
                }
                catch { /* Column probably already exists */ }

                try
                {
                    command.CommandText = "ALTER TABLE WindLoadEntity ADD COLUMN WindMoment REAL NULL;";
                    command.ExecuteNonQuery();
                }
                catch { /* Column probably already exists */ }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error updating WindLoadEntity schema: {ex.Message}");
        }
    }
}

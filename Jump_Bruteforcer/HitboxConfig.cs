using System.IO;
using System.Text.Json;

namespace Jump_Bruteforcer
{
    public class HitboxConfig
    {
        public int PlayerOriginX { get; set; } = 17;
        public int PlayerOriginY { get; set; } = 23;

        public int PlatformOffsetX { get; set; } = -5;
        public int PlatformOffsetY { get; set; } = -8;
        public int PlatformWidth { get; set; } = 41;
        public int PlatformHeight { get; set; } = 35;

        public int AppleOffsetX { get; set; } = -10;
        public int AppleOffsetY { get; set; } = -12;

        public int PlayerStartOffsetX { get; set; } = 17;
        public int PlayerStartOffsetY { get; set; } = 23;

        public int WarpOffsetX { get; set; } = 16;
        public int WarpOffsetY { get; set; } = 16;

        // Vine interaction area (relative to vine object position)
        // These define the rectangular zone used for CORNER / EDGE / INSIDE distances.
        public int VineLeft { get; set; } = -6;
        public int VineTop { get; set; } = -9;
        public int VineRight { get; set; } = 19;
        public int VineBottom { get; set; } = 44;
        public int VineHStart { get; set; } = -5;
        public int VineHLength { get; set; } = 24;
        public int VineVStart { get; set; } = -8;
        public int VineVLength { get; set; } = 52;

        // Platform landing offsets (relative to object Y)
        public int PlatformLandOffsetNormal { get; set; } = -9;
        public int PlatformLandOffsetUpside { get; set; } = 23;
        public int PlatformUpsideCheckOffset { get; set; } = 15;

        private static readonly string ConfigPath = Path.Combine("hitboxes", "config.json");

        public static HitboxConfig Load()
        {
            try
            {
                if (File.Exists(ConfigPath))
                {
                    string json = File.ReadAllText(ConfigPath);
                    return JsonSerializer.Deserialize<HitboxConfig>(json) ?? new HitboxConfig();
                }
            }
            catch { }
            return new HitboxConfig();
        }

        public void Save()
        {
            Directory.CreateDirectory("hitboxes");
            string json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(ConfigPath, json);
        }

        public static HitboxConfig Current { get; set; } = Load();
    }
}

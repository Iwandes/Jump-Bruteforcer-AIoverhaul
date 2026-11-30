using System.IO;
using System.Text.Json;

namespace Jump_Bruteforcer
{
    public static class AppSettings
    {
        public static string Language { get; set; } = "en";
        public static bool AutoUpdateHeatmap { get; set; } = true;
        public static bool WrapHorizontal { get; set; }
        public static bool WrapVertical { get; set; }

        private static string FilePath =>
            Path.Combine(AppContext.BaseDirectory, "settings.json");

        public static void Load()
        {
            try
            {
                if (!File.Exists(FilePath)) return;
                var data = JsonSerializer.Deserialize<Data>(File.ReadAllText(FilePath));
                if (data == null) return;
                Language = string.IsNullOrEmpty(data.Language) ? "en" : data.Language;
                AutoUpdateHeatmap = data.AutoUpdateHeatmap;
                WrapHorizontal = data.WrapHorizontal;
                WrapVertical = data.WrapVertical;
            }
            catch
            {
                // Keep defaults if the file is missing or unreadable.
            }
        }

        public static void Save()
        {
            try
            {
                var data = new Data
                {
                    Language = Language,
                    AutoUpdateHeatmap = AutoUpdateHeatmap,
                    WrapHorizontal = WrapHorizontal,
                    WrapVertical = WrapVertical
                };
                File.WriteAllText(FilePath, JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
            }
            catch
            {
                // A read-only program folder should not crash the UI.
            }
        }

        private sealed class Data
        {
            public string Language { get; set; } = "en";
            public bool AutoUpdateHeatmap { get; set; } = true;
            public bool WrapHorizontal { get; set; }
            public bool WrapVertical { get; set; }
        }
    }
}

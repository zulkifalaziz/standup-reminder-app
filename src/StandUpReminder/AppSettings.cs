using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace StandUpReminder
{
    /// <summary>User settings, saved to %APPDATA%\StandUpReminder\settings.json.</summary>
    [DataContract]
    internal sealed class AppSettings
    {
        public const int MinInterval = 1;
        public const int MaxInterval = 240;

        [DataMember] public int IntervalMinutes { get; set; }
        [DataMember] public bool PlaySound { get; set; }
        [DataMember] public bool ResetWhenAway { get; set; }
        [DataMember] public int AwayMinutes { get; set; }

        public AppSettings() => SetDefaults();

        [OnDeserializing]
        private void OnDeserializing(StreamingContext _) => SetDefaults();

        private void SetDefaults()
        {
            IntervalMinutes = 45;
            PlaySound = true;
            ResetWhenAway = true;
            AwayMinutes = 5;
        }

        private static string FolderPath =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "StandUpReminder");

        private static string FilePath => Path.Combine(FolderPath, "settings.json");

        public static AppSettings Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    using var stream = File.OpenRead(FilePath);
                    var loaded = (AppSettings)new DataContractJsonSerializer(typeof(AppSettings)).ReadObject(stream);
                    loaded.Clamp();
                    return loaded;
                }
            }
            catch
            {
                // A damaged settings file should never stop the app: fall back to defaults.
            }
            return new AppSettings();
        }

        public void Save()
        {
            Clamp();
            Directory.CreateDirectory(FolderPath);
            string tmp = FilePath + ".tmp";
            using (var stream = File.Create(tmp))
            {
                new DataContractJsonSerializer(typeof(AppSettings)).WriteObject(stream, this);
            }
            if (File.Exists(FilePath)) File.Delete(FilePath);
            File.Move(tmp, FilePath);
        }

        private void Clamp()
        {
            IntervalMinutes = Math.Max(MinInterval, Math.Min(MaxInterval, IntervalMinutes));
            AwayMinutes = Math.Max(1, Math.Min(60, AwayMinutes));
        }
    }
}

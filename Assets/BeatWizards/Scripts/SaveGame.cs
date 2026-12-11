using System;
using System.IO;
using UnityEngine;
namespace BeatWizards
{
    // Two files deliberately separate personal settings/progression from a restartable wave.
    public sealed class SaveGame
    {
        public string Folder { get; }
        public string Warning { get; private set; }
        public SaveGame(string folder) { Folder = folder; Directory.CreateDirectory(folder); }
        public ProfileData LoadProfile() => Read<ProfileData>("profile.json", ValidProfile) ?? new ProfileData();
        public RunData LoadRun() => Read<RunData>("run.json", ValidRun);
        public void WriteProfile(ProfileData profile) => Write("profile.json", profile, ValidProfile);
        public void WriteRun(RunData run) => Write("run.json", run, ValidRun);
        public static bool ValidProfile(ProfileData p) => p != null && p.version == 1 && p.unlockedDifficulty >= 1 && p.settings != null && p.mages != null && p.achievements != null && p.committedEvents != null && p.records != null;
        public static bool ValidRun(RunData r) => r != null && r.version == 1 && !string.IsNullOrEmpty(r.id) && !string.IsNullOrEmpty(r.mageId) && r.wave >= 1 && r.difficulty >= 0 && r.gold >= 0 && r.wallHealth >= 0 && !double.IsNaN(r.wallHealth) && r.metrics != null && r.purchases != null && r.offers != null && r.bossOffers != null && r.cooldownRemaining != null && r.cooldownRemaining.Length == 3;
        private T Read<T>(string name, Func<T, bool> valid) where T : class
        {
            string path = Path.Combine(Folder, name);
            T value = TryRead(path, valid);
            if (value != null) return value;
            value = TryRead(path + ".bak", valid);
            if (value != null) Warning = "Recovered " + name + " from its backup.";
            else if (File.Exists(path)) Warning = "Could not read " + name + ". The damaged file was preserved.";
            return value;
        }
        private static T TryRead<T>(string path, Func<T, bool> valid) where T : class
        {
            try { if (!File.Exists(path)) return null; T value = JsonUtility.FromJson<T>(File.ReadAllText(path)); return valid(value) ? value : null; }
            catch (Exception ex) when (ex is IOException || ex is ArgumentException || ex is UnauthorizedAccessException) { return null; }
        }
        private void Write<T>(string name, T value, Func<T, bool> valid) where T : class
        {
            if (!valid(value)) throw new InvalidDataException("Invalid " + name + " was not saved.");
            string path = Path.Combine(Folder, name), temp = path + ".tmp";
            using (FileStream stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            using (StreamWriter writer = new StreamWriter(stream)) { writer.Write(JsonUtility.ToJson(value, true)); writer.Flush(); stream.Flush(true); }
            if (!File.Exists(path)) File.Move(temp, path);
            else if (TryRead(path, valid) != null) File.Replace(temp, path, path + ".bak");
            else { File.Move(path, path + ".corrupt-" + Guid.NewGuid().ToString("N")); File.Move(temp, path); }
        }
    }
}

using System.IO;
using UnityEngine;

namespace FiberEmpire.Core
{
    public static class SaveService
    {
        private const string SaveFileName = "fiber-empire-save.json";
        private static string SavePath => Path.Combine(Application.persistentDataPath, SaveFileName);

        public static void Save(CompanyState state)
        {
            if (state == null) throw new System.ArgumentNullException(nameof(state));
            string json = JsonUtility.ToJson(state, true);
            string temporaryPath = SavePath + ".tmp";
            File.WriteAllText(temporaryPath, json);
            if (File.Exists(SavePath)) File.Delete(SavePath);
            File.Move(temporaryPath, SavePath);
        }

        public static CompanyState Load()
        {
            if (!File.Exists(SavePath)) return new CompanyState();
            try
            {
                CompanyState loaded = JsonUtility.FromJson<CompanyState>(File.ReadAllText(SavePath));
                return loaded ?? new CompanyState();
            }
            catch (System.Exception exception)
            {
                Debug.LogError($"Save file could not be read: {exception.Message}");
                return new CompanyState();
            }
        }
    }
}

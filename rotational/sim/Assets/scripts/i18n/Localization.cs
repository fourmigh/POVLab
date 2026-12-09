using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace POVLab
{
    [Serializable]
    public class LocalizationEntry
    {
        public string key;
        public string value;
    }

    [Serializable]
    public class LocalizationFile
    {
        public string language;
        public string languageName;
        public LocalizationEntry[] entries;
    }

    public class LanguageInfo
    {
        public string Code;
        public string Name;
        public string Path;
    }

    /// <summary>
    /// External JSON localization loaded from StreamingAssets/i18n.
    /// Add a new language by dropping a new .json file there; no code changes.
    /// </summary>
    public static class Localization
    {
        private static readonly Dictionary<string, string> Current = new Dictionary<string, string>();
        private static readonly Dictionary<string, string> Fallback = new Dictionary<string, string>();
        private static readonly List<LanguageInfo> LanguagesList = new List<LanguageInfo>();
        private static bool initialized;
        private static string currentCode = "en-US";
        private static string currentName = "English";

        public static IReadOnlyList<LanguageInfo> Languages
        {
            get { EnsureInitialized(); return LanguagesList; }
        }

        public static string CurrentCode
        {
            get { EnsureInitialized(); return currentCode; }
        }

        public static string CurrentName
        {
            get { EnsureInitialized(); return currentName; }
        }

        public static void Initialize()
        {
            if (initialized) return;
            initialized = true;
            ReloadFiles(null);
        }

        /// <summary>Re-scan the i18n folder; keeps the current language if still available.</summary>
        public static void Reload()
        {
            initialized = true;
            ReloadFiles(currentCode);
        }

        public static bool SetLanguage(string code)
        {
            EnsureInitialized();
            if (!LanguageExists(code)) return false;
            LoadLanguage(code);
            return true;
        }

        public static string Get(string key)
        {
            EnsureInitialized();
            if (Current.TryGetValue(key, out string value) && !string.IsNullOrEmpty(value)) return value;
            if (Fallback.TryGetValue(key, out value) && !string.IsNullOrEmpty(value)) return value;
            return key;
        }

        public static string Format(string key, params object[] args)
        {
            string format = Get(key);
            try
            {
                return string.Format(format, args);
            }
            catch (FormatException)
            {
                return format;
            }
        }

        private static void ReloadFiles(string preferredCode)
        {
            LanguagesList.Clear();
            Current.Clear();
            Fallback.Clear();

            string dir = Path.Combine(Application.streamingAssetsPath, "i18n");
            if (Directory.Exists(dir))
            {
                foreach (string path in Directory.GetFiles(dir, "*.json"))
                {
                    try
                    {
                        var file = JsonUtility.FromJson<LocalizationFile>(File.ReadAllText(path));
                        if (file == null || string.IsNullOrEmpty(file.language)) continue;
                        LanguagesList.Add(new LanguageInfo
                        {
                            Code = file.language,
                            Name = string.IsNullOrEmpty(file.languageName) ? file.language : file.languageName,
                            Path = path
                        });
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning("Localization: failed to read " + path + ": " + ex.Message);
                    }
                }
            }

            LanguagesList.Sort((a, b) => string.CompareOrdinal(a.Code, b.Code));

            string code = preferredCode;
            if (string.IsNullOrEmpty(code) || !LanguageExists(code))
                code = PlayerPrefs.GetString("pov.language", string.Empty);
            if (string.IsNullOrEmpty(code) || !LanguageExists(code))
                code = SystemLanguageToCode(Application.systemLanguage);
            if (!LanguageExists(code) && LanguageExists("en-US")) code = "en-US";
            if (!LanguageExists(code) && LanguagesList.Count > 0) code = LanguagesList[0].Code;

            LoadLanguage(code);
            LoadFallback("en-US");
        }

        private static void LoadLanguage(string code)
        {
            Current.Clear();
            LanguageInfo info = LanguagesList.Find(l => l.Code == code);
            if (info == null)
            {
                currentCode = code;
                currentName = code;
                return;
            }

            var file = JsonUtility.FromJson<LocalizationFile>(File.ReadAllText(info.Path));
            if (file != null && file.entries != null)
            {
                foreach (LocalizationEntry entry in file.entries)
                {
                    if (!string.IsNullOrEmpty(entry.key)) Current[entry.key] = entry.value;
                }
            }

            currentCode = code;
            currentName = info.Name;
            PlayerPrefs.SetString("pov.language", code);
        }

        private static void LoadFallback(string code)
        {
            Fallback.Clear();
            LanguageInfo info = LanguagesList.Find(l => l.Code == code);
            if (info == null) return;

            var file = JsonUtility.FromJson<LocalizationFile>(File.ReadAllText(info.Path));
            if (file != null && file.entries != null)
            {
                foreach (LocalizationEntry entry in file.entries)
                {
                    if (!string.IsNullOrEmpty(entry.key)) Fallback[entry.key] = entry.value;
                }
            }
        }

        private static bool LanguageExists(string code)
        {
            return LanguagesList.Exists(l => l.Code == code);
        }

        private static string SystemLanguageToCode(SystemLanguage language)
        {
            switch (language)
            {
                case SystemLanguage.ChineseSimplified:
                case SystemLanguage.Chinese:
                    return "zh-CN";
                case SystemLanguage.ChineseTraditional:
                    return "zh-TW";
                default:
                    return "en-US";
            }
        }

        private static void EnsureInitialized()
        {
            if (!initialized) Initialize();
        }
    }
}

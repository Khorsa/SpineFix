using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace SpineApp
{
    public static class AppLanguage
    {
        public static readonly string[] All = { "ru", "en", "pt", "zh", "ja", "id" };

        public static bool IsSupported(string language)
        {
            if (string.IsNullOrEmpty(language))
            {
                return false;
            }

            for (int i = 0; i < All.Length; i++)
            {
                if (string.Equals(All[i], language, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        public static string Normalize(string language)
        {
            if (string.IsNullOrEmpty(language))
            {
                return "en";
            }

            for (int i = 0; i < All.Length; i++)
            {
                if (string.Equals(All[i], language, StringComparison.OrdinalIgnoreCase))
                {
                    return All[i];
                }
            }

            return "en";
        }

        public static string DetectSystemLanguage()
        {
            string twoLetter = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant();
            switch (twoLetter)
            {
                case "ru":
                    return "ru";
                case "pt":
                    return "pt";
                case "zh":
                    return "zh";
                case "ja":
                    return "ja";
                case "id":
                    return "id";
                case "en":
                    return "en";
                default:
                    return "en";
            }
        }

        public static string NativeName(string language)
        {
            switch (Normalize(language))
            {
                case "ru":
                    return "Русский";
                case "pt":
                    return "Português";
                case "zh":
                    return "中文";
                case "ja":
                    return "日本語";
                case "id":
                    return "Bahasa Indonesia";
                default:
                    return "English";
            }
        }

        public static string FontResource(string language)
        {
            switch (Normalize(language))
            {
                case "zh":
                    return "Fonts/NotoSansCJKsc-Regular";
                case "ja":
                    return "Fonts/NotoSansCJKjp-Regular";
                default:
                    return "Fonts/LiberationSans";
            }
        }
    }

    public sealed class Localization
    {
        private readonly Dictionary<string, string> _strings = new Dictionary<string, string>(StringComparer.Ordinal);

        public string Language { get; private set; }

        public static Localization Load(string language)
        {
            string normalized = AppLanguage.Normalize(language);

            var result = new Localization { Language = normalized };
            if (normalized != "en")
            {
                result.Merge(LoadFile("en"));
            }

            result.Merge(LoadFile(normalized));
            if (result._strings.Count == 0)
            {
                Debug.LogWarning("[Spine] Не найден файл локализации: " + normalized);
            }

            return result;
        }

        public string Get(string key)
        {
            string value;
            return _strings.TryGetValue(key, out value) ? value : key;
        }

        public string Format(string key, params object[] arguments)
        {
            return string.Format(CultureInfo.InvariantCulture, Get(key), arguments);
        }

        private void Merge(Dictionary<string, string> source)
        {
            foreach (KeyValuePair<string, string> pair in source)
            {
                _strings[pair.Key] = pair.Value;
            }
        }

        private static Dictionary<string, string> LoadFile(string language)
        {
            var result = new Dictionary<string, string>(StringComparer.Ordinal);
            TextAsset textAsset = Resources.Load<TextAsset>("Localization/" + language);
            if (textAsset == null)
            {
                return result;
            }

            string text = textAsset.text ?? string.Empty;
            string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            foreach (string rawLine in lines)
            {
                string line = rawLine.Trim();
                if (line.Length == 0 || line[0] == '#')
                {
                    continue;
                }

                int separator = line.IndexOf('=');
                if (separator <= 0)
                {
                    continue;
                }

                string key = line.Substring(0, separator).Trim();
                string value = line.Substring(separator + 1).Trim();
                if (key.Length > 0)
                {
                    result[key] = value;
                }
            }

            return result;
        }
    }
}

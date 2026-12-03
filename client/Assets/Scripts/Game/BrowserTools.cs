using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace LakaKwietna.Client.Game
{
    public static class BrowserTools
    {
        private static bool InBrowser => Application.platform == RuntimePlatform.WebGLPlayer;

        public static string ServerAddress()
        {
            if (string.IsNullOrEmpty(Application.absoluteURL))
            {
                return "http://localhost:5299";
            }

            var page = new Uri(Application.absoluteURL);
            foreach (var part in page.Query.TrimStart('?').Split('&'))
            {
                var pair = part.Split(new[] { '=' }, 2);
                if (pair.Length == 2 && pair[0] == "server")
                {
                    return Uri.UnescapeDataString(pair[1]);
                }
            }

            return page.GetLeftPart(UriPartial.Authority);
        }

        public static string QueryParameter(string name)
        {
            if (string.IsNullOrEmpty(Application.absoluteURL))
            {
                return null;
            }

            foreach (var part in new Uri(Application.absoluteURL).Query.TrimStart('?').Split('&'))
            {
                var pair = part.Split(new[] { '=' }, 2);
                if (pair.Length == 2 && pair[0] == name)
                {
                    return Uri.UnescapeDataString(pair[1]);
                }
            }

            return null;
        }

        public static string Get(string key)
        {
            if (!InBrowser)
            {
                return PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;
            }

            // Tekst zwrócony z JavaScriptu zwalnia środowisko IL2CPP; brak wartości przychodzi jako null.
            return LkSessionGet(key);
        }

        public static void Set(string key, string value)
        {
            if (InBrowser)
            {
                LkSessionSet(key, value ?? string.Empty);
            }
            else
            {
                PlayerPrefs.SetString(key, value ?? string.Empty);
            }
        }

        public static void Remove(string key)
        {
            if (InBrowser)
            {
                LkSessionRemove(key);
            }
            else
            {
                PlayerPrefs.DeleteKey(key);
            }
        }

        public static void Copy(string text)
        {
            if (InBrowser)
            {
                LkCopyText(text);
            }
            else
            {
                GUIUtility.systemCopyBuffer = text;
            }
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern string LkSessionGet(string key);

        [DllImport("__Internal")]
        private static extern void LkSessionSet(string key, string value);

        [DllImport("__Internal")]
        private static extern void LkSessionRemove(string key);

        [DllImport("__Internal")]
        private static extern void LkCopyText(string text);

#else
        private static string LkSessionGet(string key) => null;

        private static void LkSessionSet(string key, string value)
        {
        }

        private static void LkSessionRemove(string key)
        {
        }

        private static void LkCopyText(string text)
        {
        }
#endif
    }
}

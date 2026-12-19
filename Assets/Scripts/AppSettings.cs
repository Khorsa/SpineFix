using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace SpineApp
{
    [Serializable]
    public sealed class ComplexData
    {
        public string id = string.Empty;
        public string name = string.Empty;
        public List<string> exerciseIds = new List<string>();
    }

    [Serializable]
    public sealed class AppSettingsData
    {
        public int schemaVersion = 1;
        public string language = string.Empty;
        public int exerciseSeconds = 60;
        public int delaySeconds = 5;
        public string defaultComplexId = string.Empty;
        public List<ComplexData> complexes = new List<ComplexData>();
    }

    public static class SettingsStore
    {
        private const string FileName = "spinefix.settings";
        private static readonly byte[] Header = Encoding.ASCII.GetBytes("SFX1");
        private static readonly byte[] EncryptionKey = DeriveKey("SpineFix.Settings.Encryption.v1");
        private static readonly byte[] AuthenticationKey = DeriveKey("SpineFix.Settings.Authentication.v1");

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public static string OverridePathForTests;
#endif

        public static string FilePath
        {
            get
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (!string.IsNullOrEmpty(OverridePathForTests))
                {
                    return OverridePathForTests;
                }
#endif
                return Path.Combine(Application.persistentDataPath, FileName);
            }
        }

        public static bool TryLoad(out AppSettingsData settings)
        {
            settings = null;
            try
            {
                string path = FilePath;
                if (!File.Exists(path))
                {
                    return false;
                }

                byte[] fileBytes = File.ReadAllBytes(path);
                if (fileBytes.Length < Header.Length + 16 + 32)
                {
                    Debug.LogWarning("[Spine] Файл настроек повреждён.");
                    return false;
                }

                for (int i = 0; i < Header.Length; i++)
                {
                    if (fileBytes[i] != Header[i])
                    {
                        Debug.LogWarning("[Spine] Неизвестный формат файла настроек.");
                        return false;
                    }
                }

                int cipherOffset = Header.Length + 16;
                int cipherLength = fileBytes.Length - cipherOffset - 32;
                if (cipherLength <= 0)
                {
                    return false;
                }

                byte[] iv = new byte[16];
                Buffer.BlockCopy(fileBytes, Header.Length, iv, 0, iv.Length);

                byte[] cipher = new byte[cipherLength];
                Buffer.BlockCopy(fileBytes, cipherOffset, cipher, 0, cipherLength);

                byte[] expectedMac = new byte[32];
                Buffer.BlockCopy(fileBytes, fileBytes.Length - 32, expectedMac, 0, 32);

                byte[] macInput = new byte[Header.Length + 16 + cipherLength];
                Buffer.BlockCopy(Header, 0, macInput, 0, Header.Length);
                Buffer.BlockCopy(iv, 0, macInput, Header.Length, 16);
                Buffer.BlockCopy(cipher, 0, macInput, Header.Length + 16, cipherLength);

                byte[] actualMac;
                using (var hmac = new HMACSHA256(AuthenticationKey))
                {
                    actualMac = hmac.ComputeHash(macInput);
                }

                if (!FixedTimeEquals(expectedMac, actualMac))
                {
                    Debug.LogWarning("[Spine] Проверка целостности настроек не пройдена.");
                    return false;
                }

                byte[] plain;
                using (Aes aes = Aes.Create())
                {
                    aes.KeySize = 256;
                    aes.Mode = CipherMode.CBC;
                    aes.Padding = PaddingMode.PKCS7;
                    aes.Key = EncryptionKey;
                    aes.IV = iv;
                    using (var decryptor = aes.CreateDecryptor())
                    using (var input = new MemoryStream(cipher))
                    using (var crypto = new CryptoStream(input, decryptor, CryptoStreamMode.Read))
                    using (var output = new MemoryStream())
                    {
                        crypto.CopyTo(output);
                        plain = output.ToArray();
                    }
                }

                string json = Encoding.UTF8.GetString(plain);
                settings = JsonUtility.FromJson<AppSettingsData>(json);
                if (settings == null || settings.complexes == null)
                {
                    settings = null;
                    Debug.LogWarning("[Spine] Настройки не удалось разобрать.");
                    return false;
                }

                return true;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[Spine] Ошибка чтения настроек: " + exception.Message);
                settings = null;
                return false;
            }
        }

        public static bool Save(AppSettingsData settings)
        {
            if (settings == null)
            {
                return false;
            }

            try
            {
                settings.schemaVersion = 1;
                string json = JsonUtility.ToJson(settings, false);
                byte[] plain = Encoding.UTF8.GetBytes(json);

                byte[] iv = new byte[16];
                using (RandomNumberGenerator random = RandomNumberGenerator.Create())
                {
                    random.GetBytes(iv);
                }

                byte[] cipher;
                using (Aes aes = Aes.Create())
                {
                    aes.KeySize = 256;
                    aes.Mode = CipherMode.CBC;
                    aes.Padding = PaddingMode.PKCS7;
                    aes.Key = EncryptionKey;
                    aes.IV = iv;
                    using (var encryptor = aes.CreateEncryptor())
                    using (var output = new MemoryStream())
                    {
                        using (var crypto = new CryptoStream(output, encryptor, CryptoStreamMode.Write))
                        {
                            crypto.Write(plain, 0, plain.Length);
                            crypto.FlushFinalBlock();
                        }

                        cipher = output.ToArray();
                    }
                }

                byte[] macInput = new byte[Header.Length + 16 + cipher.Length];
                Buffer.BlockCopy(Header, 0, macInput, 0, Header.Length);
                Buffer.BlockCopy(iv, 0, macInput, Header.Length, 16);
                Buffer.BlockCopy(cipher, 0, macInput, Header.Length + 16, cipher.Length);

                byte[] mac;
                using (var hmac = new HMACSHA256(AuthenticationKey))
                {
                    mac = hmac.ComputeHash(macInput);
                }

                byte[] envelope = new byte[macInput.Length + mac.Length];
                Buffer.BlockCopy(macInput, 0, envelope, 0, macInput.Length);
                Buffer.BlockCopy(mac, 0, envelope, macInput.Length, mac.Length);

                string path = FilePath;
                string directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.WriteAllBytes(path, envelope);
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError("[Spine] Не удалось сохранить настройки: " + exception.Message);
                return false;
            }
        }

        private static bool FixedTimeEquals(byte[] left, byte[] right)
        {
            if (left == null || right == null || left.Length != right.Length)
            {
                return false;
            }

            int difference = 0;
            for (int i = 0; i < left.Length; i++)
            {
                difference |= left[i] ^ right[i];
            }

            return difference == 0;
        }

        private static byte[] DeriveKey(string purpose)
        {
            using (HashAlgorithm sha = SHA256.Create())
            {
                return sha.ComputeHash(Encoding.UTF8.GetBytes(purpose));
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpineApp.EditorTools
{
    public static class SpineBuildTools
    {
        private const string SourceFolderRelative = "Exercises/new";
        private const string DoneSourceFolderRelative = "Exercises/done";
        private const string ResourcesExercisesFolder = "Assets/Resources/Exercises";
        private const string ResourcesDoneFolder = "Assets/Resources/Done";
        private const string FontsTargetFolder = "Assets/Resources/Fonts";
        private const string FontSourcePath = "Assets/TextMesh Pro/Fonts/LiberationSans.ttf";
        private const string FontLicenseSourcePath = "Assets/TextMesh Pro/Fonts/LiberationSans - OFL.txt";
        private const string AppIconAssetPath = "Assets/Resources/Images/AppIcon.png";
        private const string AdaptiveIconFolder = "Assets/Art/AdaptiveIcon";
        private const string ScenePath = "Assets/Scenes/Workout.unity";
        private const string ApkRelativePath = "Bin/spine.apk";

        private const string ProductName = "Spine Fix";
        private const string CompanyName = "Khorsa";
        private const string AndroidPackageName = "ru.khorsa.spinefix";
        private const string BundleVersion = "1.0";
        private const int BundleVersionCode = 5;

        private sealed class ExerciseFiles
        {
            public string TextPath;
            public string AudioPath;
            public string ImagePath;
        }

        private sealed class SectionFiles
        {
            public string Id;
            public string Title;
            public string Folder;
            public readonly SortedDictionary<int, ExerciseFiles> Exercises = new SortedDictionary<int, ExerciseFiles>();
        }

        private sealed class LanguageFiles
        {
            public string Code;
            public string RootFolder;
            public readonly List<SectionFiles> Sections = new List<SectionFiles>();
            public readonly List<string> NumberAudio = new List<string>();
            public string DoneVoicePath;
            public string Signature;
            public int ExerciseCount;
        }

        [MenuItem("Spine Fix/Обновить упражнения", false, 10)]
        public static void ImportExercisesMenu()
        {
            try
            {
                int count = ImportExercisesInternal();
                EditorUtility.DisplayDialog("Spine Fix", "Упражнения импортированы: " + count, "OK");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog("Spine Fix", "Ошибка импорта:\n" + exception.Message, "OK");
            }
        }

        [MenuItem("Spine Fix/Собрать APK", false, 20)]
        public static void BuildApkMenu()
        {
            try
            {
                BuildFull();
                EditorUtility.DisplayDialog(
                    "Spine Fix",
                    "APK собран:\n" + Path.Combine(GetProjectRoot(), ApkRelativePath),
                    "OK");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog("Spine Fix", "Ошибка сборки:\n" + exception.Message, "OK");
            }
        }

        public static void ImportExercisesBatch()
        {
            try
            {
                ImportExercisesInternal();
            }
            catch (Exception exception)
            {
                FailBatch(exception);
            }
        }

        public static void BuildApkBatch()
        {
            try
            {
                BuildFull();
            }
            catch (Exception exception)
            {
                FailBatch(exception);
            }
        }

        private static void BuildFull()
        {
            ImportExercisesInternal();
            EnsureScene();
            ApplyAndroidSettings();
            BuildApkInternal();
        }

        private static void FailBatch(Exception exception)
        {
            Debug.LogError("[SpineBuild] " + exception);
            Debug.LogException(exception);
            EditorApplication.Exit(1);
        }

        private static string GetProjectRoot()
        {
            return Directory.GetParent(Application.dataPath).FullName;
        }

        private static string ToAssetPath(string projectRoot, string fullPath)
        {
            string relative = fullPath.Substring(projectRoot.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            return relative.Replace('\\', '/');
        }

        private static void BuildApkInternal()
        {
            string projectRoot = GetProjectRoot();
            string outputPath = Path.Combine(projectRoot, ApkRelativePath.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));

            if (File.Exists(outputPath))
            {
                File.Delete(outputPath);
            }

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = outputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Сборка APK завершилась с результатом " + summary.result + ". Ошибок: " + summary.totalErrors);
            }

            if (!File.Exists(outputPath) || new FileInfo(outputPath).Length == 0)
            {
                throw new InvalidOperationException("APK не найден после сборки: " + outputPath);
            }

            Debug.Log("[SpineBuild] APK собран: " + outputPath + " (" + summary.totalSize + " байт)");
        }

        private static int ImportExercisesInternal()
        {
            string projectRoot = GetProjectRoot();
            string sourceRoot = Path.Combine(projectRoot, SourceFolderRelative.Replace('/', Path.DirectorySeparatorChar));
            if (!Directory.Exists(sourceRoot))
            {
                throw new DirectoryNotFoundException("Не найдена папка с упражнениями: " + sourceRoot);
            }

            var languages = new List<LanguageFiles>();
            foreach (string language in AppLanguage.All)
            {
                LanguageFiles files = ReadLanguage(projectRoot, sourceRoot, language);
                languages.Add(files);
            }

            string expectedSignature = languages[0].Signature;
            int expectedExerciseCount = languages[0].ExerciseCount;
            foreach (LanguageFiles language in languages)
            {
                if (language.Signature != expectedSignature)
                {
                    throw new InvalidDataException(
                        "Состав упражнений в языке \"" + language.Code + "\" не совпадает с языком \"" + languages[0].Code + "\".");
                }

                if (language.ExerciseCount != expectedExerciseCount)
                {
                    throw new InvalidDataException("Разное количество упражнений в языках.");
                }
            }

            foreach (LanguageFiles language in languages)
            {
                if (language.NumberAudio.Count < expectedExerciseCount)
                {
                    throw new InvalidDataException(
                        "В языке \"" + language.Code + "\" недостаточно озвучки номеров: нужно минимум "
                        + expectedExerciseCount + ", найдено " + language.NumberAudio.Count + ".");
                }
            }

            ValidateUiLocalizationFiles(projectRoot);
            EnsureFonts(projectRoot);

            if (AssetDatabase.IsValidFolder(ResourcesExercisesFolder))
            {
                AssetDatabase.DeleteAsset(ResourcesExercisesFolder);
            }

            if (AssetDatabase.IsValidFolder(ResourcesDoneFolder))
            {
                AssetDatabase.DeleteAsset(ResourcesDoneFolder);
            }

            Directory.CreateDirectory(Path.Combine(projectRoot, ResourcesExercisesFolder.Replace('/', Path.DirectorySeparatorChar)));
            Directory.CreateDirectory(Path.Combine(projectRoot, ResourcesDoneFolder.Replace('/', Path.DirectorySeparatorChar)));

            var imageAssetPaths = new List<string>();
            var audioAssetPaths = new List<string>();

            foreach (LanguageFiles language in languages)
            {
                string languageTarget = Path.Combine(projectRoot, ResourcesExercisesFolder.Replace('/', Path.DirectorySeparatorChar), language.Code);
                Directory.CreateDirectory(languageTarget);
                File.Copy(Path.Combine(language.RootFolder, "content.json"), Path.Combine(languageTarget, "content.json"), true);

                foreach (SectionFiles section in language.Sections)
                {
                    string textTarget = Path.Combine(languageTarget, "Text", section.Id);
                    string audioTarget = Path.Combine(languageTarget, "Audio", section.Id);
                    string imageTarget = Path.Combine(languageTarget, "Images", section.Id);
                    Directory.CreateDirectory(textTarget);
                    Directory.CreateDirectory(audioTarget);
                    Directory.CreateDirectory(imageTarget);

                    foreach (KeyValuePair<int, ExerciseFiles> pair in section.Exercises)
                    {
                        int number = pair.Key;
                        ExerciseFiles exercise = pair.Value;
                        string key = number.ToString(CultureInfo.InvariantCulture);

                        string sourceText = File.ReadAllText(exercise.TextPath, Encoding.UTF8);
                        string text = sourceText.TrimStart('\uFEFF').Replace("\r\n", "\n").Replace('\r', '\n').Trim();
                        if (text.Length == 0)
                        {
                            throw new InvalidDataException("Пустой текст упражнения: " + exercise.TextPath);
                        }

                        string textPath = Path.Combine(textTarget, key + ".txt");
                        File.WriteAllText(textPath, text, new UTF8Encoding(false));

                        string audioPath = Path.Combine(audioTarget, key + ".mp3");
                        File.Copy(exercise.AudioPath, audioPath, true);

                        string imagePath = Path.Combine(imageTarget, key + ".png");
                        WriteNormalizedPng(exercise.ImagePath, imagePath);

                        imageAssetPaths.Add(ToAssetPath(projectRoot, imagePath));
                        audioAssetPaths.Add(ToAssetPath(projectRoot, audioPath));
                    }
                }

                string numbersTarget = Path.Combine(languageTarget, "Numbers", "Audio");
                Directory.CreateDirectory(numbersTarget);
                for (int i = 0; i < language.NumberAudio.Count; i++)
                {
                    string key = (i + 1).ToString(CultureInfo.InvariantCulture);
                    string target = Path.Combine(numbersTarget, key + ".mp3");
                    File.Copy(language.NumberAudio[i], target, true);
                    audioAssetPaths.Add(ToAssetPath(projectRoot, target));
                }

                string doneTarget = Path.Combine(
                    projectRoot,
                    ResourcesDoneFolder.Replace('/', Path.DirectorySeparatorChar),
                    language.Code + ".mp3");
                File.Copy(language.DoneVoicePath, doneTarget, true);
                audioAssetPaths.Add(ToAssetPath(projectRoot, doneTarget));
            }

            AssetDatabase.Refresh();

            foreach (string imagePath in imageAssetPaths)
            {
                ConfigureSpriteImporter(imagePath);
            }

            foreach (string audioPath in audioAssetPaths)
            {
                ConfigureAudioImporter(audioPath);
            }

            ConfigureAppIcon();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[SpineBuild] Импортировано языков: " + languages.Count + ", упражнений: " + expectedExerciseCount);
            return expectedExerciseCount;
        }

        private static LanguageFiles ReadLanguage(string projectRoot, string sourceRoot, string language)
        {
            string languageFolder = Path.Combine(sourceRoot, language);
            string metadataPath = Path.Combine(languageFolder, "content.json");
            if (!File.Exists(metadataPath))
            {
                throw new FileNotFoundException("Не найден content.json для языка \"" + language + "\".", metadataPath);
            }

            ContentMetadata metadata;
            try
            {
                metadata = JsonUtility.FromJson<ContentMetadata>(File.ReadAllText(metadataPath, Encoding.UTF8));
            }
            catch (Exception exception)
            {
                throw new InvalidDataException("Ошибка разбора content.json языка \"" + language + "\": " + exception.Message);
            }

            if (metadata == null || metadata.sections == null || metadata.sections.Count == 0)
            {
                throw new InvalidDataException("В content.json языка \"" + language + "\" нет секций.");
            }

            if (!string.IsNullOrEmpty(metadata.language) && metadata.language != language)
            {
                throw new InvalidDataException("Поле language в content.json не совпадает с папкой \"" + language + "\".");
            }

            var result = new LanguageFiles
            {
                Code = language,
                RootFolder = languageFolder
            };

            result.DoneVoicePath = Path.Combine(
                projectRoot,
                DoneSourceFolderRelative.Replace('/', Path.DirectorySeparatorChar),
                language + ".mp3");
            if (!File.Exists(result.DoneVoicePath))
            {
                throw new FileNotFoundException("Не найден голос завершения занятия для языка \"" + language + "\".", result.DoneVoicePath);
            }

            var seenSectionIds = new HashSet<string>(StringComparer.Ordinal);
            var signatureParts = new List<string>();

            foreach (SectionMetadata sectionInfo in metadata.sections)
            {
                if (sectionInfo == null || string.IsNullOrEmpty(sectionInfo.id) || string.IsNullOrEmpty(sectionInfo.folder))
                {
                    throw new InvalidDataException("Некорректная секция в content.json языка \"" + language + "\".");
                }

                if (!seenSectionIds.Add(sectionInfo.id))
                {
                    throw new InvalidDataException("Повторяющийся id секции \"" + sectionInfo.id + "\" в языке \"" + language + "\".");
                }

                string sectionFolder = Path.Combine(languageFolder, sectionInfo.folder);
                if (!Directory.Exists(sectionFolder))
                {
                    throw new DirectoryNotFoundException("Не найдена папка секции: " + sectionFolder);
                }

                var section = new SectionFiles
                {
                    Id = sectionInfo.id,
                    Title = string.IsNullOrEmpty(sectionInfo.title) ? sectionInfo.id : sectionInfo.title,
                    Folder = sectionInfo.folder
                };

                ReadSectionExercises(sectionFolder, language, sectionInfo.id, section);
                if (section.Exercises.Count == 0)
                {
                    throw new InvalidDataException("В секции \"" + sectionInfo.id + "\" языка \"" + language + "\" нет упражнений.");
                }

                int expectedNumber = 1;
                foreach (int number in section.Exercises.Keys)
                {
                    if (number != expectedNumber)
                    {
                        throw new InvalidDataException(
                            "В секции \"" + sectionInfo.id + "\" языка \"" + language + "\" номера должны идти подряд с 1. Ожидался "
                            + expectedNumber + ", найден " + number + ".");
                    }

                    expectedNumber++;
                }

                result.Sections.Add(section);
                signatureParts.Add(sectionInfo.id + ":" + section.Exercises.Count);
                result.ExerciseCount += section.Exercises.Count;
            }

            if (string.IsNullOrEmpty(metadata.numbersFolder))
            {
                throw new InvalidDataException("В content.json языка \"" + language + "\" не указана папка озвучки номеров.");
            }

            string numbersFolder = Path.Combine(languageFolder, metadata.numbersFolder);
            if (!Directory.Exists(numbersFolder))
            {
                throw new DirectoryNotFoundException("Не найдена папка озвучки номеров: " + numbersFolder);
            }

            ReadNumberAudio(numbersFolder, language, result.NumberAudio);
            result.Signature = string.Join("|", signatureParts);
            return result;
        }

        private static void ReadSectionExercises(string sectionFolder, string language, string sectionId, SectionFiles section)
        {
            var regex = new Regex(@"^(\d+)\.(txt|mp3|png|jpg|jpeg)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            foreach (string filePath in Directory.GetFiles(sectionFolder, "*", SearchOption.TopDirectoryOnly))
            {
                string fileName = Path.GetFileName(filePath);
                Match match = regex.Match(fileName);
                if (!match.Success)
                {
                    Debug.Log("[SpineBuild] Файл пропущен: " + fileName);
                    continue;
                }

                int number;
                if (!int.TryParse(match.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out number) || number <= 0)
                {
                    throw new InvalidDataException("Некорректный номер упражнения: " + filePath);
                }

                ExerciseFiles files;
                if (!section.Exercises.TryGetValue(number, out files))
                {
                    files = new ExerciseFiles();
                    section.Exercises.Add(number, files);
                }

                string extension = match.Groups[2].Value.ToLowerInvariant();
                if (extension == "txt")
                {
                    if (files.TextPath != null)
                    {
                        throw new InvalidDataException("Несколько текстов для " + language + "/" + sectionId + "/" + number);
                    }

                    files.TextPath = filePath;
                }
                else if (extension == "mp3")
                {
                    if (files.AudioPath != null)
                    {
                        throw new InvalidDataException("Несколько mp3 для " + language + "/" + sectionId + "/" + number);
                    }

                    files.AudioPath = filePath;
                }
                else
                {
                    if (files.ImagePath != null)
                    {
                        throw new InvalidDataException("Несколько картинок для " + language + "/" + sectionId + "/" + number);
                    }

                    files.ImagePath = filePath;
                }
            }

            foreach (KeyValuePair<int, ExerciseFiles> pair in section.Exercises)
            {
                var missing = new List<string>();
                if (pair.Value.TextPath == null)
                {
                    missing.Add("txt");
                }

                if (pair.Value.AudioPath == null)
                {
                    missing.Add("mp3");
                }

                if (pair.Value.ImagePath == null)
                {
                    missing.Add("png/jpg");
                }

                if (missing.Count > 0)
                {
                    throw new InvalidDataException(
                        "Упражнение " + language + "/" + sectionId + "/" + pair.Key + ": не хватает (" + string.Join(", ", missing) + ").");
                }
            }
        }

        private static void ReadNumberAudio(string numbersFolder, string language, List<string> result)
        {
            var regex = new Regex(@"^(\d+)\.mp3$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            var byNumber = new SortedDictionary<int, string>();

            foreach (string filePath in Directory.GetFiles(numbersFolder, "*", SearchOption.TopDirectoryOnly))
            {
                string fileName = Path.GetFileName(filePath);
                Match match = regex.Match(fileName);
                if (!match.Success)
                {
                    continue;
                }

                int number;
                if (!int.TryParse(match.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out number) || number <= 0)
                {
                    throw new InvalidDataException("Некорректный номер файла озвучки: " + filePath);
                }

                if (byNumber.ContainsKey(number))
                {
                    throw new InvalidDataException("Несколько файлов озвучки номера " + number + " в языке \"" + language + "\".");
                }

                byNumber[number] = filePath;
            }

            int expected = 1;
            foreach (int number in byNumber.Keys)
            {
                if (number != expected)
                {
                    throw new InvalidDataException(
                        "Озвучка номеров в языке \"" + language + "\" должна идти подряд с 1. Ожидался номер "
                        + expected + ", найден " + number + ".");
                }

                result.Add(byNumber[number]);
                expected++;
            }
        }

        private static void ValidateUiLocalizationFiles(string projectRoot)
        {
            foreach (string language in AppLanguage.All)
            {
                string path = Path.Combine(projectRoot, "Assets", "Resources", "Localization", language + ".txt");
                if (!File.Exists(path))
                {
                    throw new FileNotFoundException("Не найден файл локализации интерфейса: " + path);
                }
            }
        }

        private static void EnsureFonts(string projectRoot)
        {
            string sourceFont = Path.Combine(projectRoot, FontSourcePath.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(sourceFont))
            {
                throw new FileNotFoundException("Не найден шрифт LiberationSans.ttf.", sourceFont);
            }

            string fontsTarget = Path.Combine(projectRoot, FontsTargetFolder.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(fontsTarget);
            File.Copy(sourceFont, Path.Combine(fontsTarget, "LiberationSans.ttf"), true);

            string licenseSource = Path.Combine(projectRoot, FontLicenseSourcePath.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(licenseSource))
            {
                File.Copy(licenseSource, Path.Combine(fontsTarget, "LiberationSans - OFL.txt"), true);
            }

            foreach (string fontName in new[] { "NotoSansCJKsc-Regular.otf", "NotoSansCJKjp-Regular.otf", "OFL-NotoSansCJK.txt" })
            {
                if (!File.Exists(Path.Combine(fontsTarget, fontName)))
                {
                    throw new FileNotFoundException("Не найден ресурс шрифта: " + fontName);
                }
            }
        }

        private static bool IsPng(byte[] bytes)
        {
            return bytes.Length >= 8
                   && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47
                   && bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A;
        }

        private static bool IsJpeg(byte[] bytes)
        {
            return bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF;
        }

        private static void WriteNormalizedPng(string sourcePath, string destinationPath)
        {
            byte[] bytes = File.ReadAllBytes(sourcePath);
            if (IsPng(bytes))
            {
                File.WriteAllBytes(destinationPath, bytes);
                return;
            }

            if (!IsJpeg(bytes))
            {
                throw new InvalidDataException("Неподдерживаемый формат картинки (нужен PNG или JPEG): " + sourcePath);
            }

            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!texture.LoadImage(bytes, false))
                {
                    throw new InvalidDataException("Не удалось прочитать JPEG: " + sourcePath);
                }

                byte[] png = texture.EncodeToPNG();
                if (png == null || png.Length == 0)
                {
                    throw new InvalidDataException("Не удалось преобразовать картинку в PNG: " + sourcePath);
                }

                File.WriteAllBytes(destinationPath, png);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        private static void ConfigureSpriteImporter(string assetPath)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                throw new InvalidOperationException("Не найден TextureImporter для " + assetPath);
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.isReadable = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 2048;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
        }

        private static void ConfigureAudioImporter(string assetPath)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as AudioImporter;
            if (importer == null)
            {
                throw new InvalidOperationException("Не найден AudioImporter для " + assetPath);
            }

            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.8f;
            settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            settings.preloadAudioData = true;
            importer.defaultSampleSettings = settings;
            importer.forceToMono = true;
            importer.SaveAndReimport();
        }

        private static void ConfigureAppIcon()
        {
            var importer = AssetImporter.GetAtPath(AppIconAssetPath) as TextureImporter;
            if (importer == null)
            {
                throw new InvalidOperationException("Не найдена иконка приложения: " + AppIconAssetPath);
            }

            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.isReadable = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 512;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();

            Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>(AppIconAssetPath);
            if (icon == null)
            {
                throw new InvalidOperationException("Не удалось загрузить иконку приложения: " + AppIconAssetPath);
            }

            PlayerSettings.SetIcons(NamedBuildTarget.Android, new[] { icon }, IconKind.Application);
            ConfigureAdaptiveIcon();
        }

        private static void ConfigureAdaptiveIcon()
        {
            AssetDatabase.Refresh();

            int[] sizes = { 432, 324, 216, 162, 108, 81 };
            foreach (int size in sizes)
            {
                ConfigureIconLayerImporter(AdaptiveLayerPath("background", size));
                ConfigureIconLayerImporter(AdaptiveLayerPath("foreground", size));
                ConfigureIconLayerImporter(AdaptiveLayerPath("monochrome", size));
            }

            PlatformIconKind adaptiveKind = null;
            PlatformIcon[] adaptiveIcons = null;
            foreach (PlatformIconKind kind in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android))
            {
                PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
                if (icons != null && icons.Length > 0 && icons[0].maxLayerCount == 3)
                {
                    adaptiveKind = kind;
                    adaptiveIcons = icons;
                    break;
                }
            }

            if (adaptiveKind == null || adaptiveIcons == null)
            {
                throw new InvalidOperationException("Не найден слот адаптивной иконки Android.");
            }

            foreach (PlatformIcon icon in adaptiveIcons)
            {
                int size = icon.width;
                if (icon.maxLayerCount != 3 || icon.height != size)
                {
                    throw new InvalidOperationException("Неожиданный формат слота адаптивной иконки Android: " + size + "x" + icon.height);
                }

                Texture2D background = LoadAdaptiveLayer("background", size);
                Texture2D foreground = LoadAdaptiveLayer("foreground", size);
                Texture2D monochrome = LoadAdaptiveLayer("monochrome", size);
                icon.SetTextures(new[] { background, foreground, monochrome });
            }

            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, adaptiveKind, adaptiveIcons);
        }

        private static string AdaptiveLayerPath(string role, int size)
        {
            return AdaptiveIconFolder + "/adaptive_" + role + "_" + size + ".png";
        }

        private static void ConfigureIconLayerImporter(string assetPath)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                throw new InvalidOperationException("Не найдена часть адаптивной иконки: " + assetPath);
            }

            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.isReadable = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 512;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
        }

        private static Texture2D LoadAdaptiveLayer(string role, int size)
        {
            string assetPath = AdaptiveLayerPath(role, size);
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            if (texture == null)
            {
                throw new InvalidOperationException("Не удалось загрузить часть адаптивной иконки: " + assetPath);
            }

            return texture;
        }

        private static void EnsureScene()
        {
            string projectRoot = GetProjectRoot();
            string sceneFullPath = Path.Combine(projectRoot, ScenePath.Replace('/', Path.DirectorySeparatorChar));

            if (!File.Exists(sceneFullPath))
            {
                if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
                {
                    AssetDatabase.CreateFolder("Assets", "Scenes");
                }

                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                if (!EditorSceneManager.SaveScene(scene, ScenePath))
                {
                    throw new InvalidOperationException("Не удалось сохранить сцену " + ScenePath);
                }

                AssetDatabase.Refresh();
            }

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        private static void ApplyAndroidSettings()
        {
            PlayerSettings.productName = ProductName;
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            NamedBuildTarget android = NamedBuildTarget.Android;
            PlayerSettings.SetApplicationIdentifier(android, AndroidPackageName);
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.Android.bundleVersionCode = BundleVersionCode;
            PlayerSettings.bundleVersion = BundleVersion;
            EditorUserBuildSettings.buildAppBundle = false;

            ConfigureAppIcon();

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            }
        }
    }
}

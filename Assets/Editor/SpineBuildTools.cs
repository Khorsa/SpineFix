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
        private const string SourceFolderRelative = "Exercises/Старое";
        private const string ResourcesExercisesFolder = "Assets/Resources/Exercises";
        private const string TextFolder = ResourcesExercisesFolder + "/Text";
        private const string AudioFolder = ResourcesExercisesFolder + "/Audio";
        private const string ImagesFolder = ResourcesExercisesFolder + "/Images";
        private const string FontsFolder = "Assets/Resources/Fonts";
        private const string FontSourcePath = "Assets/TextMesh Pro/Fonts/LiberationSans.ttf";
        private const string FontLicenseSourcePath = "Assets/TextMesh Pro/Fonts/LiberationSans - OFL.txt";
        private const string ScenePath = "Assets/Scenes/Workout.unity";
        private const string ApkRelativePath = "Bin/spine.apk";
        private const string ProductName = "Spine Fix";
        private const string CompanyName = "Khorsa";
        private const string AndroidPackageName = "ru.khorsa.spinefix";
        private const string BundleVersion = "0.1";
        private const int BundleVersionCode = 1;

        private sealed class SourceFiles
        {
            public string TextPath;
            public string AudioPath;
            public string ImagePath;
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
                BuildApkInternal();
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

        public static void PrepareBatch()
        {
            try
            {
                ImportExercisesInternal();
                EnsureScene();
                ApplyAndroidSettings();
                Debug.Log("[SpineBuild] Подготовка завершена.");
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
                BuildApkInternal();
            }
            catch (Exception exception)
            {
                FailBatch(exception);
            }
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

        private static void BuildApkInternal()
        {
            ImportExercisesInternal();
            EnsureScene();
            ApplyAndroidSettings();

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
            string sourceDirectory = Path.Combine(projectRoot, SourceFolderRelative);
            if (!Directory.Exists(sourceDirectory))
            {
                throw new DirectoryNotFoundException("Не найдена папка с упражнениями: " + sourceDirectory);
            }

            var regex = new Regex(@"^(\d+)\.(txt|mp3|png|jpg|jpeg)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            var grouped = new SortedDictionary<int, SourceFiles>();

            foreach (string filePath in Directory.GetFiles(sourceDirectory, "*", SearchOption.TopDirectoryOnly))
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
                    throw new InvalidDataException("Некорректный номер упражнения в файле: " + fileName);
                }

                SourceFiles files;
                if (!grouped.TryGetValue(number, out files))
                {
                    files = new SourceFiles();
                    grouped.Add(number, files);
                }

                string extension = match.Groups[2].Value.ToLowerInvariant();
                string path = Path.Combine(sourceDirectory, fileName);

                if (extension == "txt")
                {
                    if (files.TextPath != null)
                    {
                        throw new InvalidDataException("Упражнение " + number + ": найдено несколько txt-файлов.");
                    }

                    files.TextPath = path;
                }
                else if (extension == "mp3")
                {
                    if (files.AudioPath != null)
                    {
                        throw new InvalidDataException("Упражнение " + number + ": найдено несколько mp3-файлов.");
                    }

                    files.AudioPath = path;
                }
                else
                {
                    if (files.ImagePath != null)
                    {
                        throw new InvalidDataException("Упражнение " + number + ": найдено несколько картинок.");
                    }

                    files.ImagePath = path;
                }
            }

            if (grouped.Count == 0)
            {
                throw new InvalidDataException("В папке Exercises не найдено ни одного упражнения.");
            }

            var numbers = grouped.Keys.ToList();
            for (int i = 0; i < numbers.Count; i++)
            {
                if (numbers[i] != i + 1)
                {
                    throw new InvalidDataException(
                        "Номера упражнений должны идти подряд, начиная с 1. Ожидался номер "
                        + (i + 1) + ", найден " + numbers[i] + ".");
                }
            }

            foreach (KeyValuePair<int, SourceFiles> pair in grouped)
            {
                int number = pair.Key;
                SourceFiles files = pair.Value;
                var missing = new List<string>();

                if (files.TextPath == null)
                {
                    missing.Add("txt");
                }

                if (files.AudioPath == null)
                {
                    missing.Add("mp3");
                }

                if (files.ImagePath == null)
                {
                    missing.Add("png/jpg");
                }

                if (missing.Count > 0)
                {
                    throw new InvalidDataException(
                        "Упражнение " + number + ": не хватает файлов (" + string.Join(", ", missing) + ").");
                }
            }

            if (AssetDatabase.IsValidFolder(ResourcesExercisesFolder))
            {
                AssetDatabase.DeleteAsset(ResourcesExercisesFolder);
            }

            Directory.CreateDirectory(Path.Combine(projectRoot, TextFolder));
            Directory.CreateDirectory(Path.Combine(projectRoot, AudioFolder));
            Directory.CreateDirectory(Path.Combine(projectRoot, ImagesFolder));

            var imageDestinations = new List<string>();
            var audioDestinations = new List<string>();

            foreach (KeyValuePair<int, SourceFiles> pair in grouped)
            {
                int number = pair.Key;
                SourceFiles files = pair.Value;

                string key = number.ToString(CultureInfo.InvariantCulture);
                string textDestination = Path.Combine(projectRoot, TextFolder, key + ".txt");
                string audioDestination = Path.Combine(projectRoot, AudioFolder, key + ".mp3");
                string imageDestination = Path.Combine(projectRoot, ImagesFolder, key + ".png");

                string text = File.ReadAllText(files.TextPath, Encoding.UTF8);
                text = text.TrimStart('\uFEFF').Replace("\r\n", "\n").Replace('\r', '\n').Trim();
                if (string.IsNullOrWhiteSpace(text))
                {
                    throw new InvalidDataException("Упражнение " + number + ": пустой txt-файл.");
                }

                File.WriteAllText(textDestination, text, new UTF8Encoding(false));
                File.Copy(files.AudioPath, audioDestination, true);
                WriteNormalizedPng(files.ImagePath, imageDestination);

                audioDestinations.Add(AudioFolder + "/" + key + ".mp3");
                imageDestinations.Add(ImagesFolder + "/" + key + ".png");
            }

            EnsureFontCopied(projectRoot);
            AssetDatabase.Refresh();

            foreach (string imagePath in imageDestinations)
            {
                ConfigureSpriteImporter(imagePath);
            }

            foreach (string audioPath in audioDestinations)
            {
                ConfigureAudioImporter(audioPath);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[SpineBuild] Импортировано упражнений: " + grouped.Count);
            return grouped.Count;
        }

        private static void EnsureFontCopied(string projectRoot)
        {
            string sourcePath = Path.Combine(projectRoot, FontSourcePath.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(sourcePath))
            {
                throw new FileNotFoundException("Не найден шрифт LiberationSans.ttf.", sourcePath);
            }

            string targetFolder = Path.Combine(projectRoot, FontsFolder);
            Directory.CreateDirectory(targetFolder);
            File.Copy(sourcePath, Path.Combine(targetFolder, "LiberationSans.ttf"), true);

            string licenseSource = Path.Combine(projectRoot, FontLicenseSourcePath.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(licenseSource))
            {
                File.Copy(licenseSource, Path.Combine(targetFolder, "LiberationSans - OFL.txt"), true);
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
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.Android.bundleVersionCode = BundleVersionCode;
            PlayerSettings.bundleVersion = BundleVersion;
            EditorUserBuildSettings.buildAppBundle = false;

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            }
        }
    }
}

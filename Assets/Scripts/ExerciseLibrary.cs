using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SpineApp
{
    public sealed class Exercise
    {
        public int Number;
        public string Description = string.Empty;
        public AudioClip Voice;
        public Sprite Image;
    }

    public static class ExerciseLibrary
    {
        private const string TextFolder = "Exercises/Text";
        private const string AudioFolder = "Exercises/Audio";
        private const string ImageFolder = "Exercises/Images";

        public static List<Exercise> LoadAll()
        {
            var exercises = new List<Exercise>();
            TextAsset[] textAssets = Resources.LoadAll<TextAsset>(TextFolder);

            foreach (TextAsset textAsset in textAssets)
            {
                if (textAsset == null)
                {
                    continue;
                }

                int number;
                if (!int.TryParse(textAsset.name, NumberStyles.None, CultureInfo.InvariantCulture, out number) || number <= 0)
                {
                    continue;
                }

                string description = textAsset.text ?? string.Empty;
                description = description.TrimStart('\uFEFF').Replace("\r\n", "\n").Replace('\r', '\n').Trim();
                string key = number.ToString(CultureInfo.InvariantCulture);
                AudioClip voice = Resources.Load<AudioClip>(AudioFolder + "/" + key);
                Sprite image = Resources.Load<Sprite>(ImageFolder + "/" + key);

                if (voice == null)
                {
                    Debug.LogWarning("[Spine] Не найден звук для упражнения " + number);
                }

                if (image == null)
                {
                    Debug.LogWarning("[Spine] Не найдена картинка для упражнения " + number);
                }

                exercises.Add(new Exercise
                {
                    Number = number,
                    Description = description,
                    Voice = voice,
                    Image = image
                });
            }

            exercises.Sort((left, right) => left.Number.CompareTo(right.Number));
            return exercises;
        }
    }
}

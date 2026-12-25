using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SpineApp
{
    [Serializable]
    public sealed class SectionMetadata
    {
        public string id = string.Empty;
        public string folder = string.Empty;
        public string title = string.Empty;
    }

    [Serializable]
    public sealed class ContentMetadata
    {
        public string language = string.Empty;
        public string numbersFolder = string.Empty;
        public List<SectionMetadata> sections = new List<SectionMetadata>();
    }

    public sealed class Exercise
    {
        public string Id;
        public int LocalNumber;
        public string SectionId;
        public string SectionTitle;
        public string Description;
        public AudioClip Voice;
        public Sprite Image;
    }

    public sealed class ExerciseSection
    {
        public string Id;
        public string Title;
        public readonly List<Exercise> Exercises = new List<Exercise>();
    }

    public sealed class ExerciseCatalog
    {
        public string Language;
        public AudioClip DoneVoice;
        public readonly List<ExerciseSection> Sections = new List<ExerciseSection>();
        public readonly List<Exercise> AllExercises = new List<Exercise>();
        public readonly Dictionary<string, Exercise> ById = new Dictionary<string, Exercise>(StringComparer.Ordinal);
        private readonly List<AudioClip> _numberVoices = new List<AudioClip>();

        public static ExerciseCatalog Load(string language)
        {
            string normalized = AppLanguage.Normalize(language);
            string root = "Exercises/" + normalized;
            TextAsset metadataAsset = Resources.Load<TextAsset>(root + "/content");
            if (metadataAsset == null)
            {
                Debug.LogError("[Spine] Не найден content.json для языка " + normalized);
                return null;
            }

            ContentMetadata metadata = JsonUtility.FromJson<ContentMetadata>(metadataAsset.text);
            if (metadata == null || metadata.sections == null || metadata.sections.Count == 0)
            {
                Debug.LogError("[Spine] Некорректный content.json для языка " + normalized);
                return null;
            }

            var catalog = new ExerciseCatalog { Language = normalized };

            foreach (SectionMetadata sectionInfo in metadata.sections)
            {
                if (sectionInfo == null || string.IsNullOrEmpty(sectionInfo.id))
                {
                    continue;
                }

                string title = string.IsNullOrEmpty(sectionInfo.title) ? sectionInfo.id : sectionInfo.title;
                var section = new ExerciseSection { Id = sectionInfo.id, Title = title };
                TextAsset[] textAssets = Resources.LoadAll<TextAsset>(root + "/Text/" + sectionInfo.id);

                foreach (TextAsset textAsset in textAssets)
                {
                    if (textAsset == null)
                    {
                        continue;
                    }

                    int localNumber;
                    if (!int.TryParse(textAsset.name, NumberStyles.None, CultureInfo.InvariantCulture, out localNumber) || localNumber <= 0)
                    {
                        continue;
                    }

                    string key = localNumber.ToString(CultureInfo.InvariantCulture);
                    string description = textAsset.text ?? string.Empty;
                    description = description.TrimStart('\uFEFF').Replace("\r\n", "\n").Replace('\r', '\n').Trim();

                    var exercise = new Exercise
                    {
                        Id = sectionInfo.id + ":" + key,
                        LocalNumber = localNumber,
                        SectionId = sectionInfo.id,
                        SectionTitle = title,
                        Description = description,
                        Voice = Resources.Load<AudioClip>(root + "/Audio/" + sectionInfo.id + "/" + key),
                        Image = Resources.Load<Sprite>(root + "/Images/" + sectionInfo.id + "/" + key)
                    };

                    if (exercise.Voice == null)
                    {
                        Debug.LogWarning("[Spine] Нет озвучки описания: " + exercise.Id + " (" + normalized + ")");
                    }

                    if (exercise.Image == null)
                    {
                        Debug.LogWarning("[Spine] Нет картинки: " + exercise.Id + " (" + normalized + ")");
                    }

                    section.Exercises.Add(exercise);
                }

                section.Exercises.Sort((left, right) => left.LocalNumber.CompareTo(right.LocalNumber));

                catalog.Sections.Add(section);
                catalog.AllExercises.AddRange(section.Exercises);
            }

            foreach (Exercise exercise in catalog.AllExercises)
            {
                catalog.ById[exercise.Id] = exercise;
            }

            AudioClip[] numberClips = Resources.LoadAll<AudioClip>(root + "/Numbers/Audio");
            int maxNumber = 0;
            foreach (AudioClip clip in numberClips)
            {
                int number;
                if (clip != null && int.TryParse(clip.name, NumberStyles.None, CultureInfo.InvariantCulture, out number) && number > 0)
                {
                    maxNumber = Mathf.Max(maxNumber, number);
                }
            }

            catalog._numberVoices.Capacity = maxNumber;
            for (int i = 0; i < maxNumber; i++)
            {
                catalog._numberVoices.Add(null);
            }

            foreach (AudioClip clip in numberClips)
            {
                int number;
                if (clip != null && int.TryParse(clip.name, NumberStyles.None, CultureInfo.InvariantCulture, out number) && number > 0)
                {
                    catalog._numberVoices[number - 1] = clip;
                }
            }

            catalog.DoneVoice = Resources.Load<AudioClip>("Done/" + normalized);
            if (catalog.DoneVoice == null)
            {
                Debug.LogWarning("[Spine] Нет озвучки завершения занятия для языка " + normalized);
            }

            return catalog;
        }

        public AudioClip GetNumberVoice(int position)
        {
            int index = position - 1;
            if (index < 0 || index >= _numberVoices.Count)
            {
                return null;
            }

            return _numberVoices[index];
        }

        public Exercise Find(string id)
        {
            Exercise exercise;
            return id != null && ById.TryGetValue(id, out exercise) ? exercise : null;
        }
    }
}

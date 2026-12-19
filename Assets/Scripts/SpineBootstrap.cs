using UnityEngine;

namespace SpineApp
{
    public static class SpineBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Object.FindAnyObjectByType<WorkoutApp>() != null)
            {
                return;
            }

            var appObject = new GameObject("SpineApp");
            Object.DontDestroyOnLoad(appObject);
            appObject.AddComponent<WorkoutApp>();
        }
    }
}

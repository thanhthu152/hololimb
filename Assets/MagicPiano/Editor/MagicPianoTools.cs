using UnityEditor;
using UnityEditor.SceneManagement;

namespace HoloLimb.MagicPiano.Editor
{
    public static class MagicPianoTools
    {
        [MenuItem("Tools/HoloLimb/Play Magic Piano")]
        public static void Play() => Open("Assets/MagicPiano/Scenes/MagicPiano.unity");

        [MenuItem("Tools/HoloLimb/Play from Main Menu")]
        public static void PlayFromMenu() => Open("Assets/_Shared/Scenes/MainMenu.unity");

        static void Open(string scene)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(scene);
            EditorApplication.EnterPlaymode();
        }
    }
}

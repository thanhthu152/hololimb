#if UNITY_EDITOR_OSX
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Management;

namespace HoloLimb.MagicPiano.Editor
{
    // UnityOpenXRHands in the team configuration has no macOS native library.
    // Skip only automatic loader startup for a piano preview. Leave the serialized
    // XR settings, the other scenes' entry paths and every player build untouched.
    [InitializeOnLoad]
    static class MacPianoPreview
    {
        const string Flag = "HoloLimb.MagicPiano.MacPreview";
        static XRGeneralSettings saved;

        static MacPianoPreview()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.ExitingEditMode)
                {
                    string path = SceneManager.GetActiveScene().path;
                    SessionState.SetBool(Flag, path == "Assets/MagicPiano/Scenes/MagicPiano.unity"
                        || path == "Assets/_Shared/Scenes/MainMenu.unity");
                }
                if (state == PlayModeStateChange.EnteredEditMode) Restore();
            };
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void SkipWindowsLoader()
        {
            if (!SessionState.GetBool(Flag, false)) return;
            saved = XRGeneralSettings.Instance;
            XRGeneralSettings.Instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Restore()
        {
            if (saved != null) XRGeneralSettings.Instance = saved;
            saved = null;
        }
    }
}
#endif

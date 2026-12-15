using UnityEditor;
using UnityEngine;

// An Editor-only shortcut for reviewing scenery without playing through 200 meters.
public static class ThemePreview
{
    [MenuItem("Tools/Kitty Surfer/Preview Christmas In Play Mode")]
    private static void Preview()
    {
        if (!Application.isPlaying)
        {
            Debug.Log("Enter Play Mode in KittySurfer before previewing Christmas.");
            return;
        }
        var theme = Object.FindFirstObjectByType<ThemeTransition>();
        var game = Object.FindFirstObjectByType<GameManager>();
        if (theme == null || game == null) return;
        game.StartRun();
        game.PauseGame();
        theme.Advance(ThemeProgress.TriggerDistance, ThemeProgress.Duration);
        Debug.Log("Christmas preview is paused. Exit Play Mode to restore daytime.");
    }
}

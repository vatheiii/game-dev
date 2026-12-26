using UnityEditor;
using UnityEngine;

// An Editor-only shortcut for reviewing scenery from the menu without changing the saved map.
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
        if (theme == null || Time.timeScale != 0f || Object.FindFirstObjectByType<TMPro.TMP_InputField>() == null)
        {
            Debug.Log("Open the main menu to preview Christmas.");
            return;
        }
        theme.ApplyMap(MapType.Christmas, menuPreview: true);
    }
}

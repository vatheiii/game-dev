using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;

public class ThemeTransitionTest
{
    [UnityTest]
    public IEnumerator SceneHasWinterSceneryAndKeepsGameplayColliders()
    {
        yield return SceneManager.LoadSceneAsync("KittySurfer");
        yield return null;
        var kitty = GameObject.Find("KittyPlayer");
        var theme = kitty.GetComponent("ThemeTransition");
        Assert.That(theme, Is.Not.Null);
        var appearances = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(
            FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(component => component.GetType().Name == "SeasonalAppearance").ToArray();
        Assert.That(appearances.Length, Is.GreaterThan(0));
        var gameplayColliders = appearances.SelectMany(item => item.GetComponentsInChildren<Collider>(true)).ToArray();
        var enabledBefore = gameplayColliders.Select(item => item.enabled).ToArray();
        var tagsBefore = appearances.Select(item => item.tag).ToArray();
        theme.GetType().GetMethod("Advance").Invoke(theme, new object[] { 200f, 5f });
        var roots = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
            .Where(item => item.name == "Christmas Scenery").ToArray();
        Assert.That(roots.Length, Is.EqualTo(3));
        foreach (var root in roots)
            Assert.That(root.gameObject.activeSelf, Is.True);
        Assert.That(gameplayColliders.Select(item => item.enabled).ToArray(), Is.EqualTo(enabledBefore));
        Assert.That(appearances.Select(item => item.tag).ToArray(), Is.EqualTo(tagsBefore));
    }

    [UnityTest]
    public IEnumerator WinterStartsAt200MetersFreezesAndResets()
    {
        var type = AppDomain.CurrentDomain.GetAssemblies()
            .Select(assembly => assembly.GetType("ThemeTransition"))
            .FirstOrDefault(candidate => candidate != null);
        Assert.That(type, Is.Not.Null, "The gameplay scene needs a ThemeTransition component.");
        var root = new GameObject("Theme test");
        Color originalFog = RenderSettings.fogColor;
        float originalScale = Time.timeScale;
        try
        {
            var theme = root.AddComponent(type);
            var advance = type.GetMethod("Advance");
            var progress = type.GetProperty("Progress");
            advance.Invoke(theme, new object[] { 199.99f, 1f });
            Assert.That((float)progress.GetValue(theme), Is.Zero);
            advance.Invoke(theme, new object[] { 200f, 2.5f });
            Assert.That((float)progress.GetValue(theme), Is.EqualTo(0.5f).Within(0.001f));
            Time.timeScale = 0f;
            yield return null;
            advance.Invoke(theme, new object[] { 220f, Time.deltaTime });
            Assert.That((float)progress.GetValue(theme), Is.EqualTo(0.5f).Within(0.001f));
            Time.timeScale = 1f;
            advance.Invoke(theme, new object[] { 230f, 2.5f });
            Assert.That((float)progress.GetValue(theme), Is.EqualTo(1f));
            advance.Invoke(theme, new object[] { 1000f, 20f });
            Assert.That((float)progress.GetValue(theme), Is.EqualTo(1f));
            type.GetMethod("ResetTheme").Invoke(theme, null);
            Assert.That((float)progress.GetValue(theme), Is.Zero);
            Assert.That(RenderSettings.fogColor, Is.EqualTo(originalFog));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
            Time.timeScale = originalScale;
        }
    }
}

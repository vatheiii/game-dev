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
    public IEnumerator SnowballsAreRoundAndKeepTheirOriginalColliders()
    {
        yield return SceneManager.LoadSceneAsync("KittySurfer");
        yield return null;
        var snowballs = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(
            FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(item => item.GetType().Name == "SeasonalAppearance" && item.CompareTag("Obstacle")).ToArray();
        Assert.That(snowballs.Length, Is.GreaterThan(0));
        var colliders = snowballs.SelectMany(item => item.GetComponents<Collider>()).ToArray();
        var before = colliders.Select(item => item.bounds).ToArray();
        var theme = GameObject.Find("KittyPlayer").GetComponent("ThemeTransition");
        theme.GetType().GetMethod("Advance").Invoke(theme, new object[] { 200f, 5f });
        foreach (var snowball in snowballs)
        {
            var visible = snowball.GetComponentsInChildren<Renderer>()
                .Where(item => item.enabled).ToArray();
            Assert.That(visible.Length, Is.GreaterThan(0));
            var bounds = visible[0].bounds;
            foreach (var renderer in visible) bounds.Encapsulate(renderer.bounds);
            float smallest = Mathf.Min(bounds.size.x, bounds.size.y, bounds.size.z);
            float largest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            Assert.That(largest / smallest, Is.LessThan(1.05f), "Snowball should have equal width, height and depth.");
        }
        Assert.That(colliders.Select(item => item.bounds).ToArray(), Is.EqualTo(before));
    }

    [TearDown]
    public void RestoreTimeScale() => Time.timeScale = 1f;

    [UnityTest]
    public IEnumerator ResetSurvivesSectionsBeingDestroyedBeforeTheTheme()
    {
        yield return SceneManager.LoadSceneAsync("KittySurfer");
        yield return null;
        var theme = GameObject.Find("KittyPlayer").GetComponent("ThemeTransition");
        var type = theme.GetType();
        type.GetMethod("Advance").Invoke(theme, new object[] { 200f, 5f });
        ((Behaviour)GameObject.Find("TrackSpawner").GetComponent("TrackSpawner")).enabled = false;
        var appearance = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(
            FindObjectsInactive.Include, FindObjectsSortMode.None)
            .First(item => item.GetType().Name == "SeasonalAppearance");
        UnityEngine.Object.DestroyImmediate(appearance.transform.parent.parent.gameObject);
        Assert.DoesNotThrow(() => type.GetMethod("ResetTheme").Invoke(theme, null));
    }

    [UnityTest]
    public IEnumerator RunningPast200MetersCompletesWinterAndReplayRestoresDaytime()
    {
        yield return SceneManager.LoadSceneAsync("KittySurfer");
        yield return null;
        var kitty = GameObject.Find("KittyPlayer");
        var game = kitty.GetComponent("GameManager");
        var theme = kitty.GetComponent("ThemeTransition");
        var gameType = game.GetType();
        var themeType = theme.GetType();
        var progress = themeType.GetProperty("Progress");
        float startZ = kitty.transform.position.z;
        Color dayFog = RenderSettings.fogColor;
        // Protect the test runner from damage while exercising real forward movement.
        gameType.GetField("damageBlockedUntil", System.Reflection.BindingFlags.NonPublic |
            System.Reflection.BindingFlags.Instance).SetValue(game, float.PositiveInfinity);
        gameType.GetMethod("StartRun").Invoke(game, null);
        Time.timeScale = 5f;
        try
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 25;
            while ((float)progress.GetValue(theme) == 0f && Time.realtimeSinceStartupAsDouble < deadline)
            {
                if (kitty.transform.position.z - startZ < 199f)
                    Assert.That((float)progress.GetValue(theme), Is.Zero);
                yield return null;
            }
            Assert.That(kitty.transform.position.z - startZ, Is.GreaterThanOrEqualTo(200f));
            Assert.That((float)progress.GetValue(theme), Is.InRange(0.001f, 0.99f));
            float pausedProgress = (float)progress.GetValue(theme);
            gameType.GetMethod("PauseGame").Invoke(game, null);
            yield return null;
            var snow = kitty.GetComponentInChildren<ParticleSystem>();
            Assert.That(snow, Is.Not.Null);
            float pausedParticleTime = snow.time;
            yield return new WaitForSecondsRealtime(0.25f);
            Assert.That((float)progress.GetValue(theme), Is.EqualTo(pausedProgress));
            Assert.That(snow.time, Is.EqualTo(pausedParticleTime).Within(0.001f));
            gameType.GetMethod("ResumeGame").Invoke(game, null);
            while (Time.timeScale == 0f && Time.realtimeSinceStartupAsDouble < deadline)
                yield return null;
            Assert.That(Time.timeScale, Is.GreaterThan(0f));
            Time.timeScale = 5f;
            while ((float)progress.GetValue(theme) < 1f && Time.realtimeSinceStartupAsDouble < deadline)
                yield return null;
            Assert.That((float)progress.GetValue(theme), Is.EqualTo(1f));
            Assert.That(snow.particleCount, Is.GreaterThan(0));
            var material = snow.GetComponent<ParticleSystemRenderer>().sharedMaterial;
            Assert.That(material, Is.Not.Null, "The Windows build must include the snowfall material.");
            Assert.That(material.shader.name, Is.EqualTo("Universal Render Pipeline/Particles/Unlit"));
            Assert.That(material.shader.isSupported, Is.True);
            var particles = new ParticleSystem.Particle[snow.main.maxParticles];
            int count = snow.GetParticles(particles);
            Assert.That(count, Is.GreaterThan(0));
            Assert.That(particles.Take(count).Any(particle => particle.totalVelocity.y < 0f), Is.True);
            var followed = particles.Take(count).OrderByDescending(particle => particle.remainingLifetime).First();
            uint trackedSeed = followed.randomSeed;
            float initialHeight = followed.position.y;
            yield return new WaitForSeconds(0.1f);
            count = snow.GetParticles(particles);
            var tracked = particles.Take(count).Where(particle => particle.randomSeed == trackedSeed).ToArray();
            Assert.That(tracked.Length, Is.EqualTo(1));
            Assert.That(tracked[0].position.y, Is.LessThan(initialHeight));
            Assert.That(UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
                .Count(item => item.name == "Christmas Scenery"), Is.EqualTo(3));
            gameType.GetMethod("Replay").Invoke(game, null);
            yield return null;
            yield return null;
            var replayTheme = GameObject.Find("KittyPlayer").GetComponent("ThemeTransition");
            Assert.That((float)progress.GetValue(replayTheme), Is.Zero);
            Assert.That(RenderSettings.fogColor, Is.EqualTo(dayFog));
            Assert.That(UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
                .Any(item => item.name == "Christmas Scenery"), Is.False);
        }
        finally { Time.timeScale = 1f; }
    }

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

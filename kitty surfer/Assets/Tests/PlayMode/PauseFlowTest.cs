using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class PauseFlowTest
{
    [UnityTest]
    public IEnumerator ResumeCountsDownWhileFrozenThenRecoversForwardSpeed()
    {
        yield return SceneManager.LoadSceneAsync("KittySurfer");
        yield return null;
        var kitty = GameObject.Find("KittyPlayer");
        var body = kitty.GetComponent<Rigidbody>();
        var player = (Behaviour)kitty.GetComponent("PlayerController");
        var hud = GameObject.Find("HUD").transform;
        var pause = hud.Find("Pause Button")?.GetComponent<Button>();
        Assert.That(pause, Is.Not.Null, "The HUD needs a Pause button.");
        Assert.That(pause.gameObject.activeSelf, Is.False);
        var play = Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Single(button => Enumerable.Range(0, button.onClick.GetPersistentEventCount())
                .Any(index => button.onClick.GetPersistentMethodName(index) == "StartRun"));
        play.onClick.Invoke();
        Assert.That(Time.timeScale, Is.EqualTo(1f), "Play should start the run.");
        double movementDeadline = Time.unscaledTimeAsDouble + 2.0;
        while (body.linearVelocity.z <= 0f && Time.unscaledTimeAsDouble < movementDeadline)
            yield return null;
        Assert.That(pause.gameObject.activeInHierarchy, Is.True);
        var resume = hud.Find("Resume Button").GetComponent<Button>();
        var label = hud.Find("Pause Message/Pause Label").GetComponent<TMP_Text>();

        float pausedSpeed = body.linearVelocity.z;
        Vector3 pausedPosition = body.position;
        double pausedTime = Time.timeAsDouble;
        Assert.That(pausedSpeed, Is.GreaterThan(0f));
        pause.onClick.Invoke();
        Assert.That(resume.gameObject.activeInHierarchy, Is.True);
        Assert.That(label.text, Is.EqualTo("Paused"));
        Assert.That(player.enabled, Is.False);
        Assert.That(Time.timeScale, Is.Zero);
        yield return new WaitForSecondsRealtime(0.2f);
        Assert.That(body.position, Is.EqualTo(pausedPosition));

        double start = Time.unscaledTimeAsDouble;
        resume.onClick.Invoke();
        resume.onClick.Invoke();
        var numbers = new List<string>();
        while (Time.timeScale == 0f && Time.unscaledTimeAsDouble < start + 4.0)
        {
            Assert.That(player.enabled, Is.False);
            Assert.That(resume.gameObject.activeInHierarchy, Is.False);
            Assert.That(pause.gameObject.activeInHierarchy, Is.False);
            Assert.That(body.position, Is.EqualTo(pausedPosition));
            Assert.That(Time.timeAsDouble, Is.EqualTo(pausedTime));
            label.ForceMeshUpdate();
            string displayedCountdown = label.GetParsedText();
            if (numbers.Count == 0 || numbers[numbers.Count - 1] != displayedCountdown)
                numbers.Add(displayedCountdown);
            yield return null;
        }
        Assert.That(numbers, Is.EqualTo(new[] { "3", "2", "1" }));
        Assert.That(Time.unscaledTimeAsDouble - start, Is.InRange(2.99, 3.2));
        Assert.That(Time.timeScale, Is.EqualTo(1f));
        Assert.That(player.enabled, Is.True);
        Assert.That(label.gameObject.activeInHierarchy, Is.False);
        Assert.That(pause.gameObject.activeInHierarchy, Is.True);

        yield return new WaitForFixedUpdate();
        Assert.That(body.linearVelocity.z, Is.EqualTo(pausedSpeed * 0.75f).Within(0.04f));
        yield return new WaitForSeconds(0.9f);
        Assert.That(body.linearVelocity.z, Is.InRange(pausedSpeed * 0.77f, pausedSpeed * 0.96f));
        yield return new WaitForSeconds(1.2f);
        Assert.That(body.linearVelocity.z, Is.EqualTo(pausedSpeed).Within(0.15f));
    }

    [TearDown]
    public void RestoreTimeScale() => Time.timeScale = 1f;
}

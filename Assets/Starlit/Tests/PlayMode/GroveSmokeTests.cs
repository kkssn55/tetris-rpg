using System.Collections;
using NUnit.Framework;
using Starlit.Runtime;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Starlit.Tests
{
    public sealed class GroveSmokeTests
    {
        [UnityTest]
        public IEnumerator PlayableSceneInitializes()
        {
            yield return SceneManager.LoadSceneAsync("Assets/Starlit/Scenes/Grove.unity", LoadSceneMode.Single);
            yield return null;
            var entry = Object.FindAnyObjectByType<StarlitGame>();
            Assert.That(entry, Is.Not.Null);
            Assert.That(entry.isActiveAndEnabled, Is.True);
            Assert.That(entry.GetComponent<Camera>(), Is.EqualTo(Camera.main));
            Assert.That(entry.GetComponent<AudioSource>(), Is.Not.Null);
            Assert.That(entry.GetComponent<AudioListener>(), Is.Not.Null);
            LogAssert.NoUnexpectedReceived();
        }
    }
}

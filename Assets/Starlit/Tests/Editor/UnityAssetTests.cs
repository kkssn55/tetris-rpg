using NUnit.Framework;
using Starlit.Core;
using Starlit.View;
using UnityEditor;
using UnityEngine;

namespace Starlit.Tests
{
    public sealed class UnityAssetTests
    {
        [Test]
        public void BootSceneIsEnabledAndFirst()
        {
            var scenes = EditorBuildSettings.scenes;
            Assert.That(scenes, Is.Not.Empty);
            Assert.That(scenes[0].enabled, Is.True);
            Assert.That(scenes[0].path, Is.EqualTo("Assets/Starlit/Scenes/Grove.unity"));
            Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(scenes[0].path), Is.Not.Null);
        }

        [Test]
        public void ImportedTextureFeedsBothFieldAndBoard()
        {
            var source = Resources.Load<Texture2D>("Atlas");
            Assert.That(source, Is.Not.Null);
            Assert.That(source.isReadable, Is.True);
            Assert.That(source.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(source.format, Is.EqualTo(TextureFormat.RGBA32));
            Assert.That(source.mipmapCount, Is.EqualTo(1));
            var atlas = new Atlas(source.width, source.height, source.GetRawTextureData(),
                Resources.Load<TextAsset>("AtlasMap").text, true);
            var balance = JsonUtility.FromJson<Balance>(Resources.Load<TextAsset>("Balance").text);
            RulesSpec.VerifyBattlePixels(balance, atlas, 480);
            var ui = new Controls(new GameRun(balance, 101), 480, 101);
            var view = new GameView(ui, atlas);
            int[] first = (int[])view.Draw().Pixels.Clone();
            Assert.That(first.Length, Is.EqualTo(Viewport.Width * 480));
            for (int i = 0; i < 600 && ui.Run.State != Phase.Puzzle; i++) ui.Advance(.05);
            Assert.That(ui.Run.State, Is.EqualTo(Phase.Puzzle));
            Assert.That(view.Draw().Pixels, Is.Not.EqualTo(first));
        }
    }
}

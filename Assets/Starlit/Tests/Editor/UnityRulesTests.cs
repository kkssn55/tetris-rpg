using System.Collections.Generic;
using NUnit.Framework;
using Starlit.Core;
using UnityEngine;

namespace Starlit.Tests
{
    public sealed class UnityRulesTests
    {
        public static IEnumerable<string> Cases => RulesSpec.Cases.Keys;

        [TestCaseSource(nameof(Cases))]
        public void Check(string name)
        {
            var asset = Resources.Load<TextAsset>("Balance");
            Assert.That(asset, Is.Not.Null);
            var tuning = JsonUtility.FromJson<Balance>(asset.text);
            tuning.Validate();
            RulesSpec.Cases[name](tuning);
        }
    }
}

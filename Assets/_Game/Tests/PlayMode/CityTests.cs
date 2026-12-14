using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using Taxi;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public class CityTests
{
    [UnityTest]
    public IEnumerator BootstrapStartsDispatchAndUpgradeChangesBalance()
    {
        string dir = Path.Combine(Application.temporaryCachePath,Guid.NewGuid().ToString());
        var root = new GameObject("Test scene");
        var game = root.AddComponent<CityGame>();
        game.TestDirectory = dir;
        game.view = root.AddComponent<Camera>();
        game.view.orthographic = true;
        game.settings = ScriptableObject.CreateInstance<FleetSettings>();
        game.carPrefab = new GameObject("Car");
        game.riderPrefab = new GameObject("Rider");
        game.hud = CityHud.Create();
        try
        {
            yield return null;
            yield return new WaitForSecondsRealtime(.25f);
            Assert.IsNotNull(game.Simulation.Data.job);
            game.hud.upgradeButton.onClick.Invoke();
            Assert.AreEqual(2,game.Simulation.Data.level);
            Assert.AreEqual(1500,game.Simulation.Data.cash);
            Assert.IsTrue(File.Exists(Path.Combine(dir,"company.json")));
        }
        finally
        {
            Object.Destroy(game.carPrefab);
            Object.Destroy(game.riderPrefab);
            Object.Destroy(game.settings);
            Object.Destroy(game.hud.gameObject);
            Object.Destroy(root);
            if (Directory.Exists(dir)) Directory.Delete(dir,true);
        }
    }
}

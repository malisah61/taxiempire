using System;
using System.IO;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Taxi;

public class StorageTests
{
    string dir;
    SaveStore store;

    [SetUp]
    public void Setup()
    {
        dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        store = new SaveStore(dir, new RoadGraph());
    }

    [TearDown]
    public void Cleanup() => Directory.Delete(dir, true);

    [Test]
    public void RoundTripMidTripAndRecoverPreviousGeneration()
    {
        var sim = new Dispatch(new RoadGraph(), new Balance());
        for (int i = 0; i < 5; i++) sim.Tick();
        store.Save(sim.Data);
        var copy = store.Load();
        Assert.AreEqual(sim.Data.job.to, copy.job.to);
        Assert.AreEqual(sim.Data.progress, copy.progress);
        sim.Data.cash++;
        store.Save(sim.Data);
        File.WriteAllText(Path.Combine(dir,"company.json"), "{}");
        Assert.AreEqual(copy.cash, store.Load().cash);
        Assert.IsTrue(store.Recovered);
    }

    [Test]
    public void CorruptionWithoutBackupPreservesFile()
    {
        var file = Path.Combine(dir,"company.json");
        File.WriteAllText(file, "broken");
        Assert.Throws<InvalidDataException>(() => store.Load());
        Assert.AreEqual("broken", File.ReadAllText(file));
    }

    [Test]
    public void InvalidSettlementCannotReplaceGoodSave()
    {
        var d = new Company { cash = 1200 };
        store.Save(d);
        d.phase = Phase.DroppingOffPassenger;
        d.job = new Request { from = 1, to = 0, remaining = 1, premium = 100 };
        d.timer = 1;
        Assert.Throws<InvalidDataException>(() => store.Save(d));
        Assert.AreEqual(Phase.Idle, store.Load().phase);
    }

    [Test]
    public void ResumeFromEveryPhaseProducesIdenticalLedger()
    {
        var sim = new Dispatch(new RoadGraph(), new Balance());
        var seen = new System.Collections.Generic.HashSet<Phase>();
        for (int i = 0; i < 500; i++)
        {
            if (seen.Add(sim.Data.phase))
            {
                store.Save(sim.Data);
                var restored = new Dispatch(new RoadGraph(), new Balance(), store.Load());
                var original = new Dispatch(new RoadGraph(), new Balance(), JObject.FromObject(sim.Data).ToObject<Company>());
                for (int step = 0; step < 600; step++) { original.Tick(); restored.Tick(); }
                Assert.IsTrue(JToken.DeepEquals(JObject.FromObject(original.Data), JObject.FromObject(restored.Data)));
            }
            sim.Tick();
        }
        Assert.AreEqual(5, seen.Count);
    }

    [Test]
    public void MigrateAndProtectFutureSchema()
    {
        var json = JObject.FromObject(new Company { version = 1, cash = 123 });
        var migrated = SaveStore.Migrate(json);
        Assert.AreEqual(2, migrated.version);
        Assert.AreEqual(123, migrated.cash);
        json["version"] = 3;
        Assert.Throws<NotSupportedException>(() => SaveStore.Migrate(json));
    }

    [Test]
    public void OfflineUsesCapAndRejectsDuplicateAndRollbackAfterReload()
    {
        var b = new Balance();
        var sim = new Dispatch(new RoadGraph(), b);
        Assert.AreEqual(0, Offline.Collect(sim, b, 100));
        long payout = Offline.Collect(sim, b, 100000);
        Assert.Greater(payout, 0);
        store.Save(sim.Data);
        sim = new Dispatch(new RoadGraph(), b, store.Load());
        Assert.AreEqual(0, Offline.Collect(sim, b, 100000));
        Assert.AreEqual(0, Offline.Collect(sim, b, 20));
        Assert.AreEqual(payout, Offline.Collect(sim, b, 100000 + 8 * 3600));
        Assert.AreEqual(0, Offline.Collect(sim, b, 100001));
    }
}

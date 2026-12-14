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

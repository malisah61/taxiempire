using System;
using System.Collections.Generic;
using NUnit.Framework;
using Taxi;

public class SimulationTests
{
    [Test]
    public void RouteAvoidsClosureAndInvalidatesCache()
    {
        var graph = new RoadGraph(3, 3);
        Assert.IsTrue(graph.Connected());
        Assert.AreEqual(3, graph.Route(0, 2).Count);
        graph.Close(0, 1);
        Assert.AreEqual(5, graph.Route(0, 2).Count);
        graph.Close(0, 3);
        Assert.IsFalse(graph.Connected());
        Assert.IsEmpty(graph.Route(0, 2));
    }

    [Test]
    public void AssignNearestThenCancelExpiredPickup()
    {
        var state = new Company { nextRequest = 60 };
        state.queue.Add(new Request { from = 24, to = 0, remaining = 100, premium = 150 });
        state.queue.Add(new Request { from = 1, to = 0, remaining = 2, premium = 100 });
        var sim = new Dispatch(new RoadGraph(), new Balance(), state);
        sim.Tick();
        Assert.AreEqual(1, state.job.from);
        sim.Tick();
        Assert.AreEqual(1, state.cancelled);
        Assert.AreEqual(Phase.Idle, state.phase);
        Assert.AreEqual(0, state.cash);
    }

    [Test]
    public void ServiceVisitsEveryPhaseAndPaysExactlyOnce()
    {
        var sim = new Dispatch(new RoadGraph(), new Balance());
        var d = sim.Data;
        long before = d.cash;
        int payments = 0;
        sim.Paid += net => { payments++; Assert.AreEqual(before + net, d.cash); };
        var seen = new HashSet<Phase>();
        for (int i = 0; i < 500; i++)
        {
            seen.Add(d.phase);
            sim.Tick();
            if (payments == 1) break;
        }
        Assert.AreEqual(5, seen.Count);
        Assert.Greater(d.cash, before);
        sim.Tick();
        Assert.AreEqual(1, payments);
        Assert.AreEqual(1, d.trips);
    }

    [Test]
    public void LedgerAndMissionRejectInvalidTransactions()
    {
        var sim = new Dispatch(new RoadGraph(), new Balance());
        Assert.IsFalse(sim.Claim());
        Assert.IsTrue(sim.Upgrade());
        Assert.IsFalse(sim.Upgrade());
        Assert.AreEqual(1500, sim.Data.cash);
        sim.Data.trips = 3;
        Assert.IsTrue(sim.Claim());
        Assert.IsFalse(sim.Claim());
        Assert.AreEqual(5500, sim.Data.cash);
        Assert.AreEqual(Economy.Limit, Economy.Credit(1, long.MaxValue));
        Assert.Throws<ArgumentOutOfRangeException>(() => Economy.Credit(10, -1));
    }

    [Test]
    public void PremiumFareAndExpensesAreIntegerMinorUnits()
    {
        var b = new Balance();
        Assert.AreEqual(5280, Economy.Gross(b, 2, 4, 150, 1));
        Assert.AreEqual(675, Economy.Expenses(b, 3));
    }

    [Test]
    public void LongRunStaysOnRoadsAndDevelopsDriver()
    {
        var sim = new Dispatch(new RoadGraph(), new Balance());
        int speed = sim.Speed;
        for (int i = 0; i < 36000; i++)
        {
            int node = sim.Data.node;
            sim.Tick();
            Assert.LessOrEqual(sim.Roads.Distance(node, sim.Data.node), 1);
            Assert.IsTrue(sim.Data.Valid(sim.Roads));
        }
        Assert.Greater(sim.Speed, speed);
        Assert.Greater(sim.Data.trips, 100);
    }
}

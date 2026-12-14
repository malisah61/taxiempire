using System;
using System.Collections.Generic;

namespace Taxi
{
    public enum Phase { Idle, GoingToPickup, PickingUpPassenger, DrivingToDestination, DroppingOffPassenger }

    [Serializable]
    public class Request
    {
        public int from, to, remaining, premium;
    }

    [Serializable]
    public class Company
    {
        public int version = 2;
        public long cash, utc, earnings;
        public int level = 1, trips, node, progress, timer, emptyBlocks, paidBlocks, rideTicks;
        public int nextRequest, seed = 617, cancelled;
        public string driver = "Deniz";
        public bool english, claimed;
        public Phase phase;
        public Request job;
        public List<Request> queue = new List<Request>();

        public bool Valid(RoadGraph graph)
        {
            if (version != 2 || !graph.Contains(node) || level < 1 || level > 10 ||
                cash < 0 || cash > Economy.Limit || earnings < 0 || earnings > Economy.Limit ||
                utc < 0 || trips < 0 || progress < 0 || progress >= Dispatch.Block ||
                nextRequest < 0 || nextRequest > 600 || timer < 0 || timer > 10 ||
                emptyBlocks < 0 || emptyBlocks > graph.Count || paidBlocks < 0 || paidBlocks > graph.Count ||
                rideTicks < 0 || rideTicks > 864000 || queue == null || queue.Count > 4 ||
                !Enum.IsDefined(typeof(Phase), phase) || string.IsNullOrEmpty(driver)) return false;
            foreach (var r in queue) if (!ValidRequest(r, graph)) return false;
            if (phase == Phase.Idle) return job == null && progress == 0 && timer == 0;
            if (!ValidRequest(job, graph)) return false;
            switch (phase)
            {
                case Phase.GoingToPickup:
                    return paidBlocks == 0 && timer == 0;
                case Phase.PickingUpPassenger:
                    return paidBlocks == 0 && timer > 0 && progress == 0 && node == job.from;
                case Phase.DrivingToDestination:
                    return timer == 0 && node != job.to;
                case Phase.DroppingOffPassenger:
                    return paidBlocks > 0 && timer > 0 && progress == 0 && node == job.to;
                default: return false;
            }
        }

        static bool ValidRequest(Request r, RoadGraph graph) => r != null && graph.Contains(r.from)
            && graph.Contains(r.to) && r.to != r.from && r.premium >= 100 && r.premium <= 200
            && r.remaining > 0 && r.remaining <= 3600;
    }

    // Ten fixed ticks per second. Only this scheduler changes trip ownership.
    public sealed class Dispatch
    {
        public const int Block = 1000;
        public readonly Company Data;
        public readonly RoadGraph Roads;
        readonly Balance config;
        public int DriverRank => Math.Min(10, 1 + Data.trips / 5);
        public int Speed => config.speed + (Data.level - 1) * 6 + (DriverRank - 1) * 2;
        public long Price => (long)config.upgradeCost * Data.level;
        public event Action<long> Paid;

        public Dispatch(RoadGraph roads, Balance balance, Company saved = null)
        {
            if (!balance.Valid() || roads.Count < 2 || !roads.Connected()) throw new ArgumentException();
            Roads = roads;
            config = balance;
            Data = saved ?? new Company { cash = balance.startingCash, node = roads.Count / 2 };
            if (!Data.Valid(roads)) throw new ArgumentException("Invalid company");
        }

        public bool Upgrade()
        {
            if (Data.level >= 10 || Data.cash < Price) return false;
            Data.cash -= Price;
            Data.level++;
            return true;
        }

        public bool Claim()
        {
            if (Data.claimed || Data.trips < 3) return false;
            Data.claimed = true;
            Data.cash = Economy.Credit(Data.cash, config.firstMission);
            return true;
        }

        int RandomIndex(int count)
        {
            Data.seed = unchecked(Data.seed * 1664525 + 1013904223);
            return (int)(((uint)Data.seed >> 8) % count);
        }

        void Demand()
        {
            var queue = Data.queue;
            for (int i = queue.Count - 1; i >= 0; i--)
                if (--queue[i].remaining <= 0)
                {
                    queue.RemoveAt(i);
                    Data.cancelled++;
                }
            if (Data.nextRequest > 0) Data.nextRequest--;
            if (Data.nextRequest != 0 || queue.Count >= 4) return;
            int from = RandomIndex(Roads.Count);
            queue.Add(new Request {
                from = from, to = (from + 1 + RandomIndex(Roads.Count - 1)) % Roads.Count,
                remaining = config.tolerance, premium = RandomIndex(4) == 0 ? 150 : 100
            });
            Data.nextRequest = config.requestInterval;
        }

        void Assign()
        {
            var d = Data;
            int best = int.MaxValue;
            foreach (var request in d.queue)
            {
                int length = Roads.Route(d.node, request.from).Count;
                if (length == 0 || length >= best || Roads.Route(request.from, request.to).Count == 0) continue;
                best = length;
                d.job = request;
            }
            if (d.job == null) return;
            d.queue.Remove(d.job);
            d.emptyBlocks = d.paidBlocks = d.rideTicks = 0;
            d.phase = Phase.GoingToPickup;
        }

        public int NextNode
        {
            get
            {
                var d = Data;
                if (d.phase != Phase.GoingToPickup && d.phase != Phase.DrivingToDestination) return d.node;
                var path = Roads.Route(d.node, d.phase == Phase.GoingToPickup ? d.job.from : d.job.to);
                return path.Count > 1 ? path[1] : d.node;
            }
        }

        void Move(bool occupied)
        {
            var d = Data;
            int target = occupied ? d.job.to : d.job.from;
            if (occupied) d.rideTicks++;
            if (d.node != target)
            {
                int next = NextNode;
                if (next == d.node) { Cancel(); return; }
                d.progress += Speed;
                if (d.progress < Block) return;
                d.progress -= Block;
                d.node = next;
                if (occupied) d.paidBlocks++; else d.emptyBlocks++;
            }
            if (d.node != target) return;
            d.progress = 0;
            d.timer = 10;
            d.phase = occupied ? Phase.DroppingOffPassenger : Phase.PickingUpPassenger;
        }

        void Cancel()
        {
            Data.cancelled++;
            Data.job = null;
            Data.progress = 0;
            Data.phase = Phase.Idle;
        }

        void Settle()
        {
            var d = Data;
            long gross = Economy.Gross(config, d.paidBlocks, d.rideTicks / 10, d.job.premium, d.level);
            long net = gross - Economy.Expenses(config, d.paidBlocks + d.emptyBlocks);
            d.cash = net < 0 ? Math.Max(0, d.cash + net) : Economy.Credit(d.cash, net);
            d.earnings = Economy.Credit(d.earnings, gross);
            if (d.trips < int.MaxValue) d.trips++;
            d.job = null;
            d.phase = Phase.Idle;
            Paid?.Invoke(net);
        }

        public void Tick()
        {
            Demand();
            switch (Data.phase)
            {
                case Phase.Idle: Assign(); break;
                case Phase.GoingToPickup:
                    if (--Data.job.remaining <= 0) Cancel(); else Move(false);
                    break;
                case Phase.PickingUpPassenger:
                    if (--Data.timer <= 0) Data.phase = Phase.DrivingToDestination;
                    break;
                case Phase.DrivingToDestination: Move(true); break;
                case Phase.DroppingOffPassenger:
                    if (--Data.timer <= 0) Settle();
                    break;
            }
        }
    }
}

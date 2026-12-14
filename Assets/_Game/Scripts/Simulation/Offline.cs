using System;

namespace Taxi
{
    public static class Offline
    {
        // Advance the high-water mark even when demand yields no complete rides.
        public static long Collect(Dispatch sim, Balance b, long now)
        {
            var d = sim.Data;
            if (now <= d.utc) return 0;
            long elapsed = d.utc == 0 ? 0 : Math.Min(now - d.utc, 3600L * b.offlineHours);
            d.utc = now;
            const int paid = 3, empty = 2;
            int rideSeconds = paid * Dispatch.Block / (10 * sim.Speed);
            int cycle = 2 + (paid + empty) * Dispatch.Block / (10 * sim.Speed);
            long trips = elapsed / Math.Max(cycle, (b.requestInterval + 9) / 10);
            long net = Economy.Gross(b, paid, rideSeconds, 112, d.level)
                - Economy.Expenses(b, paid + empty);
            long before = d.cash;
            d.cash = Economy.Credit(before, trips * Math.Max(0, net) / 4);
            return d.cash - before;
        }
    }
}

using System;

namespace Taxi
{
    [Serializable]
    public class Balance
    {
        public int baseFare = 1800, perBlock = 800, perSecond = 30;
        public int fuelPerBlock = 85, salary = 300, garage = 120;
        public int upgradeCost = 5000, startingCash = 6500, speed = 50;
        public int tolerance = 300, requestInterval = 70;
        public int offlineHours = 8, firstMission = 4000;

        public bool Valid()
        {
            foreach (int n in new[]{baseFare, perBlock, perSecond, fuelPerBlock, salary,
                garage, upgradeCost, startingCash, firstMission})
                if (n < 0 || n > 1000000) return false;
            return speed >= 20 && speed <= 150 && requestInterval >= 10 && requestInterval <= 600
                && tolerance >= 10 && tolerance <= 3600 && offlineHours >= 0 && offlineHours <= 24;
        }
    }

    public static class Economy
    {
        public const long Limit = 999999999999L;
        public static long Credit(long cash, long amount)
        {
            if (cash < 0 || cash > Limit || amount < 0) throw new ArgumentOutOfRangeException();
            return cash + Math.Min(amount, Limit - cash);
        }

        public static long Gross(Balance b, int blocks, int seconds, int premiumPercent, int level)
        {
            if (blocks < 1 || blocks > 4096 || seconds < 0 || seconds > 86400 ||
                premiumPercent < 100 || premiumPercent > 200 || level < 1 || level > 10)
                throw new ArgumentOutOfRangeException();
            return (b.baseFare + (long)blocks * b.perBlock + (long)seconds * b.perSecond)
                * premiumPercent * (100 + 5 * (level - 1)) / 10000;
        }

        public static long Expenses(Balance b, int totalBlocks) =>
            b.salary + b.garage + (long)b.fuelPerBlock * totalBlocks;
    }
}

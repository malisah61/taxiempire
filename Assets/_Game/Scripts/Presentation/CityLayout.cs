using UnityEngine;

namespace Taxi
{
    public static class CityLayout
    {
        public const float Spacing = 12;
        public static Vector3 Position(RoadGraph g, int n) =>
            new Vector3(g.X(n) - (g.Width - 1) * .5f, 0, g.Z(n) - (g.Height - 1) * .5f) * Spacing;
    }
}

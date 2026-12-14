using System;
using System.Collections.Generic;

namespace Taxi
{
    public sealed class RoadGraph
    {
        public readonly int Width, Height;
        public int Count => Width * Height;
        readonly List<int>[] links;
        readonly Dictionary<int, int[]> cache = new Dictionary<int, int[]>();
        public int X(int node) => node % Width;
        public int Z(int node) => node / Width;
        public bool Contains(int node) => node >= 0 && node < Count;
        public IReadOnlyList<int> Neighbors(int node) => links[node];

        public RoadGraph(int width = 5, int height = 5)
        {
            if (width < 1 || height < 1 || (long)width * height > 4096)
                throw new ArgumentOutOfRangeException();
            Width = width;
            Height = height;
            links = new List<int>[Count];
            for (int i = 0; i < Count; i++)
            {
                links[i] = new List<int>(4);
                if (X(i) > 0) Connect(i - 1, i);
                if (Z(i) > 0) Connect(i - Width, i);
            }
        }

        void Connect(int a, int b)
        {
            links[a].Add(b);
            links[b].Add(a);
        }

        public void Close(int a, int b)
        {
            links[a].Remove(b);
            links[b].Remove(a);
            cache.Clear();
        }

        public int Distance(int a, int b) => Math.Abs(X(a) - X(b)) + Math.Abs(Z(a) - Z(b));

        // Unit-length bidirectional roads. Manhattan distance is an admissible heuristic.
        public IReadOnlyList<int> Route(int start, int goal)
        {
            if (!Contains(start) || !Contains(goal)) return Array.Empty<int>();
            int key = start * Count + goal;
            if (cache.TryGetValue(key, out var path)) return path;
            var cost = new int[Count];
            var previous = new int[Count];
            for (int i = 0; i < Count; i++) cost[i] = int.MaxValue;
            cost[start] = 0;
            var open = new List<int>{start};
            while (open.Count > 0)
            {
                int best = 0;
                for (int i = 1; i < open.Count; i++)
                    if (cost[open[i]] + Distance(open[i], goal) < cost[open[best]] + Distance(open[best], goal))
                        best = i;
                int node = open[best];
                open.RemoveAt(best);
                if (node == goal)
                {
                    path = new int[cost[node] + 1];
                    for (int i = path.Length - 1; i >= 0; i--)
                    {
                        path[i] = node;
                        node = previous[node];
                    }
                    if (cache.Count >= 2048) cache.Clear();
                    return cache[key] = path;
                }
                foreach (int next in links[node])
                {
                    if (cost[next] <= cost[node] + 1) continue;
                    cost[next] = cost[node] + 1;
                    previous[next] = node;
                    if (!open.Contains(next)) open.Add(next);
                }
            }
            return Array.Empty<int>();
        }

        public bool Connected()
        {
            for (int i = 1; i < Count; i++)
                if (Route(0, i).Count == 0) return false;
            return true;
        }
    }
}

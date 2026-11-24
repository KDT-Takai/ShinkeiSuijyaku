using System.Collections.Generic;

namespace MemoryMatch.Core
{
    /// <summary>Places for the result panel: higher score first, ties share a place (100,100,50 → 1,1,3).</summary>
    public static class Ranking
    {
        public static int[] Places(IReadOnlyList<int> scores)
        {
            var places = new int[scores.Count];
            for (int i = 0; i < scores.Count; i++)
            {
                int better = 0;
                for (int j = 0; j < scores.Count; j++)
                {
                    if (scores[j] > scores[i]) better++;
                }
                places[i] = better + 1;
            }
            return places;
        }

        /// <summary>Player indices, best first; ties keep player order.</summary>
        public static int[] Order(IReadOnlyList<int> scores)
        {
            var order = new List<int>();
            for (int i = 0; i < scores.Count; i++) order.Add(i);
            order.Sort((a, b) => scores[a] != scores[b] ? scores[b].CompareTo(scores[a]) : a.CompareTo(b));
            return order.ToArray();
        }
    }
}

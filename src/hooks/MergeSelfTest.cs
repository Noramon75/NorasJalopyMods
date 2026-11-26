using System;
using System.Collections.Generic;

namespace JalopyMod
{
    // Exercises the constructs the merger must copy (game fields, static state, exception
    // handlers, generics over framework types, arrays, loops, switch). Merged only by the tests.
    public static class MergeSelfTest
    {
        static int calls;
        static readonly string[] Words = new string[] { "zero", "one", "two" };

        public static string Describe(EnvironmentDoors door, int n)
        {
            calls++;
            List<int> squares = new List<int>();
            for (int i = 0; i < n; i++) { squares.Add(i * i); }
            string word;
            switch (n)
            {
                case 0: word = Words[0]; break;
                case 1: word = Words[1]; break;
                case 2: word = Words[2]; break;
                default: word = "many"; break;
            }
            string state;
            try
            {
                state = door.isLocked ? "locked" : "open";
            }
            catch (NullReferenceException)
            {
                state = "none";
            }
            return word + "/" + squares.Count + "/" + Sum(squares) + "/" + state + "/" + calls;
        }

        static int Sum(List<int> values)
        {
            int total = 0;
            foreach (int v in values) { total += v; }
            return total;
        }
    }
}

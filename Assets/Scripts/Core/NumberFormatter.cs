using System;

namespace CanalKeeper
{
    public static class NumberFormatter
    {
        private static readonly string[] Suffixes = { "", "K", "M", "B", "T", "aa", "bb", "cc" };

        public static string Format(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) return "0";
            if (value < 0) return "-" + Format(-value);
            if (value < 1000.0)
                return Math.Floor(value).ToString("0");

            int suffixIndex = 0;
            while (value >= 1000.0 && suffixIndex < Suffixes.Length - 1)
            {
                value /= 1000.0;
                suffixIndex++;
            }

            return value.ToString("0.##") + Suffixes[suffixIndex];
        }
    }
}

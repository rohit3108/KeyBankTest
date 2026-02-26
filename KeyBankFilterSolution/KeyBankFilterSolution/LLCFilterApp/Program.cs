using System;
using System.Collections.Generic;
using System.Linq;

namespace KeyBankFilterTestApp
{
    public static class TestFilter
    {
        public static List<string> FilterNames(List<string> names)
        {
            return names
                .Where(n =>
                    n.EndsWith("LLC", StringComparison.OrdinalIgnoreCase)
                    && n.Length >= 7)
                .ToList();
        }
    }

    class Program
    {
        static void Main(string[] args)
        {
            List<string> names = new List<string>
            {
                "Key Bank LLC",
                "Apple llc",
                "Sompo LLC",
                "Interview LLC",
                "Test LLB",
                "Rohit ABC"
            };

            var result = TestFilter.FilterNames(names);

            result.ForEach(Console.WriteLine);
        }
    }
}

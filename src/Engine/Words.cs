using System.Collections.Generic;
using System.Linq;

namespace HollowGuide
{
    /// <summary>Small helpers for the sentences on the panel.</summary>
    public static class Words
    {
        /// <summary>For a step's text in the middle of a sentence.</summary>
        public static string LowerFirst(string text)
        {
            return text.Substring(0, 1).ToLowerInvariant() + text.Substring(1);
        }

        /// <summary>"a, b and c".</summary>
        public static string List(List<string> items)
        {
            if (items.Count < 2)
                return items.FirstOrDefault();
            return string.Join(", ", items.Take(items.Count - 1).ToArray()) + " and " + items[items.Count - 1];
        }
    }
}

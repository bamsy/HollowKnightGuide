using System.Collections.Generic;
using System.Linq;

namespace HollowGuide.Sim
{
    /// <summary>A guide and a save to ask questions about.</summary>
    class Situation
    {
        public static readonly HashSet<string> None = new HashSet<string>();

        public readonly Guide Guide = Program.LoadGuide();
        public readonly FakeSave Save;

        public Situation(params string[] fields)
        {
            Save = new FakeSave(fields);
        }

        public Step Step(string id)
        {
            return Guide.Steps.First(x => x.Id == id);
        }

        /// <summary>The way to a step from an entrance such as "Town[left1]".</summary>
        public Leg Route(string id, string from, bool lenient = true)
        {
            return Route(id, Place.AtNode(from), lenient);
        }

        public Leg Route(string id, Place from, bool lenient = true)
        {
            return Guide.Route(Step(id), Guide.Search(Save, from, lenient), from.Scene, Save);
        }

        public Leg Next(
            string from,
            HashSet<string> skipped = null,
            HashSet<string> marked = null,
            string current = null
        )
        {
            return Guide.Next(Save, Place.AtNode(from), skipped ?? None, marked ?? None, current);
        }

        /// <summary>The names of every step but this one, to skip or mark them.</summary>
        public HashSet<string> AllBut(string id)
        {
            return new HashSet<string>(Guide.Steps.Select(x => x.Id).Where(x => x != id));
        }

        /// <summary>What a stop is called in the output.</summary>
        public static string Name(StopKind stop)
        {
            switch (stop)
            {
                case StopKind.SellRelics:
                    return "sell";
                case StopKind.EarnGeo:
                    return "earn";
                case StopKind.Lifeblood:
                    return "blue";
                default:
                    return stop.ToString().ToLowerInvariant();
            }
        }
    }
}

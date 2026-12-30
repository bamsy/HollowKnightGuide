using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace HollowGuide
{
    /// <summary>One entry of the route: something to collect, beat, buy or visit.</summary>
    public class Step
    {
        public string Id;
        public string Chapter;
        public string Text;
        public string Hint;

        /// <summary>The room it is in, and where in that room (x, y). The position can be null.</summary>
        public string Scene;
        public float[] Position;

        /// <summary>The ways to get there. Any one of them will do.</summary>
        public List<Approach> Approaches = new List<Approach>();

        // Conditions, see Guide.IsMet. A null condition is always met.
        public JArray Done;
        public JArray When;

        /// <summary>Met while somebody keeps something of the player's until this step is paid for (Divine).</summary>
        public JArray Held;

        /// <summary>Geo it costs. Kept apart from <see cref="When"/>, because a purchase can be earned.</summary>
        public int Price;

        /// <summary>One of the main steps in tools/route/milestones.py, as opposed to an item placed between them.</summary>
        public bool Milestone;

        /// <summary>A main step that the story does not wait for.</summary>
        public bool Side;

        /// <summary>When this step does nothing for 112%. Null if it always counts.</summary>
        public JArray OptionalIf;

        /// <summary>Masks, notches, nail upgrades and the like: worth a longer detour.</summary>
        public bool Gear;
        public bool Boss;

        /// <summary>Hands over something later steps need (dash, keys, ...).</summary>
        public bool Unlock;

        /// <summary>A conditional step that opens up other parts of the map.</summary>
        public bool OpensMap;

        /// <summary>
        /// How to do this step while <see cref="AlternativeIf"/> is met, for example once Cornifer has left.
        /// </summary>
        public Step Alternative;
        public JArray AlternativeIf;

        /// <summary>True while the alternative is swapped in.</summary>
        public bool UsesAlternative;

        public bool HasConditions
        {
            get { return When != null || Price > 0; }
        }

        public bool IsBench
        {
            get { return Id.StartsWith("Bench-"); }
        }

        /// <summary>A step of the story itself, with nothing to wait for.</summary>
        public bool IsStoryBeat
        {
            get { return Milestone && !Side && !HasConditions; }
        }

        public bool IsNailUpgrade
        {
            get { return Done != null && (string)Done[0] == "pd" && (string)Done[1] == "nailSmithUpgrades"; }
        }

        /// <summary>Exchanges the usual way of doing this step with the alternative one.</summary>
        public void SwapAlternative()
        {
            var usual = new Step
            {
                Text = Text,
                Hint = Hint,
                Scene = Scene,
                Position = Position,
                When = When,
                Price = Price,
                Approaches = Approaches,
            };
            Text = Alternative.Text;
            Hint = Alternative.Hint;
            Scene = Alternative.Scene;
            Position = Alternative.Position;
            When = Alternative.When;
            Price = Alternative.Price;
            Approaches = Alternative.Approaches;
            Alternative = usual;
            UsesAlternative = !UsesAlternative;
        }
    }

    /// <summary>
    /// One way to reach a step: the node to walk to, and what the player needs to get from there to the goal.
    /// </summary>
    public class Approach
    {
        public int[] Nodes;
        public string[] Needs;
    }

    /// <summary>A floor, wall or gate that is in the way until the player does something about it.</summary>
    public class Obstacle
    {
        public string Scene;
        public string Text;
        public float[] Position;
        public JArray Done;
    }
}

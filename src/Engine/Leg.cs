using System.Collections.Generic;

namespace HollowGuide
{
    /// <summary>Why the player should go somewhere else before the step itself.</summary>
    public enum StopKind
    {
        None,
        Bench,
        SellRelics,
        EarnGeo,
        Lifeblood,
    }

    /// <summary>A step together with the way there.</summary>
    public class Leg
    {
        public Step Step;

        /// <summary>The nodes on the way, start to finish. Empty when the way is not known yet.</summary>
        public List<string> Path = new List<string>();

        /// <summary>Roughly the seconds it takes to walk there.</summary>
        public float Cost;
        public int Rooms;

        /// <summary>The node in the current room to walk to, or null when the goal is in this room.</summary>
        public string ExitNode;

        /// <summary>Where that exit leads.</summary>
        public string NextNode;

        /// <summary>The player skipped this step, but the way on depends on it.</summary>
        public bool Needed;

        /// <summary>
        /// Where to go first, and why. The path leads there, while <see cref="Step"/> stays the real goal.
        /// </summary>
        public Step StopAt;
        public StopKind Stop;
        public string StopText;

        /// <summary>The cost including such a stop, or 0 without one.</summary>
        public float CostWithStop;

        public float FullCost
        {
            get { return CostWithStop > 0 ? CostWithStop : Cost; }
        }

        /// <summary>Where the path ends: the stop if there is one, else the step.</summary>
        public Step Destination
        {
            get { return StopAt ?? Step; }
        }

        public string LastNode
        {
            get { return Path[Path.Count - 1]; }
        }

        /// <summary>"right" or "left" when this room cannot be crossed without Crystal Heart.</summary>
        public string CrystalHeart;

        /// <summary>What has to be broken or opened in this room, in order.</summary>
        public List<Obstacle> Obstacles = new List<Obstacle>();

        /// <summary>The enemy that has to be beaten in this room before the item or the exit.</summary>
        public string Fight;

        /// <summary>Everything on the whole way that has to be beaten first.</summary>
        public HashSet<string> Foes = new HashSet<string>();

        /// <summary>Turns a leg to a stop into a leg for the step the stop is made for.</summary>
        public Leg AsStopFor(Leg goal, StopKind kind)
        {
            StopAt = Step;
            Stop = kind;
            Step = goal.Step;
            Needed = goal.Needed;
            return this;
        }
    }

    /// <summary>
    /// Where somebody is: the room, the entrance they came in by and their position. The last two can be null.
    /// </summary>
    public class Place
    {
        public readonly string Scene;
        public readonly string Gate;
        public readonly float[] Position;

        public Place(string scene, string gate, float[] position = null)
        {
            Scene = scene;
            Gate = gate;
            Position = position;
        }

        public static Place AtNode(string node, float[] position = null)
        {
            return new Place(Guide.SceneOf(node), Guide.GateOf(node), position);
        }

        /// <summary>Where the player is after walking this leg.</summary>
        public static Place EndOf(Leg leg)
        {
            return AtNode(leg.LastNode, leg.Step.Position);
        }
    }
}

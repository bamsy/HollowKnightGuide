namespace HollowGuide
{
    /// <summary>
    /// Everything the engine needs to know about the player's progress. The game implements it in <c>LiveSave</c>,
    /// the tests with a fake save. Nothing in this folder uses Unity, so all of it runs outside the game.
    /// </summary>
    public interface ISave
    {
        /// <summary>A field of the game's PlayerData. Booleans are 0 or 1, unknown fields 0.</summary>
        int Value(string field);

        /// <summary>
        /// Whether a list in PlayerData names this scene. Two lists are our own: "@benches" (benches the player has
        /// sat on) and "@respawn" (the bench they come back at).
        /// </summary>
        bool ListHas(string field, string scene);

        /// <summary>
        /// Whether an object the game remembers per room (lever, wall, chest, enemy) is used up or beaten.
        /// </summary>
        bool SceneFlag(string scene, string id);

        /// <summary>What the optional map mod knows about an item location, or null without that mod.</summary>
        bool? Tracked(string location);

        /// <summary>A field of one of the five pantheon doors in Godhome, such as "completed".</summary>
        bool PantheonDoor(int number, string field);

        /// <summary>
        /// Whether every statue in the Hall of Gods is beaten: tier 1 Attuned, 2 Ascended, 3 Radiant.
        /// </summary>
        bool StatuesBeaten(int tier);
    }

    public static class SaveExtensions
    {
        static readonly int[] RelicPrices = { 200, 450, 800, 1200 }; // Journal, Seal, Idol, Arcane Egg

        public static bool Has(this ISave save, string field)
        {
            return save.Value(field) > 0;
        }

        public static int Geo(this ISave save)
        {
            return save.Value("geo");
        }

        /// <summary>Geo in hand plus what Lemm pays for the relics in the bag.</summary>
        public static int GeoWithRelics(this ISave save)
        {
            int total = save.Geo();
            for (int i = 0; i < RelicPrices.Length; i++)
                total += RelicPrices[i] * save.Value("trinket" + (i + 1));
            return total;
        }

        /// <summary>The Delicate Flower is in hand and whole. A hit or a stag ride would break it.</summary>
        public static bool CarriesFlower(this ISave save)
        {
            return save.Has("hasXunFlower") && !save.Has("xunFlowerBroken");
        }

        /// <summary>Whether the player comes back at the bench in this room after dying.</summary>
        public static bool RestedAt(this ISave save, string scene)
        {
            return save.ListHas("@respawn", scene);
        }
    }
}

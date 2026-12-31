using System;
using System.Collections.Generic;

namespace HollowGuide
{
    /// <summary>
    /// The walkable map of one room, and the way from anywhere in it to one spot. tools/route/add_room_maps.py makes
    /// the maps. Like the rest of this folder it knows nothing about Unity: the game tells it what is shut through a
    /// callback.
    /// </summary>
    public class RoomMap
    {
        public struct Point
        {
            public float X;
            public float Y;

            public Point(float x, float y)
            {
                X = x;
                Y = y;
            }

            public float DistanceTo(Point other)
            {
                float dx = other.X - X,
                    dy = other.Y - Y;
                return (float)Math.Sqrt(dx * dx + dy * dy);
            }
        }

        // What each tile's byte says. The first two are about passing to the next tile: to the right, and up.
        const int Right = 1;
        const int Spikes = 4;
        const int Acid = 8;

        enum Passage
        {
            Blocked,
            Free,

            /// <summary>Shut, but the player can open it from this side.</summary>
            Shut,

            /// <summary>Shut, and it does not open from this side.</summary>
            WrongSide,
        }

        // Extra cost of a step, in tiles.
        const float ThroughShut = 150f;
        const float ThroughWrongSide = 100000f; // more than any way round, so only when there is none
        const float ThroughHazard = 8f;
        const float ClimbWithoutClaw = 3f;
        const float AlongWall = 0.15f;
        const float Diagonal = 1.414f;
        const float Unknown = 1e9f;

        public readonly int Width;
        public readonly int Height;
        readonly byte[] _tiles; // row by row from the bottom

        /// <summary>The gates, and the walls and floors that break.</summary>
        public readonly List<Opening> Openings;

        /// <summary>
        /// What can shut each passage. Passages are numbered tile * 2, plus 1 for the one upwards.
        /// </summary>
        readonly Dictionary<int, List<Opening>> _openingsAt = new Dictionary<int, List<Opening>>();

        // The way to the current goal: how far each tile is from it.
        float[] _distance;
        int _goal = -1;
        Point _spot;
        Moves _moves = Moves.All;

        /// <param name="width">Tiles from left to right.</param>
        /// <param name="height">Tiles from bottom to top.</param>
        /// <param name="runs">The tiles as base64: pairs of a value and how many tiles in a row have it.</param>
        /// <param name="openings">What can be shut in this room.</param>
        public RoomMap(int width, int height, string runs, List<Opening> openings)
        {
            Width = width;
            Height = height;
            _tiles = new byte[width * height];
            var bytes = Convert.FromBase64String(runs);
            int next = 0;
            for (int i = 0; i + 1 < bytes.Length; i += 2)
            for (int k = 0; k < bytes[i + 1]; k++)
                _tiles[next++] = bytes[i];

            Openings = openings;
            foreach (var opening in openings)
            foreach (int passage in opening.Passages)
            {
                List<Opening> there;
                if (!_openingsAt.TryGetValue(passage, out there))
                    there = _openingsAt[passage] = new List<Opening>();
                there.Add(opening);
            }
        }

        /// <summary>Looks which gates and breakable walls are still in the way. True when something changed.</summary>
        /// <param name="isBlocked">Whether something solid is on the line between two points (x1, y1, x2, y2).</param>
        public bool UpdateOpenings(Func<float, float, float, float, bool> isBlocked)
        {
            bool changed = false;
            foreach (var opening in Openings)
            {
                var probe = opening.Probe;
                bool shut = isBlocked(probe[0], probe[1], probe[2], probe[3]);
                changed |= shut != opening.IsShut;
                opening.IsShut = shut;
            }
            if (changed)
                _goal = -1; // work the way out again
            return changed;
        }

        /// <summary>
        /// Works out the way to a spot from everywhere in the room. False when the spot is not in the open part of it.
        /// </summary>
        public bool SetGoal(float x, float y, Moves moves)
        {
            bool same = _spot.X == x && _spot.Y == y && _moves.Equals(moves);
            if (_goal >= 0 && same)
                return true;
            _spot = new Point(x, y);
            _moves = moves;
            _goal = NearestTile(x, y, 6, tile => IsOpen(tile % Width, tile / Width));
            if (_goal < 0)
                return false;

            _distance = new float[_tiles.Length];
            for (int i = 0; i < _distance.Length; i++)
                _distance[i] = Unknown;
            _distance[_goal] = 0;
            var queue = new MinHeap();
            queue.Push(0, _goal);
            while (queue.Count > 0)
            {
                var nearest = queue.Pop();
                int tile = nearest.Value;
                if (nearest.Key > _distance[tile])
                    continue;
                // The search runs backwards: the player walks from the neighbour to this tile.
                foreach (var step in StepsAt(tile, true))
                {
                    float cost = step.Length + Hazard(tile);
                    if (step.Dy < 0 && !_moves.Climb)
                        cost += ClimbWithoutClaw;
                    if (IsTight(step.To % Width, step.To / Width))
                        cost += AlongWall;
                    if (nearest.Key + cost >= _distance[step.To])
                        continue;
                    _distance[step.To] = nearest.Key + cost;
                    queue.Push(_distance[step.To], step.To);
                }
            }
            return true;
        }

        /// <summary>
        /// The turning points from here to the goal, the goal itself last. Null when there is no way or this place is
        /// not on the map.
        /// </summary>
        public List<Point> PathFrom(float x, float y)
        {
            if (_goal < 0 || _distance == null)
                return null;
            int tile = StartTile(x, y);
            if (tile < 0)
                return null;
            var tiles = new List<int> { tile };
            while (tile != _goal && tiles.Count < _tiles.Length)
            {
                tile = NextTile(tile);
                if (tile < 0)
                    return null;
                tiles.Add(tile);
            }
            return KeepTurns(tiles, new Point(x, y));
        }

        /// <summary>
        /// Whether every way from here to the goal leads through something that cannot be opened from this side.
        /// </summary>
        public bool IsShutOff(float x, float y)
        {
            int tile = _goal < 0 ? -1 : StartTile(x, y);
            return tile >= 0 && _distance[tile] >= ThroughWrongSide;
        }

        int StartTile(float x, float y)
        {
            return NearestTile(x, y, 3, tile => _distance[tile] < Unknown / 10);
        }

        public static float Length(List<Point> path)
        {
            float length = 0;
            for (int i = 1; i < path.Count; i++)
                length += path[i].DistanceTo(path[i - 1]);
            return length;
        }

        // ---------- following the way ----------
        int NextTile(int tile)
        {
            int best = -1;
            float least = Unknown;
            foreach (var step in StepsAt(tile, false))
            {
                float cost = _distance[step.To] + step.Length + Hazard(step.To);
                if (step.Dy > 0 && !_moves.Climb)
                    cost += ClimbWithoutClaw;
                if (_distance[step.To] < _distance[tile] && cost < least)
                {
                    least = cost;
                    best = step.To;
                }
            }
            return best;
        }

        /// <summary>
        /// Keeps only the turns: from each point it goes on to the last tile that is in a straight line.
        /// </summary>
        List<Point> KeepTurns(List<int> tiles, Point start)
        {
            var path = new List<Point> { start };
            int at = 0;
            while (at < tiles.Count - 1)
            {
                int furthest = at + 1;
                for (int i = at + 2; i < tiles.Count && i <= at + 200; i++)
                {
                    if (InStraightLine(tiles[at], tiles[i]))
                        furthest = i;
                    else if (i > furthest + 25)
                        break;
                }
                at = furthest;
                path.Add(Center(tiles[at]));
            }
            if (path.Count > 1)
                path[path.Count - 1] = _spot;
            else
                path.Add(_spot);
            return path;
        }

        /// <summary>Whether a straight line between two tiles touches no wall, nothing shut and no hazard.</summary>
        bool InStraightLine(int from, int to)
        {
            // Bresenham's line algorithm
            int x = from % Width,
                y = from / Width,
                endX = to % Width,
                endY = to / Width;
            int dx = Math.Abs(endX - x),
                dy = Math.Abs(endY - y);
            int error = dx - dy;
            while (x != endX || y != endY)
            {
                int stepX = 0,
                    stepY = 0,
                    twice = 2 * error;
                if (twice > -dy)
                {
                    error -= dy;
                    stepX = Math.Sign(endX - x);
                }
                if (twice < dx)
                {
                    error += dx;
                    stepY = Math.Sign(endY - y);
                }
                if (PassageTo(x, y, stepX, stepY) != Passage.Free)
                    return false;
                x += stepX;
                y += stepY;
                bool atEnd = x == endX && y == endY;
                if (!atEnd && Hazard(y * Width + x) > 0)
                    return false;
            }
            return true;
        }

        // ---------- tiles ----------
        struct TileStep
        {
            public int To;
            public int Dy;
            public float Length;
        }

        /// <summary>The steps from a tile to its neighbours, or the other way round when arriving.</summary>
        IEnumerable<TileStep> StepsAt(int tile, bool arriving)
        {
            int x = tile % Width,
                y = tile / Width;
            for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
            {
                if (dx == 0 && dy == 0)
                    continue;
                var passage = arriving ? PassageTo(x + dx, y + dy, -dx, -dy) : PassageTo(x, y, dx, dy);
                if (passage == Passage.Blocked)
                    continue;
                float length = dx != 0 && dy != 0 ? Diagonal : 1f;
                if (passage == Passage.Shut)
                    length += ThroughShut;
                else if (passage == Passage.WrongSide)
                    length += ThroughWrongSide;
                yield return new TileStep
                {
                    To = (y + dy) * Width + x + dx,
                    Dy = dy,
                    Length = length,
                };
            }
        }

        Passage PassageTo(int x, int y, int dx, int dy)
        {
            if (dx == 0 || dy == 0)
                return PassageStraight(x, y, dx, dy);
            // A diagonal step: both ways round the corner have to be free.
            bool free =
                PassageStraight(x, y, dx, 0) == Passage.Free
                && PassageStraight(x + dx, y, 0, dy) == Passage.Free
                && PassageStraight(x, y, 0, dy) == Passage.Free
                && PassageStraight(x, y + dy, dx, 0) == Passage.Free;
            return free ? Passage.Free : Passage.Blocked;
        }

        Passage PassageStraight(int x, int y, int dx, int dy)
        {
            int toX = x + dx,
                toY = y + dy;
            if (Math.Min(x, toX) < 0 || Math.Min(y, toY) < 0 || Math.Max(x, toX) >= Width || Math.Max(y, toY) >= Height)
                return Passage.Blocked;
            int up = dy != 0 ? 1 : 0;
            int tile = Math.Min(y, toY) * Width + Math.Min(x, toX); // the lower left one of the two knows
            if ((_tiles[tile] & (Right << up)) == 0)
                return Passage.Blocked;
            List<Opening> openings;
            if (!_openingsAt.TryGetValue(tile * 2 + up, out openings))
                return Passage.Free;
            var passage = Passage.Free;
            foreach (var opening in openings)
                if (opening.IsShut && !_moves.CanOpen(opening, dx, dy))
                    return Passage.WrongSide;
                else if (opening.IsShut)
                    passage = Passage.Shut;
            return passage;
        }

        /// <summary>Whether any side of this tile leads anywhere.</summary>
        bool IsOpen(int x, int y)
        {
            return PassageStraight(x, y, 1, 0) != Passage.Blocked
                || PassageStraight(x, y, -1, 0) != Passage.Blocked
                || PassageStraight(x, y, 0, 1) != Passage.Blocked
                || PassageStraight(x, y, 0, -1) != Passage.Blocked;
        }

        /// <summary>Right next to a wall or under a ceiling.</summary>
        bool IsTight(int x, int y)
        {
            return PassageStraight(x, y, 1, 0) != Passage.Free
                || PassageStraight(x, y, -1, 0) != Passage.Free
                || PassageStraight(x, y, 0, 1) != Passage.Free;
        }

        float Hazard(int tile)
        {
            bool hurts = (_tiles[tile] & Spikes) != 0 || ((_tiles[tile] & Acid) != 0 && !_moves.Swim);
            return hurts ? ThroughHazard : 0f;
        }

        Point Center(int tile)
        {
            return new Point(tile % Width + 0.5f, tile / Width + 0.5f);
        }

        int NearestTile(float x, float y, int reach, Func<int, bool> allowed)
        {
            int centerX = Clamp((int)Math.Floor(x), Width - 1),
                centerY = Clamp((int)Math.Floor(y), Height - 1);
            int best = -1;
            float least = Unknown;
            for (int tileY = Math.Max(centerY - reach, 0); tileY <= Math.Min(centerY + reach, Height - 1); tileY++)
            for (int tileX = Math.Max(centerX - reach, 0); tileX <= Math.Min(centerX + reach, Width - 1); tileX++)
            {
                int tile = tileY * Width + tileX;
                if (!allowed(tile))
                    continue;
                float dx = tileX + 0.5f - x,
                    dy = tileY + 0.5f - y;
                float squared = dx * dx + dy * dy;
                if (squared < least)
                {
                    least = squared;
                    best = tile;
                }
            }
            return best;
        }

        static int Clamp(int value, int max)
        {
            return Math.Min(Math.Max(value, 0), max);
        }
    }
}

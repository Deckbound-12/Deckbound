using System.Collections.Generic;
using UnityEngine;

namespace DeckBound.Combat
{
    public enum NodeType { Recruit, RareTreasure, Treasure, Event, Enemy, Elite, Boss, Campfire, Random }

    public class MapNode
    {
        public int id;
        public int floor;
        public int column;
        public NodeType type;
        public readonly List<int> next = new List<int>();
    }

    // Harta unui segment, ca in Slay the Spire: drumuri care se ramifica de jos in sus, boss-ul la capat.
    public class RunMap
    {
        public const int Floors = 8;   // etaje inainte de boss
        public const int Columns = 5;
        public const int Paths = 4;

        // DOAR PENTRU TESTARE: primul etaj e tot Crossroads (recrut sau carte legendara).
        // Pune false pentru jocul final, ca run-ul sa inceapa cu o lupta.
        public static bool RecruitAtStartForTesting = true;

        public readonly List<MapNode> nodes = new List<MapNode>();
        public MapNode Boss { get; private set; }

        public MapNode Get(int id) => id >= 0 && id < nodes.Count ? nodes[id] : null;

        public static RunMap Generate(bool canRecruit)
        {
            var map = new RunMap();
            var grid = new MapNode[Floors, Columns];

            // Coloane de start diferite, ca primul etaj sa aiba mai multe optiuni.
            var starts = new List<int>();
            for (int c = 0; c < Columns; c++) starts.Add(c);
            for (int i = 0; i < starts.Count; i++)
            {
                int j = Random.Range(i, starts.Count);
                (starts[i], starts[j]) = (starts[j], starts[i]);
            }

            for (int p = 0; p < Paths; p++)
            {
                int col = starts[p % starts.Count];
                MapNode previous = null;
                for (int floor = 0; floor < Floors; floor++)
                {
                    var node = grid[floor, col];
                    if (node == null)
                    {
                        node = new MapNode { id = map.nodes.Count, floor = floor, column = col };
                        grid[floor, col] = node;
                        map.nodes.Add(node);
                    }
                    if (previous != null && !previous.next.Contains(node.id)) previous.next.Add(node.id);
                    previous = node;
                    col = NextColumn(grid, floor, col);
                }
            }

            map.Boss = new MapNode { id = map.nodes.Count, floor = Floors, column = Columns / 2, type = NodeType.Boss };
            map.nodes.Add(map.Boss);
            foreach (var node in map.nodes)
                if (node.floor == Floors - 1) node.next.Add(map.Boss.id);

            map.AssignTypes(canRecruit);
            return map;
        }

        // Mergem stanga / drept / dreapta, fara sa taiem o legatura existenta (drumurile nu se incruciseaza).
        private static int NextColumn(MapNode[,] grid, int floor, int col)
        {
            var options = new List<int>();
            for (int d = -1; d <= 1; d++)
            {
                int c = col + d;
                if (c < 0 || c >= Columns) continue;
                if (d != 0 && floor + 1 < Floors && Crosses(grid, floor, col, c)) continue;
                options.Add(c);
            }
            return options.Count > 0 ? options[Random.Range(0, options.Count)] : col;
        }

        private static bool Crosses(MapNode[,] grid, int floor, int from, int to)
        {
            // Vecinul in directia in care mergem: daca are deja legatura in sens invers, liniile s-ar incrucisa.
            var neighbor = grid[floor, to];
            var target = grid[floor + 1, from];
            return neighbor != null && target != null && neighbor.next.Contains(target.id);
        }

        private void AssignTypes(bool canRecruit)
        {
            foreach (var node in nodes)
            {
                if (node.type == NodeType.Boss) continue;

                if (node.floor == 0) node.type = RecruitAtStartForTesting && canRecruit ? NodeType.Recruit : NodeType.Enemy;
                // La mijloc: Crossroads, alegi un coechipier SAU o carte legendara.
                else if (node.floor == Floors / 2) node.type = canRecruit ? NodeType.Recruit : NodeType.Treasure;
                else if (node.floor == Floors - 1) node.type = NodeType.Campfire;
                else node.type = RollType(node.floor);
            }
        }

        private static NodeType RollType(int floor)
        {
            float roll = Random.value;
            bool late = floor >= 3;
            if (roll < 0.45f) return NodeType.Enemy;
            if (roll < 0.65f) return NodeType.Event;
            if (roll < 0.80f) return late ? NodeType.Elite : NodeType.Enemy;
            if (roll < 0.88f) return late ? NodeType.Campfire : NodeType.Event;
            if (roll < 0.95f) return NodeType.Treasure;
            return NodeType.Random;
        }
    }
}

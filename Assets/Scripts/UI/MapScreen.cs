using System.Collections.Generic;
using DeckBound.Combat;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DeckBound.UI
{
    // Harta run-ului, ca in Slay the Spire: alegi urmatorul nod dintre cele legate de cel curent.
    // Sta in scena HeroSelect, peste ecranul de selectie; luptele se joaca in SampleScene.
    public class MapScreen : MonoBehaviour
    {
        private const float ColumnSpacing = 230f;
        private const float FloorSpacing = 95f;
        private const float BottomY = -420f;

        private RectTransform canvas;
        private RectTransform root;
        private readonly List<RectTransform> pulsing = new List<RectTransform>();

        public static void Open()
        {
            if (FindFirstObjectByType<MapScreen>() != null) return;
            new GameObject("Map (auto)").AddComponent<MapScreen>();
        }

        private void Start()
        {
            canvas = RunUI.FindCanvas();
            RunUI.SetWorldSpritesVisible(false); // altfel personajele din selectie apar peste harta
            Build();
        }

        private void Update()
        {
            float s = 1f + 0.1f * Mathf.Sin(Time.time * 5f);
            foreach (var node in pulsing) if (node != null) node.localScale = Vector3.one * s;
        }

        public void Build()
        {
            if (root != null) Destroy(root.gameObject);
            pulsing.Clear();

            root = RunUI.CreateOverlay("Map", canvas, new Color(0.07f, 0.06f, 0.07f, 1f));
            var top = RunUI.CreateText(root, RunUI.PartySummary(), 34, RunUI.Bone, new Vector2(0, 495), new Vector2(1800, 60));
            top.richText = true;
            RunUI.CreateText(root, "Choose your path. The Bone Warden waits at the top.", 28, RunUI.Gold, new Vector2(0, -505), new Vector2(1400, 50));

            var map = RunState.Map;
            if (map == null) return;

            var available = RunState.AvailableNodes();
            var visited = RunState.Visited;

            // Intai liniile, ca sa fie sub noduri.
            foreach (var node in map.nodes)
                foreach (var id in node.next)
                {
                    var next = map.Get(id);
                    bool walked = visited.Contains(node.id) && visited.Contains(next.id);
                    CreateLine(Position(node), Position(next), walked ? RunUI.Gold : new Color(0.45f, 0.4f, 0.38f, 0.6f), walked ? 6f : 3f);
                }

            foreach (var node in map.nodes)
                CreateNode(node, available.Contains(node), visited.Contains(node.id), node.id == RunState.CurrentNodeId);

            CreateLegend();
            RelicBar.Create(root, 110f);
        }

        private static Vector2 Position(MapNode node)
        {
            if (node.type == NodeType.Boss) return new Vector2(0, BottomY + RunMap.Floors * FloorSpacing + 20f);
            // Un mic decalaj fix pe nod, ca harta sa nu arate ca un tabel.
            float jitterX = ((node.id * 37) % 41) - 20;
            float jitterY = ((node.id * 53) % 21) - 10;
            return new Vector2((node.column - (RunMap.Columns - 1) / 2f) * ColumnSpacing + jitterX, BottomY + node.floor * FloorSpacing + jitterY);
        }

        private void CreateLine(Vector2 a, Vector2 b, Color color, float width)
        {
            var image = RunUI.CreateImage(root, "Line", (a + b) / 2f, new Vector2(Vector2.Distance(a, b), width), color);
            image.raycastTarget = false;
            float angle = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
            image.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);
        }

        private void CreateNode(MapNode node, bool available, bool visited, bool current)
        {
            bool boss = node.type == NodeType.Boss;
            float size = boss ? 130f : 66f;
            var position = Position(node);

            var color = NodeColor(node.type);
            if (!available && !visited) color = Color.Lerp(color, new Color(0.15f, 0.13f, 0.13f), 0.55f);

            var image = RunUI.CreateImage(root, "Node " + node.type, position, new Vector2(size, size), color, RunUI.Circle);
            if (visited || current)
            {
                var outline = image.gameObject.AddComponent<Outline>();
                outline.effectColor = RunUI.Gold;
                outline.effectDistance = new Vector2(4, -4);
            }

            var letter = RunUI.CreateText(image.rectTransform, NodeLetter(node.type), boss ? 54 : 32, Color.black, Vector2.zero, new Vector2(size, size));
            letter.fontStyle = FontStyles.Bold;
            var label = RunUI.CreateText(root, NodeName(node.type), boss ? 30 : 20, available ? RunUI.Gold : new Color(0.7f, 0.65f, 0.6f, 0.8f),
                position + new Vector2(0, -(size / 2f) - 14f), new Vector2(160, 30));
            if (available) label.fontStyle = FontStyles.Bold;

            if (available)
            {
                var button = image.gameObject.AddComponent<Button>();
                button.onClick.AddListener(() => OnNodeClicked(node));
                pulsing.Add(image.rectTransform);
            }
        }

        private void CreateLegend()
        {
            var types = new[] { NodeType.Enemy, NodeType.Elite, NodeType.Event, NodeType.Treasure, NodeType.Campfire, NodeType.Random, NodeType.Recruit };
            float y = 300f;
            foreach (var type in types)
            {
                RunUI.CreateImage(root, "Legend", new Vector2(720, y), new Vector2(34, 34), NodeColor(type), RunUI.Circle);
                var text = RunUI.CreateText(root, NodeName(type), 26, RunUI.Bone, new Vector2(830, y), new Vector2(180, 40));
                text.alignment = TextAlignmentOptions.Left;
                y -= 50f;
            }
        }

        private void OnNodeClicked(MapNode node)
        {
            RunState.EnterNode(node);
            Resolve(node.type);
        }

        private void Resolve(NodeType type)
        {
            switch (type)
            {
                case NodeType.Enemy:
                case NodeType.Elite:
                case NodeType.Boss:
                    RunState.PrepareFight(type);
                    RunUI.GoToCombat();
                    break;
                case NodeType.Random:
                    // Oricare dintre comoara, event, inamici, elite, campfire (Mecanici.txt).
                    var options = new[] { NodeType.Treasure, NodeType.Event, NodeType.Enemy, NodeType.Elite, NodeType.Campfire };
                    Resolve(options[Random.Range(0, options.Length)]);
                    break;
                default:
                    NodeScreens.Show(type, canvas, Build, Resolve);
                    break;
            }
        }

        public static Color NodeColor(NodeType type)
        {
            switch (type)
            {
                case NodeType.Enemy: return new Color(0.75f, 0.3f, 0.25f);
                case NodeType.Elite: return new Color(0.85f, 0.45f, 0.1f);
                case NodeType.Boss: return new Color(0.6f, 0.05f, 0.05f);
                case NodeType.Event: return new Color(0.45f, 0.55f, 0.9f);
                case NodeType.Treasure: return new Color(0.95f, 0.8f, 0.3f);
                case NodeType.RareTreasure: return new Color(1f, 0.9f, 0.55f);
                case NodeType.Campfire: return new Color(0.95f, 0.55f, 0.2f);
                case NodeType.Recruit: return new Color(0.4f, 0.85f, 0.5f);
                default: return new Color(0.7f, 0.7f, 0.7f);
            }
        }

        public static string NodeLetter(NodeType type)
        {
            switch (type)
            {
                case NodeType.Enemy: return "F";
                case NodeType.Elite: return "E";
                case NodeType.Boss: return "B";
                case NodeType.Event: return "?";
                case NodeType.Treasure: return "T";
                case NodeType.RareTreasure: return "R";
                case NodeType.Campfire: return "C";
                case NodeType.Recruit: return "+";
                default: return "*";
            }
        }

        public static string NodeName(NodeType type)
        {
            switch (type)
            {
                case NodeType.Enemy: return "Fight";
                case NodeType.Elite: return "Elite";
                case NodeType.Boss: return "BOSS";
                case NodeType.Event: return "Event";
                case NodeType.Treasure: return "Treasure";
                case NodeType.RareTreasure: return "Ancient Hoard";
                case NodeType.Campfire: return "Campfire";
                case NodeType.Recruit: return "Crossroads";
                default: return "Random";
            }
        }
    }
}

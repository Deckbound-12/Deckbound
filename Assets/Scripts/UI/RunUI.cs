using System.Collections.Generic;
using DeckBound.Combat;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DeckBound.UI
{
    // Ecranele run-ului, construite complet din cod (nu trebuie pus nimic in scena):
    // - in HeroSelect: meniul principal, apoi harta (si nodurile fara lupta: recrutare, comori, eventuri, campfire);
    // - in SampleScene: lupta, recompensa dupa victorie si ecranul de final.
    public static class RunUI
    {
        public const int MenuSceneIndex = 0; // HeroSelect e prima scena din Build Settings
        public static string CombatSceneName = "SampleScene";

        // Proiectul nu reincarca domeniul la Play, asa ca scoatem abonarea veche inainte s-o punem din nou.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // Pentru prima scena, Unity poate apela si sceneLoaded si Init: nu cream ecranele de doua ori
            // (altfel erau doua meniuri si trebuia apasat de doua ori pe New Run).
            if (Object.FindFirstObjectByType<CombatManager>() != null)
            {
                if (Object.FindFirstObjectByType<RunCombatScreens>() == null)
                    new GameObject("RunScreens (auto)").AddComponent<RunCombatScreens>();
            }
            else if (Object.FindFirstObjectByType<HeroSelectOption>() != null)
            {
                if (RunState.Active) MapScreen.Open();
                else if (Object.FindFirstObjectByType<MainMenuScreen>() == null)
                    new GameObject("MainMenu (auto)").AddComponent<MainMenuScreen>();
            }
        }

        public static void GoToMenu()
        {
            RunState.End();
            SceneManager.LoadScene(MenuSceneIndex);
        }

        public static void GoToMap()
        {
            SceneManager.LoadScene(MenuSceneIndex); // harta e in aceeasi scena cu meniul
        }

        public static void GoToCombat()
        {
            SceneManager.LoadScene(CombatSceneName);
        }

        // ---------- Constructori de UI ----------

        public static readonly Color Gold = new Color(0.93f, 0.78f, 0.42f);
        public static readonly Color Bone = new Color(0.9f, 0.87f, 0.8f);
        public static readonly Color Blood = new Color(0.85f, 0.2f, 0.15f);
        private static readonly Color ButtonColor = new Color(0.32f, 0.1f, 0.08f, 1f);
        private static Sprite circle;

        // Canvas-ul principal din scena; daca nu exista, facem unul.
        public static RectTransform FindCanvas()
        {
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                // Sarim peste canvas-urile care traiesc intre scene (ex. numerele de damage din CombatFeedback),
                // altfel harta/meniul s-ar construi in ele si n-ar mai primi click-uri.
                if (canvas.isRootCanvas && canvas.gameObject.scene.IsValid()
                    && canvas.gameObject.scene.name != "DontDestroyOnLoad") return (RectTransform)canvas.transform;

            var go = new GameObject("Canvas (auto)", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            return (RectTransform)go.transform;
        }

        // Personajele din HeroSelect sunt sprite-uri in lume, desenate peste Canvas.
        // Le ascundem cat timp e deschis meniul sau harta (show = true le arata din nou).
        public static void SetWorldSpritesVisible(bool show)
        {
            foreach (var sprite in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                sprite.enabled = show;
        }

        // In lupta: ascundem doar eroii si inamicul (fundalul ramane), ca sa nu acopere ecranele de final.
        public static void HideCombatants()
        {
            foreach (var combatant in Object.FindObjectsByType<Combatant>(FindObjectsSortMode.None))
                foreach (var sprite in combatant.GetComponentsInChildren<SpriteRenderer>())
                    sprite.enabled = false;
        }

        // Cerc alb generat din cod (pentru nodurile hartii), colorat apoi prin Image.color.
        public static Sprite Circle
        {
            get
            {
                if (circle != null) return circle;
                const int size = 128;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                float r = size / 2f;
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                        tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(r - d)));
                    }
                tex.Apply();
                circle = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
                return circle;
            }
        }

        public static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.identity;
        }

        // Panou pe tot ecranul, care blocheaza click-urile pe ce e dedesubt.
        public static RectTransform CreateOverlay(string name, Transform parent, Color color)
        {
            var rect = CreateRect(name, parent);
            Stretch(rect);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            rect.SetAsLastSibling();
            return rect;
        }

        public static Image CreateImage(Transform parent, string name, Vector2 position, Vector2 size, Color color, Sprite sprite = null)
        {
            var rect = CreateRect(name, parent);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            return image;
        }

        public static TMP_Text CreateText(Transform parent, string text, float size, Color color, Vector2 position, Vector2 boxSize)
        {
            var rect = CreateRect("Text", parent);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = boxSize;
            var tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            return tmp;
        }

        public static TMP_Text CreateTitle(Transform parent, string text, float y, Color color, float size = 90)
        {
            var title = CreateText(parent, text, size, color, new Vector2(0, y), new Vector2(1600, 130));
            title.fontStyle = FontStyles.Bold;
            return title;
        }

        public static Button CreateButton(Transform parent, string label, Vector2 position, UnityEngine.Events.UnityAction onClick, float width = 320)
        {
            var rect = CreateRect("Button " + label, parent);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(width, 80);

            var image = rect.gameObject.AddComponent<Image>();
            image.color = ButtonColor;
            var outline = rect.gameObject.AddComponent<Outline>();
            outline.effectColor = Gold;
            outline.effectDistance = new Vector2(3, -3);

            var button = rect.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.highlightedColor = new Color(1.35f, 1.25f, 1.2f);
            colors.pressedColor = new Color(0.7f, 0.7f, 0.7f);
            button.colors = colors;
            button.onClick.AddListener(onClick);

            var text = CreateText(rect, label, 32, Gold, Vector2.zero, Vector2.zero);
            Stretch(text.rectTransform);
            text.fontStyle = FontStyles.Bold;
            return button;
        }

        // O carte pe care dai click (recompense, comori, eliminare). Foloseste prefabul Card din Resources;
        // fara el, un panou simplu cu numele si descrierea.
        public static RectTransform CreateCardChoice(Transform parent, RunCard card, Vector2 position, float scale, System.Action onClick, string extraLabel = null)
        {
            RectTransform rect;
            var prefab = Resources.Load<CardView>("DeckBound/CardView");
            if (prefab != null)
            {
                var view = Object.Instantiate(prefab, parent);
                rect = (RectTransform)view.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = position;
                rect.localRotation = Quaternion.identity;
                rect.localScale = Vector3.one * scale;
                view.Bind(new Card(card.data), _ => onClick());
                view.SetPlayable(true);
            }
            else
            {
                var panel = CreateImage(parent, "Card " + card.data.cardName, position, new Vector2(400, 558) * scale, new Color(0.15f, 0.12f, 0.1f));
                rect = panel.rectTransform;
                var outline = panel.gameObject.AddComponent<Outline>();
                outline.effectColor = Gold;
                var button = panel.gameObject.AddComponent<Button>();
                button.onClick.AddListener(() => onClick());
                CreateText(rect, card.data.cardName, 40 * scale, Gold, new Vector2(0, 200 * scale), new Vector2(380, 80) * scale);
                CreateText(rect, $"Cost {card.data.energyCost}" + (card.data.manaCost > 0 ? $" + {card.data.manaCost} Mana" : ""), 30 * scale, Bone, new Vector2(0, 120 * scale), new Vector2(380, 60) * scale);
                CreateText(rect, Keywords.Highlight(card.data.GetDescription()), 30 * scale, Bone, new Vector2(0, -60 * scale), new Vector2(360, 300) * scale);
            }
            rect.gameObject.AddComponent<RewardCardHover>();

            // Sub carte: al cui erou e (doar daca party-ul are mai multi eroi) si eventual "x3".
            var labels = new List<string>();
            if (RunState.Party.Count > 1) labels.Add(RunState.OwnerName(card));
            if (!string.IsNullOrEmpty(extraLabel)) labels.Add(extraLabel);
            if (labels.Count > 0)
            {
                var label = CreateText(parent, string.Join("  ·  ", labels), 30, Gold, position + new Vector2(0, -(558 * scale / 2f) - 28), new Vector2(400, 44));
                label.fontStyle = FontStyles.Bold;
            }
            return rect;
        }

        // "Bruiser 42/50   Watcher 60/60   Deck: 22 cards"
        public static string PartySummary()
        {
            var parts = new List<string>();
            if (Difficulty.IsHard) parts.Add("<color=#e05a4a>HARD</color>");
            foreach (var m in RunState.Party)
                parts.Add(m.maxHp > 0 ? $"{m.Name} <color=#e05a4a>{m.hp}/{m.maxHp}</color>" : m.Name);
            parts.Add($"Deck: {RunState.Deck.Count} cards");
            return string.Join("      ", parts);
        }
    }
}

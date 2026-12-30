using System.Collections;
using System.Collections.Generic;
using DeckBound.Combat;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DeckBound.UI
{

    // Ecranele run-ului, construite complet din cod (nu trebuie pus nimic in scena):
    // - in HeroSelect: meniul principal (New Run / Quit), peste ecranul de selectie;
    // - in lupta: bannerul "Fight 1/3", alegerea unei carti dupa victorie, ecranul de final.
    public static class RunUI
    {
        public const int MenuSceneIndex = 0; // HeroSelect e prima scena din Build Settings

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
            if (Object.FindFirstObjectByType<CombatManager>() != null)
                new GameObject("RunScreens (auto)").AddComponent<RunCombatScreens>();
            else if (Object.FindFirstObjectByType<HeroSelectOption>() != null && !RunState.Active)
                new GameObject("MainMenu (auto)").AddComponent<MainMenuScreen>();
        }

        public static void GoToMenu()
        {
            RunState.End();
            SceneManager.LoadScene(MenuSceneIndex);
        }

        public static void ReloadCombat()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        // ---------- Constructori de UI ----------

        public static readonly Color Gold = new Color(0.93f, 0.78f, 0.42f);
        public static readonly Color Bone = new Color(0.9f, 0.87f, 0.8f);
        private static readonly Color ButtonColor = new Color(0.32f, 0.1f, 0.08f, 1f);

        // Canvas-ul principal din scena; daca nu exista, facem unul.
        public static RectTransform FindCanvas()
        {
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (canvas.isRootCanvas && canvas.gameObject.scene.IsValid()) return (RectTransform)canvas.transform;

            var go = new GameObject("Canvas (auto)", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            return (RectTransform)go.transform;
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

        public static Button CreateButton(Transform parent, string label, Vector2 position, UnityEngine.Events.UnityAction onClick)
        {
            var rect = CreateRect("Button " + label, parent);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(320, 80);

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

            var text = CreateText(rect, label, 36, Gold, Vector2.zero, Vector2.zero);
            Stretch(text.rectTransform);
            text.fontStyle = FontStyles.Bold;
            return button;
        }
    }
}

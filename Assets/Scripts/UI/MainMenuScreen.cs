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
    // Meniul principal, pus peste ecranul de selectie a eroului.
    public class MainMenuScreen : MonoBehaviour
    {
        private RectTransform overlay;

        private void Start()
        {
            var canvas = RunUI.FindCanvas();
            overlay = RunUI.CreateOverlay("MainMenu", canvas, new Color(0.04f, 0.03f, 0.04f, 0.94f));

            var title = RunUI.CreateText(overlay, "DECKBOUND", 140, RunUI.Gold, new Vector2(0, 220), new Vector2(1400, 200));
            title.fontStyle = FontStyles.Bold;
            title.characterSpacing = 12;
            RunUI.CreateText(overlay, "Three fights. One deck. Survive the crypt.", 40, RunUI.Bone, new Vector2(0, 90), new Vector2(1400, 80));

            RunUI.CreateButton(overlay, "New Run", new Vector2(0, -60), () => Destroy(overlay.gameObject));
            RunUI.CreateButton(overlay, "Quit", new Vector2(0, -170), Quit);
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

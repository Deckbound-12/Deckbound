using UnityEngine;

namespace DeckBound.UI
{
    // Meniul principal, pus peste ecranul de selectie a eroului.
    public class MainMenuScreen : MonoBehaviour
    {
        private RectTransform overlay;

        private void Start()
        {
            var canvas = RunUI.FindCanvas();
            overlay = RunUI.CreateOverlay("MainMenu", canvas, new Color(0.04f, 0.03f, 0.04f, 1f));
            RunUI.SetWorldSpritesVisible(false);

            var title = RunUI.CreateTitle(overlay, "DECKBOUND", 220, RunUI.Gold, 140);
            title.characterSpacing = 12;
            RunUI.CreateText(overlay, "Pick a hero, recruit allies, and fight your way to the Bone Warden.", 38, RunUI.Bone, new Vector2(0, 90), new Vector2(1500, 80));

            RunUI.CreateButton(overlay, "New Run", new Vector2(0, -60), () =>
            {
                RunUI.SetWorldSpritesVisible(true); // inapoi la selectia eroului
                Destroy(overlay.gameObject);
            });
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

using DeckBound.Combat;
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

            // Doua butoane de run nou: dificultatea se alege aici, apoi urmeaza selectia eroului.
            RunUI.CreateButton(overlay, "New Run - Easy", new Vector2(0, -60), () => StartRun(GameDifficulty.Easy), 440);
            RunUI.CreateButton(overlay, "New Run - Hard", new Vector2(0, -170), () => StartRun(GameDifficulty.Hard), 440);
            RunUI.CreateText(overlay, "Hard: weaker Focus, Lifesteal, Poison and spells, Focus and Vulnerable give +25% instead of +50%, enemies have 15% more HP and damage, Rest heals 20%.",
                26, RunUI.Bone, new Vector2(0, -255), new Vector2(1300, 80));
            RunUI.CreateButton(overlay, "Quit", new Vector2(0, -360), Quit);
        }

        private void StartRun(GameDifficulty difficulty)
        {
            Difficulty.Current = difficulty;
            RunUI.SetWorldSpritesVisible(true); // inapoi la selectia eroului
            Destroy(overlay.gameObject);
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

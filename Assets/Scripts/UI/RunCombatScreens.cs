using System.Collections;
using DeckBound.Combat;
using TMPro;
using UnityEngine;

namespace DeckBound.UI
{
    // In scena de lupta: banner cu lupta curenta, recompensa dupa victorie si ecranul de final.
    public class RunCombatScreens : MonoBehaviour
    {
        [SerializeField] private float delayAfterCombat = 1f;
        [SerializeField] private float rewardCardScale = 0.75f;

        private CombatManager combat;
        private RectTransform canvas;
        private Encounter encounter;

        private void Start()
        {
            combat = FindFirstObjectByType<CombatManager>();
            canvas = RunUI.FindCanvas();
            // UI-ul (mana de carti, barele) se deseneaza peste eroi si inamic, nu sub ei.
            var rootCanvas = canvas.GetComponent<Canvas>();
            if (rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay) rootCanvas.sortingOrder = Mathf.Max(rootCanvas.sortingOrder, 100);
            combat.OnCombatEnded += HandleCombatEnded;
            combat.OnBossPhase += HandleBossPhase;
            encounter = RunState.CurrentOrDefaultEncounter(); // il tinem minte: dupa victorie RunState il sterge
            CreateBanner();
            var relics = RelicBar.Create(canvas);
            if (relics != null) relics.SetAsFirstSibling(); // Hand ramane ultimul copil al Canvas-ului
        }

        private void OnDestroy()
        {
            if (combat != null)
            {
                combat.OnCombatEnded -= HandleCombatEnded;
                combat.OnBossPhase -= HandleBossPhase;
            }
        }

        private void CreateBanner()
        {
            string kind = encounter.isBoss ? "BOSS" : encounter.isElite ? "ELITE" : "Fight";
            string label = $"Floor {RunState.Floor + 1}  ·  {kind}  ·  {encounter.enemyName}";
            var color = encounter.isBoss ? new Color(1f, 0.45f, 0.35f) : encounter.isElite ? new Color(1f, 0.65f, 0.25f) : RunUI.Gold;

            var banner = RunUI.CreateText(canvas, label, 40, color, Vector2.zero, new Vector2(1100, 70));
            var rect = banner.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0, -20);
            banner.fontStyle = FontStyles.Bold;
            banner.outlineWidth = 0.2f;
            banner.outlineColor = Color.black;
            rect.SetAsFirstSibling(); // Hand trebuie sa ramana ultimul copil al Canvas-ului (tooltip-urile)
        }

        // Boss-ul intra in faza 2: text mare pe ecran cateva secunde (nu blocheaza click-urile).
        private void HandleBossPhase(Enemy boss, BossPhase phase)
        {
            if (string.IsNullOrEmpty(phase.title) && string.IsNullOrEmpty(phase.subtitle)) return;
            StartCoroutine(ShowPhaseText(phase));
        }

        private IEnumerator ShowPhaseText(BossPhase phase)
        {
            var root = RunUI.CreateRect("BossPhaseText", canvas);
            RunUI.Stretch(root);
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            // Inaintea mainii de carti: Hand trebuie sa ramana ultimul copil al Canvas-ului (tooltip-urile).
            var hand = FindFirstObjectByType<HandLayout>();
            if (hand != null && hand.transform.parent == canvas) root.SetSiblingIndex(hand.transform.GetSiblingIndex());

            var title = RunUI.CreateText(root, phase.title, 72, new Color(0.8f, 0.45f, 1f), new Vector2(0, 230), new Vector2(1700, 100));
            title.fontStyle = FontStyles.Bold;
            title.outlineWidth = 0.25f;
            title.outlineColor = Color.black;
            var subtitle = RunUI.CreateText(root, phase.subtitle, 32, RunUI.Bone, new Vector2(0, 130), new Vector2(1500, 110));
            subtitle.outlineWidth = 0.2f;
            subtitle.outlineColor = Color.black;

            const float fadeIn = 0.3f, hold = 5f, fadeOut = 1f;
            for (float t = 0f; t < fadeIn; t += Time.deltaTime) { group.alpha = t / fadeIn; yield return null; }
            group.alpha = 1f;
            yield return new WaitForSeconds(hold);
            for (float t = 0f; t < fadeOut; t += Time.deltaTime) { group.alpha = 1f - t / fadeOut; yield return null; }
            Destroy(root.gameObject);
        }

        private void HandleCombatEnded(CombatState result)
        {
            StartCoroutine(ShowAfterDelay(result));
        }

        private IEnumerator ShowAfterDelay(CombatState result)
        {
            yield return new WaitForSeconds(delayAfterCombat);
            RunUI.HideCombatants(); // sprite-urile din lume se deseneaza peste Canvas

            if (result == CombatState.Defeat) ShowEnd(false);
            else if (encounter.isBoss) ShowEnd(true);
            else if (encounter.isElite) ShowRelicChoice();
            else ShowReward();
        }

        // Elite: intai alegi o relicva (1 din 3), apoi cartea rara.
        private void ShowRelicChoice()
        {
            var options = Relics.Roll();
            if (options.Count == 0) { ShowReward(); return; } // ai deja toate relicvele

            var overlay = RunUI.CreateOverlay("RelicReward", canvas, new Color(0f, 0f, 0f, 0.88f));
            RunUI.CreateTitle(overlay, "Elite Defeated!", 420, RunUI.Gold);
            RunUI.CreateText(overlay, "Claim a relic. Its power lasts for the whole run.", 34, RunUI.Bone, new Vector2(0, 330), new Vector2(1400, 60));

            const float spacing = 480f;
            float startX = -(options.Count - 1) * spacing / 2f;
            for (int i = 0; i < options.Count; i++)
            {
                var info = options[i];
                RelicBar.CreateOption(overlay, info, new Vector2(startX + i * spacing, 0f), () =>
                {
                    RunState.AddRelic(info.id);
                    Destroy(overlay.gameObject);
                    ShowReward();
                });
            }

            RunUI.CreateButton(overlay, "Skip", new Vector2(0, -400), () =>
            {
                Destroy(overlay.gameObject);
                ShowReward();
            });
        }

        // Victorie: alegi o carte (elitele dau carti rare) sau sari peste, apoi inapoi pe harta.
        private void ShowReward()
        {
            var overlay = RunUI.CreateOverlay("Reward", canvas, new Color(0f, 0f, 0f, 0.85f));
            RunUI.CreateTitle(overlay, encounter.isElite ? "Elite Defeated!" : "Victory!", 400, RunUI.Gold);
            string text = encounter.isElite ? "The elite drops a rare card. Choose one to add to your deck." : "Choose a card to add to your deck.";
            RunUI.CreateText(overlay, text, 34, RunUI.Bone, new Vector2(0, 300), new Vector2(1400, 60));

            NodeScreens.CardRow(overlay, RunState.RollCards(encounter.isElite), rewardCardScale, -10f, card =>
            {
                RunState.AddCard(card);
                RunUI.GoToMap();
            });

            RunUI.CreateButton(overlay, "Skip", new Vector2(0, -420), RunUI.GoToMap);
        }

        // Final de run: victorie dupa boss sau infrangere in orice lupta.
        private void ShowEnd(bool won)
        {
            var overlay = RunUI.CreateOverlay("RunEnd", canvas, won ? new Color(0.05f, 0.04f, 0.02f, 0.92f) : new Color(0.08f, 0f, 0f, 0.92f));

            string title = won ? "The Crypt Is Cleansed" : "Defeat";
            string body = won
                ? $"You defeated the {encounter.enemyName}."
                : $"Your party fell on floor {RunState.Floor + 1} against the {encounter.enemyName}.";

            RunUI.CreateTitle(overlay, title, 220, won ? RunUI.Gold : RunUI.Blood, 110);
            RunUI.CreateText(overlay, $"{body}\nFights won: {RunState.EncountersWon}   ·   Party: {RunState.Party.Count}   ·   Final deck: {RunState.Deck.Count} cards",
                36, RunUI.Bone, new Vector2(0, 70), new Vector2(1500, 130));

            RunUI.CreateButton(overlay, won ? "Play Again" : "Try Again", new Vector2(0, -90), () =>
            {
                RunState.Restart();
                RunUI.GoToMap();
            });
            RunUI.CreateButton(overlay, "Main Menu", new Vector2(0, -200), RunUI.GoToMenu);
        }
    }
}

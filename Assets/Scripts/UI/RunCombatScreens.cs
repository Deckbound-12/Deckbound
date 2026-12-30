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
    // In scena de lupta: banner cu lupta curenta, recompensa dupa victorie si ecranul de final.
    public class RunCombatScreens : MonoBehaviour
    {
        [SerializeField] private float delayAfterCombat = 1f;
        [SerializeField] private float rewardCardScale = 0.75f;
        [SerializeField] private float rewardCardSpacing = 360f;

        private CombatManager combat;
        private RectTransform canvas;
        private TMP_Text banner;

        private void Start()
        {
            combat = FindFirstObjectByType<CombatManager>();
            canvas = RunUI.FindCanvas();
            combat.OnCombatEnded += HandleCombatEnded;
            CreateBanner();
        }

        private void OnDestroy()
        {
            if (combat != null) combat.OnCombatEnded -= HandleCombatEnded;
        }

        private void CreateBanner()
        {
            var fight = RunState.CurrentFight;
            if (fight == null) return;

            string label = fight.isBoss
                ? $"BOSS  ·  {fight.enemyName}"
                : $"Fight {RunState.FightIndex + 1}/{RunState.FightCount}  ·  {fight.enemyName}";

            banner = RunUI.CreateText(canvas, label, 40, fight.isBoss ? new Color(1f, 0.45f, 0.35f) : RunUI.Gold,
                Vector2.zero, new Vector2(900, 70));
            var rect = banner.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0, -20);
            banner.fontStyle = FontStyles.Bold;
            banner.outlineWidth = 0.2f;
            banner.outlineColor = Color.black;
            rect.SetAsFirstSibling(); // Hand trebuie sa ramana ultimul copil al Canvas-ului (tooltip-urile)
        }

        private void HandleCombatEnded(CombatState result)
        {
            StartCoroutine(ShowAfterDelay(result));
        }

        private IEnumerator ShowAfterDelay(CombatState result)
        {
            yield return new WaitForSeconds(delayAfterCombat);

            if (result == CombatState.Defeat) ShowEnd(false);
            else if (RunState.IsLastFight) ShowEnd(true);
            else ShowReward();
        }

        // Victorie intr-o lupta normala: alegi o carte (sau sari peste) si treci la urmatoarea lupta.
        private void ShowReward()
        {
            var overlay = RunUI.CreateOverlay("Reward", canvas, new Color(0f, 0f, 0f, 0.85f));
            var title = RunUI.CreateText(overlay, "Victory!", 90, RunUI.Gold, new Vector2(0, 400), new Vector2(1200, 120));
            title.fontStyle = FontStyles.Bold;

            var hero = combat.Hero;
            int heal = Mathf.RoundToInt(hero.MaxHp * RunState.HealAfterFightPercent);
            RunUI.CreateText(overlay, $"Choose a card to add to your deck.\nYou rest and recover up to {heal} HP before the next fight.",
                34, RunUI.Bone, new Vector2(0, 290), new Vector2(1400, 110));

            var rewards = RunState.RollRewards();
            var prefab = FindFirstObjectByType<CombatUI>()?.CardPrefab;
            float startX = -(rewards.Count - 1) * rewardCardSpacing / 2f;

            for (int i = 0; i < rewards.Count; i++)
            {
                var data = rewards[i];
                var position = new Vector2(startX + i * rewardCardSpacing, -10);
                if (prefab != null) CreateRewardCard(prefab, overlay, data, position);
                else RunUI.CreateButton(overlay, data.cardName, position, () => PickReward(data));
            }

            RunUI.CreateButton(overlay, "Skip", new Vector2(0, -400), () => PickReward(null));
        }

        private void CreateRewardCard(CardView prefab, RectTransform parent, CardData data, Vector2 position)
        {
            var view = Instantiate(prefab, parent);
            var rect = (RectTransform)view.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one * rewardCardScale;

            view.Bind(new Card(data), _ => PickReward(data));
            view.SetPlayable(true);
            view.gameObject.AddComponent<RewardCardHover>();
        }

        private void PickReward(CardData card)
        {
            RunState.AddCard(card);
            RunState.AdvanceAfterVictory(combat.Hero.CurrentHp, combat.Hero.MaxHp);
            RunUI.ReloadCombat();
        }

        // Final de run: victorie dupa boss sau infrangere in orice lupta.
        private void ShowEnd(bool won)
        {
            var overlay = RunUI.CreateOverlay("RunEnd", canvas, won ? new Color(0.05f, 0.04f, 0.02f, 0.92f) : new Color(0.08f, 0f, 0f, 0.92f));

            string heroName = combat.Hero.DisplayName;
            string title = won ? "The Crypt Is Cleansed" : "Defeat";
            string body = won
                ? $"{heroName} defeated the {RunState.CurrentFight?.enemyName ?? "boss"} and survived all {RunState.FightCount} fights."
                : $"{heroName} fell in fight {RunState.FightIndex + 1} of {RunState.FightCount}.";
            int deckSize = RunState.Deck != null ? RunState.Deck.Count : 0;

            var titleText = RunUI.CreateText(overlay, title, 110, won ? RunUI.Gold : new Color(0.85f, 0.2f, 0.15f), new Vector2(0, 220), new Vector2(1600, 160));
            titleText.fontStyle = FontStyles.Bold;
            RunUI.CreateText(overlay, $"{body}\nFinal deck: {deckSize} cards.", 38, RunUI.Bone, new Vector2(0, 70), new Vector2(1400, 130));

            RunUI.CreateButton(overlay, won ? "Play Again" : "Try Again", new Vector2(0, -90), () =>
            {
                RunState.Restart();
                RunUI.ReloadCombat();
            });
            RunUI.CreateButton(overlay, "Main Menu", new Vector2(0, -200), RunUI.GoToMenu);
        }
    }
}

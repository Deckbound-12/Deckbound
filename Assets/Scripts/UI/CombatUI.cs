using System.Collections.Generic;
using DeckBound.Combat;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DeckBound.UI
{
    // Leaga CombatManager de UI-ul din Canvas. Inlocuieste CombatDebugUI.
    public class CombatUI : MonoBehaviour
    {
        [SerializeField] private CombatManager combat;

        [Header("Mana")]
        [Tooltip("Obiectul Hand, cu HandLayout pe el.")]
        [SerializeField] private RectTransform handContainer;
        [Tooltip("Optional; daca e gol se ia de pe Hand Container.")]
        [SerializeField] private HandLayout handLayout;
        [SerializeField] private CardView cardPrefab;

        [Header("Erou / inamic")]
        [SerializeField] private HealthBarView heroHealthBar;
        [SerializeField] private HealthBarView enemyHealthBar;
        [SerializeField] private GameObject enemyIntentRoot;
        [Tooltip("Recomandat: IntentDisplay de pe bubble (o iconita + numar per efect). Daca e setat, campurile de mai jos nu se mai folosesc.")]
        [SerializeField] private IntentDisplay intentDisplay;
        [SerializeField] private TMP_Text enemyIntentText;
        [Tooltip("Optional: iconita intentiei, schimbata dupa tipul mutarii.")]
        [SerializeField] private Image enemyIntentIcon;
        [SerializeField] private Sprite intentAttackSprite;
        [SerializeField] private Sprite intentDefendSprite;
        [Tooltip("Optional: pentru mutari fara atac care aplica poison.")]
        [SerializeField] private Sprite intentDebuffSprite;

        [Header("Resurse")]
        [SerializeField] private TMP_Text energyText;
        [Tooltip("Optional: mana curenta / maxima (Wizard).")]
        [SerializeField] private TMP_Text manaText;
        [Tooltip("Optional: obiectul care contine iconita + textul de mana. Se ascunde la eroii fara mana.")]
        [SerializeField] private GameObject manaRoot;
        [Tooltip("Distanta dintre iconita de energie si contorul de mana creat automat.")]
        [SerializeField] private float manaCounterSpacing = 15f;
        [SerializeField] private TMP_Text drawPileText;
        [SerializeField] private TMP_Text discardPileText;
        [Tooltip("Optional.")]
        [SerializeField] private TMP_Text turnText;

        [Header("Butoane")]
        [SerializeField] private Button endTurnButton;

        [Header("Final de lupta (optional)")]
        [SerializeField] private GameObject victoryPanel;
        [SerializeField] private GameObject defeatPanel;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button victoryRestartButton;

        [Header("Log (optional)")]
        [SerializeField] private TMP_Text logText;

        // Folosit de ecranul de recompensa, ca sa arate cartile la fel ca in mana.
        public CardView CardPrefab => cardPrefab;

        private readonly List<CardView> cardViews = new List<CardView>();
        private readonly List<CardView> activeViews = new List<CardView>();

        private void Awake()
        {
            if (combat == null) combat = FindObjectOfType<CombatManager>();
            if (handLayout == null && handContainer != null) handLayout = handContainer.GetComponent<HandLayout>();
        }

        private void OnEnable()
        {
            combat.OnCombatChanged += Refresh;
            if (endTurnButton != null) endTurnButton.onClick.AddListener(combat.EndPlayerTurn);
            if (restartButton != null) restartButton.onClick.AddListener(combat.StartCombat);
            if (victoryRestartButton != null) victoryRestartButton.onClick.AddListener(combat.StartCombat);
        }

        private void OnDisable()
        {
            combat.OnCombatChanged -= Refresh;
            if (endTurnButton != null) endTurnButton.onClick.RemoveListener(combat.EndPlayerTurn);
            if (restartButton != null) restartButton.onClick.RemoveListener(combat.StartCombat);
            if (victoryRestartButton != null) victoryRestartButton.onClick.RemoveListener(combat.StartCombat);
        }

        private void Start()
        {
            EnsureManaCounter();
            if (heroHealthBar != null) heroHealthBar.SetTarget(combat.Hero);
            if (enemyHealthBar != null) enemyHealthBar.SetTarget(FirstEnemy);
            // Barele si etichetele pentru coechipieri si pentru ceilalti inamici se fac din cod.
            var intent = enemyIntentRoot != null ? enemyIntentRoot : intentDisplay != null ? intentDisplay.gameObject : null;
            if (heroHealthBar != null)
                gameObject.AddComponent<PartyCombatView>().Init(combat, heroHealthBar, enemyHealthBar, intent);
            if (enemyHealthBar != null)
                gameObject.AddComponent<EnemyGroupView>().Init(combat, enemyHealthBar, intent);
            Refresh();
        }

        private void Refresh()
        {
            if (combat.Deck == null) return;

            bool playerTurn = combat.State == CombatState.PlayerTurn;
            bool over = combat.State == CombatState.Victory || combat.State == CombatState.Defeat;

            RefreshHand();

            if (energyText != null) energyText.text = $"{combat.Energy}/{combat.MaxEnergy}";
            if (manaRoot != null) manaRoot.SetActive(combat.UsesMana);
            if (manaText != null) manaText.text = $"{combat.Mana}/{combat.MaxMana}";
            if (drawPileText != null) drawPileText.text = combat.Deck.DrawPile.Count.ToString();
            if (discardPileText != null) discardPileText.text = combat.Deck.DiscardPile.Count.ToString();
            if (turnText != null) turnText.text = $"Turn {combat.TurnNumber}";

            if (enemyIntentRoot != null) enemyIntentRoot.SetActive(!over && !FirstEnemy.IsDead);
            else if (intentDisplay != null) intentDisplay.gameObject.SetActive(!over && !FirstEnemy.IsDead);
            RefreshIntent();

            if (endTurnButton != null) endTurnButton.interactable = playerTurn;
            // In run, finalul de lupta il arata RunCombatScreens (recompensa / ecran de final), nu panourile vechi.
            if (victoryPanel != null) victoryPanel.SetActive(!RunState.Active && combat.State == CombatState.Victory);
            if (defeatPanel != null) defeatPanel.SetActive(!RunState.Active && combat.State == CombatState.Defeat);

            if (logText != null) logText.text = string.Join("\n", combat.Log);
        }

        // Bara si intentia din scena sunt ale primului inamic; ceilalti au copii facute de EnemyGroupView.
        private Enemy FirstEnemy => combat.Enemies.Count > 0 ? combat.Enemies[0] : combat.Enemy;

        // Intentia arata mutarea pe care inamicul o va face in tura lui.
        private void RefreshIntent()
        {
            var move = FirstEnemy.NextMove;
            if (intentDisplay != null)
            {
                intentDisplay.Show(move);
                return;
            }
            if (move == null) return;

            bool debuffOnly = !move.IsAttack && move.armor == 0 && (move.poison > 0 || move.vulnerable > 0);

            if (enemyIntentText != null)
                enemyIntentText.text = move.IsAttack ? move.damage.ToString()
                    : debuffOnly ? Mathf.Max(move.poison, move.vulnerable).ToString()
                    : move.armor.ToString();

            if (enemyIntentIcon != null)
            {
                var sprite = move.IsAttack ? intentAttackSprite
                    : debuffOnly ? intentDebuffSprite
                    : intentDefendSprite;
                if (sprite != null) enemyIntentIcon.sprite = sprite;
            }
        }

        // Daca Mana Root / Mana Text nu sunt setate in Inspector, contorul de mana se face din cod:
        // copiem iconita de energie (cu textul ei), o punem dedesubt si ii schimbam imaginea.
        // Refresh() il ascunde la eroii fara mana.
        private void EnsureManaCounter()
        {
            if (manaText != null || energyText == null) return;

            var energyIcon = energyText.transform.parent as RectTransform;
            if (energyIcon == null || energyIcon.GetComponent<Canvas>() != null) return;

            var copy = Instantiate(energyIcon.gameObject, energyIcon.parent);
            copy.name = "Mana (auto)";
            var rect = (RectTransform)copy.transform;
            rect.anchoredPosition = energyIcon.anchoredPosition + new Vector2(0f, -(energyIcon.rect.height + manaCounterSpacing));

            var image = copy.GetComponent<Image>();
            if (image != null)
            {
                var sprite = Resources.Load<Sprite>("DeckBound/icon_mana");
                if (sprite != null) image.sprite = sprite;
                else image.color = new Color(0.45f, 0.65f, 1f); // fara sprite: energia colorata in albastru
            }

            manaText = copy.GetComponentInChildren<TMP_Text>(true);
            manaRoot = copy;
        }

        // Refoloseste CardView-urile existente in loc sa le distruga la fiecare refresh.
        private void RefreshHand()
        {
            var hand = combat.Deck.Hand;
            activeViews.Clear();

            while (cardViews.Count < hand.Count)
                cardViews.Add(Instantiate(cardPrefab, handContainer));

            for (int i = 0; i < cardViews.Count; i++)
            {
                var view = cardViews[i];
                bool used = i < hand.Count;
                view.gameObject.SetActive(used);
                if (!used) continue;

                view.Bind(hand[i], OnCardClicked);
                view.ShowCost(combat.EffectiveCost(hand[i]));
                view.SetPlayable(combat.CanPlay(hand[i]));
                activeViews.Add(view);
            }

            if (handLayout != null) handLayout.SetCards(activeViews);
        }

        private void OnCardClicked(Card card)
        {
            // In evantai cartile se suprapun; jucam cartea ridicata, nu cea de sub ea.
            if (handLayout != null && handLayout.Hovered != null) card = handLayout.Hovered.Card;
            combat.PlayCard(card);
        }
    }
}

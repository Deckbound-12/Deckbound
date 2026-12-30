using System;
using DeckBound.Combat;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DeckBound.UI
{
    // Se pune pe root-ul prefabului Card. Afiseaza o carte si trimite click-ul la CombatUI.
    // Pozitia, rotatia si scala sunt controlate de HandLayout.
    public class CardView : MonoBehaviour, IPointerClickHandler
    {
        [Header("Referinte din prefab")]
        [SerializeField] private Image artImage;
        [SerializeField] private Image frameImage;
        [SerializeField] private TMP_Text costText;
        [Tooltip("Optional, daca prefabul are text pentru nume.")]
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text descriptionText;

        [Header("Mana (optional)")]
        [Tooltip("Bula de mana de pe rama (ex. ManaCost). Se ascunde la cartile fara cost de mana.")]
        [SerializeField] private GameObject manaCostRoot;
        [SerializeField] private TMP_Text manaCostText;

        [Header("Rame pe tip")]
        [SerializeField] private Sprite attackFrame;
        [SerializeField] private Sprite skillFrame;

        [Header("Feedback")]
        [SerializeField, Range(0f, 1f)] private float unplayableAlpha = 0.5f;

        private CanvasGroup canvasGroup;
        private Action<Card> onClicked;
        private bool playable;

        public Card Card { get; private set; }
        public TMP_Text DescriptionText => descriptionText;

        // Nu in Awake: Awake nu ruleaza daca obiectul e creat sub un parinte inactiv.
        private CanvasGroup Group
        {
            get
            {
                if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
                if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
                return canvasGroup;
            }
        }

        public void Bind(Card card, Action<Card> onClick)
        {
            Card = card;
            onClicked = onClick;

            if (artImage != null && card.Data.art != null) artImage.sprite = card.Data.art;
            if (frameImage != null)
            {
                var frame = card.Data.type == CardType.Attack ? attackFrame : skillFrame;
                if (frame != null) frameImage.sprite = frame;
            }
            if (costText != null) costText.text = card.Cost.ToString();
            if (manaCostRoot == null && card.ManaCost > 0) CreateManaBubble();
            if (manaCostRoot != null) manaCostRoot.SetActive(card.ManaCost > 0);
            if (manaCostText != null) manaCostText.text = card.ManaCost.ToString();
            if (nameText != null)
            {
                // Cartile cu upgrade ("Strike+") au numele verde, ca in Slay the Spire.
                if (!nameColorSaved) { nameColor = nameText.color; nameColorSaved = true; }
                nameText.text = card.Name;
                nameText.color = card.Data.upgraded ? UpgradedColor : nameColor;
            }
            ShowCost(card.Cost);
            // In party: deasupra cartii scrie al cui erou e.
            SetOwnerLabel(card.Owner != null && RunState.Party.Count > 1 ? card.Owner.DisplayName : null);
            if (descriptionText != null)
            {
                // Fara bula de mana pe prefab, costul de mana apare in text, ca sa nu fie ascuns.
                string text = card.Description;
                if (manaCostRoot == null && card.ManaCost > 0) text = $"Costs {card.ManaCost} Mana. {text}";
                descriptionText.text = Keywords.Highlight(text);
            }
        }

        // Daca prefabul nu are bula de mana, o facem din cod: imaginea card_mana_bubble
        // pusa pe rama sub bula de energie (la 48,128 px din rama de 400x560), cu o copie a textului de cost.
        private void CreateManaBubble()
        {
            if (frameImage == null) return;

            var bubble = new GameObject("ManaCost (auto)", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)bubble.transform;
            rect.SetParent(frameImage.rectTransform, false);
            rect.anchorMin = rect.anchorMax = new Vector2(48f / 400f, 1f - 128f / 560f);
            rect.anchoredPosition = Vector2.zero;
            float scale = frameImage.rectTransform.rect.width / 400f;
            rect.sizeDelta = new Vector2(84f, 84f) * scale;

            var image = bubble.GetComponent<Image>();
            image.raycastTarget = false;
            var sprite = Resources.Load<Sprite>("DeckBound/card_mana_bubble");
            if (sprite != null) image.sprite = sprite;
            else image.color = new Color(0.25f, 0.45f, 0.95f);

            if (costText != null)
            {
                var text = Instantiate(costText, rect);
                text.name = "ManaCostText";
                text.raycastTarget = false;
                text.alignment = TextAlignmentOptions.Center;
                // Textul de cost din prefab are margini mari; fara asta cifra iese in stanga bulei.
                text.margin = Vector4.zero;
                var textRect = text.rectTransform;
                textRect.anchorMin = Vector2.zero;
                textRect.anchorMax = Vector2.one;
                textRect.pivot = new Vector2(0.5f, 0.5f);
                textRect.anchoredPosition = Vector2.zero;
                textRect.sizeDelta = Vector2.zero;
                textRect.localRotation = Quaternion.identity;
                textRect.localScale = Vector3.one;
                manaCostText = text;
            }

            // O mutam pe root-ul cartii, ultima, ca sa fie desenata peste arta si rama.
            rect.SetParent(transform, true);
            rect.SetAsLastSibling();
            manaCostRoot = bubble;
        }

        private TMP_Text ownerLabel;
        private Color nameColor = Color.white;
        private bool nameColorSaved;
        private Color costColor = Color.white;
        private bool costColorSaved;
        private static readonly Color UpgradedColor = new Color(0.5f, 1f, 0.45f);

        // Costul real (dupa relicve/pasive). Daca e mai mic decat cel tiparit, cifra devine verde.
        public void ShowCost(int cost)
        {
            if (costText == null || Card == null) return;
            if (!costColorSaved) { costColor = costText.color; costColorSaved = true; }
            costText.text = cost.ToString();
            costText.color = cost < Card.Cost ? UpgradedColor : costColor;
        }

        private void SetOwnerLabel(string owner)
        {
            if (string.IsNullOrEmpty(owner))
            {
                if (ownerLabel != null) ownerLabel.gameObject.SetActive(false);
                return;
            }
            if (ownerLabel == null)
            {
                var rect = new GameObject("Owner (auto)", typeof(RectTransform)).GetComponent<RectTransform>();
                rect.SetParent(transform, false);
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
                rect.anchoredPosition = new Vector2(0f, 22f);
                rect.sizeDelta = new Vector2(360f, 44f);
                ownerLabel = rect.gameObject.AddComponent<TextMeshProUGUI>();
                ownerLabel.alignment = TextAlignmentOptions.Center;
                ownerLabel.fontSize = 32;
                ownerLabel.fontStyle = FontStyles.Bold;
                ownerLabel.color = new Color(0.93f, 0.78f, 0.42f);
                ownerLabel.outlineWidth = 0.25f;
                ownerLabel.outlineColor = Color.black;
                ownerLabel.raycastTarget = false;
            }
            ownerLabel.gameObject.SetActive(true);
            ownerLabel.text = owner;
        }

        public void SetPlayable(bool value)
        {
            playable = value;
            Group.alpha = value ? 1f : unplayableAlpha;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (playable && Card != null) onClicked?.Invoke(Card);
        }
    }
}

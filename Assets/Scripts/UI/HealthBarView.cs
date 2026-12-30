using DeckBound.Combat;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DeckBound.UI
{
    // Bara de HP + armura pentru un Combatant (erou sau inamic).
    public class HealthBarView : MonoBehaviour
    {
        [SerializeField] private Combatant target;

        [Header("HP")]
        [Tooltip("Image cu Image Type = Filled, Fill Method = Horizontal (bar_fill.png).")]
        [SerializeField] private Image fillImage;
        [SerializeField] private TMP_Text hpText;
        [SerializeField] private Color hpColor = new Color(0.75f, 0.12f, 0.12f);
        [Tooltip("Culoarea barei cand combatantul are armura.")]
        [SerializeField] private Color armoredColor = new Color(0.35f, 0.55f, 0.8f);
        [SerializeField, Min(0f)] private float fillSpeed = 3f; // 0 = instant

        [Header("Armura (optional)")]
        [Tooltip("Obiectul cu iconita de armura; se ascunde cand armura e 0.")]
        [SerializeField] private GameObject armorRoot;
        [SerializeField] private TMP_Text armorText;

        [Header("Poison (optional)")]
        [Tooltip("Obiectul cu iconita de poison; se ascunde cand poison e 0.")]
        [SerializeField] private GameObject poisonRoot;
        [SerializeField] private TMP_Text poisonText;

        [Header("Focus (optional, pentru erou)")]
        [SerializeField] private GameObject focusRoot;
        [SerializeField] private TMP_Text focusText;

        [Header("Vulnerable (optional)")]
        [SerializeField] private GameObject vulnerableRoot;
        [SerializeField] private TMP_Text vulnerableText;

        [Header("Dread (se face din cod)")]
        [Tooltip("Culoarea portiunii de Dread, desenata peste bara de HP de la stanga. Daca trece de capatul HP-ului, eroul e in pericol.")]
        [SerializeField] private Color dreadColor = new Color(0.5f, 0.2f, 0.85f, 0.85f);

        private float targetFill = 1f;
        private Image dreadFill;

        // In party eroii se muta si se micsoreaza, deci iconitele de Focus/Vulnerable puse in scena
        // deasupra eroului solo ar ajunge pe alt erou. Le punem langa bara: Focus deasupra armurii, Vulnerable deasupra poison-ului.
        public void MoveStatusIconsNextToBar()
        {
            PlaceIcon(focusRoot, armorRoot, -233.5f);
            PlaceIcon(vulnerableRoot, poisonRoot, 240.5f);
        }

        private void PlaceIcon(GameObject icon, GameObject below, float fallbackX)
        {
            if (icon == null) return;
            var rect = icon.transform as RectTransform;
            if (rect == null || rect.parent != transform) return;
            var belowRect = below != null ? below.transform as RectTransform : null;
            float x = belowRect != null && belowRect.parent == transform ? belowRect.anchoredPosition.x : fallbackX;
            float y = belowRect != null && belowRect.parent == transform ? belowRect.anchoredPosition.y : 0f;
            rect.anchoredPosition = new Vector2(x, y + 80f);
        }

        public void SetTarget(Combatant combatant)
        {
            if (target != null) target.OnChanged -= Refresh;
            target = combatant;
            if (isActiveAndEnabled && target != null) target.OnChanged += Refresh;
            Refresh();
        }

        private bool textStyled;

        // Cifrele de HP: albe cu contur negru, ca sa se citeasca si pe partea goala (inchisa) a barei.
        private void StyleHpText()
        {
            if (textStyled || hpText == null) return;
            textStyled = true;
            hpText.color = Color.white;
            hpText.fontStyle |= TMPro.FontStyles.Bold;
            hpText.outlineWidth = 0.25f;
            hpText.outlineColor = new Color32(0, 0, 0, 255);
        }

        private void OnEnable()
        {
            StyleHpText();
            if (target != null) target.OnChanged += Refresh;
            Refresh();
            if (fillImage != null) fillImage.fillAmount = targetFill;
        }

        private void OnDisable()
        {
            if (target != null) target.OnChanged -= Refresh;
        }

        private void Update()
        {
            if (fillImage == null) return;
            // Dread peste HP: portiunia de Dread clipeste.
            if (dreadFill != null && target != null)
            {
                var c = dreadColor;
                if (target.IsDoomed) c.a *= 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.time * 5f));
                dreadFill.color = c;
            }
            fillImage.fillAmount = fillSpeed > 0f
                ? Mathf.MoveTowards(fillImage.fillAmount, targetFill, fillSpeed * Time.deltaTime)
                : targetFill;
        }

        private void Refresh()
        {
            if (target == null) return;

            targetFill = target.MaxHp > 0 ? (float)target.CurrentHp / target.MaxHp : 0f;
            if (fillImage != null) fillImage.color = target.Armor > 0 ? armoredColor : hpColor;
            if (hpText != null) hpText.text = $"{target.CurrentHp}/{target.MaxHp}";

            if (armorRoot != null) armorRoot.SetActive(target.Armor > 0);
            if (armorText != null) armorText.text = target.Armor.ToString();

            if (poisonRoot != null) poisonRoot.SetActive(target.Poison > 0);
            if (poisonText != null) poisonText.text = target.Poison.ToString();

            if (focusRoot != null) focusRoot.SetActive(target.Focus > 0);
            if (focusText != null) focusText.text = target.Focus.ToString();

            if (vulnerableRoot != null) vulnerableRoot.SetActive(target.Vulnerable > 0);
            if (vulnerableText != null) vulnerableText.text = target.Vulnerable.ToString();

            RefreshDread();
        }

        // Dread = o bara mov peste bara de HP, de la stanga, cat Dread / Max HP.
        // Daca bara mov trece de capatul celei rosii, Dread > HP: eroul moare la finalul turei.
        private void RefreshDread()
        {
            int dread = target.Dread;
            if (dread <= 0 && dreadFill == null) return;
            EnsureDreadFill();
            if (dreadFill == null) return;
            dreadFill.gameObject.SetActive(dread > 0);
            dreadFill.fillAmount = target.MaxHp > 0 ? Mathf.Clamp01((float)dread / target.MaxHp) : 0f;
        }

        private void EnsureDreadFill()
        {
            if (dreadFill != null || fillImage == null) return;
            var parent = fillImage.transform.parent;
            // O bara copiata (alt erou) are deja copilul DreadFill.
            var existing = parent != null ? parent.Find("DreadFill") : null;
            if (existing != null)
            {
                dreadFill = existing.GetComponent<Image>();
                return;
            }

            var go = new GameObject("DreadFill", typeof(RectTransform), typeof(Image));
            go.layer = fillImage.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            var source = (RectTransform)fillImage.transform;
            rect.anchorMin = source.anchorMin;
            rect.anchorMax = source.anchorMax;
            rect.pivot = source.pivot;
            rect.anchoredPosition = source.anchoredPosition;
            rect.sizeDelta = source.sizeDelta;
            rect.localScale = source.localScale;
            rect.localRotation = source.localRotation;
            // Imediat dupa bara rosie: peste ea, dar sub textul cu HP.
            rect.SetSiblingIndex(fillImage.transform.GetSiblingIndex() + 1);

            dreadFill = go.GetComponent<Image>();
            dreadFill.sprite = fillImage.sprite;
            dreadFill.type = Image.Type.Filled;
            dreadFill.fillMethod = fillImage.fillMethod;
            dreadFill.fillOrigin = fillImage.fillOrigin;
            dreadFill.color = dreadColor;
            dreadFill.raycastTarget = false;
        }
    }
}

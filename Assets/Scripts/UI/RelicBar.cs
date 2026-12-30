using System;
using DeckBound.Combat;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DeckBound.UI
{
    // Relicvele run-ului, construite din cod (nu trebuie pus nimic in scena):
    // - un rand de cercuri colorate in coltul din stanga-sus (harta si lupta), cu descrierea la hover;
    // - optiunile mari de pe ecranul de dupa elite.
    // Iconitele sunt placeholder: cerc colorat + initialele relicvei.
    public static class RelicBar
    {
        private const float ChipSize = 62f;
        private const float ChipSpacing = 72f;

        // Randul cu relicve. Returneaza null daca nu ai inca nicio relicva.
        // topOffset: cat de jos fata de marginea de sus (pe harta e mai jos, sub textul cu party-ul).
        public static RectTransform Create(Transform parent, float topOffset = 30f)
        {
            if (RunState.OwnedRelics.Count == 0) return null;

            var row = RunUI.CreateRect("Relics (auto)", parent);
            row.anchorMin = row.anchorMax = new Vector2(0f, 1f);
            row.pivot = new Vector2(0f, 1f);
            row.anchoredPosition = new Vector2(30f, -topOffset);
            row.sizeDelta = new Vector2(ChipSpacing * RunState.OwnedRelics.Count, ChipSize);
            row.localScale = Vector3.one;
            row.localRotation = Quaternion.identity;

            for (int i = 0; i < RunState.OwnedRelics.Count; i++)
            {
                var info = Relics.Get(RunState.OwnedRelics[i]);
                if (info == null) continue;
                var chip = CreateIcon(row, info, ChipSize);
                chip.anchorMin = chip.anchorMax = new Vector2(0f, 0.5f);
                chip.anchoredPosition = new Vector2(ChipSize / 2f + i * ChipSpacing, 0f);
                chip.gameObject.AddComponent<RelicTooltip>().Init(info);
            }
            return row;
        }

        // Cerc colorat cu initialele relicvei ("Anchor Stone" -> "AS").
        public static RectTransform CreateIcon(Transform parent, RelicInfo info, float size)
        {
            var image = RunUI.CreateImage(parent, "Relic " + info.name, Vector2.zero, new Vector2(size, size), info.color, RunUI.Circle);
            var outline = image.gameObject.AddComponent<Outline>();
            outline.effectColor = Color.black;
            outline.effectDistance = new Vector2(3, -3);
            var letters = RunUI.CreateText(image.rectTransform, Initials(info.name), size * 0.42f, Color.black, Vector2.zero, new Vector2(size, size));
            letters.fontStyle = FontStyles.Bold;
            return image.rectTransform;
        }

        // O optiune pe ecranul de recompensa de la elite: iconita mare, nume, descriere, buton.
        public static void CreateOption(Transform parent, RelicInfo info, Vector2 position, Action onPick)
        {
            var panel = RunUI.CreateImage(parent, "RelicOption " + info.name, position, new Vector2(430, 470), new Color(0.13f, 0.1f, 0.09f, 0.95f));
            var outline = panel.gameObject.AddComponent<Outline>();
            outline.effectColor = RunUI.Gold;
            outline.effectDistance = new Vector2(3, -3);

            var icon = CreateIcon(panel.rectTransform, info, 140f);
            icon.anchoredPosition = new Vector2(0, 120);

            var name = RunUI.CreateText(panel.rectTransform, info.name, 40, RunUI.Gold, new Vector2(0, 10), new Vector2(400, 60));
            name.fontStyle = FontStyles.Bold;
            var desc = RunUI.CreateText(panel.rectTransform, Keywords.Highlight(info.description), 28, RunUI.Bone, new Vector2(0, -85), new Vector2(380, 130));
            desc.richText = true;

            RunUI.CreateButton(panel.rectTransform, "Take", new Vector2(0, -190), () => onPick(), 220);
        }

        private static string Initials(string name)
        {
            var parts = name.Replace("'s", "").Split(' ');
            string result = "";
            foreach (var p in parts) if (p.Length > 0) result += char.ToUpperInvariant(p[0]);
            return result.Length > 2 ? result.Substring(0, 2) : result;
        }
    }

    // Hover pe o relicva din rand: apare numele si descrierea sub ea.
    public class RelicTooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private RelicInfo info;
        private RectTransform panel;

        public void Init(RelicInfo relic) => info = relic;

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (info == null) return;
            if (panel == null)
            {
                var image = RunUI.CreateImage(transform, "Tooltip", Vector2.zero, new Vector2(460, 150), new Color(0.06f, 0.05f, 0.05f, 0.95f));
                image.raycastTarget = false;
                panel = image.rectTransform;
                panel.anchorMin = panel.anchorMax = new Vector2(0f, 0f);
                panel.pivot = new Vector2(0f, 1f);
                panel.anchoredPosition = new Vector2(0f, -10f);
                var outline = image.gameObject.AddComponent<Outline>();
                outline.effectColor = RunUI.Gold;

                var text = RunUI.CreateText(panel, $"<b><color=#e8c56a>{info.name}</color></b>\n{Keywords.Highlight(info.description)}", 26, RunUI.Bone, Vector2.zero, Vector2.zero);
                RunUI.Stretch(text.rectTransform);
                text.rectTransform.offsetMin = new Vector2(16, 10);
                text.rectTransform.offsetMax = new Vector2(-16, -10);
                text.alignment = TextAlignmentOptions.TopLeft;
                text.richText = true;
            }
            panel.gameObject.SetActive(true);
            transform.SetAsLastSibling(); // peste celelalte relicve din rand
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (panel != null) panel.gameObject.SetActive(false);
        }
    }
}

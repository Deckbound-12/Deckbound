using System.Collections.Generic;
using DeckBound.Combat;
using TMPro;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DeckBound.UI
{
    // Party-ul in lupta: bara de HP pentru fiecare erou, pe cine ataca inamicul (TARGETED)
    // si cine primeste Armor/Heal din carti (BLOCK). Click pe un erou = Block-ul merge la el.
    // CombatUI il adauga singur; nu trebuie pus nimic in scena.
    public class PartyCombatView : MonoBehaviour
    {
        private Vector2 firstBarHome;

        private CombatManager combat;
        private HealthBarView firstBar;
        private readonly List<HealthBarView> bars = new List<HealthBarView>();
        private readonly List<TMP_Text> labels = new List<TMP_Text>();
        private TMP_Text hint;
        private Canvas canvas;

        private HealthBarView enemyBar;
        private GameObject enemyIntent;
        private bool enemyPlaced;

        public void Init(CombatManager combat, HealthBarView heroBar, HealthBarView enemyBar = null, GameObject enemyIntent = null)
        {
            this.combat = combat;
            firstBar = heroBar;
            this.enemyBar = enemyBar;
            this.enemyIntent = enemyIntent;
            canvas = heroBar != null ? heroBar.GetComponentInParent<Canvas>() : null;
            combat.OnCombatChanged += Refresh;
        }

        private void OnDestroy()
        {
            if (combat != null) combat.OnCombatChanged -= Refresh;
        }

        private void Update()
        {
            if (combat == null || firstBar == null) return;
            if (bars.Count < combat.Party.Count) Build();
            // Cu mai multi inamici, barele lor le aseaza EnemyGroupView.
            if (!enemyPlaced && combat.State != CombatState.NotStarted && combat.Enemies.Count <= 1) PlaceEnemyBar();
            HandleClick();
        }

        private void Build()
        {
            var party = combat.Party;
            // Mai multi eroi = bare mai mici, la fel ca eroii (copiile se fac dupa, deci au si ele scara asta).
            var firstRect = (RectTransform)firstBar.transform;
            if (party.Count > 1 && bars.Count == 0)
            {
                firstBarHome = firstRect.anchoredPosition;
                firstRect.localScale *= combat.PartyScale;
                firstBar.MoveStatusIconsNextToBar(); // inainte de copiere, ca si copiile sa le aiba langa bara
            }

            // Intai copiile barelor (inainte sa punem etichete, ca sa nu se copieze si ele).
            while (bars.Count < party.Count)
            {
                int i = bars.Count;
                HealthBarView bar = i == 0 ? firstBar : Instantiate(firstBar, firstBar.transform.parent);
                if (i > 0)
                {
                    bar.name = $"HealthBar {party[i].DisplayName}";
                    // Langa bara originala in ierarhie, deci inaintea obiectului Hand: cartea ridicata ramane deasupra.
                    bar.transform.SetSiblingIndex(firstBar.transform.GetSiblingIndex() + 1);
                    bar.SetTarget(party[i]);
                }
                if (party.Count > 1)
                {
                    // Fiecare bara sta sub eroul ei: aceeasi distanta fata de locul initial ca eroul (canvas in Screen Space - Camera).
                    var parent = firstRect.parent;
                    var worldOffset = party[i].transform.position - combat.PartyOrigin;
                    var localOffset = parent != null ? (Vector2)parent.InverseTransformVector(worldOffset) : (Vector2)worldOffset;
                    ((RectTransform)bar.transform).anchoredPosition = firstBarHome + localOffset;
                }
                bars.Add(bar);
            }

            while (labels.Count < bars.Count)
            {
                var label = RunUI.CreateText(bars[labels.Count].transform, "", 26, RunUI.Bone, new Vector2(0, 65), new Vector2(700, 40));
                label.richText = true;
                label.alignment = TextAlignmentOptions.Bottom; // randul cu pasiva creste in sus, nu peste bara
                label.textWrappingMode = TextWrappingModes.NoWrap; // altfel "TARGETED  BLOCK" se rupea pe doua randuri
                label.fontStyle = FontStyles.Bold;
                label.outlineWidth = 0.2f;
                label.outlineColor = Color.black;
                labels.Add(label);
            }

            if (party.Count > 1 && hint == null)
            {
                hint = RunUI.CreateText(firstBar.transform, "Click a hero to send Block and Heal to them.", 22, RunUI.Bone, new Vector2(0, -55), new Vector2(520, 34));
                hint.alignment = TextAlignmentOptions.Left;
            }
            Refresh();
        }

        // Inamicii mariti (elite, boss) ajung cu capul in bara de HP: o urcam deasupra lor,
        // impreuna cu intentia, dar nu mai sus decat incape intentia pe ecran.
        private void PlaceEnemyBar()
        {
            enemyPlaced = true;
            var cam = Camera.main;
            var sprite = combat.Enemy != null ? combat.Enemy.GetComponentInChildren<SpriteRenderer>() : null;
            if (enemyBar == null || sprite == null || cam == null || !cam.orthographic) return;

            var barTransform = enemyBar.transform;
            float wanted = sprite.bounds.max.y + 0.25f;
            float intentGap = enemyIntent != null ? enemyIntent.transform.position.y - barTransform.position.y : 0f;
            float maxY = cam.transform.position.y + cam.orthographicSize - 0.6f - Mathf.Max(0f, intentGap);
            float target = Mathf.Min(wanted, maxY);
            float delta = target - barTransform.position.y;
            if (delta <= 0f) return; // inamicii normali raman unde i-ai pus in scena

            barTransform.position += new Vector3(0f, delta, 0f);
            if (enemyIntent != null) enemyIntent.transform.position += new Vector3(0f, delta, 0f);
        }

        private void Refresh()
        {
            var party = combat.Party;
            bool showTags = party.Count > 1;
            for (int i = 0; i < bars.Count && i < party.Count; i++)
            {
                var member = party[i];
                string text = member.DisplayName;
                if (member.IsDead) text = $"<color=#888888>{member.DisplayName} (fallen)</color>";
                else if (showTags)
                {
                    int hits = combat.TimesTargeted(member);
                    if (hits > 0 && combat.State == CombatState.PlayerTurn)
                        text += hits > 1 ? $"  <color=#ff5a4a>TARGETED x{hits}</color>" : "  <color=#ff5a4a>TARGETED</color>";
                    if (member == combat.GuardTarget) text += "  <color=#7fb2ff>BLOCK</color>";
                }
                // Starea pasivei (Frenzy 2/3, Patience...) pe al doilea rand, mai mic.
                string passive = combat.PassiveStatus(member);
                bool showPassive = !string.IsNullOrEmpty(passive)
                    && (combat.State == CombatState.PlayerTurn || combat.State == CombatState.EnemyTurn);
                string line = showTags || member.IsDead ? text : "";
                if (showPassive) line = (line.Length > 0 ? line + "\n" : "") + $"<size=20><color=#e8c56a>{passive}</color></size>";
                // Dread (faza 2 a boss-ului): cat are, si avertisment daca a trecut de HP.
                if (member.Dread > 0 && !member.IsDead)
                {
                    string dread = member.IsDoomed
                        ? $"<color=#ff5a4a>Dread {member.Dread} > {member.CurrentHp} HP: dies at end of turn!</color>"
                        : $"<color=#c78cff>Dread {member.Dread} / {member.CurrentHp} HP</color>";
                    line = (line.Length > 0 ? line + "\n" : "") + $"<size=22>{dread}</size>";
                }
                labels[i].text = line;

                var sprite = member.GetComponentInChildren<SpriteRenderer>();
                if (sprite != null)
                {
                    var c = sprite.color;
                    c.a = member.IsDead ? 0.3f : 1f;
                    sprite.color = c;
                }
            }
        }

        private void HandleClick()
        {
            if (combat.Party.Count < 2 || combat.State != CombatState.PlayerTurn) return;
            if (!PointerPressed(out var screen)) return;

            var cam = Camera.main;
            var uiCam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            for (int i = 0; i < combat.Party.Count; i++)
            {
                var member = combat.Party[i];
                if (member.IsDead) continue;

                bool hit = i < bars.Count && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)bars[i].transform, screen, uiCam);
                var sprite = member.GetComponentInChildren<SpriteRenderer>();
                if (!hit && sprite != null && cam != null)
                {
                    var world = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, Mathf.Abs(cam.transform.position.z - sprite.transform.position.z)));
                    var b = sprite.bounds;
                    hit = world.x >= b.min.x && world.x <= b.max.x && world.y >= b.min.y && world.y <= b.max.y;
                }
                if (hit)
                {
                    combat.SetGuardTarget(member);
                    return;
                }
            }
        }

        private static bool PointerPressed(out Vector2 screen)
        {
#if ENABLE_INPUT_SYSTEM
            screen = default;
            var mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return false;
            screen = mouse.position.ReadValue();
            return true;
#else
            screen = Input.mousePosition;
            return Input.GetMouseButtonDown(0);
#endif
        }
    }
}

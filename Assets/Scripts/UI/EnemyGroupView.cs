using System.Collections.Generic;
using DeckBound.Combat;
using TMPro;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DeckBound.UI
{
    // Inamicii in lupta: bara de HP si intentia pentru fiecare inamic, tinta aleasa (TARGET)
    // si pe cine ataca fiecare. Click pe un inamic = cartile cu o singura tinta il lovesc pe el.
    // CombatUI il adauga singur; nu trebuie pus nimic in scena.
    public class EnemyGroupView : MonoBehaviour
    {
        private const float DeadFadeSpeed = 2.5f;

        private CombatManager combat;
        private HealthBarView firstBar;
        private GameObject firstIntent;
        private Canvas canvas;
        private HandLayout hand;

        // Locul si marimea barei/intentiei din scena (ale primului inamic, cand e singur).
        private bool homeSaved;
        private Vector3 barHome, intentHome, barHomeScale, intentHomeScale;

        private readonly List<Enemy> builtFor = new List<Enemy>();
        private readonly List<HealthBarView> bars = new List<HealthBarView>();
        private readonly List<GameObject> intents = new List<GameObject>();
        private readonly List<IntentDisplay> intentDisplays = new List<IntentDisplay>();
        private readonly List<TMP_Text> labels = new List<TMP_Text>();
        private TMP_Text hint;

        public void Init(CombatManager combat, HealthBarView enemyBar, GameObject enemyIntent)
        {
            this.combat = combat;
            firstBar = enemyBar;
            firstIntent = enemyIntent;
            canvas = enemyBar != null ? enemyBar.GetComponentInParent<Canvas>() : null;
            hand = FindFirstObjectByType<HandLayout>();
            combat.OnCombatChanged += Refresh;
            // Locul din scena, salvat inainte ca PartyCombatView sa urce bara boss-ului.
            SaveHome();
        }

        private void SaveHome()
        {
            if (homeSaved || firstBar == null) return;
            homeSaved = true;
            barHome = firstBar.transform.position;
            barHomeScale = firstBar.transform.localScale;
            if (firstIntent != null)
            {
                intentHome = firstIntent.transform.position;
                intentHomeScale = firstIntent.transform.localScale;
            }
        }

        private void OnDestroy()
        {
            if (combat != null) combat.OnCombatChanged -= Refresh;
        }

        private void Update()
        {
            if (combat == null || firstBar == null || combat.State == CombatState.NotStarted) return;
            if (NeedsRebuild()) Build();
            FadeDeadEnemies();
            HandleClick();
        }

        private bool NeedsRebuild()
        {
            var enemies = combat.Enemies;
            if (enemies.Count != builtFor.Count) return true;
            for (int i = 0; i < enemies.Count; i++) if (enemies[i] != builtFor[i]) return true;
            return false;
        }

        private void Build()
        {
            SaveHome();

            // Stergem copiile vechi (lupta repornita in aceeasi scena, sau boss-ul a chemat ajutoare).
            for (int i = 1; i < bars.Count; i++) if (bars[i] != null) Destroy(bars[i].gameObject);
            for (int i = 1; i < intents.Count; i++) if (intents[i] != null) Destroy(intents[i]);
            foreach (var label in labels)
            {
                if (label == null) continue;
                // Destroy se face abia la finalul frame-ului: o scoatem acum de pe bara, ca sa nu fie copiata si ea.
                label.transform.SetParent(null, false);
                Destroy(label.gameObject);
            }
            bars.Clear();
            intents.Clear();
            intentDisplays.Clear();
            labels.Clear();
            builtFor.Clear();

            var enemies = combat.Enemies;
            builtFor.AddRange(enemies);
            bool group = enemies.Count > 1;

            for (int i = 0; i < enemies.Count; i++)
            {
                HealthBarView bar = firstBar;
                GameObject intent = firstIntent;
                if (i > 0)
                {
                    // Copiile se fac inainte de etichete, ca sa nu se copieze si ele.
                    bar = Instantiate(firstBar, firstBar.transform.parent);
                    bar.name = $"HealthBar {enemies[i].DisplayName} {i + 1}";
                    // Langa bara originala in ierarhie, deci inaintea obiectului Hand: cartea ridicata ramane deasupra.
                    bar.transform.SetSiblingIndex(firstBar.transform.GetSiblingIndex() + 1);
                    if (firstIntent != null)
                    {
                        intent = Instantiate(firstIntent, firstIntent.transform.parent);
                        intent.name = $"Intent {enemies[i].DisplayName} {i + 1}";
                        intent.transform.SetSiblingIndex(firstIntent.transform.GetSiblingIndex() + 1);
                        // Iconitele intentiei se fac din cod; cele copiate de la original le stergem.
                        foreach (Transform child in intent.GetComponentsInChildren<Transform>(true))
                            if (child != null && child.name == "IntentEntry") Destroy(child.gameObject);
                    }
                }
                bar.SetTarget(enemies[i]);
                bars.Add(bar);
                intents.Add(intent);
                intentDisplays.Add(i > 0 && intent != null ? intent.GetComponentInChildren<IntentDisplay>(true) : null);

                // Fiecare bara sta deasupra inamicului ei, micsorata ca el.
                // Un inamic singur ramane cu bara din scena (PartyCombatView o urca la elite si boss).
                if (!group) continue;
                // Boss-ul care a chemat ajutoare isi pastreaza bara (deja urcata deasupra lui).
                if (combat.KeepsSceneBar(enemies[i])) continue;
                float scale = combat.LayoutScaleOf(enemies[i]);
                Vector3 slot = enemies[i].transform.position;
                Place(bar.transform, barHome, barHomeScale, slot, scale);
                if (intent != null) Place(intent.transform, intentHome, intentHomeScale, slot, scale);
            }

            for (int i = 0; i < bars.Count; i++)
            {
                var label = RunUI.CreateText(bars[i].transform, "", 26, RunUI.Bone, new Vector2(0, -58), new Vector2(520, 40));
                label.richText = true;
                label.alignment = TextAlignmentOptions.Top;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.fontStyle = FontStyles.Bold;
                label.outlineWidth = 0.2f;
                label.outlineColor = Color.black;
                labels.Add(label);
            }

            if (group && hint == null)
            {
                var root = canvas != null ? canvas.rootCanvas.transform : firstBar.transform.parent;
                hint = RunUI.CreateText(root, "Click an enemy to choose who your attacks hit.", 24, RunUI.Bone, Vector2.zero, new Vector2(900, 36));
                var rect = hint.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
                rect.pivot = new Vector2(0.5f, 1f);
                rect.anchoredPosition = new Vector2(0, -88); // sub bannerul luptei
                hint.outlineWidth = 0.2f;
                hint.outlineColor = Color.black;
                rect.SetAsFirstSibling(); // Hand trebuie sa ramana ultimul copil al Canvas-ului
            }
            Refresh();
        }

        // Pozitia din scena era pentru un inamic singur, in locul primului inamic.
        // In grup: aceeasi distanta fata de picioarele inamicului, dar micsorata ca el.
        private void Place(Transform t, Vector3 home, Vector3 homeScale, Vector3 enemySlot, float scale)
        {
            var origin = combat.EnemyOrigin;
            t.position = new Vector3(enemySlot.x + (home.x - origin.x) * scale, enemySlot.y + (home.y - origin.y) * scale, home.z);
            t.localScale = homeScale * scale;
        }

        private void Refresh()
        {
            if (combat == null || bars.Count == 0) return;
            var enemies = combat.Enemies;
            bool fighting = combat.State == CombatState.PlayerTurn || combat.State == CombatState.EnemyTurn;
            int alive = combat.AliveEnemyCount();
            bool showTargets = alive > 1 && combat.State == CombatState.PlayerTurn;
            bool showWho = combat.Party.Count > 1 && combat.State == CombatState.PlayerTurn;

            for (int i = 0; i < bars.Count && i < enemies.Count; i++)
            {
                var e = enemies[i];
                if (bars[i] != null) bars[i].gameObject.SetActive(!e.IsDead);

                // Intentia primului inamic o actualizeaza CombatUI; pe ale copiilor le facem aici.
                if (i > 0 && intents[i] != null)
                {
                    intents[i].SetActive(fighting && !e.IsDead);
                    if (intentDisplays[i] != null && !e.IsDead) intentDisplays[i].Show(e.NextMove);
                }

                string text = "";
                if (!e.IsDead)
                {
                    if (showTargets && e == combat.TargetEnemy) text = "<color=#ffd24a>TARGET</color>";
                    var move = e.NextMove;
                    bool hits = move != null && move.AffectsHero;
                    string who = move != null && move.dreadAllHeroes ? "ALL" : e.Target != null ? e.Target.DisplayName : null;
                    if (showWho && hits && who != null)
                        text += (text.Length > 0 ? "  " : "") + $"<size=22><color=#ff8a7a>-> {who}</color></size>";
                }
                if (i < labels.Count && labels[i] != null) labels[i].text = text;
            }

            if (hint != null) hint.gameObject.SetActive(showTargets);
        }

        // Inamicii morti dispar incet.
        private void FadeDeadEnemies()
        {
            foreach (var e in combat.Enemies)
            {
                if (e == null || !e.IsDead) continue;
                // Animatia de moarte (CombatFeedback) se ocupa singura de disparitie.
                if (CombatFeedback.IsPlayingDeath(e)) continue;
                foreach (var sprite in e.GetComponentsInChildren<SpriteRenderer>())
                {
                    var c = sprite.color;
                    if (c.a <= 0f) continue;
                    c.a = Mathf.MoveTowards(c.a, 0f, DeadFadeSpeed * Time.deltaTime);
                    sprite.color = c;
                }
            }
        }

        private void HandleClick()
        {
            if (combat.State != CombatState.PlayerTurn || combat.AliveEnemyCount() < 2) return;
            if (!PointerPressed(out var screen)) return;
            // Click pe o carte din mana (care poate acoperi un inamic): nu schimbam tinta.
            if (hand != null && hand.Hovered != null) return;

            var cam = Camera.main;
            var uiCam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            var enemies = combat.Enemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                var e = enemies[i];
                if (e.IsDead) continue;

                bool hit = i < bars.Count && bars[i] != null
                    && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)bars[i].transform, screen, uiCam);
                var sprite = e.GetComponentInChildren<SpriteRenderer>();
                if (!hit && sprite != null && cam != null)
                {
                    var world = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, Mathf.Abs(cam.transform.position.z - sprite.transform.position.z)));
                    // Cadrele au mult spatiu gol in jur: luam doar mijlocul sprite-ului.
                    var b = sprite.bounds;
                    float halfW = b.extents.x * 0.6f;
                    hit = world.x >= b.center.x - halfW && world.x <= b.center.x + halfW
                        && world.y >= b.min.y + b.size.y * 0.1f && world.y <= b.max.y - b.size.y * 0.1f;
                }
                if (hit)
                {
                    combat.SetTargetEnemy(e);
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

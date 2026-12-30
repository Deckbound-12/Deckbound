using System.Collections.Generic;
using UnityEngine;

namespace DeckBound.Combat
{
    // Inamic cu un pattern de mutari care se repeta in bucla (1, 2, 3, 1, 2, 3...).
    // Mutarile se editeaza din Inspector, in lista Moves.
    public class Enemy : Combatant
    {
        [Header("Pattern")]
        [Tooltip("Mutarile, in ordine. Dupa ultima se reia de la prima.")]
        [SerializeField] private List<EnemyMove> moves = new List<EnemyMove>
        {
            new EnemyMove("Slash", 4),
            new EnemyMove("Rend", 6),
            new EnemyMove("Reap", 8),
        };

        [Tooltip("Bifat: armura ramane de la o tura la alta. Debifat: dispare la inceputul turei inamicului.")]
        [SerializeField] private bool keepArmorBetweenTurns = true;

        private int moveIndex;
        private int startMove;

        public bool KeepArmorBetweenTurns => keepArmorBetweenTurns;

        // Eroul pe care il ataca tura asta (il alege CombatManager la inceputul turei party-ului).
        public Combatant Target { get; set; }

        // Mutarea pe care o va face in tura lui (ce arata intentia).
        public EnemyMove NextMove => moves.Count > 0 ? moves[moveIndex % moves.Count] : null;
        public string IntentText => NextMove != null ? NextMove.IntentText : "Waits";

        // Valori implicite cand adaugi componenta in Inspector.
        private void Reset()
        {
            displayName = "Cultist";
            maxHp = 20;
            moves = new List<EnemyMove>
            {
                new EnemyMove("Slash", 4),
                new EnemyMove("Rend", 6),
                new EnemyMove("Reap", 8),
            };
        }

        private SpriteRenderer spriteRenderer;
        private Vector3 baseScale;
        private Vector3 basePosition;
        private Color baseColor;
        private bool visualsSaved;

        // Unde stau sprite sheet-urile inamicilor (in Assets/Resources).
        public const string SpriteFolder = "DeckBound/Enemies/";
        public const float IdleFramesPerSecond = 6f;

        [Header("Animatie de atac")]
        [Tooltip("Cat sta fiecare cadru de atac: pregatire, lovitura (secunde).")]
        [SerializeField] private float[] attackFrameDurations = { 0.18f, 0.32f };
        [Tooltip("Cat inainteaza spre erou cand loveste.")]
        [SerializeField, Min(0f)] private float lungeDistance = 0.7f;

        private SpriteFrameAnimator frameAnimator;
        private Sprite[] attackFrames = new Sprite[0];
        private Vector3 restPosition;
        private Coroutine attackRoutine;

        // "Plague Ghoul" -> "enemy_plague_ghoul"
        public static string SpriteSheetName(string enemyName) =>
            "enemy_" + (enemyName ?? "").Trim().ToLowerInvariant().Replace(' ', '_');

        // Cadrele de idle ale inamicului, in ordine (enemy_x_0 ... enemy_x_3). Gol daca nu exista sprite.
        public static Sprite[] LoadIdleFrames(string enemyName) => LoadSheet(SpriteSheetName(enemyName));

        // Cadrele de atac (enemy_x_attack: pregatire + lovitura). Gol daca nu exista.
        public static Sprite[] LoadAttackFrames(string enemyName) => LoadSheet(SpriteSheetName(enemyName) + "_attack");

        private static Sprite[] LoadSheet(string sheetName)
        {
            var frames = Resources.LoadAll<Sprite>(SpriteFolder + sheetName);
            System.Array.Sort(frames, (a, b) => string.CompareOrdinal(a.name, b.name));
            return frames;
        }

        // Locul si marimea inamicului in grup (CombatManager il aseaza inainte de ApplyEncounter).
        public void SetHome(Vector3 localPosition, Vector3 localScale)
        {
            SaveVisuals();
            basePosition = localPosition;
            baseScale = localScale;
            transform.localPosition = localPosition;
            transform.localScale = localScale;
        }

        private void SaveVisuals()
        {
            if (visualsSaved) return;
            spriteRenderer = GetComponent<SpriteRenderer>();
            baseScale = transform.localScale;
            basePosition = transform.localPosition;
            baseColor = spriteRenderer != null ? spriteRenderer.color : Color.white;
            visualsSaved = true;
        }

        // Pune un inamic din lupta curenta: nume, HP, mutari si cum arata.
        public void ApplyEncounter(EnemySpec encounter)
        {
            if (encounter == null) return;

            displayName = encounter.enemyName;
            maxHp = Mathf.Max(1, encounter.maxHp);
            keepArmorBetweenTurns = encounter.keepArmorBetweenTurns;
            if (encounter.moves != null && encounter.moves.Count > 0) moves = new List<EnemyMove>(encounter.moves);
            startMove = encounter.startMove;

            SaveVisuals();
            if (attackRoutine != null) { StopCoroutine(attackRoutine); attackRoutine = null; }
            transform.localScale = baseScale * encounter.scale;
            transform.localPosition = basePosition;
            restPosition = basePosition;
            if (spriteRenderer == null) return;
            spriteRenderer.color = baseColor * encounter.tint;

            // Pixel art-ul inamicului, cu animatie de idle. Fara sprite ramane cel din scena.
            var frames = LoadIdleFrames(encounter.enemyName);
            if (frames.Length == 0)
            {
                Debug.LogWarning($"[Enemy] Nu am gasit Resources/{SpriteFolder}{SpriteSheetName(encounter.enemyName)}.png, raman pe sprite-ul din scena.");
                return;
            }
            frameAnimator = GetComponent<SpriteFrameAnimator>();
            if (frameAnimator == null) frameAnimator = gameObject.AddComponent<SpriteFrameAnimator>();
            frameAnimator.Play(frames, IdleFramesPerSecond);
            attackFrames = LoadAttackFrames(encounter.enemyName);

            // Cand e marit (elite, boss), il ridicam ca picioarele sa ramana pe aceeasi linie cu eroii.
            float belowPivot = -frames[0].bounds.min.y;
            restPosition = basePosition + Vector3.up * belowPivot * baseScale.y * (encounter.scale - 1f);
            transform.localPosition = restPosition;
        }

        public override void ResetForCombat()
        {
            moveIndex = moves.Count > 0 ? startMove % moves.Count : 0;
            Target = null;
            base.ResetForCombat();
        }

        // Executa mutarea curenta si trece la urmatoarea. Returneaza dmg-ul care a trecut de armura.
        public int TakeTurn(Combatant target)
        {
            var move = NextMove;
            if (move == null) return 0;

            // Atac sau blestem (dmg, poison, vulnerable): animatia de atac. Doar armura: fara animatie.
            if (move.damage > 0 || move.poison > 0 || move.vulnerable > 0) PlayAttack(target);

            if (move.armor > 0) GainArmor(move.armor);
            int hpLoss = move.damage > 0 ? target.TakeDamage(move.damage) : 0;
            if (move.poison > 0) target.AddPoison(move.poison);

            moveIndex = (moveIndex + 1) % moves.Count;
            return hpLoss;
        }

        // Cadrele de atac + un pas spre tinta, apoi inapoi la locul lui.
        public void PlayAttack(Combatant target)
        {
            if (frameAnimator != null && attackFrames.Length > 0) frameAnimator.PlayOnce(attackFrames, attackFrameDurations);
            if (!isActiveAndEnabled) return;
            if (attackRoutine != null) StopCoroutine(attackRoutine);
            float direction = target != null ? Mathf.Sign(target.transform.position.x - transform.position.x) : -1f;
            attackRoutine = StartCoroutine(Lunge(direction));
        }

        private System.Collections.IEnumerator Lunge(float direction)
        {
            float windup = attackFrameDurations.Length > 0 ? attackFrameDurations[0] : 0.18f;
            float strike = attackFrameDurations.Length > 1 ? attackFrameDurations[1] : 0.32f;
            Vector3 back = Vector3.right * (-direction * lungeDistance * 0.2f);
            Vector3 forward = Vector3.right * (direction * lungeDistance);

            // pregatire: se trage putin inapoi; lovitura: sare spre erou; apoi revine
            yield return MoveOffset(Vector3.zero, back, windup);
            yield return MoveOffset(back, forward, strike * 0.35f);
            yield return new WaitForSeconds(strike * 0.4f);
            yield return MoveOffset(forward, Vector3.zero, 0.25f);
            transform.localPosition = restPosition;
            attackRoutine = null;
        }

        private System.Collections.IEnumerator MoveOffset(Vector3 from, Vector3 to, float duration)
        {
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                transform.localPosition = restPosition + Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / duration));
                yield return null;
            }
            transform.localPosition = restPosition + to;
        }
    }
}

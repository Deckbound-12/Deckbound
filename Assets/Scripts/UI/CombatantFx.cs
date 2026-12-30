using System.Collections;
using DeckBound.Combat;
using UnityEngine;

namespace DeckBound.UI
{
    // Efectele vizuale de pe un erou sau inamic: flash-ul cand e lovit si animatia de moarte.
    // Il adauga singur CombatFeedback la prima lovitura (nu trebuie pus pe nimic in Unity).
    // Flash-ul e o copie a sprite-ului (copil "HitFlashOverlay") desenata peste el intr-o singura culoare.
    public class CombatantFx : MonoBehaviour
    {
        private const string OverlayName = "HitFlashOverlay";
        private const string FlashShaderPath = "DeckBound/Shaders/SpriteFlash";

        [Header("Moarte")]
        [Tooltip("Cat tremura inamicul inainte sa se prabuseasca (secunde).")]
        [SerializeField] private float deathShakeTime = 0.3f;
        [Tooltip("Cat dureaza prabusirea si disparitia (secunde).")]
        [SerializeField] private float deathCollapseTime = 0.55f;

        private static Material flashMaterial;

        private Combatant combatant;
        private SpriteRenderer main;
        private SpriteRenderer overlay;

        // Flash-ul curent: culoare, cat de tare, cat mai tine.
        private Color flashColor = Color.white;
        private float flashStrength;
        private float flashDuration = 0.14f;
        private float flashTimer;

        // In timpul mortii, silueta devine rosu inchis si se stinge odata cu inamicul.
        private Color deathTint;
        private float deathTintStrength;

        public bool IsPlayingDeath { get; private set; }

        public static CombatantFx For(Combatant target)
        {
            if (target == null) return null;
            var fx = target.GetComponent<CombatantFx>();
            if (fx == null) fx = target.gameObject.AddComponent<CombatantFx>();
            return fx;
        }

        private void Awake()
        {
            combatant = GetComponent<Combatant>();

            // O copie facuta cu Instantiate (minionii boss-ului, inamicii din grup, aliatii) primeste si
            // copilul de flash, exact cum era in clipa copierii (poate in mijlocul unui flash, cu sprite-ul
            // celui copiat). Il preluam imediat si il stingem, ca sa nu ramana o silueta alba peste copie.
            if (Main() == null) return;
            var existing = main.transform.Find(OverlayName);
            if (existing == null) return;
            overlay = existing.GetComponent<SpriteRenderer>();
            if (overlay == null) return;
            if (flashMaterial != null) overlay.sharedMaterial = flashMaterial;
            overlay.sprite = null;
            overlay.enabled = false;
            flashTimer = 0f;
            deathTintStrength = 0f;
        }

        // Sprite-ul eroului/inamicului (nu copia noastra de flash).
        private SpriteRenderer Main()
        {
            if (main != null) return main;
            main = GetComponent<SpriteRenderer>();
            if (main != null) return main;
            foreach (var sr in GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sr.gameObject.name == OverlayName) continue;
                main = sr;
                break;
            }
            return main;
        }

        private bool EnsureOverlay()
        {
            if (overlay != null) return true;
            if (Main() == null) return false;

            // Copiile inamicilor (Instantiate) au deja copilul, il refolosim.
            var existing = main.transform.Find(OverlayName);
            if (existing != null) overlay = existing.GetComponent<SpriteRenderer>();
            if (overlay == null)
            {
                var go = new GameObject(OverlayName);
                go.transform.SetParent(main.transform, false);
                overlay = go.AddComponent<SpriteRenderer>();
            }

            if (flashMaterial == null)
            {
                var shader = Resources.Load<Shader>(FlashShaderPath);
                if (shader == null)
                {
                    Debug.LogWarning($"CombatantFx: lipseste shader-ul Resources/{FlashShaderPath}. Flash-ul nu va fi alb.");
                    shader = Shader.Find("Sprites/Default");
                }
                if (shader != null) flashMaterial = new Material(shader) { name = "DeckBound Sprite Flash" };
            }
            if (flashMaterial != null) overlay.sharedMaterial = flashMaterial;
            overlay.enabled = false;
            return true;
        }

        // Clipeste in culoarea data (alb la lovituri, verde la Poison...).
        public void Flash(Color color, float strength = 1f, float duration = 0.14f)
        {
            if (!EnsureOverlay()) return;
            flashColor = color;
            flashStrength = Mathf.Clamp01(strength);
            flashDuration = Mathf.Max(0.01f, duration);
            flashTimer = flashDuration;
        }

        private void LateUpdate()
        {
            if (overlay == null || main == null) return;

            if (flashTimer > 0f) flashTimer -= Time.deltaTime;
            // Ramane alb complet prima jumatate, apoi se stinge.
            float k = flashTimer <= 0f ? 0f : Mathf.Clamp01(flashTimer / (flashDuration * 0.5f));
            float flash = flashStrength * k;

            Color color;
            float alpha;
            if (flash >= deathTintStrength) { color = flashColor; alpha = flash; }
            else { color = deathTint; alpha = deathTintStrength; }

            // Copia urmareste sprite-ul curent (animatia de idle/atac schimba cadrul).
            overlay.sprite = main.sprite;
            overlay.flipX = main.flipX;
            overlay.flipY = main.flipY;
            overlay.sortingLayerID = main.sortingLayerID;
            overlay.sortingOrder = main.sortingOrder + 1;
            overlay.transform.localPosition = Vector3.zero;
            overlay.transform.localRotation = Quaternion.identity;
            overlay.transform.localScale = Vector3.one;

            alpha *= main.color.a;
            overlay.color = new Color(color.r, color.g, color.b, alpha);
            overlay.enabled = alpha > 0.001f && main.enabled && main.sprite != null;
        }

        // Inamicul tremura, se innegreste, se prabuseste in praf de oase si dispare.
        public void PlayDeath()
        {
            if (IsPlayingDeath || !isActiveAndEnabled) return;
            if (Main() == null) return;
            EnsureOverlay();
            StartCoroutine(DeathRoutine());
        }

        private bool StillDead => combatant == null || combatant.IsDead;

        private IEnumerator DeathRoutine()
        {
            IsPlayingDeath = true;
            var t = transform;
            Vector3 startPos = t.position;
            Vector3 startScale = t.localScale;
            Bounds bounds = main.bounds;
            float feet = startPos.y - bounds.min.y;     // de la pivot pana la picioare
            float width = Mathf.Max(0.5f, bounds.size.x);

            // Oprim idle-ul, ca sa nu mai respire in timp ce moare.
            var animator = GetComponent<SpriteFrameAnimator>();
            bool animatorWasOn = animator != null && animator.enabled;
            if (animator != null) animator.enabled = false;

            Color darkRed = new Color(0.35f, 0.02f, 0.04f);

            // 1. Tremura si se innegreste.
            for (float e = 0f; e < deathShakeTime; e += Time.deltaTime)
            {
                if (!StillDead) { Abort(animator, animatorWasOn); yield break; }
                float k = e / deathShakeTime;
                t.position = startPos + Vector3.right * (Mathf.Sin(e * 80f) * 0.05f * width * (1f - k * 0.5f));
                deathTint = darkRed;
                deathTintStrength = Mathf.Lerp(0.2f, 0.75f, k);
                yield return null;
            }

            CombatFeedback.SpawnDust(main.bounds, main.sortingLayerID, main.sortingOrder + 2);

            // 2. Se prabuseste (se turteste spre picioare) si dispare.
            Color baseColor = main.color;
            for (float e = 0f; e < deathCollapseTime; e += Time.deltaTime)
            {
                if (!StillDead) { Abort(animator, animatorWasOn); yield break; }
                float k = e / deathCollapseTime;
                float ease = k * k;
                float sy = Mathf.Lerp(1f, 0.12f, ease);
                float sx = Mathf.Lerp(1f, 1.25f, ease);
                t.localScale = new Vector3(startScale.x * sx, startScale.y * sy, startScale.z);
                t.position = startPos + Vector3.down * (feet * (1f - sy));
                main.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * (1f - k));
                deathTintStrength = 0.75f;
                yield return null;
            }

            // Gata: invizibil, iar pozitia/marimea revin (lupta urmatoare il aseaza oricum din nou).
            main.color = new Color(baseColor.r, baseColor.g, baseColor.b, 0f);
            t.localScale = startScale;
            t.position = startPos;
            deathTintStrength = 0f;
            if (animator != null) animator.enabled = animatorWasOn;
            IsPlayingDeath = false;
        }

        // Lupta noua a inceput (inamicul e iar viu): CombatManager l-a pus deja la loc, doar ne oprim.
        private void Abort(SpriteFrameAnimator animator, bool animatorWasOn)
        {
            deathTintStrength = 0f;
            if (animator != null) animator.enabled = animatorWasOn;
            IsPlayingDeath = false;
        }

        private void OnDisable()
        {
            // Daca obiectul e oprit in mijlocul animatiei, corutina se opreste; nu ramanem "in moarte".
            if (IsPlayingDeath)
            {
                IsPlayingDeath = false;
                deathTintStrength = 0f;
                var animator = GetComponent<SpriteFrameAnimator>();
                if (animator != null) animator.enabled = true;
            }
        }
    }
}

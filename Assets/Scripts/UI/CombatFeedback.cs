using System;
using System.Collections;
using System.Collections.Generic;
using DeckBound.Combat;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DeckBound.UI
{
    // Feedback-ul loviturilor in lupta (pentru demo: "game feel"):
    //  - numere care sar din tinta: rosu = damage, verde = Poison, albastru = Armor (blocat / Break), mov = Dread
    //  - flash alb pe tinta lovita (verde la Poison, albastru cand Armor-ul opreste lovitura)
    //  - ecranul tremura la loviturile mari
    //  - animatia de moarte a inamicilor (tremura, se innegreste, se prabuseste in praf de oase)
    // Se porneste singur la inceputul jocului si asculta Combatant.OnAnyHit. Nu trebuie pus pe niciun obiect.
    public class CombatFeedback : MonoBehaviour
    {
        // ---- Setari (se pot schimba din cod) ----

        // Lovitura e "mare" (tremura ecranul) de la atat damage, sau de la 20% din HP-ul maxim al tintei.
        public static int ShakeMinDamage = 8;
        public static float ShakeMinFractionOfMaxHp = 0.2f;
        // Cat de tare tremura (unitati din lume) la cea mai mica / cea mai mare lovitura.
        public static float ShakeMin = 0.07f;
        public static float ShakeMax = 0.28f;
        public static float ShakeDuration = 0.28f;

        // Culorile numerelor.
        public static Color DamageColor = new Color(1f, 0.33f, 0.24f);
        public static Color PoisonColor = new Color(0.45f, 0.95f, 0.3f);
        public static Color ArmorColor  = new Color(0.35f, 0.7f, 1f);
        public static Color DreadColor  = new Color(0.78f, 0.45f, 1f);

        // Cand incepe animatia de moarte a unui inamic (aici se poate lega sunetul de moarte).
        public static event Action<Enemy> EnemyDeathStarted;

        private const float NumberLifetime = 1.0f;
        private const float NumberRise = 120f;       // pixeli (la 1080p)
        private const float NumberFontSize = 58f;
        private const float BigNumberFontSize = 78f;
        private const float StackWindow = 0.35f;     // numerele pe aceeasi tinta in acest interval nu se suprapun

        private static CombatFeedback instance;
        private static Sprite pixelSprite;

        private RectTransform canvasRect;
        private Material numberMaterial;

        // Ultimul numar aparut pe fiecare tinta (cand si al catelea), ca sa le asezam unul peste altul.
        private readonly Dictionary<Combatant, (float time, int count)> recentNumbers = new Dictionary<Combatant, (float, int)>();

        // Screen shake.
        private Camera shakeCamera;
        private Vector3 cameraRest;
        private float shakeTimer;
        private float shakeLength;
        private float shakeStrength;

        public static bool IsPlayingDeath(Combatant target)
        {
            if (target == null) return false;
            var fx = target.GetComponent<CombatantFx>();
            return fx != null && fx.IsPlayingDeath;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (instance != null) return;
            var go = new GameObject("CombatFeedback");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<CombatFeedback>();
        }

        private void Awake()
        {
            BuildCanvas();
        }

        private void OnEnable() => Combatant.OnAnyHit += HandleHit;
        private void OnDisable()
        {
            Combatant.OnAnyHit -= HandleHit;
            StopShake();
        }

        // Canvas separat, deasupra a tot, doar pentru numere (nu blocheaza click-urile).
        private void BuildCanvas()
        {
            var go = new GameObject("DamageNumbersCanvas", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasRect = (RectTransform)go.transform;

            // Contur negru gros, in stilul jocului. Un singur material pentru toate numerele.
            var font = TMP_Settings.defaultFontAsset;
            if (font != null && font.material != null)
            {
                numberMaterial = new Material(font.material) { name = "DamageNumber Outline" };
                numberMaterial.EnableKeyword(ShaderUtilities.Keyword_Outline);
                numberMaterial.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.28f);
                numberMaterial.SetColor(ShaderUtilities.ID_OutlineColor, Color.black);
                numberMaterial.SetFloat(ShaderUtilities.ID_FaceDilate, 0.15f);
            }
        }

        private void HandleHit(Combatant target, HitKind kind, int amount)
        {
            if (target == null || !target.gameObject.activeInHierarchy) return;

            SpawnNumber(target, kind, amount);

            var fx = CombatantFx.For(target);
            switch (kind)
            {
                case HitKind.Damage: fx.Flash(Color.white, 1f, 0.14f); break;
                case HitKind.Poison: fx.Flash(PoisonColor, 0.8f, 0.18f); break;
                case HitKind.Dread:  fx.Flash(DreadColor, 1f, 0.25f); break;
                case HitKind.Blocked:
                case HitKind.Break:  fx.Flash(ArmorColor, 0.55f, 0.12f); break;
            }

            // Ecranul tremura la loviturile mari (doar cand se pierde HP).
            bool losesHp = kind == HitKind.Damage || kind == HitKind.Poison || kind == HitKind.Dread;
            if (losesHp)
            {
                bool big = amount >= ShakeMinDamage || amount >= target.MaxHp * ShakeMinFractionOfMaxHp;
                if (big)
                {
                    float k = Mathf.Clamp01((amount - ShakeMinDamage) / 25f);
                    Shake(Mathf.Lerp(ShakeMin, ShakeMax, k), ShakeDuration);
                }
            }

            if (target.IsDead && target is Enemy enemy && !fx.IsPlayingDeath)
            {
                if (kind != HitKind.Silent) Shake(ShakeMin, 0.2f);
                fx.PlayDeath();
                EnemyDeathStarted?.Invoke(enemy);
            }
        }

        // ---------------- Numere ----------------

        private void SpawnNumber(Combatant target, HitKind kind, int amount)
        {
            if (kind == HitKind.Silent || canvasRect == null) return;
            var cam = Camera.main;
            if (cam == null) return;

            // Punctul de plecare: partea de sus a sprite-ului.
            Vector3 world = target.transform.position + Vector3.up;
            var sr = target.GetComponent<SpriteRenderer>();
            if (sr == null) sr = target.GetComponentInChildren<SpriteRenderer>();
            if (sr != null && sr.sprite != null)
            {
                var b = sr.bounds;
                world = new Vector3(b.center.x, Mathf.Lerp(b.center.y, b.max.y, 0.45f), b.center.z);
            }
            Vector3 screen = cam.WorldToScreenPoint(world);
            if (screen.z < 0f) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 local)) return;

            // Mai multe numere pe aceeasi tinta, unul dupa altul: le asezam in scara, nu suprapuse.
            int stack = 0;
            if (recentNumbers.TryGetValue(target, out var last) && Time.time - last.time < StackWindow) stack = last.count + 1;
            recentNumbers[target] = (Time.time, stack);
            local += new Vector2((stack % 2 == 0 ? 1f : -1f) * 28f * Mathf.Min(stack, 3), 48f * stack);

            bool big = (kind == HitKind.Damage || kind == HitKind.Poison) && amount >= ShakeMinDamage;
            string text;
            Color color;
            switch (kind)
            {
                case HitKind.Poison:  text = amount.ToString(); color = PoisonColor; break;
                case HitKind.Blocked: text = $"<size=60%>BLOCK</size> {amount}"; color = ArmorColor; break;
                case HitKind.Break:   text = $"<size=60%>BREAK</size> -{amount}"; color = ArmorColor; break;
                case HitKind.Dread:   text = "<size=70%>DREAD</size>"; color = DreadColor; break;
                default:              text = amount.ToString(); color = DamageColor; break;
            }

            var go = new GameObject("DamageNumber", typeof(RectTransform));
            go.transform.SetParent(canvasRect, false);
            var rect = (RectTransform)go.transform;
            rect.sizeDelta = new Vector2(400f, 120f);
            rect.anchoredPosition = local;

            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = big ? BigNumberFontSize : NumberFontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            if (numberMaterial != null) tmp.fontSharedMaterial = numberMaterial;

            StartCoroutine(AnimateNumber(rect, tmp, local));
        }

        // Pop (mare -> normal), urca in arc si dispare.
        private IEnumerator AnimateNumber(RectTransform rect, TextMeshProUGUI tmp, Vector2 start)
        {
            float driftX = UnityEngine.Random.Range(-45f, 45f);
            Color baseColor = tmp.color;
            for (float t = 0f; t < NumberLifetime; t += Time.deltaTime)
            {
                if (rect == null) yield break;
                float k = t / NumberLifetime;
                float pop = t < 0.12f ? Mathf.Lerp(1.8f, 1f, t / 0.12f) : 1f;
                rect.localScale = Vector3.one * pop;
                float rise = 1f - (1f - k) * (1f - k); // repede la inceput, apoi incetineste
                rect.anchoredPosition = start + new Vector2(driftX * k, NumberRise * rise);
                float alpha = k < 0.55f ? 1f : 1f - (k - 0.55f) / 0.45f;
                tmp.color = new Color(baseColor.r, baseColor.g, baseColor.b, alpha);
                yield return null;
            }
            if (rect != null) Destroy(rect.gameObject);
        }

        // ---------------- Screen shake ----------------

        // Misca putin camera. Canvas-ul de lupta (Screen Space - Camera) se misca odata cu ea,
        // deci tremura doar lumea (eroii, inamicii, fundalul), nu si cartile din mana.
        public static void Shake(float strength, float duration)
        {
            if (instance != null) instance.StartShake(strength, duration);
        }

        private void StartShake(float strength, float duration)
        {
            var cam = Camera.main;
            if (cam == null) return;
            if (shakeTimer <= 0f || shakeCamera != cam)
            {
                StopShake();
                shakeCamera = cam;
                cameraRest = cam.transform.localPosition;
                shakeStrength = 0f;
            }
            // O lovitura mai mare in timpul unui shake il intareste; una mai mica nu il slabeste.
            float remaining = shakeLength > 0f ? shakeStrength * (shakeTimer / shakeLength) : 0f;
            shakeStrength = Mathf.Max(remaining, strength);
            shakeLength = Mathf.Max(0.05f, duration);
            shakeTimer = shakeLength;
        }

        private void LateUpdate()
        {
            if (shakeTimer <= 0f) return;
            if (shakeCamera == null) { shakeTimer = 0f; return; }

            shakeTimer -= Time.deltaTime;
            if (shakeTimer <= 0f) { StopShake(); return; }
            float k = shakeTimer / shakeLength;
            Vector2 offset = UnityEngine.Random.insideUnitCircle * (shakeStrength * k * k);
            shakeCamera.transform.localPosition = cameraRest + new Vector3(offset.x, offset.y, 0f);
        }

        private void StopShake()
        {
            if (shakeCamera != null) shakeCamera.transform.localPosition = cameraRest;
            shakeCamera = null;
            shakeTimer = 0f;
        }

        // ---------------- Praf de oase (moarte) ----------------

        public static void SpawnDust(Bounds area, int sortingLayerId, int sortingOrder)
        {
            if (instance != null) instance.StartCoroutine(instance.DustRoutine(area, sortingLayerId, sortingOrder));
        }

        private static Sprite PixelSprite()
        {
            if (pixelSprite != null) return pixelSprite;
            var tex = new Texture2D(1, 1) { filterMode = FilterMode.Point, name = "DustPixel" };
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            pixelSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            return pixelSprite;
        }

        private IEnumerator DustRoutine(Bounds area, int sortingLayerId, int sortingOrder)
        {
            const int count = 18;
            const float life = 0.8f;
            var parts = new Transform[count];
            var renderers = new SpriteRenderer[count];
            var velocities = new Vector3[count];
            var colors = new Color[count];
            float unit = Mathf.Clamp(area.size.x * 0.06f, 0.05f, 0.14f);

            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("BoneDust");
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = PixelSprite();
                sr.sortingLayerID = sortingLayerId;
                sr.sortingOrder = sortingOrder;
                // Os deschis, gri si cate o bucata inchisa: arata ca praf de schelet.
                colors[i] = i % 3 == 0 ? new Color(0.3f, 0.26f, 0.3f)
                          : i % 3 == 1 ? new Color(0.86f, 0.82f, 0.7f)
                          : new Color(0.62f, 0.58f, 0.52f);
                sr.color = colors[i];
                float size = unit * UnityEngine.Random.Range(0.6f, 1.3f);
                go.transform.localScale = new Vector3(size, size, 1f);
                go.transform.position = new Vector3(
                    UnityEngine.Random.Range(area.min.x + area.size.x * 0.25f, area.max.x - area.size.x * 0.25f),
                    UnityEngine.Random.Range(area.min.y + area.size.y * 0.15f, area.center.y + area.size.y * 0.2f),
                    area.center.z);
                velocities[i] = new Vector3(UnityEngine.Random.Range(-1.6f, 1.6f), UnityEngine.Random.Range(0.8f, 3.2f), 0f);
                parts[i] = go.transform;
                renderers[i] = sr;
            }

            for (float t = 0f; t < life; t += Time.deltaTime)
            {
                float alpha = 1f - t / life;
                for (int i = 0; i < count; i++)
                {
                    if (parts[i] == null) continue;
                    velocities[i] += Vector3.down * (7f * Time.deltaTime);
                    parts[i].position += velocities[i] * Time.deltaTime;
                    var c = colors[i];
                    renderers[i].color = new Color(c.r, c.g, c.b, alpha);
                }
                yield return null;
            }

            foreach (var p in parts) if (p != null) Destroy(p.gameObject);
        }
    }
}

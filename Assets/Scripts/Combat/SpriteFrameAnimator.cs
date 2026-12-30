using UnityEngine;

namespace DeckBound.Combat
{
    // Animatie simpla din cod: schimba sprite-ul SpriteRenderer-ului prin cadre, in bucla.
    // Folosita pentru idle-ul inamicilor (4 cadre, ca la eroi), fara Animator Controller.
    // PlayOnce arata o data alte cadre (atacul), apoi revine singura la idle.
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteFrameAnimator : MonoBehaviour
    {
        [SerializeField] private Sprite[] frames;
        [Tooltip("Cadre pe secunda. Eroii au idle-ul la 6.")]
        [SerializeField, Min(0.1f)] private float framesPerSecond = 6f;

        private SpriteRenderer spriteRenderer;
        private float timer;
        private int index;

        // Cadrele jucate o singura data (atac) si cat sta fiecare pe ecran.
        private Sprite[] oneShot;
        private float[] oneShotDurations;
        private int oneShotIndex = -1;

        public void Play(Sprite[] newFrames, float fps)
        {
            frames = newFrames;
            framesPerSecond = Mathf.Max(0.1f, fps);
            index = 0;
            timer = 0f;
            oneShotIndex = -1;
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (frames != null && frames.Length > 0) spriteRenderer.sprite = frames[0];

            // Un Animator ar suprascrie sprite-ul in fiecare cadru.
            var animator = GetComponent<Animator>();
            if (animator != null) animator.enabled = false;
        }

        // Arata cadrele date, fiecare cat scrie in durations (secunde), apoi revine la idle.
        public void PlayOnce(Sprite[] shotFrames, float[] durations)
        {
            if (shotFrames == null || shotFrames.Length == 0) return;
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            oneShot = shotFrames;
            oneShotDurations = durations;
            oneShotIndex = 0;
            timer = 0f;
            spriteRenderer.sprite = oneShot[0];
        }

        public bool IsPlayingOnce => oneShotIndex >= 0;

        private void Update()
        {
            if (oneShotIndex >= 0)
            {
                timer += Time.deltaTime;
                float hold = oneShotDurations != null && oneShotIndex < oneShotDurations.Length ? oneShotDurations[oneShotIndex] : 0.2f;
                if (timer < hold) return;
                timer = 0f;
                oneShotIndex++;
                if (oneShotIndex < oneShot.Length) { spriteRenderer.sprite = oneShot[oneShotIndex]; return; }
                oneShotIndex = -1; // gata: inapoi la idle
                index = 0;
                if (frames != null && frames.Length > 0) spriteRenderer.sprite = frames[0];
                return;
            }

            if (frames == null || frames.Length < 2) return;
            timer += Time.deltaTime;
            float step = 1f / framesPerSecond;
            while (timer >= step)
            {
                timer -= step;
                index = (index + 1) % frames.Length;
                spriteRenderer.sprite = frames[index];
            }
        }
    }
}

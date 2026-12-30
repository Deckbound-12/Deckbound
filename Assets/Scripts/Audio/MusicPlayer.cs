using DeckBound.Combat;
using UnityEngine;

namespace DeckBound.Audio
{
    // Muzica de fundal: o melodie pentru tot jocul si alta in lupta cu boss-ul.
    // Se creeaza singur la pornire si ramane intre scene (nu trebuie pus pe niciun obiect in Unity).
    // Melodiile stau in Assets/Resources/DeckBound/Audio/Music: music_combat.ogg si music_boss.ogg.
    public class MusicPlayer : MonoBehaviour
    {
        private const string MusicFolder = "DeckBound/Audio/Music/";
        private const string NormalTrack = "music_combat";
        private const string BossTrack = "music_boss";

        // Volumul muzicii (0..1). Aici se ajusteaza daca acopera efectele.
        public static float Volume = 0.45f;
        // Cat dureaza trecerea de la o melodie la alta (secunde).
        private const float FadeTime = 1.5f;
        // Cat de des verificam daca trebuie schimbata melodia (secunde).
        private const float CheckInterval = 0.25f;

        public static MusicPlayer Instance { get; private set; }

        // Doua surse: una canta melodia curenta, cealalta preia urmatoarea (crossfade).
        private AudioSource current;
        private AudioSource next;
        private string currentTrack;
        private float fade = 1f;
        private float checkTimer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("MusicPlayer");
            DontDestroyOnLoad(go);
            go.AddComponent<MusicPlayer>();
        }

        private void Awake()
        {
            Instance = this;
            current = CreateSource();
            next = CreateSource();
        }

        private AudioSource CreateSource()
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.loop = true;
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.volume = 0f;
            return s;
        }

        private void Update()
        {
            checkTimer -= Time.unscaledDeltaTime;
            if (checkTimer <= 0f)
            {
                checkTimer = CheckInterval;
                string wanted = WantedTrack();
                if (wanted != currentTrack) SwitchTo(wanted);
            }

            // Crossfade: cea veche scade, cea noua creste.
            if (fade < 1f)
            {
                fade = Mathf.Min(1f, fade + Time.unscaledDeltaTime / FadeTime);
                next.volume = Volume * (1f - fade);
                if (fade >= 1f) next.Stop();
            }
            current.volume = Volume * fade;
        }

        // Muzica de boss doar cat timp suntem in lupta cu boss-ul; in rest, muzica normala.
        private static string WantedTrack()
        {
            bool inCombat = FindFirstObjectByType<CombatManager>() != null;
            var encounter = RunState.PendingEncounter;
            return inCombat && encounter != null && encounter.isBoss ? BossTrack : NormalTrack;
        }

        private void SwitchTo(string track)
        {
            var clip = Resources.Load<AudioClip>(MusicFolder + track);
            currentTrack = track;
            if (clip == null) return;

            // Sursa care canta acum devine "cea veche" si se stinge.
            (current, next) = (next, current);
            current.clip = clip;
            current.volume = 0f;
            current.Play();
            fade = next.isPlaying ? 0f : 1f;
            if (!next.isPlaying) current.volume = Volume;
        }
    }
}

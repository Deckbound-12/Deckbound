using System.Collections.Generic;
using DeckBound.Combat;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeckBound.Audio
{
    // Sunete la cartile jucate: fiecare erou are un sunet de atac si unul de aparare.
    // Fiecare inamic are un sunet de atac: Resources/DeckBound/Audio/enemy_<nume>.wav.
    // Cand moare un inamic: enemy_death.wav (boss-ul: boss_death.wav).
    // Se adauga singur in scena de lupta (nu trebuie pus pe niciun obiect in Unity).
    // Sunetele stau in Assets/Resources/DeckBound/Audio: atk_<erou>.wav si def_<erou>.wav,
    // unde <erou> e numele eroului cu litere mici (bruiser, silent, watcher, wizard).
    public class CombatSfx : MonoBehaviour
    {
        private const string AudioFolder = "DeckBound/Audio/";
        private const string FallbackHero = "bruiser";

        // Volumul general al efectelor (0..1).
        public static float MasterVolume = 1f;

        // Volum separat pe fiecare sunet (0..1). Aici se ajusteaza cand un sunet e prea tare/incet.
        private static readonly Dictionary<string, float> ClipVolumes = new Dictionary<string, float>
        {
            { "atk_bruiser", 1.0f },
            { "atk_silent",  1.0f },
            { "atk_watcher", 1.0f },
            { "atk_wizard",  1.0f },
            { "def_bruiser", 1.0f },
            { "def_silent",  1.0f },
            { "def_watcher", 0.6f }, // e mai tare decat restul
            { "def_wizard",  1.0f },
            { "enemy_cultist",      1.0f },
            { "enemy_plague_ghoul", 1.0f },
            { "enemy_bone_archer",  1.0f },
            { "enemy_grave_hound",  0.9f },
            { "enemy_crypt_knight", 1.0f },
            { "enemy_plague_witch", 0.9f },
            { "enemy_bone_warden",  1.0f },
            { "enemy_death",        0.9f },
            { "boss_death",         1.0f },
        };

        // Pitch putin diferit la fiecare redare, ca sunetul repetat sa nu para robotic.
        private const float PitchVariation = 0.05f;

        private readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
        private CombatManager combat;
        private AudioSource source;

        // Inamicii la care ascultam deja moartea, si cei pentru care sunetul a cantat deja.
        private readonly HashSet<Enemy> watchedEnemies = new HashSet<Enemy>();
        private readonly HashSet<Combatant> deathPlayed = new HashSet<Combatant>();
        private bool bossFight;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            AttachToCombat();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => AttachToCombat();

        private static void AttachToCombat()
        {
            var manager = FindFirstObjectByType<CombatManager>();
            if (manager == null || manager.GetComponent<CombatSfx>() != null) return;
            manager.gameObject.AddComponent<CombatSfx>();
        }

        private void Awake()
        {
            combat = GetComponent<CombatManager>();
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f; // 2D, se aude la fel oriunde e camera
        }

        private void OnEnable()
        {
            if (combat == null) return;
            combat.OnCardPlayed += HandleCardPlayed;
            combat.OnEnemyMove += HandleEnemyMove;
            combat.OnCombatChanged += WatchEnemies;
        }

        private void OnDisable()
        {
            if (combat == null) return;
            combat.OnCardPlayed -= HandleCardPlayed;
            combat.OnEnemyMove -= HandleEnemyMove;
            combat.OnCombatChanged -= WatchEnemies;
            foreach (var e in watchedEnemies) if (e != null) e.OnDied -= HandleEnemyDied;
            watchedEnemies.Clear();
        }

        // Inamicii apar la inceputul luptei si pot fi chemati si pe parcurs (summon),
        // asa ca la fiecare schimbare ne abonam la moartea celor noi.
        private void WatchEnemies()
        {
            // Retinem de la inceput daca e lupta cu boss-ul (dupa victorie RunState uita lupta).
            if (watchedEnemies.Count == 0) bossFight = RunState.PendingEncounter != null && RunState.PendingEncounter.isBoss;

            foreach (var e in combat.Enemies)
            {
                if (e == null || !watchedEnemies.Add(e)) continue;
                e.OnDied += HandleEnemyDied;
            }
        }

        // Boss-ul (nu si minionii chemati de el) are sunetul lui de moarte, mai lung.
        private void HandleEnemyDied(Combatant dead)
        {
            if (!deathPlayed.Add(dead)) return;
            bool isBoss = bossFight && dead is Enemy e && e.Summoner == null;
            Play(Load(isBoss ? "boss_death" : "enemy_death"));
        }

        private void HandleCardPlayed(Card card)
        {
            string kind = SoundKind(card);
            if (kind == null) return;

            Combatant owner = card.Owner != null ? card.Owner : combat.Hero;
            string hero = owner != null ? owner.DisplayName.ToLowerInvariant().Trim() : FallbackHero;

            Play(Load($"{kind}_{hero}") ?? Load($"{kind}_{FallbackHero}"));
        }

        // Inamicul are un singur sunet de atac, dupa nume: "Plague Ghoul" -> enemy_plague_ghoul.
        // Mutarile doar cu armura (Dark Ward, Iron Wall...) nu au sunet.
        private void HandleEnemyMove(EnemyMove move)
        {
            if (move.damage <= 0 && move.poison <= 0 && move.vulnerable <= 0) return;
            var actor = combat.ActingEnemy != null ? combat.ActingEnemy : combat.Enemy;
            if (actor == null) return;

            string enemyName = actor.DisplayName.ToLowerInvariant().Trim().Replace(' ', '_');
            Play(Load($"enemy_{enemyName}") ?? Load("enemy_cultist"));
        }

        private void Play(AudioClip clip)
        {
            if (clip == null) return;

            // clip.name poate avea alt caz decat cheia; cautam fara diferenta intre litere mari/mici.
            float volume = ClipVolumes.TryGetValue(clip.name.ToLowerInvariant(), out float v) ? v : 1f;

            source.pitch = 1f + Random.Range(-PitchVariation, PitchVariation);
            source.PlayOneShot(clip, Mathf.Clamp01(volume) * MasterVolume);
        }

        // Cartea care da damage suna a atac; cea cu armura sau vindecare suna a aparare.
        // Celelalte (Focus, Channel, Expose...) nu au sunet deocamdata.
        private static string SoundKind(Card card)
        {
            if (card.Damage > 0) return "atk";
            if (card.Armor > 0 || card.Heal > 0) return "def";
            return null;
        }

        private AudioClip Load(string clipName)
        {
            if (!cache.TryGetValue(clipName, out AudioClip clip))
            {
                clip = Resources.Load<AudioClip>(AudioFolder + clipName);
                cache[clipName] = clip;
            }
            return clip;
        }
    }
}

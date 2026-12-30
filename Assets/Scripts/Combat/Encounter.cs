using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeckBound.Combat
{
    // Un inamic dintr-o lupta: nume, viata, mutari si cum arata (culoare + marime).
    // Sprite-ul se ia dupa nume: "Plague Ghoul" -> Resources/DeckBound/Enemies/enemy_plague_ghoul (4 cadre de idle).
    [Serializable]
    public class EnemySpec
    {
        public string enemyName = "Cultist";
        [Min(1)] public int maxHp = 20;
        public List<EnemyMove> moves = new List<EnemyMove>();
        public bool keepArmorBetweenTurns = true;
        public Color tint = Color.white;
        [Min(0.1f)] public float scale = 1f;
        [Tooltip("De la ce mutare incepe (0 = prima). Doi inamici la fel nu mai ataca la fel in aceeasi tura.")]
        [Min(0)] public int startMove;

        // Doar pentru boss: a doua faza (null = inamic normal). Se face din cod, nu din Inspector.
        [NonSerialized] public BossPhase phaseTwo;
    }

    // A doua faza a unui boss: cand HP-ul scade la hpFraction din max, isi schimba atacurile,
    // cheama ajutoare si (daca exista) trece pe sprite-ul "empowered".
    public class BossPhase
    {
        // 0.5 = la jumatate din HP.
        public float hpFraction = 0.5f;
        // Mutarile din faza 2 (inlocuiesc complet pattern-ul din faza 1, incep de la prima).
        public List<EnemyMove> moves = new List<EnemyMove>();
        // Inamicii chemati la inceputul fazei (apar in stanga boss-ului).
        public List<EnemySpec> summons = new List<EnemySpec>();
        // Numele sprite-ului din faza 2: "Bone Warden Empowered" -> Resources/DeckBound/Enemies/enemy_bone_warden_empowered.png
        // (+ enemy_bone_warden_empowered_attack.png). Daca nu exista, ramane sprite-ul vechi, colorat cu fallbackTint.
        public string spriteName;
        public Color fallbackTint = new Color(1f, 0.72f, 0.72f);
        // Textul mare de pe ecran cand incepe faza.
        public string title = "";
        public string subtitle = "";
    }

    // O lupta: unul sau mai multi inamici (maxim 3).
    [Serializable]
    public class Encounter
    {
        [Tooltip("Numele luptei pe banner. Gol = numele inamicilor.")]
        public string title;
        public List<EnemySpec> enemies = new List<EnemySpec>();
        public bool isElite;
        public bool isBoss;

        // "Cultist" sau "Hound Pack" (pe banner si ca sa nu dai de doua ori la rand de aceeasi lupta).
        public string enemyName
        {
            get
            {
                if (!string.IsNullOrEmpty(title)) return title;
                var names = new List<string>();
                foreach (var e in enemies) names.Add(e.enemyName);
                return string.Join(" & ", names);
            }
        }

        public Encounter() { }

        public Encounter(string title, params EnemySpec[] enemies)
        {
            this.title = title;
            this.enemies.AddRange(enemies);
        }
    }

    // Toti inamicii jocului. Valorile se ajusteaza aici dupa playtest.
    public static class Encounters
    {
        public const int MaxEnemies = 3;
        // Cat de mult creste HP-ul inamicilor cu fiecare etaj (0.06 = +6% pe etaj).
        public const float HpPerFloor = 0.06f;
        // La cate etaje inamicii dau +1 dmg pe fiecare atac.
        public const int FloorsPerDamage = 3;

        // ---------- Inamicii singuri (valorile de pana acum) ----------

        private static EnemySpec Cultist() => new EnemySpec
        {
            enemyName = "Cultist", maxHp = 40,
            moves = { new EnemyMove("Slash", 6), new EnemyMove("Dark Ward", 3, armor: 6), new EnemyMove("Reap", 11) },
        };

        private static EnemySpec PlagueGhoul() => new EnemySpec
        {
            enemyName = "Plague Ghoul", maxHp = 46,
            moves = { new EnemyMove("Bite", 7), new EnemyMove("Rot Spit", 3, poison: 4), new EnemyMove("Harden", 0, armor: 8), new EnemyMove("Maul", 12) },
        };

        private static EnemySpec BoneArcher() => new EnemySpec
        {
            enemyName = "Bone Archer", maxHp = 36,
            moves = { new EnemyMove("Volley", 5, vulnerable: 1), new EnemyMove("Take Aim", 0, armor: 5), new EnemyMove("Piercing Shot", 14) },
        };

        private static EnemySpec GraveHound() => new EnemySpec
        {
            enemyName = "Grave Hound", maxHp = 42,
            moves = { new EnemyMove("Snap", 5), new EnemyMove("Howl", 3, vulnerable: 2), new EnemyMove("Lunge", 10), new EnemyMove("Snap", 5) },
        };

        private static EnemySpec CryptKnight() => new EnemySpec
        {
            enemyName = "Crypt Knight", maxHp = 90, keepArmorBetweenTurns = false, scale = 1.1f,
            moves = { new EnemyMove("Shield Bash", 8, armor: 8), new EnemyMove("Iron Wall", 0, armor: 15), new EnemyMove("Execute", 18) },
        };

        private static EnemySpec PlagueWitch() => new EnemySpec
        {
            enemyName = "Plague Witch", maxHp = 75, keepArmorBetweenTurns = false, scale = 1.1f,
            moves = { new EnemyMove("Hex", 4, poison: 3, vulnerable: 2), new EnemyMove("Curse Bolt", 12), new EnemyMove("Blight", 0, poison: 6), new EnemyMove("Drain", 9) },
        };

        // ---------- Inamicii din grupuri: mai putin HP si dmg decat singuri, ca tot grupul sa fie cam cat un inamic ----------

        private static EnemySpec SmallCultist(int startMove) => new EnemySpec
        {
            enemyName = "Cultist", maxHp = 24, startMove = startMove,
            moves = { new EnemyMove("Slash", 4), new EnemyMove("Dark Ward", 2, armor: 4), new EnemyMove("Reap", 7) },
        };

        private static EnemySpec PackHound(int startMove) => new EnemySpec
        {
            enemyName = "Grave Hound", maxHp = 15, startMove = startMove,
            moves = { new EnemyMove("Snap", 3), new EnemyMove("Howl", 2, vulnerable: 1), new EnemyMove("Lunge", 5), new EnemyMove("Snap", 3) },
        };

        private static EnemySpec SmallArcher(int startMove = 0) => new EnemySpec
        {
            enemyName = "Bone Archer", maxHp = 20, startMove = startMove,
            moves = { new EnemyMove("Volley", 3, vulnerable: 1), new EnemyMove("Take Aim", 0, armor: 4), new EnemyMove("Piercing Shot", 8) },
        };

        private static EnemySpec SmallGhoul(int startMove = 0) => new EnemySpec
        {
            enemyName = "Plague Ghoul", maxHp = 26, startMove = startMove,
            moves = { new EnemyMove("Bite", 4), new EnemyMove("Rot Spit", 2, poison: 3), new EnemyMove("Harden", 0, armor: 6), new EnemyMove("Maul", 8) },
        };

        private static EnemySpec EscortKnight() => new EnemySpec
        {
            enemyName = "Crypt Knight", maxHp = 66, keepArmorBetweenTurns = false, scale = 1.1f,
            moves = { new EnemyMove("Shield Bash", 6, armor: 6), new EnemyMove("Iron Wall", 0, armor: 12), new EnemyMove("Execute", 15) },
        };

        private static EnemySpec CovenWitch() => new EnemySpec
        {
            enemyName = "Plague Witch", maxHp = 58, keepArmorBetweenTurns = false, scale = 1.1f,
            moves = { new EnemyMove("Hex", 3, poison: 3, vulnerable: 2), new EnemyMove("Curse Bolt", 10), new EnemyMove("Blight", 0, poison: 5), new EnemyMove("Drain", 8) },
        };

        // ---------- Luptele ----------

        private static List<Encounter> Normals() => new List<Encounter>
        {
            new Encounter(null, Cultist()),
            new Encounter(null, PlagueGhoul()),
            new Encounter(null, BoneArcher()),
            new Encounter(null, GraveHound()),
            // Grupuri
            new Encounter("Cultist Pair", SmallCultist(0), SmallCultist(1)),
            new Encounter("Hound Pack", PackHound(0), PackHound(1), PackHound(2)),
            new Encounter("Archer & Ghoul", SmallGhoul(), SmallArcher()),
        };

        private static List<Encounter> Elites()
        {
            var list = new List<Encounter>
            {
                new Encounter(null, CryptKnight()),
                new Encounter(null, PlagueWitch()),
                // Grupuri
                new Encounter("Knight's Escort", EscortKnight(), SmallArcher(1)),
                new Encounter("Witch's Coven", CovenWitch(), SmallGhoul(1)),
            };
            foreach (var e in list) e.isElite = true;
            return list;
        }

        private static Encounter BossFight() => new Encounter(null, new EnemySpec
        {
            enemyName = "Bone Warden", maxHp = 170, keepArmorBetweenTurns = false,
            scale = 1.15f,
            moves =
            {
                new EnemyMove("Shatter", 9, vulnerable: 2),
                new EnemyMove("Bone Wall", 5, armor: 15),
                new EnemyMove("Cleave", 18),
                new EnemyMove("Grave Howl", 6, poison: 4),
            },
            phaseTwo = BossPhaseTwo(),
        })
        { isBoss = true };

        // Faza 2 a lui Bone Warden (de la 50% HP). Valorile sunt deja date pentru Easy si Hard,
        // deci nu li se mai adauga +15% dmg de Hard. Dread: vezi Keywords.cs / CombatManager.CheckDread.
        private static BossPhase BossPhaseTwo()
        {
            bool hard = Difficulty.IsHard;
            var phase = new BossPhase
            {
                hpFraction = 0.5f,
                spriteName = "Bone Warden Empowered",
                title = "THE BONE WARDEN AWAKENS",
                subtitle = "His attacks now apply Dread. If a hero's Dread is higher than their HP at the end of your turn, they die.\nHeal to stay alive. An attack fully blocked by Armor applies no Dread.",
                moves =
                {
                    new EnemyMove("Terrifying Howl", 0, dread: hard ? 5 : 3, dreadAllHeroes: true),
                    new EnemyMove("Doom Cleave", hard ? 16 : 14, dread: hard ? 6 : 4),
                    new EnemyMove("Soul Shatter", hard ? 10 : 9, vulnerable: 1, dread: hard ? 5 : 3),
                    new EnemyMove("Bone Wall", 0, armor: 15),
                },
            };
            // Easy: 1 schelet, Hard: 2. Prima lor mutare e Take Aim (doar armura), ca sa nu loveasca din prima tura.
            int count = hard ? 2 : 1;
            for (int i = 0; i < count; i++) phase.summons.Add(SummonedSkeleton());
            return phase;
        }

        // Scheletul chemat de boss: Bone Archer mai mic, 15 HP (la fel in Easy si Hard).
        private static EnemySpec SummonedSkeleton() => new EnemySpec
        {
            enemyName = "Bone Archer", maxHp = 15, startMove = 1,
            moves = { new EnemyMove("Volley", 3, vulnerable: 1), new EnemyMove("Take Aim", 0, armor: 3), new EnemyMove("Piercing Shot", 6) },
        };

        public static Encounter Normal(int floor, string avoidName = null)
        {
            var pool = Normals();
            if (avoidName != null && pool.Count > 1) pool.RemoveAll(e => e.enemyName == avoidName);
            return ApplyDifficulty(Scale(pool[UnityEngine.Random.Range(0, pool.Count)], floor));
        }

        public static Encounter Elite(int floor, string avoidName = null)
        {
            var pool = Elites();
            if (avoidName != null && pool.Count > 1) pool.RemoveAll(e => e.enemyName == avoidName);
            return ApplyDifficulty(Scale(pool[UnityEngine.Random.Range(0, pool.Count)], floor));
        }

        public static Encounter Boss() => ApplyDifficulty(BossFight());

        // Hard: +15% HP si +15% dmg pe fiecare atac, la fiecare inamic (poison, armura si Vulnerable raman la fel).
        private static Encounter ApplyDifficulty(Encounter e)
        {
            if (!Difficulty.IsHard) return e;
            foreach (var enemy in e.enemies)
            {
                enemy.maxHp = Mathf.RoundToInt(enemy.maxHp * Difficulty.HardEnemyHp);
                foreach (var move in enemy.moves)
                    if (move.damage > 0) move.damage = Mathf.RoundToInt(move.damage * Difficulty.HardEnemyDamage);
            }
            return e;
        }

        // Mai sus pe harta = inamici mai tari.
        private static Encounter Scale(Encounter e, int floor)
        {
            int bonus = floor / FloorsPerDamage;
            foreach (var enemy in e.enemies)
            {
                enemy.maxHp = Mathf.RoundToInt(enemy.maxHp * (1f + HpPerFloor * floor));
                if (bonus > 0)
                    foreach (var move in enemy.moves)
                        if (move.damage > 0) move.damage += bonus;
            }
            return e;
        }
    }
}

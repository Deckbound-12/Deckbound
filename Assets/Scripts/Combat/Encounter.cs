using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeckBound.Combat
{
    // O lupta: inamicul, viata lui, mutarile si cum arata (culoare + marime).
    // Sprite-ul se ia dupa nume: "Plague Ghoul" -> Resources/DeckBound/Enemies/enemy_plague_ghoul (4 cadre de idle).
    [Serializable]
    public class Encounter
    {
        public string enemyName = "Cultist";
        [Min(1)] public int maxHp = 20;
        public List<EnemyMove> moves = new List<EnemyMove>();
        public bool keepArmorBetweenTurns = true;
        public bool isElite;
        public bool isBoss;
        public Color tint = Color.white;
        [Min(0.1f)] public float scale = 1f;
    }

    // Toti inamicii jocului. Valorile se ajusteaza aici dupa playtest.
    public static class Encounters
    {
        // Cat de mult creste HP-ul inamicilor cu fiecare etaj (0.06 = +6% pe etaj).
        public const float HpPerFloor = 0.06f;
        // La cate etaje inamicii dau +1 dmg pe fiecare atac.
        public const int FloorsPerDamage = 3;

        private static List<Encounter> Normals() => new List<Encounter>
        {
            new Encounter
            {
                enemyName = "Cultist", maxHp = 40,
                moves = { new EnemyMove("Slash", 6), new EnemyMove("Dark Ward", 3, armor: 6), new EnemyMove("Reap", 11) },
            },
            new Encounter
            {
                enemyName = "Plague Ghoul", maxHp = 46,
                moves = { new EnemyMove("Bite", 7), new EnemyMove("Rot Spit", 3, poison: 4), new EnemyMove("Harden", 0, armor: 8), new EnemyMove("Maul", 12) },
            },
            new Encounter
            {
                enemyName = "Bone Archer", maxHp = 36,
                moves = { new EnemyMove("Volley", 5, vulnerable: 1), new EnemyMove("Take Aim", 0, armor: 5), new EnemyMove("Piercing Shot", 14) },
            },
            new Encounter
            {
                enemyName = "Grave Hound", maxHp = 42,
                moves = { new EnemyMove("Snap", 5), new EnemyMove("Howl", 3, vulnerable: 2), new EnemyMove("Lunge", 10), new EnemyMove("Snap", 5) },
            },
        };

        private static List<Encounter> Elites() => new List<Encounter>
        {
            new Encounter
            {
                enemyName = "Crypt Knight", maxHp = 90, isElite = true, keepArmorBetweenTurns = false,
                scale = 1.1f,
                moves = { new EnemyMove("Shield Bash", 8, armor: 8), new EnemyMove("Iron Wall", 0, armor: 15), new EnemyMove("Execute", 18) },
            },
            new Encounter
            {
                enemyName = "Plague Witch", maxHp = 75, isElite = true, keepArmorBetweenTurns = false,
                scale = 1.1f,
                moves = { new EnemyMove("Hex", 4, poison: 3, vulnerable: 2), new EnemyMove("Curse Bolt", 12), new EnemyMove("Blight", 0, poison: 6), new EnemyMove("Drain", 9) },
            },
        };

        private static Encounter BossFight() => new Encounter
        {
            enemyName = "Bone Warden", maxHp = 170, isBoss = true, keepArmorBetweenTurns = false,
            scale = 1.15f,
            moves =
            {
                new EnemyMove("Shatter", 9, vulnerable: 2),
                new EnemyMove("Bone Wall", 5, armor: 15),
                new EnemyMove("Cleave", 18),
                new EnemyMove("Grave Howl", 6, poison: 4),
            },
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

        // Hard: +15% HP si +15% dmg pe fiecare atac (poison, armura si Vulnerable de la inamici raman la fel).
        private static Encounter ApplyDifficulty(Encounter e)
        {
            if (!Difficulty.IsHard) return e;
            e.maxHp = Mathf.RoundToInt(e.maxHp * Difficulty.HardEnemyHp);
            foreach (var move in e.moves)
                if (move.damage > 0) move.damage = Mathf.RoundToInt(move.damage * Difficulty.HardEnemyDamage);
            return e;
        }

        // Mai sus pe harta = inamici mai tari.
        private static Encounter Scale(Encounter e, int floor)
        {
            e.maxHp = Mathf.RoundToInt(e.maxHp * (1f + HpPerFloor * floor));
            int bonus = floor / FloorsPerDamage;
            if (bonus > 0)
                foreach (var move in e.moves)
                    if (move.damage > 0) move.damage += bonus;
            return e;
        }
    }
}

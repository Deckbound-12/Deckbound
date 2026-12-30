using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeckBound.Combat
{
    // O lupta din run: inamicul, viata lui, mutarile si cum arata (culoare + marime).
    // Pana vine pixel art-ul echipei, toti inamicii folosesc sprite-ul Cultist-ului, colorat diferit.
    [Serializable]
    public class Encounter
    {
        public string enemyName = "Cultist";
        [Min(1)] public int maxHp = 20;
        public List<EnemyMove> moves = new List<EnemyMove>();
        public bool keepArmorBetweenTurns = true;
        public bool isBoss;
        public Color tint = Color.white;
        [Min(0.1f)] public float scale = 1f;
    }

    // Cele 3 lupte din run. Valorile se pot ajusta aici dupa playtest.
    public static class Encounters
    {
        public static List<Encounter> CreateDefaultRun()
        {
            return new List<Encounter>
            {
                new Encounter
                {
                    enemyName = "Cultist",
                    maxHp = 20,
                    moves = new List<EnemyMove>
                    {
                        new EnemyMove("Slash", 4),
                        new EnemyMove("Rend", 6),
                        new EnemyMove("Reap", 8),
                    },
                },
                new Encounter
                {
                    enemyName = "Plague Ghoul",
                    maxHp = 32,
                    moves = new List<EnemyMove>
                    {
                        new EnemyMove("Bite", 5),
                        new EnemyMove("Rot Spit", 2, poison: 3),
                        new EnemyMove("Harden", 0, armor: 6),
                        new EnemyMove("Maul", 9),
                    },
                    tint = new Color(0.6f, 1f, 0.55f),
                    scale = 1.1f,
                },
                new Encounter
                {
                    enemyName = "Bone Warden",
                    maxHp = 60,
                    isBoss = true,
                    keepArmorBetweenTurns = false, // altfel Bone Wall se aduna si lupta nu se mai termina
                    moves = new List<EnemyMove>
                    {
                        new EnemyMove("Shatter", 6, vulnerable: 2),
                        new EnemyMove("Bone Wall", 3, armor: 10),
                        new EnemyMove("Cleave", 12),
                        new EnemyMove("Grave Howl", 4, poison: 3),
                    },
                    tint = new Color(1f, 0.55f, 0.5f),
                    scale = 1.35f,
                },
            };
        }
    }
}

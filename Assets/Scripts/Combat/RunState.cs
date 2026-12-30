using System.Collections.Generic;
using UnityEngine;

namespace DeckBound.Combat
{
    // Starea unui run (3 lupte la rand). E statica, ca sa supravietuiasca reincarcarii scenei de lupta.
    public static class RunState
    {
        // Cat HP recupereaza eroul dupa fiecare victorie (din HP-ul maxim).
        public const float HealAfterFightPercent = 0.25f;
        public const int RewardChoices = 3;

        public static bool Active { get; private set; }
        public static HeroData Hero { get; private set; }
        // Pachetul eroului pentru tot run-ul. Null pana il completeaza CombatManager la prima lupta.
        public static List<CardData> Deck { get; private set; }
        // HP-ul cu care incepe urmatoarea lupta. -1 = HP maxim.
        public static int HeroHp { get; private set; } = -1;
        public static int FightIndex { get; private set; }
        public static List<Encounter> Fights { get; private set; }

        public static int FightCount => Fights != null ? Fights.Count : 0;
        public static Encounter CurrentFight => Fights != null && FightIndex < Fights.Count ? Fights[FightIndex] : null;
        public static bool IsLastFight => FightIndex >= FightCount - 1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Active = false;
            Hero = null;
            Deck = null;
            HeroHp = -1;
            FightIndex = 0;
            Fights = null;
        }

        public static void StartNew(HeroData hero)
        {
            Active = true;
            Hero = hero;
            HeroSelection.Selected = hero;
            Deck = null;
            HeroHp = -1;
            FightIndex = 0;
            Fights = Encounters.CreateDefaultRun();
        }

        // Acelasi erou, run nou (butonul "Try Again").
        public static void Restart()
        {
            StartNew(Hero);
        }

        public static void End()
        {
            ResetStatics();
            HeroSelection.Selected = null;
        }

        public static void SetDeckIfEmpty(List<CardData> deck)
        {
            if (Deck == null) Deck = new List<CardData>(deck);
        }

        public static void AddCard(CardData card)
        {
            if (card != null && Deck != null) Deck.Add(card);
        }

        // Dupa victorie: salvam HP-ul (plus vindecarea) si trecem la lupta urmatoare.
        public static void AdvanceAfterVictory(int currentHp, int maxHp)
        {
            int heal = Mathf.RoundToInt(maxHp * HealAfterFightPercent);
            HeroHp = Mathf.Clamp(currentHp + heal, 1, maxHp);
            FightIndex++;
        }

        // 3 carti diferite din pool-ul eroului. Fara pool, se aleg din cartile lui de start.
        public static List<CardData> RollRewards()
        {
            var pool = new List<CardData>();
            if (Hero != null && Hero.rewardPool != null) pool.AddRange(Hero.rewardPool);
            if (pool.Count == 0 && Deck != null) pool.AddRange(Deck);

            var unique = new List<CardData>();
            foreach (var card in pool)
                if (card != null && !unique.Contains(card)) unique.Add(card);

            var result = new List<CardData>();
            while (result.Count < RewardChoices && unique.Count > 0)
            {
                int i = Random.Range(0, unique.Count);
                result.Add(unique[i]);
                unique.RemoveAt(i);
            }
            return result;
        }
    }
}

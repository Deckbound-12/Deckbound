using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeckBound.Combat
{
    public enum GameDifficulty { Easy, Hard }

    // Dificultatea run-ului. Easy = jocul asa cum era; Hard = valorile de mai jos.
    // Se alege din meniul principal (New Run - Easy / New Run - Hard) si ramane la Try Again.
    // Toate valorile de Hard sunt aici, ca sa le poti ajusta usor dupa playtest.
    public static class Difficulty
    {
        public static GameDifficulty Current = GameDifficulty.Easy;
        public static bool IsHard => Current == GameDifficulty.Hard;

        // Focus si Vulnerable: Easy +50%, Hard +25%.
        public const float EasyBonusMultiplier = 1.5f;
        public const float HardBonusMultiplier = 1.25f;
        // Inamicii in Hard: +15% HP si +15% dmg pe atac.
        public const float HardEnemyHp = 1.15f;
        public const float HardEnemyDamage = 1.15f;
        // Rest la Campfire: cat % din Max HP vindeca.
        public const float EasyRestHeal = 0.3f;
        public const float HardRestHeal = 0.2f;

        public static float VulnerableMultiplier => IsHard ? HardBonusMultiplier : EasyBonusMultiplier;
        public static float RestHealPercent => IsHard ? HardRestHeal : EasyRestHeal;
        // "50" sau "25", pentru textele din tooltip.
        public static int BonusPercent => Mathf.RoundToInt((VulnerableMultiplier - 1f) * 100f);

        // Multiplicatorul de Focus: in Easy ramane valoarea din Inspector (CombatManager), in Hard e 1.25.
        public static float FocusMultiplier(float easyValue) => IsHard ? HardBonusMultiplier : easyValue;

        // ---------- Carti ----------

        // Cartile slabite in Hard, dupa numele din joc (cardName). Celelalte raman la fel.
        // Upgrade-ul de la Campfire se calculeaza din valorile de Hard.
        private static readonly Dictionary<string, Action<CardData>> HardCards = new Dictionary<string, Action<CardData>>
        {
            // Bruiser (Focus)
            { "Concentrate",    c => c.focus = 6 },
            { "Guarded Stance", c => c.focus = 3 },
            { "Perfect Focus",  c => c.focus = 14 },
            { "Inner Calm",     c => { c.armor = 8; c.focus = 10; } },
            { "Zen Strike",     c => c.vulnerable = 2 },
            // Watcher (Lifesteal)
            { "Consume",        c => c.lifesteal = 2 },
            { "Siphon",         c => c.lifesteal = 4 },
            { "Blood Pact",     c => { c.damage = 11; c.lifesteal = 5; } },
            { "Soul Harvest",   c => { c.damage = 14; c.lifesteal = 7; } },
            { "Undying Oath",   c => { c.armor = 15; c.heal = 5; } },
            // Silent (Poison)
            { "Toxic Strike",   c => c.poison = 4 },
            { "Venom Cloud",    c => c.poison = 5 },
            { "Plague",         c => c.poison = 8 },
            { "Toxic Burst",    c => { c.damage = 5; c.poison = 5; } },
            { "Venom Fang",     c => c.poison = 5 },
            { "Corrode",        c => { c.poison = 8; c.vulnerable = 2; } },
            { "Black Death",    c => c.poison = 15 },
            // Wizard (Mana)
            { "Mend",           c => c.heal = 6 },
            { "Arcane Barrage", c => c.damage = 12 },
            { "Starfall",       c => c.damage = 22 },
            { "Cataclysm",      c => c.damage = 45 },
            { "Mana Well",      c => { c.heal = 3; c.manaGain = 2; } },
            { "Arcane Aegis",   c => { c.armor = 15; c.heal = 4; } },
            // Cartile care lovesc toti inamicii
            { "Sweeping Blow",  c => c.damage = 5 },
            { "Blood Tide",     c => c.lifesteal = 2 },
            { "Miasma",         c => c.poison = 3 },
            { "Chain Lightning", c => c.damage = 7 },
            // Cartile cu Break (distrug Armor-ul inamicului)
            { "Breakthrough",   c => c.armorBreak = 8 },
            { "Guard Crusher",  c => c.armorBreak = 12 },
            { "Plunder",        c => c.armorBreak = 8 },
            { "Corrosive Spit", c => { c.armorBreak = 6; c.poison = 3; } },
            { "Arcane Rupture", c => { c.armorBreak = 8; c.damage = 4; } },
        };

        // asset original -> copia de Hard (o singura copie per carte, ca dublurile sa fie recunoscute)
        private static readonly Dictionary<CardData, CardData> hardCopies = new Dictionary<CardData, CardData>();
        private static readonly HashSet<CardData> isHardCopy = new HashSet<CardData>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = GameDifficulty.Easy;
            hardCopies.Clear();
            isHardCopy.Clear();
        }

        // Cartea asa cum se joaca in dificultatea curenta. In Easy (sau daca nu e in lista) e chiar asset-ul.
        // In Hard e o copie in memorie cu valorile de mai sus; asset-ul din proiect nu se schimba.
        public static CardData ForCard(CardData card)
        {
            if (!IsHard || card == null || card.upgraded || isHardCopy.Contains(card)) return card;
            if (!HardCards.TryGetValue(card.cardName, out var apply)) return card;

            if (!hardCopies.TryGetValue(card, out var copy) || copy == null)
            {
                copy = UnityEngine.Object.Instantiate(card);
                copy.name = card.name;
                copy.hideFlags = HideFlags.DontUnloadUnusedAsset; // sa nu fie sters la schimbarea scenei
                apply(copy);
                hardCopies[card] = copy;
                isHardCopy.Add(copy);
            }
            return copy;
        }
    }
}

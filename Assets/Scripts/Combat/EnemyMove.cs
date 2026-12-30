using System;
using UnityEngine;

namespace DeckBound.Combat
{
    // O mutare din pattern-ul unui inamic. Damage si Armor pot fi folosite impreuna.
    [Serializable]
    public class EnemyMove
    {
        public string moveName = "Attack";
        [Min(0)] public int damage;
        [Min(0)] public int armor;
        [Min(0)] public int poison; // stackuri aplicate eroului
        [Min(0)] public int vulnerable; // ture de Vulnerable aplicate eroului
        [Min(0)] public int dread; // Dread aplicat eroului (boss-ul in faza 2)
        [Tooltip("Bifat: Dread-ul merge la TOTI eroii in viata (fara dmg, nu poate fi blocat).")]
        public bool dreadAllHeroes;

        public EnemyMove() { }

        public EnemyMove(string moveName, int damage, int armor = 0, int poison = 0, int vulnerable = 0, int dread = 0, bool dreadAllHeroes = false)
        {
            this.dread = dread;
            this.dreadAllHeroes = dreadAllHeroes;
            this.vulnerable = vulnerable;
            this.moveName = moveName;
            this.damage = damage;
            this.armor = armor;
            this.poison = poison;
        }

        public bool IsAttack => damage > 0;

        // Mutarea loveste/blesteama un erou (animatie de atac, eticheta "-> Erou").
        public bool AffectsHero => damage > 0 || poison > 0 || vulnerable > 0 || dread > 0;

        public string IntentText
        {
            get
            {
                var parts = new System.Collections.Generic.List<string>();
                if (damage > 0) parts.Add($"Attacks for {damage}");
                if (armor > 0) parts.Add($"gains {armor} Armor");
                if (poison > 0) parts.Add($"applies {poison} Poison");
                if (vulnerable > 0) parts.Add($"applies {vulnerable} Vulnerable");
                if (dread > 0) parts.Add(dreadAllHeroes ? $"applies {dread} Dread to every hero" : $"applies {dread} Dread");
                if (parts.Count == 0) return "Waits";
                string text = string.Join(", ", parts);
                return char.ToUpper(text[0]) + text.Substring(1);
            }
        }
    }
}

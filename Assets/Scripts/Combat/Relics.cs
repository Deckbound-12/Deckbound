using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeckBound.Combat
{
    // Relicvele: bonusuri permanente pentru tot run-ul. Se primesc DOAR de la elite (alegi 1 din 3).
    // Efectele lor sunt aplicate in CombatManager (lupta) si RunState (dupa lupta / la ridicare).
    public enum RelicId
    {
        AnchorStone,    // +8 Armor pe fiecare erou in prima tura
        EmberLantern,   // +1 energie in prima tura
        ScoutSatchel,   // +2 carti in prima tura
        CrackedMirror,  // prima carte jucata in fiecare lupta costa 0
        CruelWhetstone, // atacurile fac +2 dmg
        PlagueCenser,   // de fiecare data cand aplici poison, +2 poison
        HexSigil,       // inamicul incepe lupta cu 2 Vulnerable
        GraveMoss,      // dupa fiecare victorie, eroii in viata se vindeca 6 HP
        IronHeart,      // +10 Max HP pentru fiecare erou (si pentru cei recrutati dupa)
        ManaPrism,      // +1 Max Mana si incepi lupta cu 2 Mana (doar cu mana in party)
        StillWater,     // fiecare erou incepe lupta cu 4 Focus
        BloodChalice,   // lifesteal-ul vindeca +2
    }

    public class RelicInfo
    {
        public RelicId id;
        public string name;
        public string description; // in engleza, apare in joc
        public Color color;
        public Func<bool> available; // null = mereu; altfel relicva apare doar daca are sens pentru party
    }

    public static class Relics
    {
        // Valorile relicvelor, intr-un singur loc.
        public const int AnchorArmor = 8;
        public const int WhetstoneDamage = 2;
        public const int CenserPoison = 2;
        public const int HexVulnerable = 2;
        public const int MossHeal = 6;
        public const int IronHeartHp = 10;
        public const int PrismMana = 2;
        public const int StillWaterFocus = 4;
        public const int ChaliceHeal = 2;
        public const int Choices = 3;

        public static readonly List<RelicInfo> All = new List<RelicInfo>
        {
            new RelicInfo { id = RelicId.AnchorStone, name = "Anchor Stone", color = new Color(0.55f, 0.6f, 0.7f),
                description = $"At the start of each combat, every hero gains {AnchorArmor} Armor." },
            new RelicInfo { id = RelicId.EmberLantern, name = "Ember Lantern", color = new Color(1f, 0.6f, 0.2f),
                description = "Gain 1 extra Energy on the first turn of each combat." },
            new RelicInfo { id = RelicId.ScoutSatchel, name = "Scout's Satchel", color = new Color(0.65f, 0.5f, 0.3f),
                description = "Draw 2 extra cards on the first turn of each combat." },
            new RelicInfo { id = RelicId.CrackedMirror, name = "Cracked Mirror", color = new Color(0.75f, 0.85f, 0.95f),
                description = "The first card you play each combat costs 0 Energy." },
            new RelicInfo { id = RelicId.CruelWhetstone, name = "Cruel Whetstone", color = new Color(0.85f, 0.25f, 0.2f),
                description = $"Cards that deal damage deal {WhetstoneDamage} more." },
            new RelicInfo { id = RelicId.PlagueCenser, name = "Plague Censer", color = new Color(0.45f, 0.8f, 0.3f),
                description = $"Whenever you apply Poison, apply {CenserPoison} more.",
                available = () => RunState.DeckHas(c => c.poison > 0) },
            new RelicInfo { id = RelicId.HexSigil, name = "Hex Sigil", color = new Color(0.7f, 0.35f, 0.85f),
                description = $"Enemies start each combat with {HexVulnerable} Vulnerable." },
            new RelicInfo { id = RelicId.GraveMoss, name = "Grave Moss", color = new Color(0.35f, 0.55f, 0.35f),
                description = $"After each victory, every living hero heals {MossHeal} HP." },
            new RelicInfo { id = RelicId.IronHeart, name = "Iron Heart", color = new Color(0.8f, 0.2f, 0.3f),
                description = $"Every hero gains {IronHeartHp} Max HP, including heroes who join later." },
            new RelicInfo { id = RelicId.ManaPrism, name = "Mana Prism", color = new Color(0.4f, 0.6f, 1f),
                description = $"+1 Max Mana. Start each combat with {PrismMana} Mana.",
                available = () => RunState.PartyUsesMana() },
            new RelicInfo { id = RelicId.StillWater, name = "Still Water", color = new Color(0.4f, 0.8f, 0.85f),
                description = $"Every hero starts each combat with {StillWaterFocus} Focus." },
            new RelicInfo { id = RelicId.BloodChalice, name = "Blood Chalice", color = new Color(0.6f, 0.05f, 0.1f),
                description = $"Lifesteal heals {ChaliceHeal} more HP.",
                available = () => RunState.DeckHas(c => c.lifesteal > 0) },
        };

        public static RelicInfo Get(RelicId id) => All.Find(r => r.id == id);

        // Relicve pe care party-ul nu le are inca (si care au sens pentru el), la intamplare.
        public static List<RelicInfo> Roll(int count = Choices)
        {
            var pool = All.FindAll(r => !RunState.HasRelic(r.id) && (r.available == null || r.available()));
            var result = new List<RelicInfo>();
            while (result.Count < count && pool.Count > 0)
            {
                int i = UnityEngine.Random.Range(0, pool.Count);
                result.Add(pool[i]);
                pool.RemoveAt(i);
            }
            return result;
        }
    }
}

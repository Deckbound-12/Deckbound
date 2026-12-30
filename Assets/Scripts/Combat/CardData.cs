using System.Text;
using UnityEngine;

namespace DeckBound.Combat
{
    public enum CardType { Attack, Skill }

    // Definitia unei carti (asset). Creezi una din meniu: Create > DeckBound > Card.
    [CreateAssetMenu(fileName = "NewCard", menuName = "DeckBound/Card")]
    public class CardData : ScriptableObject
    {
        public string cardName = "Card";
        public CardType type = CardType.Attack;
        [Min(0)] public int energyCost = 1;
        [Tooltip("Cost in mana (cartile de Wizard). 0 = cartea nu foloseste mana si bula de mana e ascunsa.")]
        [Min(0)] public int manaCost;
        public Sprite art;

        [Header("Efecte")]
        [Min(0)] public int damage;     // dmg aplicat inamicului
        [Min(0)] public int armor;      // armura primita de erou
        [Min(0)] public int lifesteal;  // HP recuperat cand cartea loveste
        [Min(0)] public int poison;     // stackuri de poison aplicate inamicului
        [Min(0)] public int focus;      // dmg bonus pentru urmatorul atac al eroului
        [Min(0)] public int vulnerable; // ture in care inamicul ia +50% dmg
        [Min(0)] public int heal;       // HP recuperat de erou (nu depinde de lovitura)
        [Min(0)] public int manaGain;   // mana primita
        [Tooltip("Break: distruge pana la atata Armor al inamicului, INAINTE de dmg. Nu ia niciodata din HP.")]
        [Min(0)] public int armorBreak;
        [Tooltip("Daca inamicul avea Armor si a ramas fara (dupa Break si dmg), primeste atatea ture de Vulnerable.")]
        [Min(0)] public int vulnerableIfBroken;
        [Tooltip("Eroul care joaca cartea primeste Armor egal cu jumatate (rotunjit in sus) din Armor-ul distrus de Break.")]
        public bool stealBrokenArmor;
        [Tooltip("Dmg-ul, poison-ul si Vulnerable lovesc toti inamicii, nu doar tinta aleasa.")]
        public bool hitsAllEnemies;

        [Tooltip("Cartea a primit deja upgrade la Campfire (nu mai poate primi altul).")]
        [HideInInspector] public bool upgraded;

        [Tooltip("Daca e gol, descrierea se genereaza din efecte.")]
        [TextArea] public string description;

        public string GetDescription()
        {
            if (!string.IsNullOrWhiteSpace(description))
                return description;

            var sb = new StringBuilder();
            string all = hitsAllEnemies ? " to ALL enemies" : "";
            if (armorBreak > 0) sb.Append($"Break {armorBreak}{all}. ");
            if (damage > 0) sb.Append($"Deal {damage} damage{all}. ");
            if (lifesteal > 0) sb.Append($"Lifesteal {lifesteal}. ");
            if (poison > 0) sb.Append($"Apply {poison} Poison{all}. ");
            if (vulnerable > 0) sb.Append($"Apply {vulnerable} Vulnerable{all}. ");
            if (vulnerableIfBroken > 0) sb.Append($"If the enemy loses all its Armor, apply {vulnerableIfBroken} Vulnerable. ");
            if (stealBrokenArmor) sb.Append("Gain half of the Armor broken. ");
            if (focus > 0) sb.Append($"Gain {focus} Focus. ");
            if (armor > 0) sb.Append($"Gain {armor} Armor. ");
            if (heal > 0) sb.Append($"Heal {heal} HP. ");
            if (manaGain > 0) sb.Append($"Gain {manaGain} Mana. ");
            return sb.ToString().Trim();
        }

        // ---------- Upgrade (Campfire) ----------

        public bool CanUpgrade => !upgraded;

        // Fiecare numar din carte creste cu ~30% (cu un minim, ca si cartile mici sa simta upgrade-ul):
        // dmg +30% (min +3), armura/poison/focus/heal/break +30% (min +2), lifesteal +30% (min +1),
        // Vulnerable +1 tura, mana primita +1. Costurile raman la fel.
        public static int UpgradeAmount(int value, int minimum)
        {
            if (value <= 0) return 0;
            return Mathf.Max(minimum, Mathf.CeilToInt(value * 0.3f));
        }

        // Creeaza o copie cu upgrade ("Strike" -> "Strike+"). Originalul (asset-ul) ramane neschimbat.
        public CardData CreateUpgraded()
        {
            var copy = Instantiate(this);
            copy.name = name + "+";
            copy.cardName = cardName + "+";
            copy.upgraded = true;
            // Copia exista doar in memorie: Unity sa nu o stearga la schimbarea scenei.
            copy.hideFlags = HideFlags.DontUnloadUnusedAsset;
            copy.damage += UpgradeAmount(damage, 3);
            copy.armor += UpgradeAmount(armor, 2);
            copy.lifesteal += UpgradeAmount(lifesteal, 1);
            copy.poison += UpgradeAmount(poison, 2);
            copy.focus += UpgradeAmount(focus, 2);
            copy.heal += UpgradeAmount(heal, 2);
            copy.armorBreak += UpgradeAmount(armorBreak, 2);
            if (vulnerable > 0) copy.vulnerable += 1;
            if (manaGain > 0) copy.manaGain += 1;
            return copy;
        }

        // Creeaza o carte direct din cod, fara asset in proiect.
        public static CardData CreateRuntime(string name, CardType type, int cost,
            int damage = 0, int armor = 0, int lifesteal = 0, int poison = 0,
            int focus = 0, int vulnerable = 0, Sprite art = null,
            int manaCost = 0, int heal = 0, int manaGain = 0, bool hitsAllEnemies = false)
        {
            var card = CreateInstance<CardData>();
            card.art = art;
            card.name = name;
            card.cardName = name;
            card.type = type;
            card.energyCost = cost;
            card.damage = damage;
            card.armor = armor;
            card.lifesteal = lifesteal;
            card.poison = poison;
            card.focus = focus;
            card.vulnerable = vulnerable;
            card.manaCost = manaCost;
            card.heal = heal;
            card.manaGain = manaGain;
            card.hitsAllEnemies = hitsAllEnemies;
            return card;
        }
    }
}

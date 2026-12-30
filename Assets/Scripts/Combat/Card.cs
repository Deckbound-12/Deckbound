namespace DeckBound.Combat
{
    // O copie a unei carti in pachetul din lupta. Mai multe Card pot folosi acelasi CardData
    // (ex. 3x Lovitură). Aici vor sta mai tarziu upgrade-urile/buff-urile per carte.
    public class Card
    {
        public CardData Data { get; }
        // Eroul din party caruia ii apartine cartea (Focus-ul, lifesteal-ul si animatia sunt ale lui).
        public Combatant Owner { get; }

        public Card(CardData data, Combatant owner = null)
        {
            Data = data;
            Owner = owner;
        }

        public string Name => Data.cardName;
        public int Cost => Data.energyCost;
        public int ManaCost => Data.manaCost;
        public int Damage => Data.damage;
        public int Armor => Data.armor;
        public int Lifesteal => Data.lifesteal;
        public int Poison => Data.poison;
        public int Focus => Data.focus;
        public int Vulnerable => Data.vulnerable;
        public int Heal => Data.heal;
        public int ManaGain => Data.manaGain;
        public string Description => Data.GetDescription();
    }
}

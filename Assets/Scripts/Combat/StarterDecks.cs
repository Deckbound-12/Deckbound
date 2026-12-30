using System.Collections.Generic;

namespace DeckBound.Combat
{
    // Pachete de start generate din cod, folosite cand CombatManager nu are carti asignate.
    public static class StarterDecks
    {
        public static List<CardData> CreateBruiserDeck()
        {
            var strike = CardData.CreateRuntime("Strike", CardType.Attack, 1, damage: 5);
            var defend = CardData.CreateRuntime("Defend", CardType.Skill, 1, armor: 3);
            var bloodStrike = CardData.CreateRuntime("Blood Strike", CardType.Attack, 1, damage: 5, lifesteal: 3);

            var deck = new List<CardData>();
            for (int i = 0; i < 3; i++) deck.Add(strike);
            for (int i = 0; i < 3; i++) deck.Add(defend);
            deck.Add(bloodStrike);
            return deck;
        }

        // Cartile speciale ale Wizard-ului. Se adauga peste pachetul Bruiser-ului
        // (pachetul e comun pentru tot party-ul).
        public static List<CardData> CreateWizardCards()
        {
            return new List<CardData>
            {
                // Ieftina, merge din prima tura.
                CardData.CreateRuntime("Arcane Bolt", CardType.Attack, 1, damage: 7, manaCost: 1),
                // Sinergie: costa doar energie si umple mana pentru cartile scumpe.
                CardData.CreateRuntime("Channel", CardType.Skill, 1, manaGain: 2),
                CardData.CreateRuntime("Mana Shield", CardType.Skill, 1, armor: 6, manaCost: 1),
                // Drumul de healer.
                CardData.CreateRuntime("Mend", CardType.Skill, 1, heal: 8, manaCost: 2),
                // Drumul de damage: inutila la inceput, foarte puternica cand ai strans mana.
                CardData.CreateRuntime("Meteor", CardType.Attack, 2, damage: 25, manaCost: 4),
            };
        }
    }
}

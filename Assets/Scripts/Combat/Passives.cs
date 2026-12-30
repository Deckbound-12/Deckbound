namespace DeckBound.Combat
{
    // Pasiva fiecarui erou (din Caractere.txt). Se alege pe asset-ul eroului (HeroData.passive).
    public enum HeroPassive
    {
        None = 0,
        Patience = 1,      // Bruiser (Focus): tura fara atacuri -> +5 Focus la inceputul turei urmatoare
        Contagion = 2,     // Silent (Poison): jumatate din poison-ul inamicului ucis trece la urmatorul inamic
        Frenzy = 3,        // Watcher: dupa 3 lovituri primite, urmatoarea lui carte costa 1 energie mai putin
        ArcaneBattery = 4, // Wizard: energia nefolosita devine mana (logica e in CombatManager)
    }

    public static class Passives
    {
        // Valorile pasivelor, intr-un singur loc ca sa fie usor de echilibrat.
        public const int PatienceFocus = 5;
        public const int FrenzyHitsNeeded = 3;
        public const int FrenzyDiscount = 1;
        public const float ContagionShare = 0.5f; // cat din poison trece mai departe (rotunjit in sus)

        public static string Name(HeroPassive passive)
        {
            switch (passive)
            {
                case HeroPassive.Patience: return "Patience";
                case HeroPassive.Contagion: return "Contagion";
                case HeroPassive.Frenzy: return "Frenzy";
                case HeroPassive.ArcaneBattery: return "Arcane Battery";
                default: return "";
            }
        }

        // Textul din joc (in engleza).
        public static string Description(HeroPassive passive)
        {
            switch (passive)
            {
                case HeroPassive.Patience:
                    return $"If this hero played no Attack last turn, gain {PatienceFocus} Focus at the start of the turn.";
                case HeroPassive.Contagion:
                    return "When a poisoned enemy dies, half of its Poison spreads to the next enemy you face.";
                case HeroPassive.Frenzy:
                    return $"Every {FrenzyHitsNeeded} hits this hero takes, their next card costs {FrenzyDiscount} less Energy.";
                case HeroPassive.ArcaneBattery:
                    return "Gain 1 Mana each turn. Half of your unused Energy becomes Mana. +1 Max Mana every 3 fights.";
                default: return "";
            }
        }

        // "Patience: If this hero..." (gol daca eroul n-are pasiva).
        public static string Line(HeroData hero)
        {
            if (hero == null || hero.passive == HeroPassive.None) return "";
            return $"<color=#e8c56a>{Name(hero.passive)}:</color> {Description(hero.passive)}";
        }
    }
}

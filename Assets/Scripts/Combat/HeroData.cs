using System.Collections.Generic;
using UnityEngine;

namespace DeckBound.Combat
{
    // Un erou care poate fi ales. Creezi unul din meniu: Create > DeckBound > Hero.
    [CreateAssetMenu(fileName = "NewHero", menuName = "DeckBound/Hero")]
    public class HeroData : ScriptableObject
    {
        public string displayName = "Hero";
        [Tooltip("Trebuie sa aiba starile Idle si Attack.")]
        public RuntimeAnimatorController animatorController;

        [Header("Lupta")]
        [Min(1)] public int maxHp = 50;
        [Tooltip("Pachetul de start al eroului. Daca e gol, se foloseste pachetul din CombatManager.")]
        public List<CardData> startingDeck = new List<CardData>();
        [Tooltip("Eroul foloseste mana (Wizard): apare contorul de mana si merge pasiva Arcane Battery.")]
        public bool usesMana;
        [Tooltip("Pasiva eroului (vezi Passives.cs). Bruiser = Patience, Silent = Contagion, Watcher = Frenzy, Wizard = Arcane Battery.")]
        public HeroPassive passive;

        [Header("Run")]
        [Tooltip("Cartile care pot aparea ca recompensa dupa o victorie (se aleg 3 diferite). Daca e gol, se aleg din pachetul de start.")]
        public List<CardData> rewardPool = new List<CardData>();
        [Tooltip("Carti rare: dupa elite, din comori si din Ancient Hoard. Daca e gol, se foloseste Reward Pool.")]
        public List<CardData> rarePool = new List<CardData>();
        [Tooltip("Carti legendare, foarte puternice: la Crossroads (mijlocul hartii), in locul unui coechipier nou.")]
        public List<CardData> legendaryPool = new List<CardData>();
        [Tooltip("Text scurt (in engleza) aratat pe ecranul de recrutare.")]
        [TextArea] public string description;
    }
}

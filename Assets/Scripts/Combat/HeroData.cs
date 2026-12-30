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

        [Header("Run")]
        [Tooltip("Cartile care pot aparea ca recompensa dupa o victorie (se aleg 3 diferite). Daca e gol, se aleg din pachetul de start.")]
        public List<CardData> rewardPool = new List<CardData>();
    }
}

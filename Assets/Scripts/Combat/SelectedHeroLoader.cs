using UnityEngine;

namespace DeckBound.Combat
{
    // Aplica eroul ales pe obiectul Hero din lupta. Fara selectie ramane eroul din scena.
    [RequireComponent(typeof(Combatant), typeof(Animator))]
    public class SelectedHeroLoader : MonoBehaviour
    {
        private void Awake()
        {
            var hero = HeroSelection.Selected;
            if (hero == null) return;

            var combatant = GetComponent<Combatant>();
            combatant.SetDisplayName(hero.displayName);
            combatant.SetMaxHp(hero.maxHp);
            GetComponent<Animator>().runtimeAnimatorController = hero.animatorController;
        }
    }
}

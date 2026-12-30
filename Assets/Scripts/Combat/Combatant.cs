using System;
using UnityEngine;

namespace DeckBound.Combat
{
    // Ce fel de lovitura a primit cineva (pentru numerele care sar din tinta, flash, shake).
    public enum HitKind
    {
        Damage,   // HP pierdut dintr-un atac (rosu)
        Poison,   // HP pierdut din Poison (verde)
        Blocked,  // dmg oprit de Armor (albastru)
        Break,    // Armor distrus de Break (albastru)
        Dread,    // erou ucis de Dread (mov)
        Silent,   // fara numar (ex. scheletii care mor odata cu boss-ul)
    }

    // Orice entitate cu HP si armura (erou sau inamic).
    public class Combatant : MonoBehaviour
    {
        [SerializeField] protected string displayName = "Bruiser";
        [SerializeField, Min(1)] protected int maxHp = 50;

        public string DisplayName => displayName;
        public int MaxHp => maxHp;
        public int CurrentHp { get; private set; }
        public int Armor { get; private set; }
        public int Poison { get; private set; }
        public int Focus { get; private set; }       // dmg bonus pentru urmatorul atac
        public int Vulnerable { get; private set; }  // ture ramase cu dmg primit marit
        public int Dread { get; private set; }       // daca trece de HP la finalul turei party-ului, eroul moare
        // Dread mai mare decat HP-ul curent: eroul moare la finalul turei, daca nu se vindeca.
        public bool IsDoomed => !IsDead && Dread > CurrentHp;

        // Easy x1.5, Hard x1.25 (vezi Difficulty.cs). Se aplica si eroilor si inamicilor.
        public static float VulnerableMultiplier => Difficulty.VulnerableMultiplier;
        public bool IsDead => CurrentHp <= 0;

        public event Action OnChanged;
        public event Action<Combatant> OnDied;

        // Orice lovitura primita de oricine (erou sau inamic): tinta, felul loviturii, cat.
        // O asculta CombatFeedback (numere de damage, flash alb, screen shake, animatia de moarte).
        public static event Action<Combatant, HitKind, int> OnAnyHit;

        private void RaiseHit(HitKind kind, int amount)
        {
            if (amount > 0) OnAnyHit?.Invoke(this, kind, amount);
        }

        protected virtual void Awake()
        {
            ResetForCombat();
        }

        public void SetDisplayName(string value)
        {
            displayName = value;
        }

        // Folosit de SelectedHeroLoader: fiecare erou are HP-ul lui.
        public void SetMaxHp(int value)
        {
            maxHp = Mathf.Max(1, value);
            ResetForCombat();
        }

        // Run-ul pastreaza HP-ul intre lupte: dupa ResetForCombat, CombatManager pune HP-ul salvat.
        public void SetCurrentHp(int value)
        {
            CurrentHp = Mathf.Clamp(value, 1, maxHp);
            OnChanged?.Invoke();
        }

        public virtual void ResetForCombat()
        {
            CurrentHp = maxHp;
            Armor = 0;
            Poison = 0;
            Focus = 0;
            Vulnerable = 0;
            Dread = 0;
            OnChanged?.Invoke();
        }

        // Armura absoarbe dmg-ul prima. Returneaza cat HP s-a pierdut efectiv.
        public int TakeDamage(int amount)
        {
            if (IsDead || amount <= 0) return 0;

            if (Vulnerable > 0) amount = Mathf.FloorToInt(amount * VulnerableMultiplier);

            int blocked = Mathf.Min(Armor, amount);
            Armor -= blocked;
            int hpLoss = amount - blocked;
            CurrentHp = Mathf.Max(0, CurrentHp - hpLoss);

            OnChanged?.Invoke();
            RaiseHit(HitKind.Blocked, blocked);
            RaiseHit(HitKind.Damage, hpLoss);
            if (IsDead) OnDied?.Invoke(this);
            return hpLoss;
        }

        public void GainArmor(int amount)
        {
            if (IsDead || amount <= 0) return;
            Armor += amount;
            OnChanged?.Invoke();
        }

        // Returneaza cat HP s-a recuperat efectiv (nu trece de maxHp).
        public int Heal(int amount)
        {
            if (IsDead || amount <= 0) return 0;
            int before = CurrentHp;
            CurrentHp = Mathf.Min(maxHp, CurrentHp + amount);
            OnChanged?.Invoke();
            return CurrentHp - before;
        }

        // Pierdere de HP care ignora armura (ex. poison). Returneaza HP-ul pierdut efectiv.
        // kind spune cum arata numarul care sare din tinta (implicit verde, Poison).
        public int LoseHp(int amount, HitKind kind = HitKind.Poison)
        {
            if (IsDead || amount <= 0) return 0;

            int hpLoss = Mathf.Min(CurrentHp, amount);
            CurrentHp -= hpLoss;

            OnChanged?.Invoke();
            RaiseHit(kind, hpLoss);
            if (IsDead) OnDied?.Invoke(this);
            return hpLoss;
        }

        // Stackurile noi se aduna peste cele existente.
        public void AddPoison(int stacks)
        {
            if (IsDead || stacks <= 0) return;
            Poison += stacks;
            OnChanged?.Invoke();
        }

        public void ReducePoison(int stacks)
        {
            if (Poison == 0 || stacks <= 0) return;
            Poison = Mathf.Max(0, Poison - stacks);
            OnChanged?.Invoke();
        }

        public void AddFocus(int amount)
        {
            if (IsDead || amount <= 0) return;
            Focus += amount;
            OnChanged?.Invoke();
        }

        // Returneaza tot Focus-ul acumulat si il reseteaza (il foloseste un atac).
        public int ConsumeFocus()
        {
            int focus = Focus;
            if (focus == 0) return 0;
            Focus = 0;
            OnChanged?.Invoke();
            return focus;
        }

        // Duratele se aduna (2 ture + 2 ture = 4 ture).
        public void AddVulnerable(int turns)
        {
            if (IsDead || turns <= 0) return;
            Vulnerable += turns;
            OnChanged?.Invoke();
        }

        public void ReduceVulnerable(int turns)
        {
            if (Vulnerable == 0 || turns <= 0) return;
            Vulnerable = Mathf.Max(0, Vulnerable - turns);
            OnChanged?.Invoke();
        }

        // Break: distruge pana la "amount" Armor, fara sa atinga HP-ul.
        // Nu e afectat de Vulnerable. Returneaza cat Armor s-a distrus efectiv.
        public int BreakArmor(int amount)
        {
            if (IsDead || amount <= 0 || Armor == 0) return 0;
            int broken = Mathf.Min(Armor, amount);
            Armor -= broken;
            OnChanged?.Invoke();
            RaiseHit(HitKind.Break, broken);
            return broken;
        }

        // Dread se aduna si nu scade in timpul luptei. Doar vindecarea te scoate din pericol.
        public void AddDread(int amount)
        {
            if (IsDead || amount <= 0) return;
            Dread += amount;
            OnChanged?.Invoke();
        }

        public void ClearArmor()
        {
            if (Armor == 0) return;
            Armor = 0;
            OnChanged?.Invoke();
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DeckBound.Combat
{
    public enum CombatState { NotStarted, PlayerTurn, EnemyTurn, Victory, Defeat }

    // Bucla de lupta: tura eroului -> tura inamicului -> repeta, pana moare cineva.
    public class CombatManager : MonoBehaviour
    {
        [Header("Participanti")]
        [SerializeField] private Combatant hero;
        [SerializeField] private Enemy enemy;

        [Header("Pachet")]
        [Tooltip("Pachetul folosit cand eroul ales nu are pachet propriu (sau cand pornesti direct SampleScene). Daca e gol, se foloseste pachetul de start din cod.")]
        [SerializeField] private List<CardData> startingDeck = new List<CardData>();

        [Header("Reguli")]
        [SerializeField, Min(0)] private int energyPerTurn = 3;
        [SerializeField, Min(0)] private int cardsPerTurn = 3;
        [SerializeField, Min(0f)] private float enemyTurnDelay = 0.75f;
        [SerializeField] private bool startOnPlay = true;
        [Tooltip("Pasiva: atacul care consuma Focus face dmg-ul total (carte + Focus) x acest multiplicator. Vulnerable se aplica peste.")]
        [SerializeField, Min(1f)] private float focusReleaseMultiplier = 1.5f;

        [Header("Mana (Wizard)")]
        [Tooltip("Mana cu care incepe lupta.")]
        [SerializeField, Min(0)] private int startingMana = 0;
        [Tooltip("Mana primita la inceputul fiecarei ture. Mana ramasa se pastreaza intre ture.")]
        [SerializeField, Min(0)] private int manaPerTurn = 1;
        [Tooltip("Maximul de mana. Wizard-ul scaleaza crescand valoarea asta pe parcursul run-ului.")]
        [SerializeField, Min(0)] private int maxMana = 5;
        [Tooltip("Pasiva Arcane Battery: la finalul turei, jumatate din energia nefolosita (rotunjit in jos) devine mana.")]
        [SerializeField] private bool arcaneBattery = true;

        private const int MaxLogLines = 8;
        private readonly List<string> log = new List<string>();

        public Combatant Hero => hero;
        public Enemy Enemy => enemy;
        public DeckManager Deck { get; private set; }
        public int Energy { get; private set; }
        public int MaxEnergy => energyPerTurn;
        public int Mana { get; private set; }
        public int MaxMana => maxMana;
        // Mana e activa doar pentru eroii care o folosesc (Wizard) sau daca pachetul are carti cu mana.
        public bool UsesMana { get; private set; }
        public int TurnNumber { get; private set; }
        public CombatState State { get; private set; } = CombatState.NotStarted;
        public IReadOnlyList<string> Log => log;

        // UI-ul asculta aici ca sa se redeseneze.
        public event Action OnCombatChanged;
        public event Action<CombatState> OnCombatEnded;
        public event Action<Card> OnCardPlayed;

        private void Start()
        {
            if (startOnPlay) StartCombat();
        }

        public void StartCombat()
        {
            if (hero == null || enemy == null)
            {
                Debug.LogError("CombatManager: asigneaza Hero si Enemy in Inspector.", this);
                return;
            }

            StopAllCoroutines();
            log.Clear();
            TurnNumber = 0;

            // Pornit direct din SampleScene (fara meniu): incepem un run cu eroul din scena.
            if (!RunState.Active) RunState.StartNew(HeroSelection.Selected);
            RunState.SetDeckIfEmpty(ChooseStartingDeck());
            enemy.ApplyEncounter(RunState.CurrentFight);

            hero.ResetForCombat();
            enemy.ResetForCombat();
            if (RunState.HeroHp > 0) hero.SetCurrentHp(RunState.HeroHp);

            var deckData = new List<CardData>(RunState.Deck);
            Deck = new DeckManager(deckData);

            var selected = HeroSelection.Selected;
            UsesMana = (selected != null && selected.usesMana) || deckData.Exists(c => c != null && c.manaCost > 0);
            Mana = UsesMana ? Mathf.Min(startingMana, maxMana) : 0;
            Deck.OnReshuffled += () => AddLog("Discard pile shuffled into the draw pile.");

            AddLog($"Fight {RunState.FightIndex + 1}/{RunState.FightCount}: {hero.DisplayName} vs {enemy.DisplayName}.");
            StartPlayerTurn();
        }

        private void StartPlayerTurn()
        {
            TurnNumber++;
            State = CombatState.PlayerTurn;
            hero.ClearArmor();
            DecayPoison(enemy); // poison-ul aplicat de erou scade la inceputul turei lui
            Energy = energyPerTurn;
            if (UsesMana) GainMana(manaPerTurn);
            Deck.Draw(cardsPerTurn);
            AddLog($"— Turn {TurnNumber} —");
            NotifyChanged();
        }

        public bool CanPlay(Card card)
        {
            return State == CombatState.PlayerTurn
                && card != null
                && Energy >= card.Cost
                && Mana >= card.ManaCost
                && ContainsInHand(card);
        }

        public bool PlayCard(Card card)
        {
            if (!CanPlay(card)) return false;

            Energy -= card.Cost;
            Mana -= card.ManaCost;

            if (card.Damage > 0)
            {
                // Focus-ul acumulat se adauga la acest atac si se consuma.
                int focus = hero.ConsumeFocus();
                int damage = card.Damage + focus;
                if (focus > 0) damage = Mathf.FloorToInt(damage * focusReleaseMultiplier);
                int hpLoss = enemy.TakeDamage(damage);
                string bonus = focus > 0 ? $" (+{focus} Focus, x{focusReleaseMultiplier})" : "";
                AddLog($"{card.Name}{bonus}: {enemy.DisplayName} loses {hpLoss} HP.");

                if (card.Lifesteal > 0)
                {
                    int healed = hero.Heal(card.Lifesteal);
                    AddLog($"{hero.DisplayName} heals {healed} HP.");
                }
            }

            if (card.Vulnerable > 0)
            {
                enemy.AddVulnerable(card.Vulnerable);
                AddLog($"{card.Name}: {enemy.DisplayName} is Vulnerable for {enemy.Vulnerable} turns.");
            }

            if (card.Focus > 0)
            {
                hero.AddFocus(card.Focus);
                AddLog($"{card.Name}: {hero.DisplayName} has {hero.Focus} Focus.");
            }

            if (card.Poison > 0)
            {
                enemy.AddPoison(card.Poison);
                AddLog($"{card.Name}: {enemy.DisplayName} gains {card.Poison} Poison ({enemy.Poison} total).");
            }

            if (card.Armor > 0)
            {
                hero.GainArmor(card.Armor);
                AddLog($"{card.Name}: {hero.DisplayName} gains {card.Armor} Armor.");
            }

            if (card.Heal > 0)
            {
                int healed = hero.Heal(card.Heal);
                AddLog($"{card.Name}: {hero.DisplayName} heals {healed} HP.");
            }

            if (card.ManaGain > 0)
            {
                int gained = GainMana(card.ManaGain);
                AddLog($"{card.Name}: gain {gained} Mana ({Mana}/{maxMana}).");
            }

            Deck.Discard(card);
            OnCardPlayed?.Invoke(card);

            if (!CheckCombatEnd()) NotifyChanged();
            return true;
        }

        public void EndPlayerTurn()
        {
            if (State != CombatState.PlayerTurn) return;

            // Arcane Battery: energia ramasa nu se pierde, devine mana.
            // Primesti jumatate din energia ramasa, rotunjit in jos (ex. 3 energie -> 1 mana).
            if (UsesMana && arcaneBattery && Energy > 0)
            {
                int gained = GainMana(Energy / 2);
                if (gained > 0) AddLog($"Arcane Battery: {Energy} unused Energy becomes {gained} Mana ({Mana}/{maxMana}).");
                Energy = 0;
            }

            Deck.DiscardHand();
            StartCoroutine(EnemyTurnRoutine());
        }

        private IEnumerator EnemyTurnRoutine()
        {
            State = CombatState.EnemyTurn;

            // Final de tura erou: inamicul ia dmg din poison, iar Vulnerable scade cu 1.
            TickPoison(enemy);
            enemy.ReduceVulnerable(1);
            NotifyChanged();
            if (CheckCombatEnd()) yield break;

            if (enemyTurnDelay > 0f) yield return new WaitForSeconds(enemyTurnDelay);

            DecayPoison(hero); // inceput de tura inamic

            if (!enemy.KeepArmorBetweenTurns) enemy.ClearArmor();
            var move = enemy.NextMove;
            int armorBefore = hero.Armor;
            bool heroVulnerable = hero.Vulnerable > 0;
            int hpLoss = enemy.TakeTurn(hero);

            if (move != null && move.damage > 0)
            {
                int incoming = heroVulnerable ? Mathf.FloorToInt(move.damage * Combatant.VulnerableMultiplier) : move.damage;
                int blocked = Mathf.Min(armorBefore, incoming);
                AddLog($"{enemy.DisplayName} uses {move.moveName}: {blocked} blocked, {hpLoss} damage taken.");
            }
            if (move != null && move.armor > 0)
                AddLog($"{enemy.DisplayName} gains {move.armor} Armor.");
            if (move != null && move.poison > 0)
                AddLog($"{hero.DisplayName} gains {move.poison} Poison.");

            if (CheckCombatEnd()) yield break;

            // Final de tura inamic: eroul ia dmg din poison, iar Vulnerable scade cu 1.
            TickPoison(hero);
            hero.ReduceVulnerable(1);

            // Vulnerable de la inamic se aplica DUPA scadere, ca "2 ture" sa insemne
            // urmatoarele 2 atacuri ale inamicului (altfel prima tura s-ar pierde imediat).
            if (move != null && move.vulnerable > 0)
            {
                hero.AddVulnerable(move.vulnerable);
                AddLog($"{hero.DisplayName} is Vulnerable for {hero.Vulnerable} turns.");
            }
            if (CheckCombatEnd()) yield break;

            StartPlayerTurn();
        }

        // Poison: la finalul turei, pierde HP cat are stackuri (ignora armura).
        private void TickPoison(Combatant target)
        {
            if (target.Poison <= 0 || target.IsDead) return;
            int hpLoss = target.LoseHp(target.Poison);
            AddLog($"{target.DisplayName} takes {hpLoss} Poison damage.");
        }

        // Poison: la inceputul turei pierde 1 stack.
        private void DecayPoison(Combatant target)
        {
            target.ReducePoison(1);
        }

        // Returneaza true daca lupta s-a terminat.
        private bool CheckCombatEnd()
        {
            if (enemy.IsDead) return EndCombat(CombatState.Victory, "Victory!");
            if (hero.IsDead) return EndCombat(CombatState.Defeat, "Defeat...");
            return false;
        }

        private bool EndCombat(CombatState result, string message)
        {
            State = result;
            AddLog(message);
            NotifyChanged();
            OnCombatEnded?.Invoke(result);
            return true;
        }

        private bool ContainsInHand(Card card)
        {
            foreach (var c in Deck.Hand)
            {
                if (c == card) return true;
            }
            return false;
        }

        private void AddLog(string line)
        {
            log.Add(line);
            if (log.Count > MaxLogLines) log.RemoveAt(0);
            Debug.Log($"[Combat] {line}");
        }

        private void NotifyChanged()
        {
            OnCombatChanged?.Invoke();
        }

        // Ordinea: pachetul eroului ales -> pachetul din Inspector -> pachetul din cod.
        private List<CardData> ChooseStartingDeck()
        {
            var selected = HeroSelection.Selected;
            if (selected != null && selected.startingDeck != null && selected.startingDeck.Count > 0)
                return new List<CardData>(selected.startingDeck);
            if (startingDeck.Count > 0) return new List<CardData>(startingDeck);
            return StarterDecks.CreateBruiserDeck();
        }

        // Adauga mana fara sa treaca de maxim. Returneaza cata s-a adaugat de fapt.
        private int GainMana(int amount)
        {
            int before = Mana;
            Mana = Mathf.Clamp(Mana + amount, 0, maxMana);
            return Mana - before;
        }

        // Pentru progresia din run (pasiva Arcane Battery: +1 mana maxima la fiecare 3 encountere).
        public void IncreaseMaxMana(int amount)
        {
            maxMana = Mathf.Max(0, maxMana + amount);
            NotifyChanged();
        }
    }
}

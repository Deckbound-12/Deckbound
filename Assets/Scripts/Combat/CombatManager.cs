using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DeckBound.Combat
{
    public enum CombatState { NotStarted, PlayerTurn, EnemyTurn, Victory, Defeat }

    // Bucla de lupta: tura party-ului -> tura inamicului -> repeta, pana moare inamicul sau tot party-ul.
    public class CombatManager : MonoBehaviour
    {
        [Header("Participanti")]
        [Tooltip("Primul erou din party. Coechipierii recrutati sunt copii ale lui, puse langa el.")]
        [SerializeField] private Combatant hero;
        [SerializeField] private Enemy enemy;

        [Header("Pachet")]
        [Tooltip("Pachetul folosit cand eroul ales nu are pachet propriu (sau cand pornesti direct SampleScene). Daca e gol, se foloseste pachetul de start din cod.")]
        [SerializeField] private List<CardData> startingDeck = new List<CardData>();

        [Header("Reguli")]
        [SerializeField, Min(0)] private int energyPerTurn = 3;
        [SerializeField, Min(0)] private int cardsPerTurn = 4;
        [Tooltip("Carti trase in plus pe tura pentru fiecare coechipier in viata.")]
        [SerializeField, Min(0)] private int extraCardsPerAlly = 1;
        [SerializeField, Min(0f)] private float enemyTurnDelay = 0.75f;
        [SerializeField] private bool startOnPlay = true;
        [Tooltip("Pasiva: atacul care consuma Focus face dmg-ul total (carte + Focus) x acest multiplicator. Vulnerable se aplica peste.")]
        [SerializeField, Min(1f)] private float focusReleaseMultiplier = 1.5f;

        [Header("Party")]
        // Eroii stau in zig-zag (jos, sus, jos...), ca in Slay the Spire 2. Distantele sunt in unitati din lume.
        [Tooltip("Distanta pe orizontala intre doi eroi vecini.")]
        [SerializeField] private float partySpacingX = 1.5f;
        [Tooltip("Cat de sus stau eroii de pe randul din spate (al 2-lea, al 4-lea...).")]
        [SerializeField] private float partyBackRowY = 1.2f;
        [Tooltip("Cu 3+ eroi, tot party-ul se muta putin spre stanga, ca sa nu ajunga peste mana de carti.")]
        [SerializeField] private float partyShiftLeftForThree = 0.6f;
        [Tooltip("Marimea eroilor cu 2 eroi in party.")]
        [SerializeField, Range(0.3f, 1f)] private float partyScaleTwo = 0.8f;
        [Tooltip("Marimea eroilor cu 3+ eroi in party.")]
        [SerializeField, Range(0.3f, 1f)] private float partyScaleThree = 0.7f;

        [Header("Mana (Wizard)")]
        [Tooltip("Mana cu care incepe lupta.")]
        [SerializeField, Min(0)] private int startingMana = 0;
        [Tooltip("Mana primita la inceputul fiecarei ture. Mana ramasa se pastreaza intre ture.")]
        [SerializeField, Min(0)] private int manaPerTurn = 1;
        [Tooltip("Maximul de mana la inceputul run-ului. Creste cu 1 la fiecare 3 lupte castigate (Arcane Battery).")]
        [SerializeField, Min(0)] private int maxMana = 5;
        [Tooltip("Pasiva Arcane Battery: la finalul turei, jumatate din energia nefolosita (rotunjit in jos) devine mana.")]
        [SerializeField] private bool arcaneBattery = true;

        private const int MaxLogLines = 8;
        private readonly List<string> log = new List<string>();
        private readonly List<Combatant> party = new List<Combatant>();
        private int currentMaxMana;

        public Combatant Hero => hero;
        // Locul eroului din scena inainte de asezarea party-ului; barele de HP se aliniaza fata de el.
        public Vector3 PartyOrigin { get; private set; }
        // Cat de mari sunt eroii acum (1 = solo); barele de HP folosesc aceeasi scara.
        public float PartyScale { get; private set; } = 1f;
        public IReadOnlyList<Combatant> Party => party;
        public Enemy Enemy => enemy;
        public DeckManager Deck { get; private set; }
        public int Energy { get; private set; }
        public int MaxEnergy => energyPerTurn;
        public int Mana { get; private set; }
        public int MaxMana => currentMaxMana;
        // Mana e activa doar daca cineva din party o foloseste (Wizard) sau daca pachetul are carti cu mana.
        public bool UsesMana { get; private set; }
        public int TurnNumber { get; private set; }
        public CombatState State { get; private set; } = CombatState.NotStarted;
        public IReadOnlyList<string> Log => log;

        // Pe cine ataca inamicul tura asta (se vede deasupra eroului).
        public Combatant EnemyTarget { get; private set; }
        // Cine primeste Armor-ul si Heal-ul din carti. Implicit cel atacat; se schimba cu click pe erou.
        public Combatant GuardTarget { get; private set; }

        // UI-ul asculta aici ca sa se redeseneze.
        public event Action OnCombatChanged;
        public event Action<CombatState> OnCombatEnded;
        public event Action<Card> OnCardPlayed;
        // Inamicul tocmai si-a facut mutarea (folosit pentru sunete/efecte).
        public event Action<EnemyMove> OnEnemyMove;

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

            // Pornit direct din SampleScene (fara harta): incepem un run cu eroul din scena.
            if (!RunState.Active) RunState.StartNew(HeroSelection.Selected);
            RunState.EnsureDeck(ChooseStartingDeck());

            BuildParty();
            enemy.ApplyEncounter(RunState.CurrentOrDefaultEncounter());
            enemy.ResetForCombat();

            var cards = new List<Card>();
            foreach (var rc in RunState.Deck)
                cards.Add(new Card(rc.data, party[Mathf.Clamp(rc.owner, 0, party.Count - 1)]));
            Deck = new DeckManager(cards);

            bool heroUsesMana = RunState.Party.Exists(m => m.hero != null && m.hero.usesMana);
            UsesMana = heroUsesMana || RunState.Deck.Exists(c => c.data.manaCost > 0);
            currentMaxMana = maxMana + (arcaneBattery ? RunState.EncountersWon / RunState.EncountersPerMaxMana : 0);
            Mana = UsesMana ? Mathf.Min(startingMana, currentMaxMana) : 0;
            Deck.OnReshuffled += () => AddLog("Discard pile shuffled into the draw pile.");

            AddLog($"{PartyNames()} vs {enemy.DisplayName}.");
            StartPlayerTurn();
        }

        // Primul erou e cel din scena; ceilalti sunt copii ale lui, cu datele eroului recrutat.
        private void BuildParty()
        {
            if (party.Count == 0)
            {
                PartyOrigin = hero.transform.position;
                party.Add(hero);
                for (int i = 1; i < RunState.Party.Count; i++)
                {
                    var copy = Instantiate(hero.gameObject, PartySlot(i, RunState.Party.Count), hero.transform.rotation, hero.transform.parent);
                    copy.name = $"Hero {i + 1} ({RunState.Party[i].Name})";
                    var loader = copy.GetComponent<SelectedHeroLoader>();
                    var combatant = copy.GetComponent<Combatant>();
                    if (loader != null) loader.Apply(RunState.Party[i].hero);
                    else combatant.SetDisplayName(RunState.Party[i].Name);
                    party.Add(combatant);
                }

                if (party.Count > 1)
                {
                    PartyScale = party.Count >= 3 ? partyScaleThree : partyScaleTwo;
                    for (int i = 0; i < party.Count; i++)
                    {
                        var member = party[i];
                        member.transform.position = PartySlot(i, party.Count);
                        member.transform.localScale *= PartyScale;
                        // Randul din fata se deseneaza peste cel din spate (ordinea doar creste, ca sa nu treaca sub fundal).
                        foreach (var sprite in member.GetComponentsInChildren<SpriteRenderer>()) sprite.sortingOrder += i % 2 == 0 ? 2 : 1;
                        var animator = member.GetComponent<CardPlayAnimator>();
                        if (animator != null) animator.SetRestPosition(member.transform.position);
                    }
                }
            }

            for (int i = 0; i < party.Count; i++)
            {
                var member = RunState.Party[i];
                if (member.maxHp <= 0) { member.maxHp = party[i].MaxHp; member.hp = member.maxHp; }
                party[i].SetMaxHp(member.maxHp); // reseteaza armura, poison, focus...
                party[i].SetCurrentHp(member.hp);
            }
        }

        // Locul eroului i in zig-zag: pozitiile pare jos (in fata), cele impare sus (in spate).
        private Vector3 PartySlot(int index, int count)
        {
            float shift = count >= 3 ? -partyShiftLeftForThree : 0f;
            float y = index % 2 == 1 ? partyBackRowY : 0f;
            return PartyOrigin + new Vector3(shift + index * partySpacingX, y, 0f);
        }

        private void StartPlayerTurn()
        {
            TurnNumber++;
            State = CombatState.PlayerTurn;
            foreach (var member in party) member.ClearArmor();
            DecayPoison(enemy); // poison-ul aplicat de party scade la inceputul turei
            Energy = energyPerTurn;
            if (UsesMana) GainMana(manaPerTurn);
            Deck.Draw(cardsPerTurn + extraCardsPerAlly * Mathf.Max(0, AliveCount() - 1));
            PickEnemyTarget();
            AddLog($"— Turn {TurnNumber} —");
            NotifyChanged();
        }

        // Inamicul alege la inceputul turei pe cine ataca; Armor-ul merge implicit la acel erou.
        private void PickEnemyTarget()
        {
            var alive = party.FindAll(c => !c.IsDead);
            EnemyTarget = alive.Count > 0 ? alive[UnityEngine.Random.Range(0, alive.Count)] : null;
            GuardTarget = EnemyTarget;
        }

        // Click pe un erou: Armor-ul si Heal-ul din carti merg la el.
        public void SetGuardTarget(Combatant member)
        {
            if (member == null || member.IsDead || !party.Contains(member)) return;
            GuardTarget = member;
            NotifyChanged();
        }

        public bool CanPlay(Card card)
        {
            return State == CombatState.PlayerTurn
                && card != null
                && (card.Owner == null || !card.Owner.IsDead)
                && Energy >= card.Cost
                && Mana >= card.ManaCost
                && ContainsInHand(card);
        }

        public bool PlayCard(Card card)
        {
            if (!CanPlay(card)) return false;

            var owner = card.Owner != null ? card.Owner : hero;
            var guard = GuardTarget != null && !GuardTarget.IsDead ? GuardTarget : owner;

            Energy -= card.Cost;
            Mana -= card.ManaCost;

            if (card.Damage > 0)
            {
                // Focus-ul acumulat de eroul cartii se adauga la acest atac si se consuma.
                int focus = owner.ConsumeFocus();
                int damage = card.Damage + focus;
                if (focus > 0) damage = Mathf.FloorToInt(damage * focusReleaseMultiplier);
                int hpLoss = enemy.TakeDamage(damage);
                string bonus = focus > 0 ? $" (+{focus} Focus, x{focusReleaseMultiplier})" : "";
                AddLog($"{owner.DisplayName}: {card.Name}{bonus}, {enemy.DisplayName} loses {hpLoss} HP.");

                if (card.Lifesteal > 0)
                {
                    int healed = owner.Heal(card.Lifesteal);
                    AddLog($"{owner.DisplayName} heals {healed} HP.");
                }
            }

            if (card.Vulnerable > 0)
            {
                enemy.AddVulnerable(card.Vulnerable);
                AddLog($"{card.Name}: {enemy.DisplayName} is Vulnerable for {enemy.Vulnerable} turns.");
            }

            if (card.Focus > 0)
            {
                owner.AddFocus(card.Focus);
                AddLog($"{card.Name}: {owner.DisplayName} has {owner.Focus} Focus.");
            }

            if (card.Poison > 0)
            {
                enemy.AddPoison(card.Poison);
                AddLog($"{card.Name}: {enemy.DisplayName} gains {card.Poison} Poison ({enemy.Poison} total).");
            }

            if (card.Armor > 0)
            {
                guard.GainArmor(card.Armor);
                AddLog($"{card.Name}: {guard.DisplayName} gains {card.Armor} Armor.");
            }

            if (card.Heal > 0)
            {
                int healed = guard.Heal(card.Heal);
                AddLog($"{card.Name}: {guard.DisplayName} heals {healed} HP.");
            }

            if (card.ManaGain > 0)
            {
                int gained = GainMana(card.ManaGain);
                AddLog($"{card.Name}: gain {gained} Mana ({Mana}/{currentMaxMana}).");
            }

            Deck.Discard(card);
            OnCardPlayed?.Invoke(card);

            if (!CheckCombatEnd()) NotifyChanged();
            return true;
        }

        public void EndPlayerTurn()
        {
            if (State != CombatState.PlayerTurn) return;

            // Arcane Battery: jumatate din energia ramasa (rotunjit in jos) devine mana.
            if (UsesMana && arcaneBattery && Energy > 0)
            {
                int gained = GainMana(Energy / 2);
                if (gained > 0) AddLog($"Arcane Battery: {Energy} unused Energy becomes {gained} Mana ({Mana}/{currentMaxMana}).");
                Energy = 0;
            }

            Deck.DiscardHand();
            StartCoroutine(EnemyTurnRoutine());
        }

        private IEnumerator EnemyTurnRoutine()
        {
            State = CombatState.EnemyTurn;

            // Final de tura party: inamicul ia dmg din poison, iar Vulnerable scade cu 1.
            TickPoison(enemy);
            enemy.ReduceVulnerable(1);
            NotifyChanged();
            if (CheckCombatEnd()) yield break;

            if (enemyTurnDelay > 0f) yield return new WaitForSeconds(enemyTurnDelay);

            foreach (var member in party) DecayPoison(member); // inceput de tura inamic

            // Daca tinta a murit intre timp, inamicul isi alege alta.
            if (EnemyTarget == null || EnemyTarget.IsDead) PickEnemyTarget();
            var target = EnemyTarget;

            if (!enemy.KeepArmorBetweenTurns) enemy.ClearArmor();
            var move = enemy.NextMove;
            int armorBefore = target.Armor;
            bool targetVulnerable = target.Vulnerable > 0;
            int hpLoss = enemy.TakeTurn(target);
            if (move != null) OnEnemyMove?.Invoke(move);

            if (move != null && move.damage > 0)
            {
                int incoming = targetVulnerable ? Mathf.FloorToInt(move.damage * Combatant.VulnerableMultiplier) : move.damage;
                int blocked = Mathf.Min(armorBefore, incoming);
                AddLog($"{enemy.DisplayName} uses {move.moveName} on {target.DisplayName}: {blocked} blocked, {hpLoss} damage taken.");
            }
            if (move != null && move.armor > 0)
                AddLog($"{enemy.DisplayName} gains {move.armor} Armor.");
            if (move != null && move.poison > 0)
                AddLog($"{target.DisplayName} gains {move.poison} Poison.");
            if (target.IsDead) AddLog($"{target.DisplayName} has fallen!");

            if (CheckCombatEnd()) yield break;

            // Final de tura inamic: party-ul ia dmg din poison, iar Vulnerable scade cu 1.
            foreach (var member in party)
            {
                TickPoison(member);
                member.ReduceVulnerable(1);
            }

            // Vulnerable de la inamic se aplica DUPA scadere, ca "2 ture" sa insemne urmatoarele 2 atacuri.
            if (move != null && move.vulnerable > 0 && !target.IsDead)
            {
                target.AddVulnerable(move.vulnerable);
                AddLog($"{target.DisplayName} is Vulnerable for {target.Vulnerable} turns.");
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

        private int AliveCount()
        {
            int count = 0;
            foreach (var member in party) if (!member.IsDead) count++;
            return count;
        }

        // Returneaza true daca lupta s-a terminat.
        private bool CheckCombatEnd()
        {
            if (enemy.IsDead) return EndCombat(CombatState.Victory, "Victory!");
            if (AliveCount() == 0) return EndCombat(CombatState.Defeat, "Defeat...");
            return false;
        }

        private bool EndCombat(CombatState result, string message)
        {
            State = result;
            if (result == CombatState.Victory) RunState.RecordVictory(party);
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

        private string PartyNames()
        {
            var names = new List<string>();
            foreach (var member in party) names.Add(member.DisplayName);
            return string.Join(" & ", names);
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
            Mana = Mathf.Clamp(Mana + amount, 0, currentMaxMana);
            return Mana - before;
        }

        public void IncreaseMaxMana(int amount)
        {
            currentMaxMana = Mathf.Max(0, currentMaxMana + amount);
            NotifyChanged();
        }
    }
}

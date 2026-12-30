using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DeckBound.Combat
{
    public enum CombatState { NotStarted, PlayerTurn, EnemyTurn, Victory, Defeat }

    // Bucla de lupta: tura party-ului -> tura inamicilor -> repeta, pana mor toti inamicii sau tot party-ul.
    public class CombatManager : MonoBehaviour
    {
        [Header("Participanti")]
        [Tooltip("Primul erou din party. Coechipierii recrutati sunt copii ale lui, puse langa el.")]
        [SerializeField] private Combatant hero;
        [Tooltip("Primul inamic. Ceilalti inamici din grup sunt copii ale lui, puse langa el.")]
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
        [Tooltip("Pauza dintre mutarile inamicilor, cand sunt mai multi.")]
        [SerializeField, Min(0f)] private float delayBetweenEnemies = 0.6f;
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

        [Header("Inamici")]
        // Inamicii stau tot in zig-zag, in oglinda fata de eroi: primul in dreapta jos, urmatorii spre mijloc.
        [Tooltip("Distanta pe orizontala intre doi inamici vecini.")]
        [SerializeField] private float enemySpacingX = 1.6f;
        [Tooltip("Cat de sus stau inamicii de pe randul din spate (al 2-lea).")]
        [SerializeField] private float enemyBackRowY = 1.3f;
        [Tooltip("Cu 3 inamici, grupul se muta putin spre dreapta, ca sa nu ajunga peste mana de carti.")]
        [SerializeField] private float enemyShiftRightForThree = 0.6f;
        [Tooltip("Marimea inamicilor cu 2 inamici in lupta.")]
        [SerializeField, Range(0.3f, 1f)] private float enemyScaleTwo = 0.8f;
        [Tooltip("Marimea inamicilor cu 3 inamici in lupta.")]
        [SerializeField, Range(0.3f, 1f)] private float enemyScaleThree = 0.7f;

        [Header("Boss")]
        [Tooltip("Marimea scheletilor chemati de boss in faza 2 (fata de un inamic normal).")]
        [SerializeField, Range(0.3f, 1f)] private float summonScale = 0.65f;
        [Tooltip("Cat de mult intra un schelet chemat peste marginea boss-ului / a vecinului (unitati din lume).")]
        [SerializeField] private float summonOverlap = 0.2f;
        [Tooltip("Pentru test: pornit direct din SampleScene, lupta e cu boss-ul (Bone Warden).")]
        [SerializeField] private bool testBossFight = false;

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
        private readonly List<Enemy> enemies = new List<Enemy>();
        private int currentMaxMana;
        private bool enemyHomeSaved;
        private Vector3 enemyHomeScale;
        private int[] enemyBaseSorting = new int[0];

        // Starea pasivelor, cate o valoare pentru fiecare erou din party (acelasi index ca Party).
        private bool[] playedAttackThisTurn = new bool[0]; // Patience
        private int[] frenzyHits = new int[0];              // Frenzy: lovituri primite
        private bool[] frenzyReady = new bool[0];           // Frenzy: urmatoarea carte costa mai putin
        private bool firstCardPlayed;                       // relicva Cracked Mirror
        private int enemiesDefeated;                        // Frenzy: inamici ucisi in lupta asta

        public Combatant Hero => hero;
        // Locul eroului din scena inainte de asezarea party-ului; barele de HP se aliniaza fata de el.
        public Vector3 PartyOrigin { get; private set; }
        // Cat de mari sunt eroii acum (1 = solo); barele de HP folosesc aceeasi scara.
        public float PartyScale { get; private set; } = 1f;
        public IReadOnlyList<Combatant> Party => party;
        // Toti inamicii luptei (si cei morti), in ordinea din grup. Primul e cel din scena.
        public IReadOnlyList<Enemy> Enemies => enemies;
        // Inamicul pe care il lovesc cartile cu o singura tinta (se schimba cu click pe inamic).
        public Enemy TargetEnemy { get; private set; }
        // Pentru codul vechi (animatii, debug UI): tinta curenta, altfel primul inamic.
        public Enemy Enemy => TargetEnemy != null ? TargetEnemy : enemies.Count > 0 ? enemies[0] : enemy;
        // Inamicul care isi face mutarea chiar acum (pentru sunete).
        public Enemy ActingEnemy { get; private set; }
        // Locul primului inamic inainte de asezarea grupului; barele de HP se aliniaza fata de el.
        public Vector3 EnemyOrigin { get; private set; }
        // Cat de mari sunt inamicii acum (1 = singur); barele de HP folosesc aceeasi scara.
        public float EnemyGroupScale { get; private set; } = 1f;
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

        // Pe cine ataca primul inamic in viata tura asta (fiecare inamic are tinta lui: Enemy.Target).
        public Combatant EnemyTarget
        {
            get
            {
                foreach (var e in enemies) if (!e.IsDead && e.Target != null) return e.Target;
                return null;
            }
        }
        // Cine primeste Armor-ul si Heal-ul din carti. Implicit cel atacat; se schimba cu click pe erou.
        public Combatant GuardTarget { get; private set; }

        // UI-ul asculta aici ca sa se redeseneze.
        public event Action OnCombatChanged;
        public event Action<CombatState> OnCombatEnded;
        public event Action<Card> OnCardPlayed;
        // Un inamic tocmai si-a facut mutarea (folosit pentru sunete/efecte). Inamicul e in ActingEnemy.
        public event Action<EnemyMove> OnEnemyMove;
        // Un boss a intrat in faza 2 (pentru textul mare de pe ecran).
        public event Action<Enemy, BossPhase> OnBossPhase;

        private void Awake()
        {
            // Test: pornit direct din SampleScene cu "Test Boss Fight" bifat, lupta e cu boss-ul.
            // In Awake, ca bannerul si ecranul de final (RunCombatScreens) sa stie de la inceput ca e boss.
            if (testBossFight && !RunState.Active)
            {
                RunState.StartNew(HeroSelection.Selected);
                RunState.SetPendingEncounter(Encounters.Boss());
            }
        }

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
            BuildEnemies(RunState.CurrentOrDefaultEncounter());

            playedAttackThisTurn = new bool[party.Count];
            frenzyHits = new int[party.Count];
            frenzyReady = new bool[party.Count];
            firstCardPlayed = false;
            enemiesDefeated = 0;

            var cards = new List<Card>();
            foreach (var rc in RunState.Deck)
                cards.Add(new Card(rc.data, party[Mathf.Clamp(rc.owner, 0, party.Count - 1)]));
            Deck = new DeckManager(cards);

            bool heroUsesMana = RunState.Party.Exists(m => m.hero != null && m.hero.usesMana);
            UsesMana = heroUsesMana || RunState.Deck.Exists(c => c.data.manaCost > 0);
            currentMaxMana = maxMana + (arcaneBattery ? RunState.EncountersWon / RunState.EncountersPerMaxMana : 0);
            if (RunState.HasRelic(RelicId.ManaPrism)) currentMaxMana += 1;
            Mana = UsesMana ? Mathf.Min(startingMana, currentMaxMana) : 0;
            Deck.OnReshuffled += () => AddLog("Discard pile shuffled into the draw pile.");

            AddLog($"{PartyNames()} vs {EnemyNames()}.");
            ApplyStartOfCombatEffects();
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

        // Inamicii luptei: primul e cel din scena, ceilalti sunt copii ale lui, puse in zig-zag spre mijloc.
        private void BuildEnemies(Encounter encounter)
        {
            var specs = encounter != null && encounter.enemies.Count > 0 ? encounter.enemies : new List<EnemySpec> { null };
            int count = Mathf.Clamp(specs.Count, 1, Encounters.MaxEnemies);

            if (!enemyHomeSaved)
            {
                enemyHomeSaved = true;
                EnemyOrigin = enemy.transform.position;
                enemyHomeScale = enemy.transform.localScale;
                var sprites = enemy.GetComponentsInChildren<SpriteRenderer>();
                enemyBaseSorting = new int[sprites.Length];
                for (int i = 0; i < sprites.Length; i++) enemyBaseSorting[i] = sprites[i].sortingOrder;
            }

            // Copiile din lupta trecuta (doar daca lupta se reporneste in aceeasi scena).
            foreach (var old in enemies) old.OnDied -= HandleEnemyDied;
            for (int i = 1; i < enemies.Count; i++) if (enemies[i] != null) Destroy(enemies[i].gameObject);
            enemies.Clear();

            EnemyGroupScale = count >= 3 ? enemyScaleThree : count == 2 ? enemyScaleTwo : 1f;
            for (int i = 0; i < count; i++)
            {
                Enemy e = enemy;
                if (i > 0)
                {
                    e = Instantiate(enemy.gameObject, enemy.transform.parent).GetComponent<Enemy>();
                    e.name = $"Enemy {i + 1}";
                }
                e.gameObject.SetActive(true);
                var slot = EnemySlot(i, count);
                var parent = e.transform.parent;
                e.SetHome(parent != null ? parent.InverseTransformPoint(slot) : slot, enemyHomeScale * EnemyGroupScale);

                // Randul din fata se deseneaza peste cel din spate (ordinea doar creste, ca sa nu treaca sub fundal).
                var sprites = e.GetComponentsInChildren<SpriteRenderer>();
                for (int s = 0; s < sprites.Length; s++)
                {
                    int baseOrder = s < enemyBaseSorting.Length ? enemyBaseSorting[s] : sprites[s].sortingOrder;
                    sprites[s].sortingOrder = baseOrder + (count <= 1 ? 0 : i % 2 == 1 ? 1 : 2);
                    var c = sprites[s].color;
                    c.a = 1f;
                    sprites[s].color = c;
                    sprites[s].enabled = true;
                }

                if (specs[i] != null) e.ApplyEncounter(specs[i]);
                e.ResetForCombat();
                e.OnDied += HandleEnemyDied;
                enemies.Add(e);
            }
            TargetEnemy = enemies[0];
        }

        // Locul inamicului i: in oglinda fata de eroi. Pozitiile pare jos (in fata), cele impare sus (in spate).
        private Vector3 EnemySlot(int index, int count)
        {
            if (count <= 1) return EnemyOrigin;
            float shift = count >= 3 ? enemyShiftRightForThree : 0f;
            float y = index % 2 == 1 ? enemyBackRowY : 0f;
            return EnemyOrigin + new Vector3(shift - index * enemySpacingX, y, 0f);
        }

        // Marimea unui inamic in grup (pentru bara lui de HP): scheletii chemati au marimea lor.
        public float LayoutScaleOf(Enemy e) => e != null && e.Summoner != null ? summonScale : EnemyGroupScale;

        // Boss-ul care a chemat ajutoare ramane mare, la locul lui, cu bara din scena.
        public bool KeepsSceneBar(Enemy e) => e != null && enemies.Exists(x => x.Summoner == e);

        public int AliveEnemyCount()
        {
            int count = 0;
            foreach (var e in enemies) if (!e.IsDead) count++;
            return count;
        }

        private List<Enemy> AliveEnemies() => enemies.FindAll(e => !e.IsDead);

        // Inamicul in viata cu cel mai putin HP (Contagion), sau null.
        private Enemy LowestHpEnemy()
        {
            Enemy best = null;
            foreach (var e in enemies)
                if (!e.IsDead && (best == null || e.CurrentHp < best.CurrentHp)) best = e;
            return best;
        }

        // Click pe un inamic: cartile cu o singura tinta il lovesc pe el.
        public void SetTargetEnemy(Enemy target)
        {
            if (target == null || target.IsDead || !enemies.Contains(target)) return;
            TargetEnemy = target;
            NotifyChanged();
        }

        // Daca tinta a murit, trecem la urmatorul inamic in viata.
        private void EnsureTargetEnemy()
        {
            if (TargetEnemy != null && !TargetEnemy.IsDead) return;
            TargetEnemy = null;
            foreach (var e in enemies) if (!e.IsDead) { TargetEnemy = e; break; }
        }

        // Cati inamici in viata il ataca pe acest erou tura asta.
        public int TimesTargeted(Combatant member)
        {
            int count = 0;
            foreach (var e in enemies) if (!e.IsDead && e.Target == member) count++;
            return count;
        }

        // Un inamic a murit (lovitura sau poison).
        private void HandleEnemyDied(Combatant dead)
        {
            enemiesDefeated++;
            AddLog($"{dead.DisplayName} is defeated!");

            // Cand moare boss-ul, scheletii chemati de el se prabusesc si ei.
            foreach (var minion in enemies.ToArray())
            {
                if (minion.IsDead || minion.Summoner != dead) continue;
                AddLog($"{minion.DisplayName} crumbles to dust.");
                minion.LoseHp(minion.CurrentHp, HitKind.Silent);
            }

            // Frenzy: fiecare inamic ucis intareste cartile eroului cu Frenzy pana la finalul luptei.
            if (AliveEnemyCount() > 0)
                for (int i = 0; i < party.Count; i++)
                    if (PassiveOf(i) == HeroPassive.Frenzy && !party[i].IsDead)
                        AddLog($"Frenzy: {party[i].DisplayName}'s cards get +{FrenzyBonus()} damage and Armor.");

            // Contagion: jumatate din poison-ul inamicului mort trece la inamicul cu cel mai putin HP.
            // Daca era ultimul inamic, trece la primul inamic din lupta urmatoare.
            if (PartyHasPassive(HeroPassive.Contagion) && dead.Poison > 0)
            {
                int spread = Mathf.CeilToInt(dead.Poison * Passives.ContagionShare);
                var next = LowestHpEnemy();
                if (next != null)
                {
                    next.AddPoison(spread);
                    AddLog($"Contagion: {spread} Poison spreads to {next.DisplayName} ({next.Poison} total).");
                }
                else
                {
                    RunState.CarriedPoison = spread;
                    AddLog($"Contagion: {spread} Poison will spread to the next fight.");
                }
            }
            EnsureTargetEnemy();
        }

        // Bonusul Frenzy de acum (dmg si armura pe cartile eroului cu Frenzy).
        private int FrenzyBonus() => enemiesDefeated * Passives.FrenzyKillBonus;

        // Relicvele si pasivele care se aplica o singura data, la inceputul luptei.
        private void ApplyStartOfCombatEffects()
        {
            // Contagion: poison-ul ramas pe inamicul ucis in lupta trecuta.
            if (RunState.CarriedPoison > 0)
            {
                var first = LowestHpEnemy();
                first.AddPoison(RunState.CarriedPoison);
                AddLog($"Contagion: {first.DisplayName} starts with {RunState.CarriedPoison} Poison.");
                RunState.CarriedPoison = 0;
            }

            if (RunState.HasRelic(RelicId.HexSigil))
            {
                foreach (var e in enemies) e.AddVulnerable(Relics.HexVulnerable);
                AddLog($"Hex Sigil: every enemy is Vulnerable for {Relics.HexVulnerable} turns.");
            }

            if (RunState.HasRelic(RelicId.StillWater))
            {
                foreach (var member in party) member.AddFocus(Relics.StillWaterFocus);
                AddLog($"Still Water: every hero gains {Relics.StillWaterFocus} Focus.");
            }

            if (UsesMana && RunState.HasRelic(RelicId.ManaPrism))
            {
                int gained = GainMana(Relics.PrismMana);
                if (gained > 0) AddLog($"Mana Prism: gain {gained} Mana.");
            }
        }

        // Pasiva eroului de pe pozitia i din party.
        private HeroPassive PassiveOf(int index)
        {
            if (index < 0 || index >= RunState.Party.Count) return HeroPassive.None;
            var data = RunState.Party[index].hero;
            return data != null ? data.passive : HeroPassive.None;
        }

        private HeroPassive PassiveOf(Combatant member) => PassiveOf(party.IndexOf(member));

        private bool PartyHasPassive(HeroPassive passive)
        {
            for (int i = 0; i < party.Count; i++)
                if (PassiveOf(i) == passive && !party[i].IsDead) return true;
            return false;
        }

        // Text scurt pentru UI, sub numele eroului (ex. "Frenzy 2/3"). Gol daca nu e nimic de aratat.
        public string PassiveStatus(Combatant member)
        {
            int i = party.IndexOf(member);
            if (i < 0 || member.IsDead || i >= frenzyHits.Length) return "";
            switch (PassiveOf(i))
            {
                case HeroPassive.Frenzy:
                    string kills = FrenzyBonus() > 0 ? $"  +{FrenzyBonus()} dmg/Armor" : "";
                    return (frenzyReady[i] ? "FRENZY: next card -1 Energy" : $"Frenzy {frenzyHits[i]}/{Passives.FrenzyHitsNeeded}") + kills;
                case HeroPassive.Patience:
                    return playedAttackThisTurn[i] ? "Patience: attacked" : $"Patience: +{Passives.PatienceFocus} Focus next turn";
                default:
                    return "";
            }
        }

        // Costul real al cartii acum (dupa relicve si pasive). Cartea arata acest cost.
        public int EffectiveCost(Card card)
        {
            if (card == null) return 0;
            int cost = card.Cost;
            if (RunState.HasRelic(RelicId.CrackedMirror) && !firstCardPlayed) cost = 0;
            int i = party.IndexOf(card.Owner != null ? card.Owner : hero);
            if (cost > 0 && i >= 0 && i < frenzyReady.Length && frenzyReady[i]) cost -= Passives.FrenzyDiscount;
            return Mathf.Max(0, cost);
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
            foreach (var e in enemies) DecayPoison(e); // poison-ul aplicat de party scade la inceputul turei
            AddLog($"— Turn {TurnNumber} —");

            // Patience: eroul care n-a jucat niciun atac tura trecuta primeste Focus.
            for (int i = 0; i < party.Count; i++)
            {
                if (TurnNumber > 1 && PassiveOf(i) == HeroPassive.Patience && !party[i].IsDead && !playedAttackThisTurn[i])
                {
                    party[i].AddFocus(Passives.PatienceFocus);
                    AddLog($"Patience: {party[i].DisplayName} gains {Passives.PatienceFocus} Focus ({party[i].Focus}).");
                }
                playedAttackThisTurn[i] = false;
            }

            Energy = energyPerTurn;
            int draw = cardsPerTurn + extraCardsPerAlly * Mathf.Max(0, AliveCount() - 1);

            // Relicvele de prima tura.
            if (TurnNumber == 1)
            {
                if (RunState.HasRelic(RelicId.AnchorStone))
                {
                    foreach (var member in party) member.GainArmor(Relics.AnchorArmor);
                    AddLog($"Anchor Stone: every hero gains {Relics.AnchorArmor} Armor.");
                }
                if (RunState.HasRelic(RelicId.EmberLantern)) Energy += 1;
                if (RunState.HasRelic(RelicId.ScoutSatchel)) draw += 2;
            }

            if (UsesMana) GainMana(manaPerTurn);
            Deck.Draw(draw);
            PickEnemyTargets();
            EnsureTargetEnemy();
            NotifyChanged();
        }

        // Fiecare inamic alege la inceputul turei pe cine ataca. Armor-ul merge implicit la eroul atacat de cei mai multi.
        private void PickEnemyTargets()
        {
            foreach (var e in enemies) if (!e.IsDead) e.Target = RandomLivingHero();

            Combatant guard = null;
            int best = 0;
            foreach (var member in party)
            {
                int hits = TimesTargeted(member);
                if (!member.IsDead && hits > best) { best = hits; guard = member; }
            }
            GuardTarget = guard != null ? guard : RandomLivingHero();
        }

        private Combatant RandomLivingHero()
        {
            var alive = party.FindAll(c => !c.IsDead);
            return alive.Count > 0 ? alive[UnityEngine.Random.Range(0, alive.Count)] : null;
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
                && Energy >= EffectiveCost(card)
                && Mana >= card.ManaCost
                && ContainsInHand(card);
        }

        public bool PlayCard(Card card)
        {
            if (!CanPlay(card)) return false;

            var owner = card.Owner != null ? card.Owner : hero;
            var guard = GuardTarget != null && !GuardTarget.IsDead ? GuardTarget : owner;

            int ownerIndex = party.IndexOf(owner);
            int cost = EffectiveCost(card);
            // Frenzy se consuma doar daca a scazut chiar costul cartii (nu pe o carte de 0).
            bool usedFrenzy = ownerIndex >= 0 && frenzyReady[ownerIndex] && cost < card.Cost
                && !(RunState.HasRelic(RelicId.CrackedMirror) && !firstCardPlayed);
            if (usedFrenzy)
            {
                frenzyReady[ownerIndex] = false;
                AddLog($"Frenzy: {owner.DisplayName}'s {card.Name} costs {cost}.");
            }
            // Cracked Mirror se consuma doar pe o carte care chiar costa ceva.
            if (card.Cost > 0)
            {
                if (RunState.HasRelic(RelicId.CrackedMirror) && !firstCardPlayed) AddLog($"Cracked Mirror: {card.Name} costs 0.");
                firstCardPlayed = true;
            }

            Energy -= cost;
            Mana -= card.ManaCost;

            // Patience: atacul jucat de erou anuleaza Focus-ul gratuit de tura viitoare.
            if (ownerIndex >= 0 && (card.Damage > 0 || card.Data.type == CardType.Attack))
                playedAttackThisTurn[ownerIndex] = true;

            // Tintele: inamicul ales (click) sau toti inamicii in viata (cartile "ALL enemies").
            EnsureTargetEnemy();
            var targets = card.Data.hitsAllEnemies ? AliveEnemies() : new List<Enemy>();
            if (!card.Data.hitsAllEnemies && TargetEnemy != null) targets.Add(TargetEnemy);
            // Frenzy: +dmg/+armura pentru fiecare inamic ucis in lupta asta, doar pe cartile eroului cu Frenzy.
            int frenzyBonus = PassiveOf(ownerIndex) == HeroPassive.Frenzy ? FrenzyBonus() : 0;

            // Cine avea Armor inainte de carte (pentru Guard Crusher: Vulnerable daca ramane fara Armor).
            var hadArmor = new List<Enemy>();
            foreach (var t in targets) if (t.Armor > 0) hadArmor.Add(t);

            // Break: intai distruge Armor-ul (fara Focus/Vulnerable, nu ia din HP), apoi vine dmg-ul cartii.
            if (card.Data.armorBreak > 0)
            {
                int totalBroken = 0;
                var breaks = new List<string>();
                foreach (var t in targets)
                {
                    int broken = t.BreakArmor(card.Data.armorBreak);
                    totalBroken += broken;
                    breaks.Add($"{t.DisplayName} -{broken}");
                }
                AddLog($"{owner.DisplayName}: {card.Name} breaks Armor: {string.Join(", ", breaks)}.");

                // Plunder: eroul ia jumatate (rotunjit in sus) din Armor-ul distrus.
                if (card.Data.stealBrokenArmor && totalBroken > 0)
                {
                    int stolen = Mathf.CeilToInt(totalBroken / 2f);
                    owner.GainArmor(stolen);
                    AddLog($"{card.Name}: {owner.DisplayName} gains {stolen} Armor.");
                }
            }

            if (card.Damage > 0)
            {
                // Focus-ul acumulat de eroul cartii se adauga la acest atac si se consuma (o data, si la cartile pe toti).
                int focus = owner.ConsumeFocus();
                int baseDamage = card.Damage + frenzyBonus + (RunState.HasRelic(RelicId.CruelWhetstone) ? Relics.WhetstoneDamage : 0);
                int damage = baseDamage + focus;
                float focusMultiplier = Difficulty.FocusMultiplier(focusReleaseMultiplier); // Hard: x1.25
                if (focus > 0) damage = Mathf.FloorToInt(damage * focusMultiplier);
                string bonus = focus > 0 ? $" (+{focus} Focus, x{focusMultiplier})" : "";
                var hits = new List<string>();
                foreach (var t in targets)
                {
                    string name = t.DisplayName;
                    int hpLoss = t.TakeDamage(damage);
                    hits.Add($"{name} -{hpLoss}");
                }
                AddLog($"{owner.DisplayName}: {card.Name}{bonus}: {string.Join(", ", hits)} HP.");

                if (card.Lifesteal > 0)
                {
                    int lifesteal = card.Lifesteal + (RunState.HasRelic(RelicId.BloodChalice) ? Relics.ChaliceHeal : 0);
                    int healed = owner.Heal(lifesteal);
                    AddLog($"{owner.DisplayName} heals {healed} HP.");
                }
            }

            if (card.Vulnerable > 0)
            {
                foreach (var t in targets)
                {
                    if (t.IsDead) continue;
                    t.AddVulnerable(card.Vulnerable);
                    AddLog($"{card.Name}: {t.DisplayName} is Vulnerable for {t.Vulnerable} turns.");
                }
            }

            if (card.Data.vulnerableIfBroken > 0)
            {
                foreach (var t in hadArmor)
                {
                    if (t.IsDead || t.Armor > 0) continue;
                    t.AddVulnerable(card.Data.vulnerableIfBroken);
                    AddLog($"{card.Name}: {t.DisplayName}'s guard is broken! Vulnerable for {t.Vulnerable} turns.");
                }
            }

            if (card.Focus > 0)
            {
                owner.AddFocus(card.Focus);
                AddLog($"{card.Name}: {owner.DisplayName} has {owner.Focus} Focus.");
            }

            if (card.Poison > 0)
            {
                int poison = card.Poison + (RunState.HasRelic(RelicId.PlagueCenser) ? Relics.CenserPoison : 0);
                foreach (var t in targets)
                {
                    if (t.IsDead) continue;
                    t.AddPoison(poison);
                    AddLog($"{card.Name}: {t.DisplayName} gains {poison} Poison ({t.Poison} total).");
                }
            }

            if (card.Armor > 0)
            {
                int armor = card.Armor + frenzyBonus;
                guard.GainArmor(armor);
                AddLog($"{card.Name}: {guard.DisplayName} gains {armor} Armor.");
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
            EnsureTargetEnemy();
            OnCardPlayed?.Invoke(card);

            if (!CheckCombatEnd()) NotifyChanged();
            return true;
        }

        public void EndPlayerTurn()
        {
            if (State != CombatState.PlayerTurn) return;

            // Dread: eroul care are mai mult Dread decat HP moare acum, la finalul turei.
            if (CheckDread() && CheckCombatEnd()) return;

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

            // Final de tura party: inamicii iau dmg din poison, iar Vulnerable scade cu 1.
            foreach (var e in enemies)
            {
                TickPoison(e);
                e.ReduceVulnerable(1);
            }
            NotifyChanged();
            if (CheckCombatEnd()) yield break;

            if (enemyTurnDelay > 0f) yield return new WaitForSeconds(enemyTurnDelay);

            foreach (var member in party) DecayPoison(member); // inceput de tura inamic

            // Vulnerable de la inamici se aplica la final, dupa scadere (vezi mai jos).
            var pendingVulnerable = new List<KeyValuePair<Combatant, int>>();
            bool first = true;
            // Copie a listei: un boss poate chema inamici noi in timpul turei (ei actioneaza abia tura viitoare).
            foreach (var e in enemies.ToArray())
            {
                if (e.IsDead) continue;
                if (!first && delayBetweenEnemies > 0f)
                {
                    NotifyChanged();
                    yield return new WaitForSeconds(delayBetweenEnemies);
                    if (e.IsDead) continue;
                }
                first = false;

                // Daca tinta lui a murit intre timp, isi alege alt erou.
                if (e.Target == null || e.Target.IsDead) e.Target = RandomLivingHero();
                var target = e.Target;
                if (target == null) break;

                EnemyAct(e, target, pendingVulnerable);
                if (CheckCombatEnd()) yield break;
            }
            ActingEnemy = null;

            // Final de tura inamicilor: party-ul ia dmg din poison, iar Vulnerable scade cu 1.
            foreach (var member in party)
            {
                TickPoison(member);
                member.ReduceVulnerable(1);
            }

            // Vulnerable de la inamici se aplica DUPA scadere, ca "2 ture" sa insemne urmatoarele 2 atacuri.
            foreach (var pair in pendingVulnerable)
            {
                if (pair.Key.IsDead) continue;
                pair.Key.AddVulnerable(pair.Value);
                AddLog($"{pair.Key.DisplayName} is Vulnerable for {pair.Key.Vulnerable} turns.");
            }
            if (CheckCombatEnd()) yield break;

            StartPlayerTurn();
        }

        // Mutarea unui singur inamic asupra eroului lui.
        private void EnemyAct(Enemy e, Combatant target, List<KeyValuePair<Combatant, int>> pendingVulnerable)
        {
            ActingEnemy = e;
            if (!e.KeepArmorBetweenTurns) e.ClearArmor();
            var move = e.NextMove;
            int armorBefore = target.Armor;
            bool targetVulnerable = target.Vulnerable > 0;
            int hpLoss = e.TakeTurn(target);
            if (move != null) OnEnemyMove?.Invoke(move);

            if (move != null && move.damage > 0)
            {
                int incoming = targetVulnerable ? Mathf.FloorToInt(move.damage * Combatant.VulnerableMultiplier) : move.damage;
                int blocked = Mathf.Min(armorBefore, incoming);
                AddLog($"{e.DisplayName} uses {move.moveName} on {target.DisplayName}: {blocked} blocked, {hpLoss} damage taken.");
            }
            if (move != null && move.armor > 0)
                AddLog($"{e.DisplayName} gains {move.armor} Armor.");
            if (move != null && move.poison > 0)
                AddLog($"{target.DisplayName} gains {move.poison} Poison.");
            if (target.IsDead) AddLog($"{target.DisplayName} has fallen!");

            // Frenzy: fiecare a 3-a lovitura primita ieftineste urmatoarea carte a eroului.
            int targetIndex = party.IndexOf(target);
            if (move != null && move.damage > 0 && !target.IsDead && PassiveOf(targetIndex) == HeroPassive.Frenzy)
            {
                frenzyHits[targetIndex]++;
                if (frenzyHits[targetIndex] >= Passives.FrenzyHitsNeeded)
                {
                    frenzyHits[targetIndex] = 0;
                    frenzyReady[targetIndex] = true;
                    AddLog($"Frenzy: {target.DisplayName}'s next card costs {Passives.FrenzyDiscount} less.");
                }
            }

            if (move != null && move.vulnerable > 0 && !target.IsDead)
                pendingVulnerable.Add(new KeyValuePair<Combatant, int>(target, move.vulnerable));
            if (move != null && move.dread > 0) ApplyDread(e, move, target, hpLoss);
            NotifyChanged();
        }

        // Dread de la mutarea unui inamic. Un atac blocat complet de Armor nu aplica Dread;
        // o mutare fara dmg (Terrifying Howl) nu poate fi blocata.
        private void ApplyDread(Enemy e, EnemyMove move, Combatant target, int hpLoss)
        {
            if (move.dreadAllHeroes)
            {
                foreach (var member in party) member.AddDread(move.dread);
                AddLog($"{e.DisplayName} uses {move.moveName}: every hero gains {move.dread} Dread.");
                return;
            }
            if (target == null || target.IsDead) return;
            if (move.damage > 0 && hpLoss == 0)
            {
                AddLog($"{target.DisplayName} fully blocks {move.moveName}: no Dread.");
                return;
            }
            target.AddDread(move.dread);
            AddLog($"{target.DisplayName} gains {move.dread} Dread ({target.Dread} total, {target.CurrentHp} HP).");
        }

        // La finalul turei party-ului: eroii cu Dread mai mare decat HP-ul curent mor. Returneaza true daca a murit cineva.
        private bool CheckDread()
        {
            bool anyDied = false;
            foreach (var member in party)
            {
                if (!member.IsDoomed) continue;
                AddLog($"{member.DisplayName} is consumed by Dread! ({member.Dread} Dread > {member.CurrentHp} HP)");
                member.LoseHp(member.CurrentHp, HitKind.Dread);
                anyDied = true;
            }
            if (anyDied) NotifyChanged();
            return anyDied;
        }

        // Boss-ul a scazut sub pragul fazei 2: cheama scheletii, apoi isi schimba atacurile si sprite-ul.
        private void CheckBossPhases()
        {
            foreach (var e in enemies.ToArray())
            {
                var phase = e.PendingPhase;
                if (phase == null) continue;
                SummonEnemies(e, phase.summons);
                e.EnterPhase(phase);
                AddLog($"{e.DisplayName} is empowered! Its attacks now apply Dread.");
                OnBossPhase?.Invoke(e, phase);
            }
        }

        // Inamicii chemati apar in stanga celui care i-a chemat, pe randul din spate (deasupra mainii de carti),
        // mai mici, fiecare putin peste marginea vecinului din dreapta.
        private void SummonEnemies(Enemy summoner, List<EnemySpec> specs)
        {
            if (specs == null || specs.Count == 0) return;

            // Boss-ul se deseneaza peste scheletii din spatele lui.
            SetEnemySorting(summoner, 2);
            float nextRight = VisibleMinX(summoner, SummonerVisibleFraction) + summonOverlap;
            int added = 0;
            foreach (var spec in specs)
            {
                if (enemies.Count >= Encounters.MaxEnemies) break;
                var e = Instantiate(enemy.gameObject, enemy.transform.parent).GetComponent<Enemy>();
                e.name = $"Summon {++added} ({spec.enemyName})";
                e.gameObject.SetActive(true);

                var slot = new Vector3(nextRight, EnemyOrigin.y + enemyBackRowY, EnemyOrigin.z);
                var parent = e.transform.parent;
                e.SetHome(parent != null ? parent.InverseTransformPoint(slot) : slot, enemyHomeScale * summonScale);
                SetEnemySorting(e, 1);
                e.ApplyEncounter(spec);
                e.ResetForCombat();

                // Acum stim cat de lat e: il mutam ca marginea lui dreapta sa fie la nextRight.
                e.ShiftHome(new Vector3(nextRight - VisibleMaxX(e), 0f, 0f));
                nextRight = VisibleMinX(e) + summonOverlap;

                e.Summoner = summoner;
                e.Target = RandomLivingHero();
                e.OnDied += HandleEnemyDied;
                enemies.Add(e);
                AddLog($"{summoner.DisplayName} summons a {spec.enemyName}!");
            }
        }

        // Cadrele au spatiu gol in jur: la un inamic obisnuit partea desenata e cam 55% din jumatatea cadrului, de fiecare parte.
        private const float VisibleFraction = 0.55f;
        // Bone Warden isi tine toporul departe in stanga: desenul ajunge la ~90% din jumatatea cadrului.
        private const float SummonerVisibleFraction = 0.9f;

        private static float VisibleMinX(Enemy e, float fraction = VisibleFraction)
        {
            var sprite = e.GetComponentInChildren<SpriteRenderer>();
            if (sprite == null) return e.transform.position.x - 1f;
            return sprite.bounds.center.x - sprite.bounds.extents.x * fraction;
        }

        private static float VisibleMaxX(Enemy e)
        {
            var sprite = e.GetComponentInChildren<SpriteRenderer>();
            if (sprite == null) return e.transform.position.x + 1f;
            return sprite.bounds.center.x + sprite.bounds.extents.x * VisibleFraction;
        }

        // Ordinea de desenare a inamicului = cea din scena + extra (mai mare = mai in fata). Il face si vizibil.
        private void SetEnemySorting(Enemy e, int extra)
        {
            var sprites = e.GetComponentsInChildren<SpriteRenderer>();
            for (int s = 0; s < sprites.Length; s++)
            {
                int baseOrder = s < enemyBaseSorting.Length ? enemyBaseSorting[s] : sprites[s].sortingOrder;
                sprites[s].sortingOrder = baseOrder + extra;
                var c = sprites[s].color;
                c.a = 1f;
                sprites[s].color = c;
                sprites[s].enabled = true;
            }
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
            CheckBossPhases();
            if (enemies.Count > 0 && AliveEnemyCount() == 0) return EndCombat(CombatState.Victory, "Victory!");
            if (AliveCount() == 0) return EndCombat(CombatState.Defeat, "Defeat...");
            return false;
        }

        private bool EndCombat(CombatState result, string message)
        {
            State = result;
            // Contagion (poison-ul dus in lupta urmatoare) se calculeaza in HandleEnemyDied.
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

        private string EnemyNames()
        {
            var names = new List<string>();
            foreach (var e in enemies) names.Add(e.DisplayName);
            return string.Join(", ", names);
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

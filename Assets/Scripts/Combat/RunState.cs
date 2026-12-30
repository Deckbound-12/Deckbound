using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace DeckBound.Combat
{
    // Un erou din party, cu HP-ul pastrat intre lupte.
    public class PartyMember
    {
        public HeroData hero;
        public int maxHp;   // 0 = se ia din scena la prima lupta
        public int hp;
        public string Name => hero != null ? hero.displayName : "Hero";
    }

    // O carte din pachetul comun, cu eroul caruia ii apartine (index in Party).
    public class RunCard
    {
        public CardData data;
        public int owner;
        // In Hard, cartea devine automat varianta ei de Hard (vezi Difficulty.cs).
        public RunCard(CardData data, int owner) { this.data = Difficulty.ForCard(data); this.owner = owner; }
    }

    // Starea run-ului: party, pachet, harta si unde suntem pe ea.
    // E statica, ca sa supravietuiasca schimbarii de scena (harta <-> lupta).
    public static class RunState
    {
        public const int MaxPartySize = 3; // erou de start + recrut la inceput (testare) + recrut la mijloc
        public const int RewardChoices = 3;
        public const int EncountersPerMaxMana = 3; // Arcane Battery: +1 mana maxima la fiecare 3 lupte castigate

        public static bool Active { get; private set; }
        public static readonly List<PartyMember> Party = new List<PartyMember>();
        public static readonly List<RunCard> Deck = new List<RunCard>();
        public static readonly List<HeroData> KnownHeroes = new List<HeroData>();

        public static RunMap Map { get; private set; }
        public static int CurrentNodeId { get; private set; } = -1;
        public static readonly List<int> Visited = new List<int>();
        public static Encounter PendingEncounter { get; private set; }
        public static int EncountersWon { get; private set; }
        public static bool BossDefeated { get; private set; }
        // Relicvele castigate de la elite (tot run-ul).
        public static readonly List<RelicId> OwnedRelics = new List<RelicId>();
        // Pasiva Contagion: poison-ul care trece la inamicul din lupta urmatoare.
        public static int CarriedPoison;
        private static string lastEnemyName;

        public static HeroData Hero => Party.Count > 0 ? Party[0].hero : null;
        public static MapNode CurrentNode => Map?.Get(CurrentNodeId);
        public static int Floor => CurrentNode != null ? CurrentNode.floor : 0;
        public static bool CanRecruit => Party.Count < MaxPartySize;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Active = false;
            Party.Clear();
            Deck.Clear();
            KnownHeroes.Clear();
            Map = null;
            CurrentNodeId = -1;
            Visited.Clear();
            PendingEncounter = null;
            EncountersWon = 0;
            BossDefeated = false;
            OwnedRelics.Clear();
            CarriedPoison = 0;
            lastEnemyName = null;
        }

        public static void RegisterKnownHero(HeroData hero)
        {
            if (hero != null && !KnownHeroes.Contains(hero)) KnownHeroes.Add(hero);
        }

        public static void StartNew(HeroData hero)
        {
            Active = true;
            Party.Clear();
            Deck.Clear();
            CurrentNodeId = -1;
            Visited.Clear();
            PendingEncounter = null;
            EncountersWon = 0;
            BossDefeated = false;
            OwnedRelics.Clear();
            CarriedPoison = 0;
            lastEnemyName = null;
            HeroSelection.Selected = hero;
            AddHero(hero);
            Map = RunMap.Generate(CanRecruit);
        }

        public static void Restart()
        {
            StartNew(Hero);
        }

        public static void End()
        {
            Active = false;
            Party.Clear();
            Deck.Clear();
            Map = null;
            CurrentNodeId = -1;
            PendingEncounter = null;
            OwnedRelics.Clear();
            CarriedPoison = 0;
            HeroSelection.Selected = null;
        }

        // Eroul intra in party, cu tot pachetul lui de start in pachetul comun.
        public static void AddHero(HeroData hero)
        {
            if (Party.Count >= MaxPartySize) return;
            int index = Party.Count;
            int hp = hero != null ? hero.maxHp : 0;
            // Iron Heart se aplica si eroilor recrutati dupa ce ai luat relicva.
            if (hp > 0 && HasRelic(RelicId.IronHeart)) hp += Relics.IronHeartHp;
            Party.Add(new PartyMember { hero = hero, maxHp = hp, hp = hp });
            if (hero != null)
                foreach (var card in hero.startingDeck)
                    if (card != null) Deck.Add(new RunCard(card, index));
        }

        // Pornit direct din SampleScene: pachetul vine din CombatManager / cod.
        public static void EnsureDeck(List<CardData> fallback)
        {
            if (Deck.Count > 0) return;
            foreach (var card in fallback) if (card != null) Deck.Add(new RunCard(card, 0));
        }

        public static void AddCard(RunCard card)
        {
            if (card != null && card.data != null) Deck.Add(card);
        }

        public static void RemoveCard(RunCard card)
        {
            Deck.Remove(card);
        }

        // Campfire: cartea primeste upgrade (o copie mai puternica, "Strike+"). Doar o data per carte.
        public static void UpgradeCard(RunCard card)
        {
            if (card == null || card.data == null || !card.data.CanUpgrade) return;
            card.data = card.data.CreateUpgraded();
        }

        public static bool DeckHas(Predicate<CardData> match)
        {
            return Deck.Exists(c => c.data != null && match(c.data));
        }

        public static bool PartyUsesMana()
        {
            return Party.Exists(m => m.hero != null && m.hero.usesMana) || DeckHas(c => c.manaCost > 0);
        }

        // ---------- Relicve ----------

        public static bool HasRelic(RelicId id) => OwnedRelics.Contains(id);

        public static void AddRelic(RelicId id)
        {
            if (HasRelic(id)) return;
            OwnedRelics.Add(id);
            if (id == RelicId.IronHeart) AddMaxHp(Relics.IronHeartHp);
        }

        // ---------- Harta ----------

        // Nodurile in care poti merge acum.
        public static List<MapNode> AvailableNodes()
        {
            var result = new List<MapNode>();
            if (Map == null) return result;
            if (CurrentNode == null)
            {
                foreach (var n in Map.nodes) if (n.floor == 0) result.Add(n);
            }
            else
            {
                foreach (var id in CurrentNode.next) result.Add(Map.Get(id));
            }
            return result;
        }

        public static void EnterNode(MapNode node)
        {
            CurrentNodeId = node.id;
            Visited.Add(node.id);
        }

        // Pregateste lupta pentru nodul curent (Enemy / Elite / Boss).
        public static void PrepareFight(NodeType type)
        {
            int floor = Floor;
            PendingEncounter = type == NodeType.Boss ? Encounters.Boss()
                : type == NodeType.Elite ? Encounters.Elite(floor, lastEnemyName)
                : Encounters.Normal(floor, lastEnemyName);
            lastEnemyName = PendingEncounter.enemyName;
        }

        // Pentru Play direct din SampleScene, fara harta.
        // Pentru test (CombatManager.testBossFight): lupta urmatoare e asta.
        public static void SetPendingEncounter(Encounter encounter) => PendingEncounter = encounter;

        public static Encounter CurrentOrDefaultEncounter()
        {
            if (PendingEncounter == null) PendingEncounter = Encounters.Normal(Floor);
            return PendingEncounter;
        }

        // ---------- HP ----------

        // Dupa victorie: HP-ul ramas se pastreaza. Eroii cazuti se ridica cu 1 HP.
        public static void RecordVictory(IReadOnlyList<Combatant> fighters)
        {
            for (int i = 0; i < Party.Count && i < fighters.Count; i++)
            {
                Party[i].maxHp = fighters[i].MaxHp;
                Party[i].hp = Mathf.Max(1, fighters[i].CurrentHp);
                // Grave Moss: eroii ramasi in picioare se vindeca dupa lupta.
                if (HasRelic(RelicId.GraveMoss) && !fighters[i].IsDead)
                    Party[i].hp = Mathf.Min(Party[i].maxHp, Party[i].hp + Relics.MossHeal);
            }
            EncountersWon++;
            if (PendingEncounter != null && PendingEncounter.isBoss) BossDefeated = true;
            PendingEncounter = null;
        }

        public static void HealParty(float percentOfMax)
        {
            foreach (var m in Party)
            {
                if (m.maxHp <= 0) continue;
                m.hp = Mathf.Clamp(m.hp + Mathf.CeilToInt(m.maxHp * percentOfMax), 1, m.maxHp);
            }
        }

        public static void ChangeHp(int amount)
        {
            foreach (var m in Party)
            {
                if (m.maxHp <= 0) continue;
                m.hp = Mathf.Clamp(m.hp + amount, 1, m.maxHp);
            }
        }

        public static void AddMaxHp(int amount)
        {
            foreach (var m in Party)
            {
                if (m.maxHp <= 0) continue;
                m.maxHp += amount;
                m.hp += amount;
            }
        }

        // ---------- Recompense ----------

        // Carti diferite din pool-urile eroilor din party. rare = intai din rarePool (elite si comori);
        // daca nu ajung cartile rare, restul locurilor se completeaza din rewardPool.
        public static List<RunCard> RollCards(bool rare, int count = RewardChoices)
        {
            var result = new List<RunCard>();
            if (rare) PickInto(result, BuildPool(true), count);
            PickInto(result, BuildPool(false), count);
            if (result.Count < count)
            {
                var fromDeck = new List<RunCard>();
                foreach (var card in Deck) fromDeck.Add(new RunCard(card.data, card.owner));
                PickInto(result, fromDeck, count);
            }
            return result;
        }

        // Cartile legendare de la Crossroads (din legendaryPool-ul eroilor din party).
        public static List<RunCard> RollLegendary(int count = RewardChoices)
        {
            var result = new List<RunCard>();
            var pool = new List<RunCard>();
            for (int i = 0; i < Party.Count; i++)
            {
                var hero = Party[i].hero;
                if (hero == null) continue;
                foreach (var card in hero.legendaryPool)
                    if (card != null) pool.Add(new RunCard(card, i));
            }
            PickInto(result, pool, count);
            if (result.Count < count) PickInto(result, BuildPool(true), count);
            return result;
        }

        private static List<RunCard> BuildPool(bool rare)
        {
            var pool = new List<RunCard>();
            for (int i = 0; i < Party.Count; i++)
            {
                var hero = Party[i].hero;
                if (hero == null) continue;
                foreach (var card in rare ? hero.rarePool : hero.rewardPool)
                    if (card != null) pool.Add(new RunCard(card, i));
            }
            return pool;
        }

        // Adauga carti la intamplare din pool pana la count, fara dubluri.
        private static void PickInto(List<RunCard> result, List<RunCard> pool, int count)
        {
            pool.RemoveAll(p => result.Exists(r => r.data == p.data));
            while (result.Count < count && pool.Count > 0)
            {
                int i = Random.Range(0, pool.Count);
                var pick = pool[i];
                result.Add(pick);
                pool.RemoveAll(p => p.data == pick.data);
            }
        }

        public static string OwnerName(RunCard card)
        {
            return card != null && card.owner >= 0 && card.owner < Party.Count ? Party[card.owner].Name : "";
        }
    }
}

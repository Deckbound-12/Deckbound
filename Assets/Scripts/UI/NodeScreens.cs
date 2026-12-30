using System;
using System.Collections.Generic;
using DeckBound.Combat;
using TMPro;
using UnityEngine;

namespace DeckBound.UI
{
    // Nodurile de pe harta care nu sunt lupte: recrutare, comori, eventuri, campfire.
    // Fiecare ecran se pune peste harta; la final se inchide si harta se redeseneaza (onDone).
    public static class NodeScreens
    {
        private static readonly Color Backdrop = new Color(0.03f, 0.02f, 0.03f, 1f);

        // resolve: pentru eventurile care duc intr-o lupta (Ambush).
        public static void Show(NodeType type, RectTransform canvas, Action onDone, Action<NodeType> resolve)
        {
            var overlay = RunUI.CreateOverlay(type + " (screen)", canvas, Backdrop);
            Action close = () =>
            {
                UnityEngine.Object.Destroy(overlay.gameObject);
                onDone();
            };

            switch (type)
            {
                case NodeType.Recruit: Recruit(overlay, close); break;
                case NodeType.RareTreasure: RareTreasure(overlay, close); break;
                case NodeType.Treasure: Treasure(overlay, close); break;
                case NodeType.Campfire: Campfire(overlay, close); break;
                case NodeType.Event: RandomEvent(overlay, close, t =>
                {
                    UnityEngine.Object.Destroy(overlay.gameObject);
                    resolve(t);
                }); break;
                default: close(); break;
            }
        }

        // ---------- Coechipier ----------

        // La mijlocul hartii: un coechipier nou SAU o carte legendara. Doar una dintre ele.
        private static void Recruit(RectTransform overlay, Action close)
        {
            RunUI.CreateTitle(overlay, "Crossroads", 450, RunUI.Gold);
            RunUI.CreateText(overlay, "Choose one: an ally who fights beside you, or a legendary card.", 32, RunUI.Bone, new Vector2(0, 370), new Vector2(1500, 60));

            var candidates = new List<HeroData>();
            foreach (var hero in RunState.KnownHeroes)
                if (!RunState.Party.Exists(m => m.hero == hero)) candidates.Add(hero);
            while (candidates.Count > 2) candidates.RemoveAt(UnityEngine.Random.Range(0, candidates.Count));

            // Stanga: recrutii.
            const float leftX = -520f;
            var header = RunUI.CreateText(overlay, "Recruit an Ally", 44, new Color(0.4f, 0.85f, 0.5f), new Vector2(leftX, 270), new Vector2(700, 60));
            header.fontStyle = FontStyles.Bold;
            if (candidates.Count == 0 || !RunState.CanRecruit)
                RunUI.CreateText(overlay, "Nobody is waiting here.", 32, RunUI.Bone, new Vector2(leftX, 100), new Vector2(600, 60));

            for (int i = 0; i < candidates.Count; i++)
            {
                var hero = candidates[i];
                float y = 100f - i * 280f;
                RunUI.CreateImage(overlay, "Hero " + hero.displayName, new Vector2(leftX, y), new Vector2(640, 260), new Color(0.16f, 0.12f, 0.1f));
                var name = RunUI.CreateText(overlay, hero.displayName, 46, RunUI.Gold, new Vector2(leftX - 120, y + 80), new Vector2(380, 60));
                name.fontStyle = FontStyles.Bold;
                name.alignment = TextAlignmentOptions.Left;
                var stats = RunUI.CreateText(overlay, $"{hero.maxHp} HP  ·  {hero.startingDeck.Count} cards", 28, RunUI.Blood, new Vector2(leftX - 120, y + 30), new Vector2(380, 40));
                stats.alignment = TextAlignmentOptions.Left;
                // Descrierea + pasiva eroului.
                string about = hero.description ?? "";
                string passive = Passives.Line(hero);
                if (passive.Length > 0) about += "\n" + passive;
                var desc = RunUI.CreateText(overlay, about, 21, RunUI.Bone, new Vector2(leftX - 120, y - 55), new Vector2(380, 125));
                desc.alignment = TextAlignmentOptions.TopLeft;
                desc.richText = true;
                RunUI.CreateButton(overlay, "Recruit", new Vector2(leftX + 190, y - 70), () =>
                {
                    RunState.AddHero(hero);
                    close();
                }, 220);
            }

            // Dreapta: cartile legendare.
            const float rightX = 380f;
            var orText = RunUI.CreateText(overlay, "OR", 50, RunUI.Bone, new Vector2(-110, 0), new Vector2(120, 70));
            orText.fontStyle = FontStyles.Bold;
            var cardHeader = RunUI.CreateText(overlay, "Claim a Legendary Card", 44, new Color(1f, 0.6f, 0.2f), new Vector2(rightX, 270), new Vector2(800, 60));
            cardHeader.fontStyle = FontStyles.Bold;

            var cards = RunState.RollLegendary();
            const float scale = 0.6f;
            const float spacing = 280f;
            float startX = rightX - (cards.Count - 1) * spacing / 2f;
            for (int i = 0; i < cards.Count; i++)
            {
                var card = cards[i];
                RunUI.CreateCardChoice(overlay, card, new Vector2(startX + i * spacing, 20), scale, () =>
                {
                    RunState.AddCard(card);
                    close();
                }, "LEGENDARY");
            }

            RunUI.CreateButton(overlay, "Take Nothing", new Vector2(0, -440), () => close());
        }

        // ---------- Comori ----------

        // Primul etaj, in locul coechipierului: alegi una din 3 carti rare.
        private static void RareTreasure(RectTransform overlay, Action close)
        {
            RunUI.CreateTitle(overlay, "Ancient Hoard", 400, RunUI.Gold);
            RunUI.CreateText(overlay, "Ancient power rests here. Take one card that can shape your whole run.", 32, RunUI.Bone, new Vector2(0, 300), new Vector2(1500, 60));
            CardRow(overlay, RunState.RollCards(true), 0.75f, -10f, card =>
            {
                RunState.AddCard(card);
                close();
            });
            RunUI.CreateButton(overlay, "Leave It", new Vector2(0, -400), () => close());
        }

        private static void Treasure(RectTransform overlay, Action close)
        {
            RunUI.CreateTitle(overlay, "Treasure Chest", 400, RunUI.Gold);
            RunUI.CreateText(overlay, "Take the card, or the strange elixir beside it.", 32, RunUI.Bone, new Vector2(0, 300), new Vector2(1500, 60));

            var cards = RunState.RollCards(true, 1);
            if (cards.Count > 0)
                RunUI.CreateCardChoice(overlay, cards[0], new Vector2(-260, -10), 0.75f, () =>
                {
                    RunState.AddCard(cards[0]);
                    close();
                });

            RunUI.CreateText(overlay, "Elixir of Vigor\n<size=28>+6 Max HP for every hero.</size>", 40, RunUI.Bone, new Vector2(300, 60), new Vector2(500, 140));
            RunUI.CreateButton(overlay, "Drink", new Vector2(300, -60), () =>
            {
                RunState.AddMaxHp(6);
                close();
            });
        }

        // ---------- Campfire ----------

        // Easy 30%, Hard 20% (vezi Difficulty.cs).
        public static float RestHealPercent => Difficulty.RestHealPercent;

        private static void Campfire(RectTransform overlay, Action close)
        {
            RunUI.CreateTitle(overlay, "Campfire", 400, new Color(0.95f, 0.6f, 0.25f));
            var summary = RunUI.CreateText(overlay, RunUI.PartySummary(), 32, RunUI.Bone, new Vector2(0, 300), new Vector2(1700, 60));
            summary.richText = true;

            RunUI.CreateText(overlay, "Choose one:", 34, RunUI.Gold, new Vector2(0, 210), new Vector2(800, 60));

            // Trei optiuni, alegi doar una: odihna, upgrade la o carte sau scoti o carte.
            RunUI.CreateText(overlay, $"Rest\n<size=28>Every hero heals {Mathf.RoundToInt(RestHealPercent * 100)}% of their Max HP.</size>", 44, RunUI.Bone, new Vector2(-560, 80), new Vector2(500, 140));
            RunUI.CreateButton(overlay, "Rest", new Vector2(-560, -40), () =>
            {
                RunState.HealParty(RestHealPercent);
                close();
            });

            bool canUpgrade = RunState.DeckHas(c => c.CanUpgrade);
            RunUI.CreateText(overlay, "Upgrade\n<size=28>Make one card stronger, for the rest of the run.</size>", 44, RunUI.Bone, new Vector2(0, 80), new Vector2(500, 140));
            var upgrade = RunUI.CreateButton(overlay, "Upgrade", new Vector2(0, -40), () => UpgradeCardScreen(overlay, close));
            upgrade.interactable = canUpgrade;

            RunUI.CreateText(overlay, "Purge\n<size=28>Remove one card from your deck.</size>", 44, RunUI.Bone, new Vector2(560, 80), new Vector2(500, 140));
            RunUI.CreateButton(overlay, "Purge", new Vector2(560, -40), () => RemoveCardScreen(overlay, close));
        }

        // Cartile din pachet care pot primi upgrade (grupate). Click = vezi inainte/dupa, apoi confirmi.
        private static void UpgradeCardScreen(RectTransform overlay, Action close)
        {
            Clear(overlay);
            RunUI.CreateTitle(overlay, "Upgrade a Card", 450, RunUI.Gold, 70);

            var groups = new List<RunCard>();
            var counts = new List<int>();
            foreach (var card in RunState.Deck)
            {
                if (card.data == null || !card.data.CanUpgrade) continue;
                int index = groups.FindIndex(g => g.data == card.data && g.owner == card.owner);
                if (index < 0) { groups.Add(card); counts.Add(1); }
                else counts[index]++;
            }

            CardGrid(overlay, groups, counts, card => UpgradePreview(overlay, card, close));
            RunUI.CreateButton(overlay, "Back", new Vector2(0, -480), () =>
            {
                Clear(overlay);
                Campfire(overlay, close);
            });
        }

        // Inainte -> dupa, ca sa vezi exact ce primesti.
        private static void UpgradePreview(RectTransform overlay, RunCard card, Action close)
        {
            Clear(overlay);
            RunUI.CreateTitle(overlay, "Upgrade a Card", 420, RunUI.Gold, 70);

            var upgraded = new RunCard(card.data.CreateUpgraded(), card.owner);
            RunUI.CreateCardChoice(overlay, card, new Vector2(-300, 20), 0.75f, () => { });
            var arrow = RunUI.CreateText(overlay, ">>", 100, RunUI.Gold, new Vector2(0, 20), new Vector2(200, 160));
            arrow.fontStyle = FontStyles.Bold;
            RunUI.CreateCardChoice(overlay, upgraded, new Vector2(300, 20), 0.75f, () => ConfirmUpgrade(card, upgraded.data, close));

            RunUI.CreateButton(overlay, "Upgrade", new Vector2(170, -400), () => ConfirmUpgrade(card, upgraded.data, close));
            RunUI.CreateButton(overlay, "Back", new Vector2(-170, -400), () => UpgradeCardScreen(overlay, close));
        }

        // Cartea din pachet primeste copia cu upgrade aratata in dreapta.
        private static void ConfirmUpgrade(RunCard card, CardData upgraded, Action close)
        {
            if (card.data != null && card.data.CanUpgrade) card.data = upgraded;
            close();
        }

        private static void Clear(RectTransform overlay)
        {
            for (int i = overlay.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(overlay.GetChild(i).gameObject);
        }

        // Toate cartile din pachet (grupate), click = o scoti.
        private static void RemoveCardScreen(RectTransform overlay, Action close)
        {
            Clear(overlay);
            RunUI.CreateTitle(overlay, "Remove a Card", 450, RunUI.Gold, 70);

            var groups = new List<RunCard>();
            var counts = new List<int>();
            foreach (var card in RunState.Deck)
            {
                int index = groups.FindIndex(g => g.data == card.data && g.owner == card.owner);
                if (index < 0) { groups.Add(card); counts.Add(1); }
                else counts[index]++;
            }

            CardGrid(overlay, groups, counts, card =>
            {
                RunState.RemoveCard(card);
                close();
            });
            RunUI.CreateButton(overlay, "Cancel", new Vector2(0, -480), () => close());
        }

        // Grila de carti (7 pe rand), cu "x3" sub cartile care apar de mai multe ori.
        private static void CardGrid(RectTransform overlay, List<RunCard> groups, List<int> counts, Action<RunCard> onPick)
        {
            const int perRow = 7;
            const float scale = 0.42f;
            float dx = 215f, dy = 300f;
            int rows = Mathf.CeilToInt(groups.Count / (float)perRow);
            for (int i = 0; i < groups.Count; i++)
            {
                int row = i / perRow, col = i % perRow;
                int inRow = Mathf.Min(perRow, groups.Count - row * perRow);
                var pos = new Vector2((col - (inRow - 1) / 2f) * dx, 230f - row * dy + (3 - rows) * 60f);
                var card = groups[i];
                RunUI.CreateCardChoice(overlay, card, pos, scale, () => onPick(card), counts[i] > 1 ? $"x{counts[i]}" : null);
            }
        }

        // ---------- Eventuri ----------

        private class EventOption
        {
            public string label;
            public Func<string> apply; // returneaza textul cu rezultatul; null = alt ecran se ocupa
        }

        private static void RandomEvent(RectTransform overlay, Action close, Action<NodeType> startFight)
        {
            int pick = UnityEngine.Random.Range(0, 4);
            switch (pick)
            {
                case 0:
                    EventScreen(overlay, close, "Blood Altar", "A stone altar hums, hungry for blood. Something glitters in the basin.",
                        new EventOption { label = "Offer blood (-8 HP each): gain a rare card", apply = () =>
                        {
                            RunState.ChangeHp(-8);
                            var cards = RunState.RollCards(true, 1);
                            if (cards.Count == 0) return "The altar drinks, but gives nothing back.";
                            RunState.AddCard(cards[0]);
                            return $"You gain {cards[0].data.cardName}.";
                        } },
                        new EventOption { label = "Walk away", apply = () => "You leave the altar untouched." });
                    break;
                case 1:
                    EventScreen(overlay, close, "Wandering Monk", "A blind monk sits by the road. \"I can mend the body, or lighten the mind.\"",
                        new EventOption { label = "Heal 25% HP", apply = () => { RunState.HealParty(0.25f); return "Your wounds close."; } },
                        new EventOption { label = "Remove a card from your deck", apply = () => { RemoveCardScreen(overlay, close); return null; } });
                    break;
                case 2:
                    EventScreen(overlay, close, "Forgotten Armory", "Rusted racks of weapons line the walls. A training dummy still stands.",
                        new EventOption { label = "Take weapons (-5 HP each): gain 2 cards", apply = () =>
                        {
                            RunState.ChangeHp(-5);
                            var cards = RunState.RollCards(false, 2);
                            var names = new List<string>();
                            foreach (var c in cards) { RunState.AddCard(c); names.Add(c.data.cardName); }
                            return names.Count > 0 ? $"You gain {string.Join(" and ", names)}." : "The racks are empty.";
                        } },
                        new EventOption { label = "Train (+4 Max HP each)", apply = () => { RunState.AddMaxHp(4); return "You feel tougher."; } });
                    break;
                default:
                    EventScreen(overlay, close, "Ambush!", "Shadows move between the graves. Something has been following you.",
                        new EventOption { label = "Fight", apply = () => { startFight(NodeType.Enemy); return null; } },
                        new EventOption { label = "Flee (-6 HP each)", apply = () => { RunState.ChangeHp(-6); return "You escape, bruised."; } });
                    break;
            }
        }

        private static void EventScreen(RectTransform overlay, Action close, string title, string text, params EventOption[] options)
        {
            RunUI.CreateTitle(overlay, title, 330, new Color(0.55f, 0.65f, 1f));
            RunUI.CreateText(overlay, text, 36, RunUI.Bone, new Vector2(0, 190), new Vector2(1300, 140));

            float y = 20f;
            foreach (var option in options)
            {
                var o = option;
                RunUI.CreateButton(overlay, o.label, new Vector2(0, y), () =>
                {
                    string result = o.apply();
                    if (result == null) return; // optiunea a deschis alt ecran (sau o lupta)
                    for (int i = overlay.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(overlay.GetChild(i).gameObject);
                    RunUI.CreateTitle(overlay, title, 330, new Color(0.55f, 0.65f, 1f));
                    RunUI.CreateText(overlay, result, 40, RunUI.Bone, new Vector2(0, 120), new Vector2(1300, 120));
                    RunUI.CreateButton(overlay, "Continue", new Vector2(0, -60), () => close());
                }, 820);
                y -= 110f;
            }
        }

        // ---------- Ajutor ----------

        public static void CardRow(RectTransform parent, List<RunCard> cards, float scale, float y, Action<RunCard> onPick)
        {
            float spacing = 480f * scale;
            float startX = -(cards.Count - 1) * spacing / 2f;
            for (int i = 0; i < cards.Count; i++)
            {
                var card = cards[i];
                RunUI.CreateCardChoice(parent, card, new Vector2(startX + i * spacing, y), scale, () => onPick(card));
            }
        }
    }
}

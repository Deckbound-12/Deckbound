using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace DeckBound.Combat
{
    // Cuvintele cheie din descrierile cartilor si explicatia lor (tooltip la hover).
    // Ca sa adaugi unul nou (ex. Poison), adauga-l in lista All.
    public static class Keywords
    {
        public class Keyword
        {
            public string Id;
            public string Title;
            // Daca Describe e setat, textul se calculeaza la fiecare afisare (ex. procentul depinde de dificultate).
            public System.Func<string> Describe;
            private string description;
            public string Description
            {
                get => Describe != null ? Describe() : description;
                set => description = value;
            }
        }

        public const string HighlightColor = "#E8B44A";

        public static readonly List<Keyword> All = new List<Keyword>
        {
            new Keyword
            {
                Id = "armor",
                Title = "Armor",
                Description = "Blocks incoming damage until it runs out. Armor is removed at the start of your turn.",
            },
            new Keyword
            {
                Id = "lifesteal",
                Title = "Lifesteal",
                Description = "When this card hits, heal HP equal to its Lifesteal value. Cannot heal above max HP.",
            },
            new Keyword
            {
                Id = "poison",
                Title = "Poison",
                Description = "At the end of your turn, a poisoned enemy loses HP equal to its Poison, ignoring Armor. At the start of your next turn, its Poison goes down by 1. New Poison stacks on top.",
            },
            new Keyword
            {
                Id = "focus",
                Title = "Focus",
                Describe = () => $"Your next attack deals bonus damage equal to your Focus, and that whole hit deals {Difficulty.BonusPercent}% more damage. Focus stacks up between turns and is used up by that attack.",
            },
            new Keyword
            {
                Id = "vulnerable",
                Title = "Vulnerable",
                Describe = () => $"Takes {Difficulty.BonusPercent}% more damage from attacks. Lasts for the given number of turns.",
            },
            new Keyword
            {
                Id = "dread",
                Title = "Dread",
                Description = "Applied by the Bone Warden in his second phase. Dread builds up and never goes down. If a hero's Dread is higher than their current HP at the end of your turn, that hero dies. Healing keeps you safe, and an attack fully blocked by Armor applies no Dread.",
            },
            new Keyword
            {
                Id = "break",
                Title = "Break",
                Description = "Destroys up to this much of the enemy's Armor before the card deals damage. Break never removes HP and is not increased by Focus or Vulnerable.",
            },
            new Keyword
            {
                Id = "mana",
                Title = "Mana",
                Description = "The Wizard's resource. Some cards cost Mana on top of Energy. You gain 1 Mana at the start of each turn and it carries over between turns, up to your max Mana. Arcane Battery: at the end of your turn, half of your unused Energy (rounded down) turns into Mana.",
            },
        };

        private static Regex pattern;

        public static Keyword Find(string id)
        {
            foreach (var keyword in All)
            {
                if (keyword.Id == id) return keyword;
            }
            return null;
        }

        // Transforma "Gain 3 Armor." in "Gain 3 <link="armor"><color=...>Armor</color></link>."
        // ca TextMeshPro sa stie unde e cuvantul cheie. Merge si pe descrierile scrise de mana.
        public static string Highlight(string text)
        {
            if (string.IsNullOrEmpty(text) || text.Contains("<link")) return text;

            if (pattern == null)
            {
                var titles = new List<string>();
                foreach (var keyword in All) titles.Add(Regex.Escape(keyword.Title));
                pattern = new Regex($@"\b({string.Join("|", titles)})\b", RegexOptions.IgnoreCase);
            }

            return pattern.Replace(text, match =>
            {
                var keyword = FindByTitle(match.Value);
                return $"<link=\"{keyword.Id}\"><color={HighlightColor}>{match.Value}</color></link>";
            });
        }

        private static Keyword FindByTitle(string title)
        {
            foreach (var keyword in All)
            {
                if (string.Equals(keyword.Title, title, System.StringComparison.OrdinalIgnoreCase)) return keyword;
            }
            return null;
        }
    }
}

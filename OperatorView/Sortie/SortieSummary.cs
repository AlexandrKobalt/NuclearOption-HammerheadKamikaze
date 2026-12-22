using System.Collections.Generic;
using System.Linq;

namespace HammerheadKamikaze.OperatorView.Sortie
{
    /// <summary>
    /// The sortie as the report shows it, one list per side: destroyed units grouped by type first, then the damaged ones.
    /// </summary>
    internal sealed class SortieSummary
    {
        internal struct Line
        {
            public UnitDefinition Definition;
            public string Name;
            public int Count;
            public bool Destroyed;
            /// <summary>Damage done by this drone, 0..1; negative if it cannot be told.</summary>
            public float Damage;
        }

        // Below this the hit is a scratch (or a jamming credit) and is not listed.
        private const float SmallestDamage = 0.01f;

        public readonly List<Line> Enemy = new List<Line>();
        public readonly List<Line> Friendly = new List<Line>();
        /// <summary>Price of the units destroyed, millions of dollars.</summary>
        public float EnemyLosses { get; private set; }
        public float FriendlyLosses { get; private set; }

        /// <summary>What the sortie was worth: own losses count against it.</summary>
        public float Net
        {
            get { return EnemyLosses - FriendlyLosses; }
        }

        public void Rebuild(SortieDamage damage)
        {
            damage.Refresh();
            EnemyLosses = Fill(Enemy, damage.Targets.Where(t => !t.Friendly).ToList());
            FriendlyLosses = Fill(Friendly, damage.Targets.Where(t => t.Friendly).ToList());
        }

        // Returns the price of the destroyed units.
        private static float Fill(List<Line> lines, List<SortieDamage.Target> targets)
        {
            lines.Clear();
            var destroyed = targets.Where(t => t.Destroyed).ToList();
            foreach (var group in destroyed.GroupBy(t => t.Name).OrderByDescending(g => g.Sum(t => t.Value)))
            {
                lines.Add(new Line { Definition = group.First().Definition, Name = group.Key, Count = group.Count(), Destroyed = true, Damage = 1f });
            }

            var damaged = new List<Line>();
            foreach (SortieDamage.Target target in targets)
            {
                if (target.Destroyed)
                {
                    continue;
                }

                float done = target.DamageNow < 0f ? -1f : target.DamageNow - System.Math.Max(0f, target.DamageBefore);
                if (done < 0f && target.DamageNow >= 0f)
                {
                    done = 0f;
                }

                if (done >= 0f && done < SmallestDamage)
                {
                    continue;
                }

                damaged.Add(new Line { Definition = target.Definition, Name = target.Name, Count = 1, Damage = done });
            }

            lines.AddRange(damaged.OrderByDescending(line => line.Damage));
            return destroyed.Sum(t => t.Value);
        }
    }
}

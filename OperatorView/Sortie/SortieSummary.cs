using System.Collections.Generic;
using System.Linq;

namespace HammerheadKamikaze.OperatorView.Sortie
{
    /// <summary>The sortie as the report shows it: destroyed units grouped by type first, then the damaged ones.</summary>
    internal sealed class SortieSummary
    {
        internal struct Line
        {
            public string Name;
            public int Count;
            public bool Friendly;
            public bool Destroyed;
            /// <summary>Damage done by this drone, 0..1; negative if it cannot be told.</summary>
            public float Damage;
        }

        // Below this the hit is a scratch (or a jamming credit) and is not listed.
        private const float SmallestDamage = 0.01f;

        public readonly List<Line> Lines = new List<Line>();
        public int Destroyed { get; private set; }
        public int Damaged { get; private set; }
        /// <summary>Price of the enemy units destroyed, millions of dollars.</summary>
        public float EnemyLosses { get; private set; }

        public void Rebuild(SortieDamage damage)
        {
            Lines.Clear();
            Destroyed = 0;
            Damaged = 0;
            EnemyLosses = 0f;
            damage.Refresh();

            var destroyed = damage.Targets.Where(t => t.Destroyed).ToList();
            foreach (var group in destroyed.GroupBy(t => new { t.Name, t.Friendly })
                         .OrderBy(g => g.Key.Friendly).ThenByDescending(g => g.Sum(t => t.Value)))
            {
                Lines.Add(new Line { Name = group.Key.Name, Count = group.Count(), Friendly = group.Key.Friendly, Destroyed = true, Damage = 1f });
            }

            Destroyed = destroyed.Count;
            EnemyLosses = destroyed.Where(t => !t.Friendly).Sum(t => t.Value);

            var damaged = new List<Line>();
            foreach (SortieDamage.Target target in damage.Targets)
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

                damaged.Add(new Line { Name = target.Name, Count = 1, Friendly = target.Friendly, Damage = done });
            }

            Damaged = damaged.Count;
            Lines.AddRange(damaged.OrderByDescending(line => line.Damage));
        }
    }
}

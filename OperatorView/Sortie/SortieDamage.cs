using System.Collections.Generic;
using HammerheadKamikaze.OperatorView.Ui;

namespace HammerheadKamikaze.OperatorView.Sortie
{
    /// <summary>The units this drone has hit: how each was before the first hit, and whether it is gone since.</summary>
    internal sealed class SortieDamage
    {
        internal sealed class Target
        {
            public Unit Unit;
            public UnitDefinition Definition;
            public string Name;
            /// <summary>Price in millions of dollars.</summary>
            public float Value;
            public bool Friendly;
            public float DamageBefore;
            public float DamageNow;
            public bool Destroyed;
        }

        private readonly Dictionary<PersistentID, Target> _targets = new Dictionary<PersistentID, Target>();
        private readonly HashSet<PersistentID> _wrecks = new HashSet<PersistentID>();

        public IEnumerable<Target> Targets
        {
            get { return _targets.Values; }
        }

        /// <summary>Call before the damage is applied, so the first call sees the unit as it was.</summary>
        public void Hit(Unit unit, FactionHQ droneFaction)
        {
            if (unit == null || unit is Missile || unit is Scenery || unit.definition == null
                || _targets.ContainsKey(unit.persistentID) || _wrecks.Contains(unit.persistentID))
            {
                return;
            }

            // Something that was already destroyed is not this drone's work.
            if (unit.disabled)
            {
                _wrecks.Add(unit.persistentID);
                return;
            }

            _targets[unit.persistentID] = new Target
            {
                Unit = unit,
                Definition = unit.definition,
                Name = NameOf(unit.definition),
                Value = unit.definition.value,
                Friendly = droneFaction != null && unit.NetworkHQ == droneFaction,
                DamageBefore = UnitCondition.Damage(unit),
                DamageNow = -1f
            };
        }

        /// <summary>The game reports a unit destroyed; <paramref name="byDrone"/> if it credits this drone.</summary>
        public void Destroyed(PersistentID id, bool byDrone, FactionHQ droneFaction)
        {
            if (!_targets.TryGetValue(id, out Target target))
            {
                if (!byDrone || !UnitRegistry.TryGetPersistentUnit(id, out PersistentUnit persistent)
                    || persistent.unit is Missile || persistent.unit is Scenery || persistent.definition == null)
                {
                    return;
                }

                target = new Target
                {
                    Unit = persistent.unit,
                    Definition = persistent.definition,
                    Name = NameOf(persistent.definition),
                    Value = persistent.definition.value,
                    Friendly = droneFaction != null && persistent.GetHQ() == droneFaction,
                    DamageBefore = -1f,
                    DamageNow = -1f
                };
                _targets[id] = target;
            }

            target.Destroyed = true;
        }

        /// <summary>Reads the current state of the units hit.</summary>
        public void Refresh()
        {
            foreach (Target target in _targets.Values)
            {
                if (target.Destroyed)
                {
                    continue;
                }

                if (target.Unit == null || target.Unit.disabled)
                {
                    target.Destroyed = true;
                }
                else
                {
                    target.DamageNow = UnitCondition.Damage(target.Unit);
                }
            }
        }

        private static string NameOf(UnitDefinition definition)
        {
            return TextFormat.Truncate(TextFormat.Clean(definition.unitName), 24);
        }
    }
}

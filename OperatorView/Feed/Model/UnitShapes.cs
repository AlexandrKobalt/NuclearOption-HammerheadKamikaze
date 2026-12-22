using System;
using System.Collections.Generic;
using System.Diagnostics;
using HammerheadKamikaze.Core;
using HarmonyLib;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Feed.Model
{
    /// <summary>
    /// The shapes of the units seen so far, kept until the game is closed. They are read ahead, as units appear in the
    /// mission (see <c>Patches.UnitRegisteredPatch</c>): one part of a model per frame, more behind the loading screen.
    /// </summary>
    internal sealed class UnitShapes : MonoBehaviour
    {
        // Spent per frame while the loading screen is up, milliseconds.
        private const long LoadingBudget = 20;

        private sealed class Entry
        {
            public UnitDefinition Definition;
            public bool Urgent;
            /// <summary>Written by the background thread, after <see cref="Shape"/>.</summary>
            public volatile bool Ready;
            public UnitShape Shape;
        }

        private static readonly AccessTools.FieldRef<LoadingScreen> Loading =
            AccessTools.StaticFieldRefAccess<LoadingScreen>(AccessTools.Field(typeof(LoadingScreen), "i"));

        private static readonly Dictionary<UnitDefinition, Entry> Entries = new Dictionary<UnitDefinition, Entry>();
        private static readonly LinkedList<Entry> Waiting = new LinkedList<Entry>();
        private static UnitShapes _loader;

        private readonly Stopwatch _frame = new Stopwatch();
        private Entry _entry;
        private UnitShapeReader _reader;

        /// <summary>Has the shape of this type of unit read, unless it is known already.</summary>
        /// <param name="urgent">Before the others.</param>
        public static void Request(UnitDefinition definition, bool urgent = false)
        {
            if (!Entries.TryGetValue(definition, out Entry entry))
            {
                Entries[definition] = entry = new Entry { Definition = definition };
                Waiting.AddLast(entry);
            }

            if (urgent && !entry.Urgent)
            {
                entry.Urgent = true;
                if (Waiting.Remove(entry))
                {
                    Waiting.AddFirst(entry);
                }
            }

            if (_loader == null && Waiting.Count > 0)
            {
                var host = new GameObject("HK_UnitShapes") { hideFlags = HideFlags.HideAndDontSave };
                DontDestroyOnLoad(host);
                _loader = host.AddComponent<UnitShapes>();
            }
        }

        /// <summary>The shape of this type of unit; null while it is not read, and for good if it cannot be.</summary>
        public static UnitShape Get(UnitDefinition definition)
        {
            return Entries.TryGetValue(definition, out Entry entry) && entry.Ready ? entry.Shape : null;
        }

        private void Update()
        {
            if (_entry == null && Waiting.Count == 0)
            {
                return;
            }

            LoadingScreen loading = Loading();
            bool covered = loading != null && loading.gameObject.activeInHierarchy;
            _frame.Restart();
            do
            {
                Step();
            }
            while (covered && _frame.ElapsedMilliseconds < LoadingBudget && (_entry != null || Waiting.Count > 0));
        }

        private void Step()
        {
            try
            {
                if (_entry == null)
                {
                    _entry = Waiting.First.Value;
                    Waiting.RemoveFirst();
                    _reader = new UnitShapeReader(_entry.Definition);
                }
                else if (!_reader.ReadNext())
                {
                    Finish();
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning($"Sortie report: could not read the model of '{_entry.Definition.jsonKey}': {ex}");
                // Not ready for good: the unit is shown without a picture.
                Clear();
            }
        }

        // The rest needs no game objects.
        private void Finish()
        {
            Entry entry = _entry;
            UnitShapeReader reader = _reader;
            string name = entry.Definition.jsonKey;
            Clear();
            BackgroundQueue.Post(() =>
            {
                entry.Shape = reader.Build();
                entry.Ready = true;
                Plugin.Log.LogDebug(entry.Shape == null
                    ? $"Sortie report: '{name}' has no usable model."
                    : $"Sortie report: '{name}' read, {entry.Shape.Triangles.Length / 3} triangles, size {entry.Shape.Max - entry.Shape.Min}.");
            });
        }

        private void Clear()
        {
            _entry = null;
            _reader = null;
        }
    }
}

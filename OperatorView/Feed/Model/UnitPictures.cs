using System.Collections.Generic;
using HammerheadKamikaze.Core;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Feed.Model
{
    /// <summary>
    /// The turning pictures drawn so far, by type of unit and size, kept from report to report until the game is closed.
    /// Over <see cref="MaxBytes"/> those not shown for the longest time go first.
    /// </summary>
    internal static class UnitPictures
    {
        // All pictures a report has on screen at once fit in at any resolution.
        private const long MaxBytes = 64L * 1024 * 1024;

        private sealed class Entry
        {
            public (UnitDefinition, Vector2Int) Key;
            public UnitPicture Picture;
        }

        private static readonly Dictionary<(UnitDefinition, Vector2Int), LinkedListNode<Entry>> Entries =
            new Dictionary<(UnitDefinition, Vector2Int), LinkedListNode<Entry>>();

        // The one used last is at the end.
        private static readonly LinkedList<Entry> ByUse = new LinkedList<Entry>();
        // Only for the background thread.
        private static readonly UnitRenderer Renderer = new UnitRenderer();
        private static long _bytes;

        /// <summary>The picture, or null while the shape of the unit is not known. It is drawn in the background as long as it is asked for.</summary>
        /// <param name="step">The angle needed first.</param>
        public static UnitPicture Get(UnitDefinition definition, Vector2Int size, int step)
        {
            if (size.x <= 0 || size.y <= 0)
            {
                return null;
            }

            var key = (definition, size);
            if (Entries.TryGetValue(key, out LinkedListNode<Entry> node))
            {
                ByUse.Remove(node);
                ByUse.AddLast(node);
                Ask(node.Value.Picture, step);
                return node.Value.Picture;
            }

            UnitShape shape = UnitShapes.Get(definition);
            if (shape == null)
            {
                UnitShapes.Request(definition, urgent: true);
                return null;
            }

            var picture = new UnitPicture(shape, size);
            _bytes += picture.Bytes;
            while (_bytes > MaxBytes && ByUse.Count > 0)
            {
                Entry oldest = ByUse.First.Value;
                ByUse.RemoveFirst();
                Entries.Remove(oldest.Key);
                oldest.Picture.Drop();
                _bytes -= oldest.Picture.Bytes;
            }

            Entries[key] = ByUse.AddLast(new Entry { Key = key, Picture = picture });
            Ask(picture, step);
            return picture;
        }

        private static void Ask(UnitPicture picture, int step)
        {
            picture.Ask(step);
            if (!picture.Rendering && !picture.Complete)
            {
                picture.Rendering = true;
                Render(picture);
            }
        }

        // One angle at a time and back to the end of the queue, so that all pictures of a report get on together.
        private static void Render(UnitPicture picture)
        {
            BackgroundQueue.Post(() =>
            {
                if (picture.RenderNext(Renderer))
                {
                    Render(picture);
                }
                else
                {
                    picture.Rendering = false;
                }
            });
        }
    }
}

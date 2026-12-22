using System;
using System.Collections.Concurrent;
using System.Threading;

namespace HammerheadKamikaze.Core
{
    /// <summary>
    /// Work done beside the game, one piece after another on a single thread of low priority. A piece may only calculate:
    /// Unity's objects belong to the main thread.
    /// </summary>
    internal static class BackgroundQueue
    {
        private static readonly BlockingCollection<Action> Work = new BlockingCollection<Action>();
        private static Thread _thread;

        /// <summary>Call from the main thread or from a piece of work.</summary>
        public static void Post(Action work)
        {
            Work.Add(work);
            if (_thread == null)
            {
                _thread = new Thread(Run) { Name = "HammerheadKamikaze", IsBackground = true, Priority = ThreadPriority.BelowNormal };
                _thread.Start();
            }
        }

        private static void Run()
        {
            foreach (Action work in Work.GetConsumingEnumerable())
            {
                try
                {
                    work();
                }
                catch (Exception ex)
                {
                    Plugin.Log.LogError($"Background work failed: {ex}");
                }
            }
        }
    }
}

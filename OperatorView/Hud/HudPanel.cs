namespace HammerheadKamikaze.OperatorView.Hud
{
    /// <summary>One independent part of <see cref="DroneFlightHud"/>.</summary>
    internal abstract class HudPanel
    {
        /// <summary>Every frame: what has to move smoothly.</summary>
        public virtual void Update()
        {
        }

        /// <summary>A few times a second: the readouts.</summary>
        public virtual void Refresh()
        {
        }
    }
}

namespace HammerheadKamikaze.OperatorView.Feed
{
    /// <summary>What the start-up screens print: the drone and its link, as they are right now.</summary>
    internal struct BootData
    {
        public string Unit;
        public string Operator;
        /// <summary>Yield of the mod's warhead, null without one.</summary>
        public string Warhead;
        public bool Armed;
        public float Fuel;
        public float Throttle;
        public string Wind;
        public bool HasRelay;
        public string Relay;
        public string RelayDistance;
        public bool LineOfSight;
        public string LocalTime;
        public string SkipKey;
    }
}

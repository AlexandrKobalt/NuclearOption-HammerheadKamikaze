namespace HammerheadKamikaze.OperatorView.Feed
{
    /// <summary>What the start-up screens print: the drone and its link, as they are right now.</summary>
    internal struct BootData
    {
        public string Unit;
        /// <summary>The unit as a file name, the way the game's cockpit log writes it.</summary>
        public string Profile;
        public string Operator;
        /// <summary>Yield of the mod's warhead, null without one.</summary>
        public string Warhead;
        public bool Armed;
        public bool HasRelay;
        public string Relay;
        public string RelayDistance;
        public bool LineOfSight;
        public string Faction;
        public string Map;
        public bool HasWeapons;
        public bool HasRadar;
        public bool HasJammer;
        public string SkipKey;
    }
}

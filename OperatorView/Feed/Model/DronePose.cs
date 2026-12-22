using System;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Feed.Model
{
    /// <summary>What a mesh of the drone belongs to, as far as the station's checks tell parts apart.</summary>
    [Flags]
    internal enum DroneParts
    {
        None = 0,
        Fuselage = 1,
        Nose = 2,
        Tail = 4,
        WingRoots = 8,
        Wings = 16,
        ControlSurfaces = 32
    }

    internal enum DroneView
    {
        Top,
        Side,
        Front,
        RearQuarter,
        AboveQuarter,
        BelowQuarter,
        FrontQuarter
    }

    /// <summary>One moment of the drawing: how much of the drone is there, from where it is seen, what is pointed out.</summary>
    internal struct DronePose
    {
        /// <summary>Drawn so far from tail to nose, 0..1.</summary>
        public float Build;
        /// <summary>Wings: 0 folded, 1 spread.</summary>
        public float Spread;
        public DroneView From;
        public DroneView To;
        /// <summary>Turn from one view to the other, 0..1.</summary>
        public float Turn;
        /// <summary>Parts drawn in <see cref="HighlightColor"/>, the rest steps back.</summary>
        public DroneParts Highlight;
        public Color32 HighlightColor;
        /// <summary>Marks the camera on board.</summary>
        public bool MarkCamera;

        /// <summary>The drone only ever shows its side here, so it may fill the area without room to turn.</summary>
        public bool Still;

        /// <summary>Complete, wings spread, seen from the side.</summary>
        public static DronePose Finished
        {
            get { return new DronePose { Build = 1f, Spread = 1f, From = DroneView.Side, To = DroneView.Side, Turn = 1f, Still = true }; }
        }
    }
}

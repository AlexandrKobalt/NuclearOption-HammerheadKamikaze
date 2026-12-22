using System.Collections.Generic;
using HammerheadKamikaze.OperatorView.Feed.Model;
using HammerheadKamikaze.OperatorView.Terminal;
using HammerheadKamikaze.OperatorView.Ui;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Feed
{
    /// <summary>
    /// The log the station prints while the drone boots. Mostly atmosphere: wording, layout and rhythm follow the game's
    /// own cockpit log (<c>BootHandler</c>, <c>BootSequence</c>), with the drone's real equipment, relay, player, faction
    /// and map filled in. It ends with the camera waiting for the video link. It also directs the drawing of the drone:
    /// a check turns the drone and lights up the part it is about (<see cref="Pose"/>).
    /// </summary>
    internal sealed class StationLog
    {
        private struct Entry
        {
            /// <summary>Script seconds at which the line appears.</summary>
            public float At;
            public string Text;
            /// <summary>Null for a line without a result.</summary>
            public string Result;
            public Color32 Color;
            public bool Rule;
            /// <summary>Null keeps the drone as it is turned.</summary>
            public DroneView? View;
            public DroneParts Parts;
            public bool Camera;
        }

        // The drone is drawn during the first pause.
        private const float BuildTime = 0.8f;
        private const float HeadPause = 0.25f;
        private const float LinePause = 0.1f;
        // Long enough to see which part it is.
        private const float CheckPause = 0.55f;
        private const float TurnTime = 0.5f;
        private const float SpreadTime = 0.4f;

        private readonly List<Entry> _entries = new List<Entry>();
        private float _length;

        public StationLog(in BootData data)
        {
            Head("Performing systems checks");
            _length = BuildTime;
            Check("ENGINE", true, DroneView.RearQuarter, DroneParts.Tail);
            Check("FLIGHT CONTROLS", true, DroneView.AboveQuarter, DroneParts.ControlSurfaces);
            Check("WING LOCKS", true, DroneView.Front, DroneParts.Wings);
            Check("WPN SYSTEM", data.HasWeapons, DroneView.BelowQuarter, DroneParts.Fuselage);
            if (data.Warhead != null)
            {
                Result("FUZE", data.Armed ? "ARMED" : "SAFE", data.Armed ? TerminalPalette.Alert : TerminalPalette.Warn);
                Show(DroneView.BelowQuarter, DroneParts.Fuselage, false);
                _length += LinePause;
            }

            Check("RADAR", data.HasRadar, DroneView.FrontQuarter, DroneParts.Nose);
            Status("JAMMING SUITE", data.HasJammer);

            Head("Verifying flight status");
            Show(DroneView.Side, DroneParts.None, false);
            Plain("Found profile " + data.Operator + ".ID");
            Plain("Connecting to " + data.Faction + " mesh network");
            Plain(data.HasRelay ? "Relay " + data.Relay : "No relay in range");
            Status("DATALINK", data.HasRelay && data.LineOfSight);

            Head("Synchronizing navigation system");
            Plain("Loading " + data.Map + ".NAV file");
            Status("SUMCHECK", true);
            Status("NAV SYSTEM", true);

            Head("Starting onboard camera");
            Show(DroneView.FrontQuarter, DroneParts.None, false);
            Status("CAMERA", true);
            Show(DroneView.FrontQuarter, DroneParts.None, true);
            _length += CheckPause;
            Result("VIDEO SIGNAL", "WAITING", TerminalPalette.Warn);
            Show(DroneView.FrontQuarter, DroneParts.None, true);
            _length += CheckPause;
        }

        /// <summary>Script seconds until the log is complete.</summary>
        public float Length
        {
            get { return _length; }
        }

        /// <summary>How many lines are printed at this time.</summary>
        public int Printed(float time)
        {
            int count = 0;
            while (count < _entries.Count && _entries[count].At <= time)
            {
                count++;
            }

            return count;
        }

        /// <summary>The drone as the last printed line shows it.</summary>
        public DronePose Pose(float time)
        {
            var pose = new DronePose { Build = time / BuildTime, From = DroneView.Top, To = DroneView.Top };
            float turnedAt = 0f;
            for (int i = 0, printed = Printed(time); i < printed; i++)
            {
                Entry entry = _entries[i];
                if (entry.View.HasValue && entry.View.Value != pose.To)
                {
                    pose.From = pose.To;
                    pose.To = entry.View.Value;
                    turnedAt = entry.At;
                }

                pose.Highlight = entry.Parts;
                pose.HighlightColor = entry.Color;
                pose.MarkCamera = entry.Camera;
                if (entry.Parts == DroneParts.Wings)
                {
                    pose.Spread = Mathf.Clamp01((time - entry.At) / SpreadTime);
                }
            }

            pose.Turn = Mathf.Clamp01((time - turnedAt) / TurnTime);
            return pose;
        }

        /// <summary>The last printed lines that fit between <paramref name="top"/> and <paramref name="bottom"/>.</summary>
        public void Draw(PixelCanvas canvas, int top, int bottom, int printed)
        {
            int rows = Mathf.Max(1, (bottom - top) / PixelCanvas.GlyphHeight);
            for (int i = Mathf.Max(0, printed - rows), y = top; i < printed; i++, y += PixelCanvas.GlyphHeight)
            {
                Entry entry = _entries[i];
                if (entry.Rule)
                {
                    StationPage.Rule(canvas, y, StationPage.Columns);
                }
                else if (entry.Result != null)
                {
                    StationPage.Result(canvas, y, entry.Text, entry.Result, entry.Color);
                }
                else
                {
                    canvas.Text(StationPage.Margin, y, entry.Text, entry.Color);
                }
            }
        }

        // An empty line, the heading and the rule under it appear together; then the log dwells on them, as in the cockpit.
        private void Head(string text)
        {
            if (_entries.Count > 0)
            {
                Add(string.Empty, null, TerminalPalette.Label, 0f);
            }

            Add("> " + text, null, TerminalPalette.Accent, 0f);
            _entries.Add(new Entry { At = _length, Rule = true });
            _length += HeadPause;
        }

        private void Plain(string text)
        {
            Add("  " + TextFormat.Truncate(text, StationPage.Columns - 2), null, TerminalPalette.Label, LinePause);
        }

        private void Status(string name, bool ok)
        {
            Result(name, ok ? "OK" : "NOK", ok ? TerminalPalette.Accent : TerminalPalette.Warn);
        }

        // A check of something on the airframe: the log waits while the drone shows it.
        private void Check(string name, bool ok, DroneView view, DroneParts parts)
        {
            Status(name, ok);
            Show(view, parts, false);
            _length += CheckPause - LinePause;
        }

        // What the drone does on the line added last.
        private void Show(DroneView view, DroneParts parts, bool camera)
        {
            Entry entry = _entries[_entries.Count - 1];
            entry.View = view;
            entry.Parts = parts;
            entry.Camera = camera;
            _entries[_entries.Count - 1] = entry;
        }

        private void Result(string name, string result, Color32 color)
        {
            Add("  " + name, result, color, LinePause);
        }

        private void Add(string text, string result, Color32 color, float pause)
        {
            _entries.Add(new Entry { At = _length, Text = text, Result = result, Color = color });
            _length += pause;
        }
    }
}

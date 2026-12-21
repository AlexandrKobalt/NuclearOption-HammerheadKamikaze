using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HammerheadKamikaze.Presentation
{
    /// <summary>
    /// The operator's own flight HUD, drawn instead of the vanilla one (see <see cref="VanillaHud"/>), in the style of a
    /// real sensor-feed overlay: thin lines, small monospaced text, information blocks in the corners, a speed tape on the
    /// left and an altitude tape on the right, a heading scale at the bottom, a bracketed reticle on the nose with a
    /// light pitch ladder and a flight-path marker. Numbers come from the same sources as the vanilla instruments and
    /// follow the player's unit setting.
    /// </summary>
    internal sealed class DroneFlightHud
    {
        private static readonly Color Ink = new Color(0.78f, 1f, 0.82f, 0.95f);
        private static readonly Color Faint = new Color(0.78f, 1f, 0.82f, 0.5f);
        private const string Dim = "<color=#8fb596>";
        private const string WarnTag = "<color=#ffb030>";
        private const string AlertTag = "<color=#ff4040>";

        private const float LineWidth = 2f;
        private const float FontSize = 22f;

        // tapes
        private const float TapeLength = 340f;
        private const float TapeX = 400f;

        // reticle and ladder
        private const float ReticleBracket = 36f;
        private const float ReticleArmInner = 46f;
        private const float ReticleArmOuter = 104f;
        private const int LadderStep = 10;
        private const int LadderMax = 30;
        private const float LadderHalfGap = 130f;
        private const float LadderLength = 56f;
        private const float HorizonLength = 150f;

        /// <summary>A scrolling scale: ticks and labels move past a fixed index.</summary>
        private sealed class Tape
        {
            private readonly bool _horizontal;
            private readonly float _length;
            private readonly float _pixelsPerUnit;
            private readonly float _major;
            private readonly float _minor;
            private readonly Image[] _ticks;
            private readonly TextMeshProUGUI[] _labels;
            private readonly int[] _labelValues;
            private readonly int _side;

            public RectTransform Root { get; }

            /// <param name="side">Vertical tape: +1 ticks on the right edge (labels to the left), -1 the opposite. Horizontal: ignored.</param>
            public Tape(Transform parent, string name, bool horizontal, float length, float thickness, float pixelsPerUnit, float major, float minor, int side)
            {
                _horizontal = horizontal;
                _length = length;
                _pixelsPerUnit = pixelsPerUnit;
                _major = major;
                _minor = minor;
                _side = side;

                Root = NewRect(name, parent);
                Root.anchorMin = Root.anchorMax = new Vector2(0.5f, 0.5f);
                Root.sizeDelta = horizontal ? new Vector2(length, thickness) : new Vector2(thickness, length);
                Root.gameObject.AddComponent<RectMask2D>();

                _ticks = new Image[Mathf.CeilToInt(length / pixelsPerUnit / minor) + 3];
                for (int i = 0; i < _ticks.Length; i++)
                {
                    _ticks[i] = NewImage("Tick", Root, Ink);
                    RectTransform rt = _ticks[i].rectTransform;
                    if (horizontal)
                    {
                        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
                        rt.pivot = new Vector2(0.5f, 1f);
                    }
                    else
                    {
                        float edge = side > 0 ? 1f : 0f;
                        rt.anchorMin = rt.anchorMax = new Vector2(edge, 0.5f);
                        rt.pivot = new Vector2(edge, 0.5f);
                    }
                }

                _labels = new TextMeshProUGUI[Mathf.CeilToInt(length / pixelsPerUnit / major) + 3];
                _labelValues = new int[_labels.Length];
                for (int i = 0; i < _labels.Length; i++)
                {
                    _labels[i] = NewText(Root, horizontal ? TextAlignmentOptions.Top : (side > 0 ? TextAlignmentOptions.Right : TextAlignmentOptions.Left), 20f, Ink);
                    RectTransform rt = _labels[i].rectTransform;
                    rt.sizeDelta = new Vector2(80f, 24f);
                    if (horizontal)
                    {
                        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
                        rt.pivot = new Vector2(0.5f, 1f);
                    }
                    else
                    {
                        float edge = side > 0 ? 1f : 0f;
                        rt.anchorMin = rt.anchorMax = new Vector2(edge, 0.5f);
                        rt.pivot = new Vector2(edge, 0.5f);
                    }

                    _labelValues[i] = int.MinValue;
                }
            }

            public void Update(float value, Func<float, string> format)
            {
                float half = _length * 0.5f / _pixelsPerUnit;
                float first = Mathf.Ceil((value - half - _minor) / _minor) * _minor;
                int labelIndex = 0;

                for (int i = 0; i < _ticks.Length; i++)
                {
                    float mark = first + i * _minor;
                    float position = (mark - value) * _pixelsPerUnit;
                    bool inside = Mathf.Abs(position) <= _length * 0.5f + 2f;
                    bool major = Mathf.Abs(Mathf.Repeat(mark + _major * 0.5f, _major) - _major * 0.5f) < _minor * 0.01f;

                    RectTransform rt = _ticks[i].rectTransform;
                    if (!inside)
                    {
                        rt.anchoredPosition = new Vector2(100000f, 0f);
                        continue;
                    }

                    float tickLength = major ? 16f : 8f;
                    if (_horizontal)
                    {
                        rt.anchoredPosition = new Vector2(position, 0f);
                        rt.sizeDelta = new Vector2(LineWidth, tickLength);
                    }
                    else
                    {
                        rt.anchoredPosition = new Vector2(0f, position);
                        rt.sizeDelta = new Vector2(tickLength, LineWidth);
                    }

                    if (!major || labelIndex >= _labels.Length)
                    {
                        continue;
                    }

                    TextMeshProUGUI label = _labels[labelIndex];
                    label.rectTransform.anchoredPosition = _horizontal
                        ? new Vector2(position, -22f)
                        : new Vector2(_side > 0 ? -24f : 24f, position);

                    int rounded = Mathf.RoundToInt(mark);
                    if (_labelValues[labelIndex] != rounded)
                    {
                        _labelValues[labelIndex] = rounded;
                        label.text = format(mark);
                    }

                    labelIndex++;
                }

                for (; labelIndex < _labels.Length; labelIndex++)
                {
                    _labels[labelIndex].rectTransform.anchoredPosition = new Vector2(100000f, 0f);
                }
            }
        }

        private sealed class LadderLine
        {
            public int Pitch;
            public RectTransform Root;
        }

        private readonly Aircraft _aircraft;
        private readonly FeedTelemetry _telemetry;
        private readonly RectTransform _root;
        private readonly Canvas _canvas;
        private readonly bool _metric;
        private readonly string _unitLabel;

        private Tape _speedTape;
        private Tape _altitudeTape;
        private Tape _headingTape;
        private TextMeshProUGUI _speedBox;
        private TextMeshProUGUI _altitudeBox;
        private TextMeshProUGUI _headingText;

        private RectTransform _reticle;
        private RectTransform _ladder;
        private LadderLine[] _lines;
        private RectTransform _fpv;
        private float _roll;

        private TextMeshProUGUI _topLeft;
        private TextMeshProUGUI _modeBox;
        private TextMeshProUGUI _linkText;
        private TextMeshProUGUI _topRight;
        private TextMeshProUGUI _leftLabels;
        private TextMeshProUGUI _leftValues;
        private TextMeshProUGUI _rightLabels;
        private TextMeshProUGUI _rightValues;
        private TextMeshProUGUI _speedNotes;
        private TextMeshProUGUI _speedNoteValues;
        private TextMeshProUGUI _altitudeNotes;
        private TextMeshProUGUI _altitudeNoteValues;

        private static Texture2D _ring;

        private float _textTimer;
        private float _maxG = 1f;

        public DroneFlightHud(Transform parent, Aircraft aircraft, FeedTelemetry telemetry)
        {
            _aircraft = aircraft;
            _telemetry = telemetry;
            _metric = PlayerSettings.unitSystem == PlayerSettings.UnitSystem.Metric;

            string name = aircraft.definition != null && !string.IsNullOrEmpty(aircraft.definition.unitName) ? aircraft.definition.unitName : "DRONE";
            _unitLabel = name.Split(' ')[0].ToUpperInvariant();

            GameObject rootObject = new GameObject("FlightHud");
            rootObject.transform.SetParent(parent, false);
            _root = rootObject.AddComponent<RectTransform>();
            Stretch(_root);
            _canvas = parent.GetComponentInParent<Canvas>();

            BuildTapes();
            BuildReticle();
            BuildLadder();
            BuildFlightPathMarker();
            BuildCornerBlocks();
            RefreshTexts();
        }

        public void Destroy()
        {
            if (_root != null)
            {
                UnityEngine.Object.Destroy(_root.gameObject);
            }
        }

        // ------------------------------------------------------------------ build

        private void BuildTapes()
        {
            // Speed on the left, altitude on the right; the value sits in a boxed index at the middle of the tape.
            float speedPixels = _metric ? 1.2f : 2f;
            float speedMajor = _metric ? 50f : 20f;
            float speedMinor = _metric ? 10f : 5f;
            _speedTape = new Tape(_root, "SpeedTape", false, TapeLength, 110f, speedPixels, speedMajor, speedMinor, 1);
            _speedTape.Root.anchoredPosition = new Vector2(-TapeX, 0f);
            _speedBox = BuildIndexBox(_root, new Vector2(-TapeX - 8f, 0f), "<");

            float altitudePixels = _metric ? 0.6f : 0.2f;
            float altitudeMajor = _metric ? 100f : 200f;
            float altitudeMinor = _metric ? 20f : 50f;
            _altitudeTape = new Tape(_root, "AltitudeTape", false, TapeLength, 110f, altitudePixels, altitudeMajor, altitudeMinor, -1);
            _altitudeTape.Root.anchoredPosition = new Vector2(TapeX, 0f);
            _altitudeBox = BuildIndexBox(_root, new Vector2(TapeX + 8f, 0f), ">");

            // Heading scale at the bottom with a caret and the numeric heading under it.
            _headingTape = new Tape(_root, "HeadingTape", true, 560f, 46f, 8f, 10f, 5f, 0);
            _headingTape.Root.anchorMin = _headingTape.Root.anchorMax = new Vector2(0.5f, 0f);
            _headingTape.Root.pivot = new Vector2(0.5f, 0f);
            _headingTape.Root.anchoredPosition = new Vector2(0f, 74f);

            TextMeshProUGUI caret = NewText(_root, TextAlignmentOptions.Top, 20f, Ink);
            SetAnchored(caret.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 76f), new Vector2(40f, 22f), new Vector2(0.5f, 1f));
            caret.text = "^";

            _headingText = NewText(_root, TextAlignmentOptions.Top, FontSize, Ink);
            SetAnchored(_headingText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 52f), new Vector2(160f, 28f), new Vector2(0.5f, 1f));

            // Notes under the tapes: Mach / AoA / G under the speed, radar altitude / climb / time to ground under the altitude.
            BuildTwoColumns("SpeedNotes", new Vector2(-TapeX, -TapeLength / 2f - 14f), new Vector2(300f, 120f), out _speedNotes, out _speedNoteValues);
            BuildTwoColumns("AltitudeNotes", new Vector2(TapeX, -TapeLength / 2f - 14f), new Vector2(300f, 120f), out _altitudeNotes, out _altitudeNoteValues);
        }

        /// <summary>The boxed current value of a tape: dark plate, thin frame, a pointer character on the side facing the centre.</summary>
        private TextMeshProUGUI BuildIndexBox(Transform parent, Vector2 position, string pointer)
        {
            RectTransform box = NewRect("IndexBox", parent);
            box.anchorMin = box.anchorMax = new Vector2(0.5f, 0.5f);
            box.sizeDelta = new Vector2(96f, 30f);
            box.anchoredPosition = position;

            Image plate = NewImage("Plate", box, new Color(0f, 0.05f, 0.02f, 0.85f));
            Stretch(plate.rectTransform);
            AddFrame(box, Ink);

            TextMeshProUGUI value = NewText(box, TextAlignmentOptions.Center, FontSize, Ink);
            Stretch(value.rectTransform);

            TextMeshProUGUI mark = NewText(box, TextAlignmentOptions.Center, FontSize, Ink);
            bool left = pointer == "<";
            SetAnchored(mark.rectTransform, new Vector2(left ? 1f : 0f, 0.5f), new Vector2(left ? 1f : 0f, 0.5f), new Vector2(left ? 4f : -4f, 0f), new Vector2(20f, 28f), new Vector2(left ? 0f : 1f, 0.5f));
            mark.text = left ? ">" : "<";
            return value;
        }

        private static void AddFrame(Transform parent, Color color)
        {
            const float t = 1.5f;
            Image top = NewImage("FrameTop", parent, color);
            SetAnchored(top.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, t), new Vector2(0.5f, 1f));
            Image bottom = NewImage("FrameBottom", parent, color);
            SetAnchored(bottom.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, t), new Vector2(0.5f, 0f));
            Image left = NewImage("FrameLeft", parent, color);
            SetAnchored(left.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(t, 0f), new Vector2(0f, 0.5f));
            Image right = NewImage("FrameRight", parent, color);
            SetAnchored(right.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 1f), Vector2.zero, new Vector2(t, 0f), new Vector2(1f, 0.5f));
        }

        private void BuildReticle()
        {
            _reticle = NewRect("Reticle", _root);
            _reticle.anchorMin = _reticle.anchorMax = new Vector2(0.5f, 0.5f);
            _reticle.sizeDelta = Vector2.zero;

            // Four arms with a gap in the middle.
            float arm = ReticleArmOuter - ReticleArmInner;
            float mid = (ReticleArmOuter + ReticleArmInner) * 0.5f;
            AddBar(_reticle, "ArmL", new Vector2(-mid, 0f), new Vector2(arm, LineWidth));
            AddBar(_reticle, "ArmR", new Vector2(mid, 0f), new Vector2(arm, LineWidth));
            AddBar(_reticle, "ArmU", new Vector2(0f, mid), new Vector2(LineWidth, arm));
            AddBar(_reticle, "ArmD", new Vector2(0f, -mid), new Vector2(LineWidth, arm));

            // Corner brackets of the targeting square.
            const float leg = 16f;
            for (int corner = 0; corner < 4; corner++)
            {
                float sx = (corner & 1) == 0 ? -1f : 1f;
                float sy = (corner & 2) == 0 ? -1f : 1f;
                AddBar(_reticle, "BracketH" + corner, new Vector2(sx * (ReticleBracket - leg / 2f), sy * ReticleBracket), new Vector2(leg, LineWidth));
                AddBar(_reticle, "BracketV" + corner, new Vector2(sx * ReticleBracket, sy * (ReticleBracket - leg / 2f)), new Vector2(LineWidth, leg));
            }
        }

        private void BuildLadder()
        {
            _ladder = NewRect("Ladder", _root);
            _ladder.anchorMin = _ladder.anchorMax = new Vector2(0.5f, 0.5f);
            _ladder.sizeDelta = Vector2.zero;

            int count = LadderMax / LadderStep * 2 + 1;
            _lines = new LadderLine[count];
            for (int i = 0; i < count; i++)
            {
                _lines[i] = BuildLadderLine((i - LadderMax / LadderStep) * LadderStep);
            }
        }

        private LadderLine BuildLadderLine(int pitch)
        {
            bool horizon = pitch == 0;
            float length = horizon ? HorizonLength : LadderLength;
            Color color = pitch < 0 ? Faint : Ink;

            LadderLine line = new LadderLine { Pitch = pitch, Root = NewRect("Pitch" + pitch, _ladder) };
            line.Root.anchorMin = line.Root.anchorMax = new Vector2(0.5f, 0.5f);
            line.Root.sizeDelta = Vector2.zero;

            float center = LadderHalfGap + length / 2f;
            AddBar(line.Root, "L", new Vector2(-center, 0f), new Vector2(length, LineWidth), color);
            AddBar(line.Root, "R", new Vector2(center, 0f), new Vector2(length, LineWidth), color);

            if (horizon)
            {
                return line;
            }

            // End ticks point towards the horizon.
            float tickY = pitch > 0 ? -6f : 6f;
            AddBar(line.Root, "LT", new Vector2(-LadderHalfGap - length, tickY), new Vector2(LineWidth, 12f), color);
            AddBar(line.Root, "RT", new Vector2(LadderHalfGap + length, tickY), new Vector2(LineWidth, 12f), color);

            TextMeshProUGUI leftLabel = NewText(line.Root, TextAlignmentOptions.Right, 18f, color);
            SetAnchored(leftLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-LadderHalfGap - length - 10f, 0f), new Vector2(50f, 24f), new Vector2(1f, 0.5f));
            leftLabel.text = Mathf.Abs(pitch).ToString();
            TextMeshProUGUI rightLabel = NewText(line.Root, TextAlignmentOptions.Left, 18f, color);
            SetAnchored(rightLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(LadderHalfGap + length + 10f, 0f), new Vector2(50f, 24f), new Vector2(0f, 0.5f));
            rightLabel.text = Mathf.Abs(pitch).ToString();
            return line;
        }

        private void BuildFlightPathMarker()
        {
            _fpv = NewRect("FlightPath", _root);
            _fpv.anchorMin = _fpv.anchorMax = new Vector2(0.5f, 0.5f);
            _fpv.sizeDelta = Vector2.zero;

            RawImage ring = NewRawImage("Ring", _fpv, Ink);
            ring.texture = GetRing();
            SetAnchored(ring.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26f, 26f));

            AddBar(_fpv, "WingL", new Vector2(-24f, 0f), new Vector2(20f, LineWidth));
            AddBar(_fpv, "WingR", new Vector2(24f, 0f), new Vector2(20f, LineWidth));
            AddBar(_fpv, "Fin", new Vector2(0f, 21f), new Vector2(LineWidth, 14f));
        }

        private void BuildCornerBlocks()
        {
            // Top left: clocks and the recording lamp. Starts below the game's own chat line.
            _topLeft = NewText(_root, TextAlignmentOptions.TopLeft, FontSize, Ink);
            SetAnchored(_topLeft.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -64f), new Vector2(360f, 110f), new Vector2(0f, 1f));

            // Top centre: inverted mode plate and the link line under it.
            RectTransform plate = NewRect("ModePlate", _root);
            SetAnchored(plate, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -44f), new Vector2(120f, 30f), new Vector2(0.5f, 1f));
            Image plateImage = plate.gameObject.AddComponent<Image>();
            plateImage.color = new Color(0.78f, 1f, 0.82f, 0.92f);
            plateImage.raycastTarget = false;
            _modeBox = NewText(plate, TextAlignmentOptions.Center, FontSize, new Color(0.02f, 0.08f, 0.03f, 1f));
            Stretch(_modeBox.rectTransform);

            _linkText = NewText(_root, TextAlignmentOptions.Top, 20f, Ink);
            SetAnchored(_linkText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(420f, 28f), new Vector2(0.5f, 1f));

            // Top right: position. Kept left of the vanilla weapon panel.
            _topRight = NewText(_root, TextAlignmentOptions.TopRight, FontSize, Ink);
            SetAnchored(_topRight.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-330f, -64f), new Vector2(360f, 110f), new Vector2(1f, 1f));

            // Bottom blocks sit beside the vanilla map (left) and damage silhouette (right).
            BuildTwoColumns("AircraftBlock", new Vector2(300f, 48f), new Vector2(270f, 150f), out _leftLabels, out _leftValues, new Vector2(0f, 0f), new Vector2(0f, 0f));
            BuildTwoColumns("SystemBlock", new Vector2(-330f, 48f), new Vector2(300f, 150f), out _rightLabels, out _rightValues, new Vector2(1f, 0f), new Vector2(1f, 0f));
        }

        /// <summary>Rows with the labels on the left and the values on the right.</summary>
        private void BuildTwoColumns(string name, Vector2 position, Vector2 size, out TextMeshProUGUI labels, out TextMeshProUGUI values, Vector2? anchor = null, Vector2? pivot = null)
        {
            RectTransform block = NewRect(name, _root);
            Vector2 anchorValue = anchor ?? new Vector2(0.5f, 0.5f);
            SetAnchored(block, anchorValue, anchorValue, position, size, pivot ?? new Vector2(0.5f, 1f));

            labels = NewText(block, TextAlignmentOptions.TopLeft, FontSize, Ink);
            Stretch(labels.rectTransform);
            values = NewText(block, TextAlignmentOptions.TopRight, FontSize, Ink);
            Stretch(values.rectTransform);
        }

        // ------------------------------------------------------------------ update

        public void Update(float dt)
        {
            if (_aircraft == null || _root == null)
            {
                return;
            }

            CameraStateManager cameraManager = SceneSingleton<CameraStateManager>.i;
            Camera camera = cameraManager != null ? cameraManager.mainCamera : null;

            float speedFactor = _metric ? 3.6f : 1.94384f;
            float altitudeFactor = _metric ? 1f : 3.28084f;
            _speedTape.Update(_aircraft.speed * speedFactor, FormatNumber);
            _altitudeTape.Update(_aircraft.transform.position.GlobalY() * altitudeFactor, FormatNumber);
            _headingTape.Update(Heading(), FormatHeading);

            if (camera != null)
            {
                UpdateLadder(camera);
            }

            _textTimer += dt;
            if (_textTimer >= 0.1f)
            {
                _textTimer = 0f;
                RefreshTexts();
            }
        }

        private float Heading()
        {
            return _aircraft.transform.eulerAngles.y;
        }

        private static string FormatNumber(float value)
        {
            return Mathf.RoundToInt(value).ToString(CultureInfo.InvariantCulture);
        }

        private static string FormatHeading(float degrees)
        {
            int wrapped = Mathf.RoundToInt(Mathf.Repeat(degrees, 360f)) % 360;
            return wrapped == 0 ? "N" : wrapped.ToString("000");
        }

        private void UpdateLadder(Camera camera)
        {
            Transform cockpit = _aircraft.cockpit != null ? _aircraft.cockpit.transform : _aircraft.transform;
            Vector3 origin = camera.transform.position;
            Vector3 forward = cockpit.forward;
            float scale = _canvas != null ? Mathf.Max(_canvas.scaleFactor, 0.01f) : 1f;
            Vector2 screenCenter = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

            // The reticle and the ladder follow the nose direction on the screen.
            Vector3 nose = camera.WorldToScreenPoint(origin + forward * 1000f);
            bool noseVisible = nose.z > 0f;
            _reticle.gameObject.SetActive(noseVisible);
            _ladder.gameObject.SetActive(noseVisible);
            if (noseVisible)
            {
                Vector2 nosePosition = ((Vector2)nose - screenCenter) / scale;
                _reticle.anchoredPosition = nosePosition;
                _ladder.anchoredPosition = nosePosition;

                // The screen direction of "up in the world" gives the roll of the ladder.
                Vector3 up = camera.WorldToScreenPoint(origin + forward * 100f + Vector3.up * 5f) - camera.WorldToScreenPoint(origin + forward * 100f);
                if (new Vector2(up.x, up.y).sqrMagnitude > 0.01f)
                {
                    _roll = Mathf.Atan2(-up.x, up.y) * Mathf.Rad2Deg;
                }

                _ladder.localEulerAngles = new Vector3(0f, 0f, _roll);

                float nosePitch = Mathf.Asin(Mathf.Clamp(forward.y, -1f, 1f)) * Mathf.Rad2Deg;
                float focal = Screen.height * 0.5f / Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad) / scale;
                float limit = Screen.height / scale;

                foreach (LadderLine line in _lines)
                {
                    float delta = line.Pitch - nosePitch;
                    bool show = Mathf.Abs(delta) < 75f;
                    float y = show ? Mathf.Tan(delta * Mathf.Deg2Rad) * focal : 0f;
                    show &= Mathf.Abs(y) < limit;
                    if (line.Root.gameObject.activeSelf != show)
                    {
                        line.Root.gameObject.SetActive(show);
                    }

                    if (show)
                    {
                        line.Root.anchoredPosition = new Vector2(0f, y);
                    }
                }
            }

            // Flight-path marker: where the drone is actually going.
            Rigidbody body = _aircraft.CockpitRB();
            Vector3 velocity = body != null ? body.linearVelocity : Vector3.zero;
            bool moving = velocity.sqrMagnitude > 64f;
            Vector3 path = moving ? camera.WorldToScreenPoint(origin + velocity.normalized * 1000f) : Vector3.zero;
            bool pathVisible = moving && path.z > 0f;
            _fpv.gameObject.SetActive(pathVisible);
            if (pathVisible)
            {
                _fpv.anchoredPosition = ((Vector2)path - screenCenter) / scale;
                _fpv.localEulerAngles = new Vector3(0f, 0f, _roll);
            }
        }

        private void RefreshTexts()
        {
            if (_aircraft == null)
            {
                return;
            }

            float speed = _aircraft.speed;
            float altitude = _aircraft.GlobalPosition().y;
            float mach = speed / Mathf.Max(LevelInfo.GetSpeedOfSound(altitude), 1f);

            float aoa = 0f;
            if (_aircraft.cockpit != null && _aircraft.cockpit.rb != null)
            {
                Vector3 local = _aircraft.cockpit.transform.InverseTransformDirection(_aircraft.cockpit.rb.linearVelocity);
                aoa = Mathf.Atan2(local.y, local.z) * -Mathf.Rad2Deg;
            }

            float g = _telemetry != null ? _telemetry.GLoad : 1f;
            _maxG = Mathf.Max(_maxG, g);

            Rigidbody body = _aircraft.CockpitRB();
            float climb = body != null ? body.linearVelocity.y : 0f;
            float radar = _aircraft.radarAlt;

            // Boxed tape values.
            _speedBox.text = Mathf.RoundToInt(speed * (_metric ? 3.6f : 1.94384f)).ToString(CultureInfo.InvariantCulture);
            _altitudeBox.text = Mathf.RoundToInt(altitude * (_metric ? 1f : 3.28084f)).ToString(CultureInfo.InvariantCulture);
            _headingText.text = (Mathf.RoundToInt(Mathf.Repeat(Heading(), 360f)) % 360).ToString("000") + "°";

            // Notes under the tapes.
            string aoaText = speed > 10f ? aoa.ToString("0.0", CultureInfo.InvariantCulture) + "°" : "--";
            if (speed > 10f && Mathf.Abs(aoa) > 20f)
            {
                aoaText = WarnTag + aoaText + "</color>";
            }

            _speedNotes.text = Dim + "MACH\nAOA\nG\nG MAX</color>";
            _speedNoteValues.text = FeedStyle.Mono(mach.ToString("0.00", CultureInfo.InvariantCulture) + "\n" + aoaText + "\n" +
                                                   g.ToString("0.0", CultureInfo.InvariantCulture) + "\n" + _maxG.ToString("0.0", CultureInfo.InvariantCulture));

            string ttg = "--";
            if (_telemetry != null && _telemetry.TimeToGround > 0f && _telemetry.TimeToGround < 60f)
            {
                ttg = _telemetry.TimeToGround.ToString("0.0", CultureInfo.InvariantCulture) + " s";
                if (_telemetry.TimeToGround < 5f)
                {
                    ttg = AlertTag + ttg + "</color>";
                }
                else if (_telemetry.TimeToGround < 15f)
                {
                    ttg = WarnTag + ttg + "</color>";
                }
            }

            _altitudeNotes.text = Dim + "RAD\nV/S\nTTG</color>";
            _altitudeNoteValues.text = FeedStyle.Mono((radar > 0f ? UnitConverter.AltitudeReading(radar) : "--") + "\n" + UnitConverter.ClimbRateReading(climb) + "\n" + ttg);

            // Corners.
            string clock = "--:--";
            string mission = "--:--:--";
            if (NetworkSceneSingleton<LevelInfo>.i != null)
            {
                clock = UnitConverter.TimeOfDay(NetworkSceneSingleton<LevelInfo>.i.timeOfDay, includeSeconds: false);
            }

            if (NetworkSceneSingleton<MissionManager>.i != null)
            {
                mission = UnitConverter.TimeOfDay(NetworkSceneSingleton<MissionManager>.i.MissionTime / 3600f, includeSeconds: true);
            }

            bool blink = Mathf.Repeat(Time.unscaledTime, 1.2f) < 0.7f;
            string rec = (blink ? "<color=#ff3030>REC</color>" : "<color=#ff303050>REC</color>") + " " + FormatTime(_telemetry != null ? _telemetry.FlightTime : 0f);
            _topLeft.text = FeedStyle.Mono(Dim + "GAME</color> " + clock + "\n" + Dim + "MSN</color>  " + mission + "\n" + rec);

            _modeBox.text = _unitLabel;
            if (_telemetry != null && _telemetry.HasBase)
            {
                string los = _telemetry.HasLineOfSight ? "LOS" : WarnTag + "OBSTR</color>";
                _linkText.text = FeedStyle.Mono(Dim + "LINK</color> " + los + " " + UnitConverter.DistanceReading(_telemetry.BaseDistance));
            }
            else
            {
                _linkText.text = FeedStyle.Mono(Dim + "LINK</color> --");
            }

            GlobalPosition position = _aircraft.GlobalPosition();
            (float lat, float lon) geodetic = ACMITelemetryManager.CartesianToGeodetic(position.x, position.z);
            _topRight.text = FeedStyle.Mono(Coordinate(geodetic.lat, 'N', 'S', 2) + "\n" + Coordinate(geodetic.lon, 'E', 'W', 3) + "\n" +
                                            Dim + "HAT</color> " + (radar > 0f ? UnitConverter.AltitudeReading(radar) : "--"));

            float fuel = _telemetry != null ? _telemetry.FuelFraction : _aircraft.GetFuelLevel();
            float throttle = 0f;
            ControlInputs inputs = _aircraft.GetInputs();
            if (inputs != null)
            {
                throttle = Mathf.Clamp01(inputs.throttle);
            }

            string fuelText = Mathf.RoundToInt(fuel * 100f) + "%";
            if (fuel < 0.1f)
            {
                fuelText = AlertTag + fuelText + "</color>";
            }
            else if (fuel < 0.25f || (_telemetry != null && _telemetry.Bingo))
            {
                fuelText = WarnTag + fuelText + "</color>";
            }

            string endurance = _telemetry != null && _telemetry.EnduranceSeconds >= 0f ? FormatTime(_telemetry.EnduranceSeconds) : "--:--";
            string range = _telemetry != null && _telemetry.RangeMeters >= 0f ? UnitConverter.DistanceReading(_telemetry.RangeMeters) : "---";
            _leftLabels.text = "ACFT\n" + Dim + "FUEL\nTHR\nENDR\nRNG</color>";
            _leftValues.text = FeedStyle.Mono("\n" + fuelText + "\n" + Mathf.RoundToInt(throttle * 100f) + "%\n" + endurance + "\n" + range);

            string relay = "NONE";
            if (_telemetry != null && _telemetry.HasBase)
            {
                relay = _telemetry.BaseName.ToUpperInvariant().Replace('\n', ' ');
                if (relay.Length > 12)
                {
                    relay = relay.Substring(0, 12);
                }
            }

            string wind = _telemetry != null && _telemetry.WindSpeed > 0.5f
                ? Mathf.RoundToInt(_telemetry.WindFrom).ToString("000") + "°/" + UnitConverter.SpeedReading(_telemetry.WindSpeed)
                : "CALM";
            _rightLabels.text = "SYS\n" + Dim + "RELAY\nSTRUC\nWIND\nDIST</color>";
            _rightValues.text = FeedStyle.Mono("\n" + relay + "\n" + Mathf.RoundToInt((_telemetry != null ? _telemetry.Structure : 1f) * 100f) + "%\n" + wind + "\n" +
                                               UnitConverter.DistanceReading(_telemetry != null ? _telemetry.DistanceFlown : 0f));
        }

        private static string Coordinate(float degrees, char positive, char negative, int degreeDigits)
        {
            char hemisphere = degrees >= 0f ? positive : negative;
            degrees = Mathf.Abs(degrees);
            int whole = (int)degrees;
            float minutes = (degrees - whole) * 60f;
            return hemisphere + " " + whole.ToString(CultureInfo.InvariantCulture).PadLeft(degreeDigits, '0') + "°" + minutes.ToString("00.000", CultureInfo.InvariantCulture) + "'";
        }

        private static string FormatTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.RoundToInt(seconds));
            return (total / 60).ToString("00") + ":" + (total % 60).ToString("00");
        }

        // ------------------------------------------------------------------ widgets

        private static void AddBar(Transform parent, string name, Vector2 position, Vector2 size, Color? color = null)
        {
            Image bar = NewImage(name, parent, color ?? Ink);
            SetAnchored(bar.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, size);
        }

        private static RectTransform NewRect(string name, Transform parent)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            return obj.AddComponent<RectTransform>();
        }

        private static Image NewImage(string name, Transform parent, Color color)
        {
            RectTransform rect = NewRect(name, parent);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static RawImage NewRawImage(string name, Transform parent, Color color)
        {
            RectTransform rect = NewRect(name, parent);
            RawImage image = rect.gameObject.AddComponent<RawImage>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static TextMeshProUGUI NewText(Transform parent, TextAlignmentOptions alignment, float size, Color color)
        {
            RectTransform rect = NewRect("Text", parent);
            TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            TMP_FontAsset font = FeedStyle.Font;
            if (font != null)
            {
                text.font = font;
            }

            text.alignment = alignment;
            text.fontSize = size;
            text.color = color;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.richText = true;
            text.text = string.Empty;
            return text;
        }

        private static void SetAnchored(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size, Vector2? pivot = null)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        /// <summary>A thin ring for the flight-path marker, generated once.</summary>
        private static Texture2D GetRing()
        {
            if (_ring != null)
            {
                return _ring;
            }

            const int size = 64;
            const float outer = 30f;
            const float thickness = 3f;
            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size / 2f, size / 2f));
                    float edge = Mathf.Min(outer - distance, distance - (outer - thickness));
                    byte alpha = (byte)(Mathf.Clamp01(edge + 0.5f) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }

            _ring = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "HK_FlightPathRing",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            _ring.SetPixels32(pixels);
            _ring.Apply(false, true);
            return _ring;
        }
    }
}

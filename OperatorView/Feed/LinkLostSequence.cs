using HammerheadKamikaze.OperatorView.Sortie;
using HammerheadKamikaze.OperatorView.Terminal;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Feed
{
    /// <summary>
    /// The drone is lost. The last frame stays on screen, the test card cuts in with "NO SIGNAL", breaks up, and the
    /// sortie report follows and stays until the player closes it. It outlives the cockpit view (the game leaves it
    /// when the drone dies), which is why it is on the overlay.
    /// </summary>
    internal sealed class LinkLostSequence
    {
        private const float FreezeDuration = 0.9f;
        private const float CardDuration = 0.7f;
        private const float BreakUpDuration = 0.35f;
        private const float CollectDuration = 1.2f;
        private const float LineStep = 0.12f;

        private const float CardAt = FreezeDuration;
        private const float BreakUpAt = CardAt + CardDuration;
        private const float ReportAt = BreakUpAt + BreakUpDuration;

        private readonly FeedOverlay _overlay;
        private readonly FrameRecorder _recorder;
        private readonly SortieTracker _sortie;
        private readonly SortieSummary _summary = new SortieSummary();
        private readonly string _operator;

        private float _time;
        private float _summaryTimer;
        private int _scroll;
        private float _scrollRepeat;
        private int _linesShown;
        private bool _cardShown;
        private bool _brokeUp;

        public LinkLostSequence(FeedOverlay overlay, FrameRecorder recorder, SortieTracker sortie, string operatorName)
        {
            _overlay = overlay;
            _recorder = recorder;
            _sortie = sortie;
            _operator = operatorName;

            overlay.Reset();
            overlay.Visible = true;
            overlay.Backdrop.enabled = true;
            overlay.Frozen.enabled = recorder.Frame != null;
            overlay.Frozen.texture = recorder.Frame;
            overlay.Frozen.uvRect = recorder.Flipped ? new Rect(0f, 1f, 1f, -1f) : new Rect(0f, 0f, 1f, 1f);
        }

        /// <summary>The player has closed the report.</summary>
        public bool Finished { get; private set; }

        private float ReportComplete
        {
            get { return ReportAt + CollectDuration + ReportScreen.Shown(_summary) * LineStep; }
        }

        public void Update(float dt)
        {
            // The overlay would hide the pause menu, so it steps aside and the sequence waits.
            _overlay.Visible = !GameplayUI.GameIsPaused;
            if (GameplayUI.GameIsPaused)
            {
                return;
            }

            _time += dt;
            _overlay.AnimateNoise(dt);

            // Damage keeps arriving while the shockwave travels, so the table is rebuilt as long as it is up.
            _summaryTimer -= dt;
            if (_summaryTimer <= 0f)
            {
                _summaryTimer = 0.2f;
                _summary.Rebuild(_sortie.Damage);
            }

            if (SkipKey.Pressed())
            {
                // The first press jumps to the finished report, the next one closes it.
                if (_time < ReportComplete)
                {
                    _time = ReportComplete;
                }
                else
                {
                    Finished = true;
                    return;
                }
            }

            Scroll(dt);

            if (_time < CardAt)
            {
                UpdateFreeze();
            }
            else if (_time < BreakUpAt)
            {
                UpdateCard();
            }
            else if (_time < ReportAt)
            {
                UpdateBreakUp();
            }
            else
            {
                UpdateReport();
            }
        }

        // Arrows (held keys repeat) and the mouse wheel move a table that does not fit.
        private void Scroll(float dt)
        {
            int step = Input.GetKey(KeyCode.DownArrow) ? 1 : Input.GetKey(KeyCode.UpArrow) ? -1 : 0;
            if (step == 0)
            {
                _scrollRepeat = 0f;
            }
            else
            {
                bool first = Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.UpArrow);
                _scrollRepeat = first ? 0.35f : _scrollRepeat - dt;
                if (!first && _scrollRepeat > 0f)
                {
                    step = 0;
                }
                else if (!first)
                {
                    _scrollRepeat = 0.06f;
                }
            }

            float wheel = Input.mouseScrollDelta.y;
            if (wheel != 0f)
            {
                step = wheel > 0f ? -3 : 3;
            }

            _scroll = Mathf.Clamp(_scroll + step, 0, ReportScreen.ScrollLimit(_summary));
        }

        private void UpdateFreeze()
        {
            const float glitch = FreezeDuration * 0.35f;
            float left = CardAt - _time;
            if (left < glitch)
            {
                _overlay.FrozenTear.Show(_recorder.Frame, _recorder.Flipped, (glitch - left) / glitch * 0.8f, _time);
                _overlay.SetNoise(0.06f);
            }
        }

        private void UpdateCard()
        {
            if (!_cardShown)
            {
                _cardShown = true;
                _overlay.Frozen.enabled = false;
                _overlay.FrozenTear.Hide();
                _overlay.Card.gameObject.SetActive(true);
                _overlay.Card.localScale = Vector3.one;
                _overlay.CardImage.color = Color.white;
                _overlay.SetNoise(0f);
                _overlay.Screen.Begin();
                _overlay.Stamp("NO SIGNAL", TerminalPalette.Alert);
                _overlay.Screen.End();
                FeedAudio.PlayNoSignal();
            }
        }

        private void UpdateBreakUp()
        {
            if (!_brokeUp)
            {
                _brokeUp = true;
                _overlay.Frozen.enabled = false;
                _overlay.FrozenTear.Hide();
                _overlay.Card.gameObject.SetActive(true);
                _overlay.Screen.Begin();
                _overlay.Screen.End();
                FeedAudio.PlayCrackle();
            }

            float k = (_time - BreakUpAt) / BreakUpDuration;
            _overlay.Card.localScale = new Vector3(1f, Mathf.Max(0.006f, 1f - k * k), 1f);
            _overlay.CardTear.Show(_overlay.CardImage.texture, false, 0.4f + k * 2f, _time);
            _overlay.SetNoise(0.25f + 0.6f * k);
        }

        private void UpdateReport()
        {
            _overlay.Frozen.enabled = false;
            _overlay.FrozenTear.Hide();
            _overlay.Card.gameObject.SetActive(false);

            float age = _time - ReportAt;
            _overlay.SetNoise(0f);

            _overlay.Screen.Begin();
            ReportScreen.Draw(_overlay.Screen, _sortie, _summary, _operator, age, CollectDuration, LineStep, _scroll);
            _overlay.Screen.End();

            int lines = age < CollectDuration ? 0 : Mathf.Min(ReportScreen.Shown(_summary), 1 + Mathf.FloorToInt((age - CollectDuration) / LineStep));
            if (lines > _linesShown)
            {
                _linesShown = lines;
                FeedAudio.PlayBlip();
            }
        }
    }
}

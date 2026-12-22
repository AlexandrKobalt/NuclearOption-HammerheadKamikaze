using HammerheadKamikaze.OperatorView.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HammerheadKamikaze.OperatorView.Hud.Panels
{
    /// <summary>The bracketed reticle on the nose, the pitch ladder around it and the flight-path marker.</summary>
    internal sealed class AimSymbology : HudPanel
    {
        private const float BracketHalf = 36f;
        private const float BracketLeg = 12f;
        private const float ArmInner = 46f;
        private const float ArmOuter = 84f;
        private const int LadderStep = 10;
        private const int LadderMax = 80;
        private const float LadderHalfGap = 110f;
        private const float LadderLength = 60f;
        private const float HorizonLength = 160f;

        // The ladder is clipped to this band, clear of the heading scale above and the panels below.
        private const float LadderTop = 190f;
        private const float LadderBottom = 770f;

        private sealed class Rung
        {
            public int Pitch;
            public RectTransform Root;
        }

        private readonly Aircraft _aircraft;
        private readonly RectTransform _reticle;
        private readonly RectTransform _ladder;
        private readonly RectTransform _marker;
        private readonly Rung[] _rungs;
        private readonly float _clipCentre;
        private float _roll;

        public AimSymbology(Transform parent, Aircraft aircraft)
        {
            _aircraft = aircraft;

            RectTransform clip = HudDraw.Node("LadderClip", parent, HudBand.Middle, 960f, (LadderTop + LadderBottom) / 2f);
            clip.sizeDelta = new Vector2(1920f, LadderBottom - LadderTop);
            clip.gameObject.AddComponent<RectMask2D>();
            _clipCentre = clip.anchoredPosition.y;

            _ladder = UiFactory.Rect("Ladder", clip);
            _ladder.sizeDelta = Vector2.zero;
            _rungs = new Rung[LadderMax / LadderStep * 2 + 1];
            for (int i = 0; i < _rungs.Length; i++)
            {
                _rungs[i] = BuildRung((i - LadderMax / LadderStep) * LadderStep);
            }

            _reticle = BuildReticle(parent);
            _marker = BuildMarker(parent);
        }

        public override void Update()
        {
            CameraStateManager cameraManager = SceneSingleton<CameraStateManager>.i;
            Camera camera = cameraManager != null ? cameraManager.mainCamera : null;
            if (camera == null)
            {
                return;
            }

            Transform cockpit = _aircraft.cockpit != null ? _aircraft.cockpit.transform : _aircraft.transform;
            Vector3 origin = camera.transform.position;
            Vector3 forward = cockpit.forward;
            float scale = FeedStyle.PixelsPerUnit();
            Vector2 screenCentre = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

            // The reticle and the ladder follow the nose direction on the screen.
            Vector3 nose = camera.WorldToScreenPoint(origin + forward * 1000f);
            bool noseVisible = nose.z > 0f;
            _reticle.gameObject.SetActive(noseVisible);
            _ladder.gameObject.SetActive(noseVisible);
            if (noseVisible)
            {
                Vector2 nosePosition = ((Vector2)nose - screenCentre) / scale;
                _reticle.anchoredPosition = nosePosition;
                _ladder.anchoredPosition = nosePosition - new Vector2(0f, _clipCentre);

                // The screen direction of "up in the world" gives the roll of the ladder.
                Vector3 up = camera.WorldToScreenPoint(origin + forward * 100f + Vector3.up * 5f) - camera.WorldToScreenPoint(origin + forward * 100f);
                if (new Vector2(up.x, up.y).sqrMagnitude > 0.01f)
                {
                    _roll = Mathf.Atan2(-up.x, up.y) * Mathf.Rad2Deg;
                }

                _ladder.localEulerAngles = new Vector3(0f, 0f, _roll);
                PlaceRungs(camera, forward, scale);
            }

            // Flight-path marker: where the drone is actually going.
            Rigidbody body = _aircraft.CockpitRB();
            Vector3 velocity = body != null ? body.linearVelocity : Vector3.zero;
            bool moving = velocity.sqrMagnitude > 64f;
            Vector3 path = moving ? camera.WorldToScreenPoint(origin + velocity.normalized * 1000f) : Vector3.zero;
            bool pathVisible = moving && path.z > 0f;
            _marker.gameObject.SetActive(pathVisible);
            if (pathVisible)
            {
                _marker.anchoredPosition = ((Vector2)path - screenCentre) / scale;
                _marker.localEulerAngles = new Vector3(0f, 0f, _roll);
            }
        }

        private void PlaceRungs(Camera camera, Vector3 forward, float scale)
        {
            float nosePitch = Mathf.Asin(Mathf.Clamp(forward.y, -1f, 1f)) * Mathf.Rad2Deg;
            float focal = Screen.height * 0.5f / Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad) / scale;
            float limit = Screen.height / scale;

            foreach (Rung rung in _rungs)
            {
                float delta = rung.Pitch - nosePitch;
                bool show = Mathf.Abs(delta) < 75f;
                float y = show ? Mathf.Tan(delta * Mathf.Deg2Rad) * focal : 0f;
                show &= Mathf.Abs(y) < limit;
                if (rung.Root.gameObject.activeSelf != show)
                {
                    rung.Root.gameObject.SetActive(show);
                }

                if (show)
                {
                    rung.Root.anchoredPosition = new Vector2(0f, y);
                }
            }
        }

        private Rung BuildRung(int pitch)
        {
            bool horizon = pitch == 0;
            float length = horizon ? HorizonLength : LadderLength;
            Color color = pitch < 0 ? HudStyle.Faint : HudStyle.Ink;

            Rung rung = new Rung { Pitch = pitch, Root = UiFactory.Rect("Pitch" + pitch, _ladder) };
            rung.Root.sizeDelta = Vector2.zero;

            float centre = LadderHalfGap + length / 2f;
            HudDraw.Bar(rung.Root, new Vector2(-centre, 0f), new Vector2(length, HudStyle.FineWidth), color);
            HudDraw.Bar(rung.Root, new Vector2(centre, 0f), new Vector2(length, HudStyle.FineWidth), color);
            if (horizon)
            {
                return rung;
            }

            // End ticks point towards the horizon.
            float tickY = pitch > 0 ? -5f : 5f;
            float inner = LadderHalfGap;
            float outer = LadderHalfGap + length;
            HudDraw.Bar(rung.Root, new Vector2(-inner, tickY), new Vector2(HudStyle.FineWidth, 10f), color);
            HudDraw.Bar(rung.Root, new Vector2(inner, tickY), new Vector2(HudStyle.FineWidth, 10f), color);

            string degrees = Mathf.Abs(pitch).ToString();
            new HudText(rung.Root, new Vector2(-outer - 12f, 0f), 17f, TextAlignmentOptions.MidlineRight, color).Set(degrees);
            new HudText(rung.Root, new Vector2(outer + 12f, 0f), 17f, TextAlignmentOptions.MidlineLeft, color).Set(degrees);
            return rung;
        }

        private static RectTransform BuildReticle(Transform parent)
        {
            RectTransform reticle = HudDraw.Node("Reticle", parent, HudBand.Middle, 960f, 540f);

            // Four arms with a gap in the middle.
            float arm = ArmOuter - ArmInner;
            float middle = (ArmOuter + ArmInner) * 0.5f;
            HudDraw.Bar(reticle, new Vector2(-middle, 0f), new Vector2(arm, HudStyle.FineWidth), HudStyle.Sight);
            HudDraw.Bar(reticle, new Vector2(middle, 0f), new Vector2(arm, HudStyle.FineWidth), HudStyle.Sight);
            HudDraw.Bar(reticle, new Vector2(0f, middle), new Vector2(HudStyle.FineWidth, arm), HudStyle.Sight);
            HudDraw.Bar(reticle, new Vector2(0f, -middle), new Vector2(HudStyle.FineWidth, arm), HudStyle.Sight);

            // Corner brackets of the targeting square.
            for (int corner = 0; corner < 4; corner++)
            {
                float sx = (corner & 1) == 0 ? -1f : 1f;
                float sy = (corner & 2) == 0 ? -1f : 1f;
                HudDraw.Bar(reticle, new Vector2(sx * (BracketHalf - BracketLeg / 2f), sy * BracketHalf), new Vector2(BracketLeg, HudStyle.FineWidth), HudStyle.Sight);
                HudDraw.Bar(reticle, new Vector2(sx * BracketHalf, sy * (BracketHalf - BracketLeg / 2f)), new Vector2(HudStyle.FineWidth, BracketLeg), HudStyle.Sight);
            }

            return reticle;
        }

        private static RectTransform BuildMarker(Transform parent)
        {
            RectTransform marker = HudDraw.Node("FlightPath", parent, HudBand.Middle, 960f, 540f);

            RawImage ring = UiFactory.RawImage("Ring", marker, HudStyle.Sight);
            ring.texture = HudDraw.Ring;
            UiFactory.Place(ring.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22f, 22f));

            HudDraw.Bar(marker, new Vector2(-16f, 0f), new Vector2(14f, HudStyle.FineWidth), HudStyle.Sight);
            HudDraw.Bar(marker, new Vector2(16f, 0f), new Vector2(14f, HudStyle.FineWidth), HudStyle.Sight);
            HudDraw.Bar(marker, new Vector2(0f, 14f), new Vector2(HudStyle.FineWidth, 10f), HudStyle.Sight);
            return marker;
        }
    }
}

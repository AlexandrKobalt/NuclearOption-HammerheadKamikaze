using HarmonyLib;
using HammerheadKamikaze.OperatorView.Ui;
using NuclearOption.PhysicalHUD;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Hud
{
    /// <summary>
    /// Puts the game's target camera window (<c>PhysicalTargetScreen</c>, bottom centre of the 3D HUD by default) on
    /// the right, at mid height, where it covers neither the warhead state nor the alerts. The screen is shifted once,
    /// inside the game's HUD, and everything else about it stays the game's own: it shows and hides it, turns it with
    /// the cockpit and holds its size when zooming. <see cref="Restore"/> puts it back. The empty frame the game draws
    /// at the old place while no target is selected (<c>placeholderLines</c>) is hidden meanwhile.
    /// </summary>
    internal sealed class VanillaTargetScreen
    {
        // Centre of the window relative to the screen centre, in layout units, and the space it needs to the edge.
        private const float OffsetX = 760f;
        private const float HalfWidth = 170f;

        private static readonly AccessTools.FieldRef<PhysicalTargetScreen, MeshRenderer> ScreenRenderer =
            AccessTools.FieldRefAccess<PhysicalTargetScreen, MeshRenderer>("screenRenderer");

        private static readonly AccessTools.FieldRef<PhysicalTargetScreen, MeshRenderer[]> PlaceholderLines =
            AccessTools.FieldRefAccess<PhysicalTargetScreen, MeshRenderer[]>("placeholderLines");

        private readonly Aircraft _aircraft;
        private PhysicalHUDApp _app;
        private MeshRenderer _renderer;
        private MeshRenderer[] _placeholder;
        private Transform _screen;
        private Vector3 _homePosition;
        private bool _moved;

        public VanillaTargetScreen(Aircraft aircraft)
        {
            _aircraft = aircraft;
        }

        /// <summary>Call every frame after the game's HUD scripts.</summary>
        public void Maintain()
        {
            if (_screen == null && !Find())
            {
                return;
            }

            // The game switches these back on whenever the target camera goes off.
            SetPlaceholder(false);

            if (!_moved)
            {
                Move();
            }
        }

        public void Restore()
        {
            if (_screen != null)
            {
                _screen.localPosition = _homePosition;

                // As the game has it: the empty frame shows while the screen itself is off.
                SetPlaceholder(!_renderer.gameObject.activeSelf);
                _screen = null;
                _moved = false;
            }
        }

        private void Move()
        {
            PhysicalHUDRoot root = SceneSingleton<PhysicalHUDRoot>.i;
            if (root == null || root.HUDCenter == null)
            {
                return;
            }

            // The cockpit start-up animation shrinks the HUD panels; a position taken then would be wrong.
            if (root.LoadingScreen != null && root.LoadingScreen.IsPlaying)
            {
                return;
            }

            MeshFilter mesh = _renderer.GetComponent<MeshFilter>();
            Vector3 centre = mesh != null && mesh.sharedMesh != null ? _screen.TransformPoint(mesh.sharedMesh.bounds.center) : _screen.position;

            // The HUD is collimated: a sideways distance in it is a fixed share of the picture at any zoom, with
            // CollimatedHalfHeight covering half the picture height.
            float scale = FeedStyle.PixelsPerUnit();
            float offset = Mathf.Min(OffsetX, Screen.width / scale / 2f - HalfWidth);
            float sideways = root.CollimatedHalfHeight * offset * scale / (Screen.height / 2f);

            Transform hud = root.HUDCenter;
            Vector3 current = Quaternion.Inverse(hud.rotation) * (centre - hud.position);
            Vector3 delta = hud.rotation * new Vector3(sideways - current.x, -current.y, 0f);
            _screen.localPosition = _homePosition + (_screen.parent != null ? _screen.parent.InverseTransformVector(delta) : delta);
            _moved = true;

            Plugin.Log.LogInfo($"Target screen moved: '{_screen.name}' under '{_app.name}' (app root itself: {_screen == _app.transform}), " +
                $"was at x {current.x:0.00}, y {current.y:0.00} of the HUD, now x {sideways:0.00}, y 0.");
        }

        private void SetPlaceholder(bool visible)
        {
            if (_placeholder == null)
            {
                return;
            }

            foreach (MeshRenderer line in _placeholder)
            {
                if (line != null && line.enabled != visible)
                {
                    line.enabled = visible;
                }
            }
        }

        private bool Find()
        {
            PhysicalHUDAppManager manager = SceneSingleton<PhysicalHUDAppManager>.i;
            if (manager == null || manager.Aircraft != _aircraft || manager.Apps == null)
            {
                return false;
            }

            foreach (PhysicalHUDApp app in manager.Apps)
            {
                if (!(app is PhysicalTargetScreen targetScreen))
                {
                    continue;
                }

                _renderer = ScreenRenderer(targetScreen);
                if (_renderer == null)
                {
                    return false;
                }

                _app = app;
                _placeholder = PlaceholderLines(targetScreen);
                _screen = _renderer.transform;
                _homePosition = _screen.localPosition;
                _moved = false;
                return true;
            }

            return false;
        }
    }
}

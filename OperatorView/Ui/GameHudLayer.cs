using System;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace HammerheadKamikaze.OperatorView.Ui
{
    /// <summary>
    /// A full-screen UI layer that lives inside the canvas of the vanilla flight HUD (<c>FlightHud</c>), i.e. exactly
    /// where the HUD it replaces or decorates lives. It therefore draws in the same order as the vanilla HUD (the map,
    /// menus, chat and anything else the game puts above its HUD stay above it) and is shown and hidden by the game
    /// itself (<c>FlightHud.EnableCanvas</c>: map, pause, camera changes). No visibility rules are duplicated here.
    /// <para>
    /// Layout units are the mod's own (<see cref="FeedStyle.ReferenceResolution"/>), independent of the game's canvas
    /// scaler: the layer is scaled relative to the game canvas every frame (<see cref="Refresh"/>).
    /// If the vanilla HUD canvas cannot be found, the layer falls back to a standalone overlay canvas.
    /// </para>
    /// </summary>
    internal sealed class GameHudLayer
    {
        public enum Placement
        {
            /// <summary>Under the vanilla HUD elements: picture effects.</summary>
            Below,
            /// <summary>Over the vanilla HUD elements: HUD content.</summary>
            Above
        }

        // Fallback overlay order: below the intro / "link terminated" overlay (FeedOverlay.SortingOrder).
        private const int FallbackSortingOrder = 4000;

        private static readonly AccessTools.FieldRef<FlightHud, Canvas> FlightHudCanvas =
            AccessTools.FieldRefAccess<FlightHud, Canvas>("canvas");

        private readonly Canvas _canvas;
        private readonly bool _hosted;

        public RectTransform Root { get; }

        /// <summary>Fades the whole layer.</summary>
        public CanvasGroup Group { get; }

        private GameHudLayer(string name, Placement placement)
        {
            GameObject obj = new GameObject(name);
            Root = obj.AddComponent<RectTransform>();

            // Own (nested) canvas: our per-frame changes do not force the game's HUD canvas to rebuild.
            _canvas = obj.AddComponent<Canvas>();
            Group = obj.AddComponent<CanvasGroup>();
            Group.interactable = false;
            Group.blocksRaycasts = false;

            Canvas host = FindVanillaHudCanvas();
            if (host != null)
            {
                _hosted = true;
                Root.SetParent(host.transform, false);
                if (placement == Placement.Below)
                {
                    Root.SetAsFirstSibling();
                }
                else
                {
                    Root.SetAsLastSibling();
                }

                Root.anchorMin = Root.anchorMax = Root.pivot = new Vector2(0.5f, 0.5f);
                Root.anchoredPosition = Vector2.zero;
                Refresh();

                Canvas root = host.rootCanvas;
                Plugin.Log.LogInfo($"Operator view layer '{name}' hosted in the vanilla HUD canvas '{host.name}' (root '{root.name}', {root.renderMode}, order {root.sortingOrder}, scale {root.scaleFactor:0.###}).");
                return;
            }

            Plugin.Log.LogWarning($"Operator view layer '{name}': vanilla HUD canvas not found, drawn as a standalone overlay (it will cover the map and menus).");
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = FallbackSortingOrder + (placement == Placement.Above ? 1 : 0);
            CanvasScaler scaler = obj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = FeedStyle.ReferenceResolution;
            scaler.matchWidthOrHeight = FeedStyle.MatchWidthOrHeight;
        }

        public static GameHudLayer Create(string name, Placement placement)
        {
            return new GameHudLayer(name, placement);
        }

        /// <summary>
        /// Keeps the layer covering the screen in the mod's layout units. A nested canvas ignores its own scaler and
        /// inherits the game's root canvas scale, whose reference resolution may differ; call once per frame.
        /// </summary>
        public void Refresh()
        {
            if (!_hosted || Root == null || _canvas == null || _canvas.rootCanvas == null)
            {
                return;
            }

            Canvas rootCanvas = _canvas.rootCanvas;
            float ownScale = FeedStyle.PixelsPerUnit();
            float hostScale = Mathf.Max(rootCanvas.scaleFactor, 0.0001f);

            // Correct for any scaling between the root canvas and our parent.
            Transform parent = Root.parent;
            float rootLossy = rootCanvas.transform.lossyScale.x;
            float parentRelative = parent != null && rootLossy != 0f ? parent.lossyScale.x / rootLossy : 1f;
            float local = ownScale / hostScale / (parentRelative != 0f ? parentRelative : 1f);

            Root.localScale = new Vector3(local, local, 1f);
            Root.sizeDelta = new Vector2(Screen.width, Screen.height) / ownScale;
        }

        public void Destroy()
        {
            if (Root != null)
            {
                UnityEngine.Object.Destroy(Root.gameObject);
            }
        }

        private static Canvas FindVanillaHudCanvas()
        {
            try
            {
                FlightHud flightHud = SceneSingleton<FlightHud>.i;
                return flightHud != null ? FlightHudCanvas(flightHud) : null;
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning($"Could not read the vanilla HUD canvas: {ex.Message}");
                return null;
            }
        }
    }
}

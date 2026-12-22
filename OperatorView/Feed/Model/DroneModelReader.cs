using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Feed.Model
{
    /// <summary>
    /// Builds a <see cref="DroneModel"/> from the collision meshes of the aircraft's prefab, so the drawing always
    /// shows the drone of the installed game version and the mod ships none of the game's files.
    /// </summary>
    internal static class DroneModelReader
    {
        // The Q-4D has 246; far more than that would neither read as a line drawing nor be quick to draw.
        private const int MaxTriangles = 4000;

        private static readonly Dictionary<string, DroneModel> Cache = new Dictionary<string, DroneModel>();

        private static readonly AccessTools.FieldRef<FoldingWing, AeroPart> Part = AccessTools.FieldRefAccess<FoldingWing, AeroPart>("part");
        private static readonly AccessTools.FieldRef<FoldingWing, Transform> Anchor = AccessTools.FieldRefAccess<FoldingWing, Transform>("anchor");
        private static readonly AccessTools.FieldRef<FoldingWing, float> MinAngle = AccessTools.FieldRefAccess<FoldingWing, float>("minAngle");
        private static readonly AccessTools.FieldRef<FoldingWing, float> MaxAngle = AccessTools.FieldRefAccess<FoldingWing, float>("maxAngle");

        /// <summary>The model of this type of aircraft, null if it cannot be read (the screens then go without).</summary>
        public static DroneModel For(AircraftDefinition definition)
        {
            if (definition == null || definition.unitPrefab == null)
            {
                return null;
            }

            if (!Cache.TryGetValue(definition.jsonKey, out DroneModel model))
            {
                try
                {
                    model = Read(definition.unitPrefab.transform);
                    Plugin.Log.LogInfo(model == null
                        ? $"Station screens: '{definition.jsonKey}' has no usable collision meshes, it is not drawn."
                        : $"Station screens: model of '{definition.jsonKey}' read, {model.VertexCount} vertices, {model.Triangles.Count / 3} triangles, size {model.Max - model.Min}.");
                }
                catch (Exception ex)
                {
                    model = null;
                    Plugin.Log.LogWarning($"Station screens: could not read the model of '{definition.jsonKey}': {ex}");
                }

                Cache[definition.jsonKey] = model;
            }

            return model;
        }

        private static DroneModel Read(Transform root)
        {
            var model = new DroneModel();
            var wings = new List<KeyValuePair<Transform, int>>();
            foreach (FoldingWing wing in root.GetComponentsInChildren<FoldingWing>(true))
            {
                Transform anchor = Anchor(wing);
                if (Part(wing) == null || anchor == null)
                {
                    continue;
                }

                // The game turns the wing about the anchor's z axis, from minAngle (as in the prefab) to maxAngle.
                var hinge = new DroneModel.Hinge
                {
                    Point = root.InverseTransformPoint(anchor.position),
                    Axis = root.InverseTransformDirection(anchor.forward).normalized,
                    Angle = MaxAngle(wing) - MinAngle(wing)
                };
                wings.Add(new KeyValuePair<Transform, int>(Part(wing).transform, model.AddHinge(hinge)));
                Plugin.Log.LogDebug($"Station screens: wing '{Part(wing).name}' turns {hinge.Angle} deg about {hinge.Axis} at {hinge.Point}.");
            }

            foreach (MeshCollider collider in root.GetComponentsInChildren<MeshCollider>(true))
            {
                Mesh mesh = collider.sharedMesh;
                if (mesh == null)
                {
                    continue;
                }

                var reader = new MeshReader(mesh);
                Vector3[] vertices = reader.Vertices();
                for (int i = 0; i < vertices.Length; i++)
                {
                    vertices[i] = root.InverseTransformPoint(collider.transform.TransformPoint(vertices[i]));
                }

                int hinge = -1;
                foreach (KeyValuePair<Transform, int> wing in wings)
                {
                    if (collider.transform.IsChildOf(wing.Key))
                    {
                        hinge = wing.Value;
                    }
                }

                model.AddPart(PartOf(collider.name), vertices, reader.Triangles(), hinge);
                if (model.Triangles.Count / 3 > MaxTriangles)
                {
                    return null;
                }
            }

            if (model.Triangles.Count == 0)
            {
                return null;
            }

            Aircraft aircraft = root.GetComponent<Aircraft>();
            if (aircraft != null && aircraft.cockpitViewPoint != null)
            {
                model.Camera = root.InverseTransformPoint(aircraft.cockpitViewPoint.position);
            }

            model.Complete();
            return model;
        }

        // By the names of the game's parts: nose, tail, wingRoot_L, wing_L, aileron_L, canard_L, vstab_L; the fuselage is the root.
        private static DroneParts PartOf(string name)
        {
            bool Has(string part)
            {
                return name.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0;
            }

            return Has("aileron") || Has("canard") || Has("stab") || Has("rudder") || Has("elevator") ? DroneParts.ControlSurfaces
                : Has("wingRoot") ? DroneParts.WingRoots
                : Has("wing") ? DroneParts.Wings
                : Has("nose") ? DroneParts.Nose
                : Has("tail") ? DroneParts.Tail
                : DroneParts.Fuselage;
        }

    }
}

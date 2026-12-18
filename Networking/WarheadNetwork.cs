using System;
using HammerheadKamikaze.Combat;
using HammerheadKamikaze.Components;
using Mirage;
using Mirage.Serialization;
using NuclearOption.Networking;
using UnityEngine;

namespace HammerheadKamikaze.Networking
{
    /// <summary>Owner client -> server: the pilot switched the warhead to ARMED or back to SAFE.</summary>
    internal struct WarheadArmMessage
    {
        public bool Armed;
    }

    /// <summary>Owner client -> server: the owner's physics simulation saw the armed drone hit something.</summary>
    internal struct WarheadDetonateMessage
    {
        public GlobalPosition Position;
        public Vector3 Normal;
        public bool HitArmor;
        public bool HitTerrain;
    }

    /// <summary>
    /// Multiplayer transport for the warhead. The explosion itself needs no extra sync: the server spawns a real
    /// <see cref="Missile"/> and calls <c>Missile.Detonate</c>, which broadcasts the game's own <c>RpcDetonate</c> to every
    /// client. What the game cannot know is (a) the SAFE/ARMED switch, which lives with the pilot's client, and
    /// (b) impacts of a player-flown drone: its physics is simulated by the owner's client (<c>Unit.LocalSim</c>),
    /// so only that client sees the collision. Both travel to the server as custom Mirage messages.
    /// </summary>
    internal static class WarheadNetwork
    {
        // The owner's report may lag the server's copy of the drone by a few hundred milliseconds of flight
        // (Q-4D tops out around 150 m/s), so the limit is generous; it only blocks reports from the other end of the map.
        private const float MaxReportDistanceMeters = 400f;

        // The client keeps asking until the server destroys the drone; this only stops a burst from one impact.
        private const float DetonationRetrySeconds = 0.5f;

        private static NetworkManagerNuclearOption _hookedManager;
        private static bool _serializersReady;
        private static float _lastDetonationRequestTime = -100f;

        /// <summary>True on a connected client that is not also the host.</summary>
        public static bool IsRemoteClient
        {
            get
            {
                NetworkManagerNuclearOption manager = NetworkManagerNuclearOption.i;
                return manager != null && manager.Client.Active && !manager.Server.Active;
            }
        }

        public static void Hook(NetworkManagerNuclearOption manager)
        {
            if (manager == null || ReferenceEquals(_hookedManager, manager))
            {
                return;
            }

            _hookedManager = manager;
            EnsureSerializers();

            manager.Server.Started.AddListener(() => RegisterServerHandlers(manager));
            manager.Client.Started.AddListener(() => Plugin.Log.LogDebug("Network client started; the warhead only needs server-side handlers."));
            Plugin.Log.LogInfo("Warhead network messages hooked.");
        }

        private static void EnsureSerializers()
        {
            if (_serializersReady)
            {
                return;
            }

            // Mirage normally gets these from its IL weaver; a plugin is not woven, so the writers are written by hand.
            Writer<WarheadArmMessage>.Write = (writer, message) => writer.WriteBoolean(message.Armed);
            Reader<WarheadArmMessage>.Read = reader => new WarheadArmMessage { Armed = reader.ReadBoolean() };

            Writer<WarheadDetonateMessage>.Write = (writer, message) =>
            {
                writer.WriteGlobalPosition(message.Position);
                writer.WriteVector3(message.Normal);
                writer.WriteBoolean(message.HitArmor);
                writer.WriteBoolean(message.HitTerrain);
            };
            Reader<WarheadDetonateMessage>.Read = reader => new WarheadDetonateMessage
            {
                Position = reader.ReadGlobalPosition(),
                Normal = reader.ReadVector3(),
                HitArmor = reader.ReadBoolean(),
                HitTerrain = reader.ReadBoolean(),
            };

            try
            {
                MessagePacker.RegisterMessage<WarheadArmMessage>();
                MessagePacker.RegisterMessage<WarheadDetonateMessage>();
            }
            catch (Exception ex)
            {
                // Registration is idempotent in practice; a failure here would show up as unknown-message errors later.
                Plugin.Log.LogWarning($"MessagePacker.RegisterMessage: {ex.Message}");
            }

            _serializersReady = true;
        }

        private static void RegisterServerHandlers(NetworkManagerNuclearOption manager)
        {
            try
            {
                manager.Server.MessageHandler.RegisterHandler<WarheadArmMessage>(OnArmMessage, false);
                manager.Server.MessageHandler.RegisterHandler<WarheadDetonateMessage>(OnDetonateMessage, false);
                Plugin.Log.LogInfo("Warhead server handlers registered.");
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError($"Failed to register warhead server handlers: {ex}");
            }
        }

        // ---- client side ----

        /// <summary>Tells the server about a SAFE/ARMED switch. Does nothing for the host and in single player.</summary>
        public static void SendArmState(bool armed)
        {
            if (!IsRemoteClient)
            {
                return;
            }

            NetworkManagerNuclearOption.i.Client.Send(new WarheadArmMessage { Armed = armed }, Channel.Reliable);
        }

        /// <summary>
        /// Reports an impact seen by the local simulation to the server, which does the actual detonation.
        /// Returns true when the request was sent.
        /// </summary>
        public static bool RequestDetonation(Vector3 position, Vector3 normal, bool hitArmor, bool hitTerrain)
        {
            if (!IsRemoteClient || Time.unscaledTime - _lastDetonationRequestTime < DetonationRetrySeconds)
            {
                return false;
            }

            _lastDetonationRequestTime = Time.unscaledTime;
            NetworkManagerNuclearOption.i.Client.Send(new WarheadDetonateMessage
            {
                Position = position.ToGlobalPosition(),
                Normal = normal,
                HitArmor = hitArmor,
                HitTerrain = hitTerrain,
            }, Channel.Reliable);
            return true;
        }

        // ---- server side ----

        private static bool TryGetSenderWarhead(INetworkPlayer sender, out KamikazeWarheadWeapon warhead)
        {
            warhead = null;
            if (sender == null || !sender.TryGetPlayer(out Player player) || player == null)
            {
                return false;
            }

            Aircraft aircraft = player.Aircraft;
            return aircraft != null && !aircraft.disabled && KamikazeWarheadWeapon.TryGet(aircraft, out warhead);
        }

        private static void OnArmMessage(INetworkPlayer sender, WarheadArmMessage message)
        {
            if (!TryGetSenderWarhead(sender, out KamikazeWarheadWeapon warhead))
            {
                return;
            }

            warhead.SetArmed(message.Armed);
            Plugin.Log.LogInfo($"Warhead of {warhead.attachedUnit} is now {(warhead.IsArmed ? "ARMED" : "SAFE")} (reported by its pilot).");
        }

        private static void OnDetonateMessage(INetworkPlayer sender, WarheadDetonateMessage message)
        {
            if (!TryGetSenderWarhead(sender, out KamikazeWarheadWeapon warhead) || !warhead.IsArmed || warhead.HasDetonated)
            {
                return;
            }

            UnitPart part = warhead.AttachedPart;
            if (part == null)
            {
                return;
            }

            Vector3 position = message.Position.ToLocalPosition();
            Vector3 normal = message.Normal;
            if (!IsFinite(position) || !IsFinite(normal))
            {
                return;
            }

            if ((part.xform.position - position).sqrMagnitude > MaxReportDistanceMeters * MaxReportDistanceMeters)
            {
                Plugin.Log.LogWarning($"Rejected a detonation report for {warhead.attachedUnit}: too far from the drone.");
                return;
            }

            WarheadDetonator.Detonate(warhead, position, normal, message.HitArmor, message.HitTerrain);
        }

        private static bool IsFinite(Vector3 v)
        {
            return !(float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z)
                || float.IsInfinity(v.x) || float.IsInfinity(v.y) || float.IsInfinity(v.z));
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using TortalPortalLite.Core;
using TortalPortalLite.Core.Data;
using TortalPortalLite.Core.Hooks;
using TortalPortalLite.Subsystems.Foundations;

namespace TortalPortalLite.Subsystems.Topology
{
    /// <summary>
    /// #207 Corpse-Run Gate - on a player's death the server raises a private, ephemeral, ONE-WAY portal
    /// (origin near their bed/the world hub, leading to their tombstone) tagged with a zero-width
    /// per-player prefix so typing the tag is impractical (not impossible - see failure modes). By
    /// design this is a one-way trip, not a round-trip pair: the grave-side end is never wired back to
    /// the origin (see TargetedPhantomPortalFactory.CreateStandaloneOneWay) - both ends are torn down
    /// together when the tombstone despawns or a TTL expires.
    ///
    /// Two promises this engine has to keep, and what each one costs:
    ///
    /// BOTH ENDS ALWAYS APPEAR. Death detection is driven off the tombstone table
    /// (TargetedTombstoneEngine), never off the connected-player list, so a player who died and
    /// disconnected before a gate could be raised still gets one - standing and waiting when they return,
    /// with the notification deferred until they are back. Detection latency is closed from the other
    /// side too: a player whose character ZDO is replaced (respawn) or disappears (logout) opens a short
    /// death watch that scans their last known position directly, which is where a fresh tombstone is, so
    /// a death resolves in a tick or two rather than waiting for the paced background sweep's cursor.
    /// Nothing is ever dropped silently: a raise that cannot complete is retried with backoff and the
    /// death is only marked handled once a gate is genuinely standing. And every maintenance pass checks
    /// BOTH ends and re-mints whichever one is missing at the position it was placed at, so losing an end
    /// to anything at all is self-healing rather than terminal.
    ///
    /// The single biggest reason this feature was unreliable before 1.0.8 is not in this file: vanilla's
    /// own Game.ConnectPortals reconciler tears down any portal link whose partner points at None
    /// (:100474-100481), and a one-way gate's destination points at None BY DESIGN - so vanilla cleared
    /// the origin's connection within 5 s of every raise, and the phantom factory's generic "connection
    /// target gone -> reap" rule then destroyed the bed-side gate a moment later. Both halves are fixed:
    /// the ends are minted engine-owned so the factory leaves them alone, and OnVanillaReconcilePass
    /// re-asserts the one-way link from a ConnectPortals POSTFIX - synchronously, in the same frame, so no
    /// client ever receives the intermediate disconnected state.
    ///
    /// THE PORTALS CANNOT BE DESTROYED. Both ends - not just the grave side - are registered with
    /// TargetedPortalProtection, which owns the ownership lock, the removal veto and the WearNTear no-ops.
    /// Read that file's header for why server ownership alone is a complete answer to damage, including a
    /// troll's AoE: damage is never applied by the attacker, only ever by the ZDO's owner.
    ///
    /// Origin resolution (1.1.0) prefers the real wake point - the respawned character's first position - then
    /// #187 Bed Engine's claimed-bed guess, then the world's Start Temple; with none of them the raise is retried,
    /// never placed at (0,0,0), which is open ocean on most seeds. 1.1.0 also adds the grave ward (vanilla's
    /// Staff_shield granted on arrival), tears gates down when the feature is switched off, caps re-mints at 6
    /// and never gives up on a grave for good (ported from TortalPortal 1.5.x-1.6.5, where it fits a server).
    ///
    /// Placement of both ends goes through TargetedWorldGenValidation.FindPortalPlacement: real
    /// heightmap ground (terraforming included), edge-to-edge clearance from every solid thing's
    /// collider footprint graded down from CorpseRunClearanceMeters but never below MinRoomMeters,
    /// searched outward to CorpseRunSearchRadiusMeters and wider if that is not enough.
    ///
    /// Since 1.1.2 that search is spread over frames (<see cref="Raise"/>): SearchMsPerFrame of every frame until both spots are
    /// known, one gate at a time, and only then are the two ends minted, both in one frame. Nothing is written to the world
    /// while it looks, so whatever comes between simply drops the search: the grave is emptied (no gate), the player dies
    /// again (it starts over for the new grave), the feature is switched off, the server stops. A player who logs off or walks
    /// away changes nothing: the gate opens where they woke. An older gate of the same player stands until the new pair does,
    /// so the search sees the same surroundings as when all of it ran in the frame that took the old gate down.
    /// </summary>
    public static class TargetedCorpseRunEngine
    {
        private sealed class Gate
        {
            public long PlayerId;
            public ZDOID Origin;
            public ZDOID Destination;
            public ZDOID Tombstone;
            public float Age;
            public string Tag = "";
            public Vector3 OriginPos;
            public Quaternion OriginRot;
            public Vector3 GravePos;
            public Quaternion GraveRot;
            public bool OriginIsBed;
            public bool GraveFromInterior;
            public int Remints;
        }

        /// <summary>Where a player's new character first appeared after a death: the real wake point (1.1.0).</summary>
        private struct WakePoint
        {
            public Vector3 Position;
            public float At;
        }

        private struct PendingGate
        {
            public ZDOID Tombstone;
            public float Remaining;
            public int Attempts;
            public float QueuedAt;
            public float WaitedForWake;
        }

        /// <summary>
        /// A gate whose two spots are being looked for (1.1.2). The anchors and settings are read once, when it starts. The entry
        /// in _pendingGates stays until the gate stands, and it is what says this search is still wanted.
        /// </summary>
        private sealed class Raise
        {
            public long PlayerId;
            public ZDOID Tombstone;
            public Vector3 OriginAnchor;
            public bool OriginIsBed;
            public float OriginMinOffset;
            public Vector3 GravePos;
            public float GraveMinOffset;
            public float SearchRadius;
            public float Clearance;
            public float MinRoom;
            public TargetedWorldGenValidation.Search OriginSearch;
            /// <summary>Starts once the origin's spot is known: the two ends must not land in the same clearing.</summary>
            public TargetedWorldGenValidation.Search? GraveSearch;
            public float LastWorkedAt;
            public bool Faulted;
            // What it cost, for the log.
            public int Frames;
            public double TotalMs;
            public double LongestFrameMs;
            public double LongestStepMs;
            public string LongestStep = "";
        }

        private struct DeathWatch
        {
            public Vector3 LastKnownPosition;
            public float Remaining;
            public float NextScanIn;
        }

        private struct TrackedPlayer
        {
            public ZDOID Character;
            public Vector3 Position;
        }

        /// <summary>How long a freshly seen tombstone gets to stop falling/sliding before its position is trusted for placement.</summary>
        private const float SettleSeconds = 3f;
        /// <summary>Wait between attempts when a raise could not complete, and how many attempts before giving up on that death.</summary>
        private const float RetrySeconds = 2f;
        private const int MaxAttempts = 5;
        /// <summary>After giving up on a raise, how long before the same grave is tried again (1.1.0: never "handled for good").</summary>
        private const float GiveUpRetrySeconds = 60f;
        /// <summary>Re-mints allowed per gate. Vanilla's RPC_DestroyZDO has no sender check, so a peer that keeps destroying an
        /// end could otherwise force re-mints for ever; a failed mint counts too (1.1.0, from TortalPortal).</summary>
        private const int MaxRemints = 6;
        /// <summary>How long a fresh death waits for the respawned character to show where the player really wakes (1.1.0).
        /// Vanilla respawns 10 s after death plus loading.</summary>
        private const float WakeWaitSeconds = 60f;
        /// <summary>A wake point this much older than the grave's sighting still counts (the sweep can find a grave late).</summary>
        private const float WakeLeadSeconds = 60f;
        /// <summary>A tombstone younger than this is a fresh death, worth waiting on the wake point for.</summary>
        private const double FreshDeathSeconds = 180.0;
        /// <summary>Vanilla wakes a player at a bed only if the bed stands within 5 m of the saved spawn point; a little slack.</summary>
        private const float WakeBedRadius = 8f;
        /// <summary>Grave ward: a jump of at least this far between two sightings, landing this close to the grave end, is an arrival.</summary>
        private const float WardJumpMeters = 30f;
        private const float WardArrivalRadius = 10f;
        private const float WardRepeatSeconds = 15f;
        /// <summary>A search that was not worked on for this long (the whole mod was switched off meanwhile) looked at a world that has moved on: it starts over.</summary>
        private const float StaleSearchSeconds = 5f;
        /// <summary>While the feature is off, how often leftovers are still reaped.</summary>
        private const float OffReapSeconds = 30f;
        /// <summary>Vanilla's Staff of Protection shield (SE_Shield): absorb = 200 + 5 x skillLevel (+300 per world level),
        /// lasts 60 s x itemLevel. Read from the 1.0.31 bundle. itemLevel 0 would mean it never expires: always send 1+.</summary>
        private static readonly int StaffShieldHash = "Staff_shield".GetStableHashCode();
        private const float ShieldBaseAbsorb = 200f;
        private const float ShieldAbsorbPerSkill = 5f;
        /// <summary>How long a death watch keeps scanning a vanished player's last position, and how often.</summary>
        private const float DeathWatchSeconds = 30f;
        private const float DeathWatchScanSeconds = 0.5f;
        /// <summary>A tombstone drops and slides from the death point but never far; this covers it with room to spare.</summary>
        private const float DeathWatchRadius = 64f;
        /// <summary>Cadence of the "gates are up and holding" heartbeat, so the promise is observable in the log rather than assumed.</summary>
        private const float StatusSeconds = 300f;

        private const string OriginKind = "corpserungate:origin";
        private const string DestinationKind = "corpserungate:dest";

        private static readonly Dictionary<long, Gate> _activeGates = new Dictionary<long, Gate>();
        private static readonly Dictionary<long, PendingGate> _pendingGates = new Dictionary<long, PendingGate>();
        /// <summary>The one gate being placed right now. One at a time, so SearchMsPerFrame holds however many graves are waiting.</summary>
        private static Raise? _raise;
        private static readonly System.Diagnostics.Stopwatch _frameClock = new System.Diagnostics.Stopwatch();
        private static readonly Dictionary<long, ZDOID> _handledTombstone = new Dictionary<long, ZDOID>();
        private static readonly Dictionary<long, DeathWatch> _deathWatches = new Dictionary<long, DeathWatch>();
        private static readonly Dictionary<long, TrackedPlayer> _trackedPlayers = new Dictionary<long, TrackedPlayer>();
        private static readonly HashSet<long> _pendingAnnounce = new HashSet<long>();
        private static readonly List<KeyValuePair<long, ZDOID>> _trackedTombstones = new List<KeyValuePair<long, ZDOID>>();
        private static readonly HashSet<long> _seenThisTick = new HashSet<long>();
        private static readonly Dictionary<long, WakePoint> _wakePoints = new Dictionary<long, WakePoint>();
        private static readonly Dictionary<long, KeyValuePair<ZDOID, float>> _retryAfter = new Dictionary<long, KeyValuePair<ZDOID, float>>();
        private static readonly Dictionary<long, float> _wardGrantedAt = new Dictionary<long, float>();
        private static readonly Dictionary<long, float> _announceAfter = new Dictionary<long, float>();
        private static bool _wasOff;
        private static float _offReapTimer = OffReapSeconds;   // first pass at once
        private static float _timer;
        private static float _statusTimer;
        private static bool _hookRegistered;

        public static void Initialize()
        {
            if (_hookRegistered)
            {
                return;
            }
            _hookRegistered = true;
            // Priority -1000: the same "correct vanilla's pass in the same frame it ran" slot
            // RoutingPairingAuthorityEngine uses. A postfix, never a prefix veto - see the hook's header.
            ConnectPortalsHook.RegisterPostfix(-1000, OnVanillaReconcilePass);
        }

        /// <summary>The server is stopping: a search in the middle is dropped. Nothing of it is in the world, and after the restart the grave gets its gate.</summary>
        public static void Shutdown()
        {
            _raise = null;
        }

        public static void OnUpdate(float dt)
        {
            if (ZDOMan.instance == null)
            {
                _raise = null;
                return;
            }
            if (TargetedConfig.CorpseRunEnabled?.Value == false)
            {
                RunWhileOff(dt);
                return;
            }
            _wasOff = false;

            TrackPlayers();
            RunDeathWatches(dt);
            DetectNewDeaths();
            RaiseSettledGates(dt);

            _timer += dt;
            float interval = TargetedConfig.MaintenanceIntervalSeconds?.Value ?? 2f;
            if (_timer < interval)
            {
                return;
            }
            float elapsed = _timer;
            _timer = 0f;
            MaintainGates(elapsed);
            Heartbeat(elapsed);
        }

        // ------------------------------------------------------------------------------ death detection

        /// <summary>
        /// Keeps each connected player's character ZDO and position current, and opens a death watch the
        /// moment a tracked player's character is replaced or disappears. Respawning mints a brand-new
        /// Player ZDO (a new ZDOID arrives via RPC_CharacterID), so "the character behind this playerID
        /// changed" is a death; "it vanished" is a death or a logout, and both are worth scanning - the
        /// logout case simply finds no new tombstone.
        /// </summary>
        private static void TrackPlayers()
        {
            List<ConnectedCharacter> connected = ConnectedCharacters.All();
            HashSet<long> seen = _seenThisTick;
            seen.Clear();

            foreach (ConnectedCharacter cc in connected)
            {
                long playerId = cc.PlayerId;
                if (playerId == 0L)
                {
                    continue;
                }
                seen.Add(playerId);
                ZDOID character = cc.Zdo.m_uid;
                Vector3 now = cc.Position;
                if (_trackedPlayers.TryGetValue(playerId, out TrackedPlayer previous))
                {
                    if (previous.Character != character)
                    {
                        OpenDeathWatch(playerId, previous.Position);
                        // The new character's first position is where the game really woke them: their bed, or the
                        // temple when vanilla found no bed within 5 m of the saved spawn point (1.1.0).
                        if (now != Vector3.zero)
                        {
                            _wakePoints[playerId] = new WakePoint { Position = now, At = Time.time };
                        }
                    }
                    else if (_activeGates.TryGetValue(playerId, out Gate g) && (now - previous.Position).sqrMagnitude > WardJumpMeters * WardJumpMeters
                             && (now - g.GravePos).sqrMagnitude < WardArrivalRadius * WardArrivalRadius)
                    {
                        // A jump that lands at the grave end: they came through the corpse gate.
                        GrantWard(cc, playerId);
                    }
                }
                _trackedPlayers[playerId] = new TrackedPlayer { Character = character, Position = now };

                // Told once they are up: never to the dying body (its ZDO is destroyed at respawn), and a gate raised
                // while they were away waits for them to come back.
                if (_pendingAnnounce.Contains(playerId) && _activeGates.TryGetValue(playerId, out Gate waiting)
                    && !cc.Zdo.GetBool(ZDOVars.s_dead) && (!_announceAfter.TryGetValue(playerId, out float after) || Time.time >= after))
                {
                    _pendingAnnounce.Remove(playerId);
                    _announceAfter.Remove(playerId);
                    Announce(cc, waiting);
                }
            }

            if (_trackedPlayers.Count == seen.Count)
            {
                return;
            }
            List<long> gone = null;
            foreach (KeyValuePair<long, TrackedPlayer> kvp in _trackedPlayers)
            {
                if (!seen.Contains(kvp.Key))
                {
                    (gone ??= new List<long>()).Add(kvp.Key);
                }
            }
            if (gone == null)
            {
                return;
            }
            foreach (long playerId in gone)
            {
                OpenDeathWatch(playerId, _trackedPlayers[playerId].Position);
                _trackedPlayers.Remove(playerId);
            }
        }

        private static void OpenDeathWatch(long playerId, Vector3 lastKnownPosition)
        {
            _deathWatches[playerId] = new DeathWatch
            {
                LastKnownPosition = lastKnownPosition,
                Remaining = DeathWatchSeconds,
                NextScanIn = 0f,
            };
        }

        /// <summary>
        /// Scans a vanished player's last known position for a tombstone, repeatedly and briefly. This is
        /// purely a latency shortcut - the background sweep would find the same tombstone eventually, just
        /// tens of seconds later on a built-up map.
        /// </summary>
        private static void RunDeathWatches(float dt)
        {
            if (_deathWatches.Count == 0)
            {
                return;
            }
            List<long> expired = null;
            var keys = new List<long>(_deathWatches.Keys);
            foreach (long playerId in keys)
            {
                DeathWatch watch = _deathWatches[playerId];
                watch.Remaining -= dt;
                watch.NextScanIn -= dt;
                if (watch.NextScanIn <= 0f)
                {
                    watch.NextScanIn = DeathWatchScanSeconds;
                    TargetedTombstoneEngine.ObserveNear(watch.LastKnownPosition, DeathWatchRadius);
                }
                if (watch.Remaining <= 0f)
                {
                    (expired ??= new List<long>()).Add(playerId);
                }
                _deathWatches[playerId] = watch;
            }
            if (expired != null)
            {
                foreach (long playerId in expired)
                {
                    _deathWatches.Remove(playerId);
                }
            }
        }

        /// <summary>
        /// Queues a gate for every tracked tombstone this engine has not already raised one for - online
        /// or not. A tombstone standing at boot counts as a new death: its grave was never recovered, so a
        /// gate to it is exactly as useful as one raised the moment it appeared.
        /// </summary>
        private static void DetectNewDeaths()
        {
            TargetedTombstoneEngine.Tracked(_trackedTombstones);
            for (int i = 0; i < _trackedTombstones.Count; i++)
            {
                long playerId = _trackedTombstones[i].Key;
                ZDOID tombId = _trackedTombstones[i].Value;
                if (playerId == 0L || tombId == ZDOID.None)
                {
                    continue;
                }
                if (_handledTombstone.TryGetValue(playerId, out ZDOID handled) && handled == tombId)
                {
                    continue;
                }
                if (_pendingGates.TryGetValue(playerId, out PendingGate queued) && queued.Tombstone == tombId)
                {
                    continue;
                }
                if (_retryAfter.TryGetValue(playerId, out KeyValuePair<ZDOID, float> later) && later.Key == tombId && Time.time < later.Value)
                {
                    continue;
                }
                if (IsTooOld(tombId))
                {
                    // Recorded as handled so an age-barred grave is not re-examined every tick.
                    _handledTombstone[playerId] = tombId;
                    continue;
                }
                _pendingGates[playerId] = new PendingGate { Tombstone = tombId, Remaining = SettleSeconds, Attempts = 0, QueuedAt = Time.time };
            }
        }

        private static bool IsTooOld(ZDOID tombId)
        {
            float maxMinutes = TargetedConfig.CorpseRunMaxGraveAgeMinutes?.Value ?? 0f;
            if (maxMinutes <= 0f)
            {
                return false;
            }
            ZDO tomb = ZDOMan.instance.GetZDO(tombId);
            System.TimeSpan age = TargetedTombstoneEngine.AgeOf(tomb);
            // An unreadable timestamp is "unknown", never "ancient" - barring a gate on a missing field
            // would silently drop real deaths.
            return age != System.TimeSpan.MaxValue && age.TotalMinutes > maxMinutes;
        }

        private static void RaiseSettledGates(float dt)
        {
            if (_pendingGates.Count == 0)
            {
                _raise = null;
                return;
            }
            var keys = new List<long>(_pendingGates.Keys);
            foreach (long playerId in keys)
            {
                PendingGate pending = _pendingGates[playerId];
                pending.Remaining -= dt;
                _pendingGates[playerId] = pending;
            }
            _frameClock.Restart();
            if (_raise != null && !StillWanted(_raise))
            {
                _raise = null;
            }
            if (_raise == null)
            {
                StartNextRaise(keys);
            }
            if (_raise == null || !WorkOn(_raise))
            {
                return;
            }
            Raise ready = _raise;
            _raise = null;
            if (FinishRaise(ready))
            {
                _pendingGates.Remove(ready.PlayerId);
                _handledTombstone[ready.PlayerId] = ready.Tombstone;
            }
            else
            {
                RetryLater(ready.PlayerId);
            }
        }

        /// <summary>Is this search still for the grave it started for? If the grave is gone there is nothing left to gate to, and that is not a failure.</summary>
        private static bool StillWanted(Raise raise)
        {
            bool sameGrave = _pendingGates.TryGetValue(raise.PlayerId, out PendingGate pending) && pending.Tombstone == raise.Tombstone;
            ZDO tomb = ZDOMan.instance.GetZDO(raise.Tombstone);
            if (tomb == null || !tomb.IsValid())
            {
                if (sameGrave)
                {
                    _pendingGates.Remove(raise.PlayerId);
                    _handledTombstone[raise.PlayerId] = raise.Tombstone;
                }
                PortalDebug.LogAlways($"[CorpseRun] player {raise.PlayerId}'s grave was emptied while their gate was being placed - no gate needed.");
                return false;
            }
            if (!sameGrave)
            {
                PortalDebug.LogAlways($"[CorpseRun] player {raise.PlayerId} has a newer grave than the one their gate was being placed for - starting over for the new one.");
                return false;
            }
            return Time.time - raise.LastWorkedAt < StaleSearchSeconds;
        }

        /// <summary>
        /// Picks the next settled grave: players who are here, or were a moment ago (the death screen has no character), go first,
        /// so that a death never waits behind the old graves a server finds after a restart. Otherwise in the order they stand.
        /// </summary>
        private static void StartNextRaise(List<long> keys)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                foreach (long playerId in keys)
                {
                    if (!_pendingGates.TryGetValue(playerId, out PendingGate pending) || pending.Remaining > 0f
                        || (_deathWatches.ContainsKey(playerId) || FindConnected(playerId).HasValue) != (pass == 0))
                    {
                        continue;
                    }
                    if (ShouldWaitForWake(playerId, pending))
                    {
                        pending.WaitedForWake += 1f - pending.Remaining;   // Remaining is <= 0 here: the time actually waited
                        pending.Remaining = 1f;
                        _pendingGates[playerId] = pending;
                        continue;
                    }
                    _raise = StartRaise(playerId, pending.Tombstone, pending.QueuedAt, out bool retry);
                    if (_raise != null)
                    {
                        return;
                    }
                    if (retry)
                    {
                        RetryLater(playerId);
                        continue;
                    }
                    // The grave itself is gone - nothing left to gate to, and not a failure.
                    _pendingGates.Remove(playerId);
                    _handledTombstone[playerId] = pending.Tombstone;
                }
            }
        }

        private static void RetryLater(long playerId)
        {
            PendingGate pending = _pendingGates[playerId];
            pending.Attempts++;
            if (pending.Attempts >= MaxAttempts)
            {
                // Not "handled": the grave is tried again after a pause, so a transient fault never costs the gate for good.
                _pendingGates.Remove(playerId);
                _retryAfter[playerId] = new KeyValuePair<ZDOID, float>(pending.Tombstone, Time.time + GiveUpRetrySeconds);
                PortalDebug.LogError($"[CorpseRun] could not raise a gate for player {playerId} after {pending.Attempts} attempts - their grave at {DescribePosition(pending.Tombstone)} has no gate yet; trying again in {GiveUpRetrySeconds:0} s. The portal prefab registry or an unknown respawn point is the usual cause.");
                return;
            }
            pending.Remaining = RetrySeconds * pending.Attempts;   // 2, 4, 6, 8 s
            _pendingGates[playerId] = pending;
        }

        // ------------------------------------------------------------------------------------- raising

        /// <summary>
        /// Begins a raise: everything that must be known before the search. Returns null with retry=true when something transient
        /// got in the way (the portal prefab not resolved yet, no idea where the player wakes), null with retry=false when
        /// the grave itself is gone and there is nothing left to build a gate to.
        /// </summary>
        private static Raise? StartRaise(long playerId, ZDOID tombId, float queuedAt, out bool retry)
        {
            retry = true;
            ZDO tomb = ZDOMan.instance.GetZDO(tombId);
            if (tomb == null || !tomb.IsValid())
            {
                retry = false;
                return null;
            }

            if (PortalRegistry.PrefabHashes.Count == 0)
            {
                // Nothing can be minted yet (pre-world-ready, or a build whose Game.PortalPrefabHash is
                // empty) - found out here rather than after paying for two full placement scans, since
                // this is the one failure the retry loop actually waits on.
                return null;
            }

            if (!ResolveOrigin(playerId, queuedAt, out Vector3 originAnchor, out bool originIsBed))
            {
                // No wake point, no bed, no temple yet: retried, never placed at (0,0,0) (open ocean on most seeds).
                return null;
            }

            var raise = new Raise
            {
                PlayerId = playerId,
                Tombstone = tombId,
                OriginAnchor = originAnchor,
                OriginIsBed = originIsBed,
                OriginMinOffset = TargetedConfig.BedOffsetMeters?.Value ?? 3f,
                GravePos = tomb.GetPosition(),
                GraveMinOffset = TargetedConfig.CorpseRunOffsetMeters?.Value ?? 2f,
                SearchRadius = TargetedConfig.CorpseRunSearchRadiusMeters?.Value ?? 40f,
                Clearance = TargetedConfig.CorpseRunClearanceMeters?.Value ?? 10f,
                MinRoom = TargetedConfig.CorpseRunMinRoomMeters?.Value ?? TargetedWorldGenValidation.DefaultMinRoom,
                LastWorkedAt = Time.time,
            };
            raise.OriginSearch = new TargetedWorldGenValidation.Search(
                raise.OriginAnchor, raise.OriginMinOffset, raise.SearchRadius, raise.Clearance, ignoreZdo: default, avoid: null, minRoom: raise.MinRoom);
            return raise;
        }

        /// <summary>
        /// Works on the two searches until this frame's share is used up. True when both spots are known, or a search failed and the
        /// gate must do with fixed offsets.
        /// </summary>
        private static bool WorkOn(Raise raise)
        {
            double budget = TargetedConfig.CorpseRunSearchMsPerFrame?.Value ?? 2f;
            raise.Frames++;
            raise.LastWorkedAt = Time.time;
            double from = _frameClock.Elapsed.TotalMilliseconds;
            double now = from;
            bool ready = false;
            try
            {
                while (!ready && now < budget)
                {
                    TargetedWorldGenValidation.Search search = raise.GraveSearch ?? raise.OriginSearch;
                    if (!search.Step())
                    {
                        if (raise.GraveSearch != null)
                        {
                            ready = true;
                        }
                        else
                        {
                            // The origin's spot is spoken for before it exists as a ZDO - a death beside one's own
                            // bed must not land both ends of the gate in the same clearing.
                            raise.GraveSearch = new TargetedWorldGenValidation.Search(
                                raise.GravePos, raise.GraveMinOffset, raise.SearchRadius, raise.Clearance, ignoreZdo: raise.Tombstone,
                                avoid: new[] { raise.OriginSearch.Result.Position }, minRoom: raise.MinRoom);
                        }
                    }
                    double after = _frameClock.Elapsed.TotalMilliseconds;
                    if (after - now > raise.LongestStepMs)
                    {
                        raise.LongestStepMs = after - now;
                        raise.LongestStep = search.Phase;
                    }
                    now = after;
                }
            }
            catch (System.Exception ex)
            {
                // A gate in a poor spot still beats no gate: never let a scan fault eat the death event.
                PortalDebug.LogError($"[CorpseRun] placement scan faulted for player {raise.PlayerId}, falling back to fixed offsets: {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}");
                raise.Faulted = true;
                ready = true;
            }
            raise.TotalMs += now - from;
            raise.LongestFrameMs = System.Math.Max(raise.LongestFrameMs, now);
            return ready;
        }

        /// <summary>
        /// Both spots are known: takes down the player's previous gate and mints both ends, all in this one frame. False when an end
        /// could not be minted; the whole raise is then tried again.
        /// </summary>
        private static bool FinishRaise(Raise raise)
        {
            long playerId = raise.PlayerId;
            TargetedWorldGenValidation.Placement origin = raise.Faulted ? TargetedWorldGenValidation.FixedOffset(raise.OriginAnchor, raise.OriginMinOffset) : raise.OriginSearch.Result;
            TargetedWorldGenValidation.Placement grave = raise.Faulted ? TargetedWorldGenValidation.FixedOffset(raise.GravePos, raise.GraveMinOffset) : raise.GraveSearch!.Result;

            // #207's own rule: cap at one active gate per player - tear down any previous gate first.
            if (_activeGates.TryGetValue(playerId, out Gate old))
            {
                TearDown(old);
                _activeGates.Remove(playerId);
            }

            LogPlacement(playerId, "origin", raise.OriginAnchor, origin);
            LogPlacement(playerId, "grave", raise.GravePos, grave);
            PortalDebug.LogAlways($"[CorpseRun] looking for both spots took {raise.TotalMs:0.0} ms over {raise.Frames} frame(s), at most {raise.LongestFrameMs:0.0} ms in one (longest step {raise.LongestStepMs:0.00} ms: {raise.LongestStep}).");

            // Zero-width prefix keeps players from casually typing it (no length cap on a server write -
            // #178's own citation); uid makes it unique per player so an unrelated third portal can never
            // share the tag by coincidence.
            string tag = $"​cr:{playerId}";

            // One-way trip by design: the origin (bed-side) leads to the grave, but the grave-side end
            // is not wired back - no automatic return leg. BOTH ends are minted indestructible.
            (ZDO originZdo, ZDO destinationZdo) = TargetedPhantomPortalFactory.CreateStandaloneOneWay(
                origin.Position, origin.Rotation, OriginKind,
                grave.Position, grave.Rotation, DestinationKind,
                tag,
                indestructible: true);

            if (originZdo == null || destinationZdo == null)
            {
                PortalDebug.LogError($"[CorpseRun] gate for player {playerId} could not be minted (portal prefab unresolved?) - will retry.");
                return false;
            }

            var gate = new Gate
            {
                PlayerId = playerId,
                Origin = originZdo.m_uid,
                Destination = destinationZdo.m_uid,
                Tombstone = raise.Tombstone,
                Age = 0f,
                Tag = tag,
                OriginPos = origin.Position,
                OriginRot = origin.Rotation,
                GravePos = grave.Position,
                GraveRot = grave.Rotation,
                OriginIsBed = raise.OriginIsBed,
                GraveFromInterior = grave.ReanchoredFromInterior,
            };
            TargetedPortalProtection.Protect(gate.Origin);
            TargetedPortalProtection.Protect(gate.Destination);
            _activeGates[playerId] = gate;

            // Told from TrackPlayers once the player is up (not the dying body); an offline player is told on return.
            _pendingAnnounce.Add(playerId);
            _announceAfter[playerId] = Time.time + 2f;
            if (!FindConnected(playerId).HasValue)
            {
                PortalDebug.LogAlways($"[CorpseRun] gate raised for offline player {playerId} - it stands at their {(raise.OriginIsBed ? "bed" : "spawn")} until they return.");
            }
            return true;
        }

        private static void Announce(ConnectedCharacter who, Gate gate)
        {
            string where = gate.OriginIsBed ? "near your bed" : "where you woke";
            string note = gate.GraveFromInterior ? " It comes out at the dungeon entrance." : "";
            int ward = TargetedConfig.CorpseRunArrivalWardMinutes?.Value ?? 0;
            string shield = ward > 0 ? $" Step into the arch: a shield guards you at your grave for {ward} min." : " Step into the arch to reach your grave.";
            PlayerNotify.Toast(who, $"A corpse gate has opened {where}.{note}{shield}");
            TargetedMapPingEngine.PushSavedPin(who, "Corpse gate", gate.OriginPos);
        }

        private static void LogPlacement(long playerId, string end, Vector3 anchor, TargetedWorldGenValidation.Placement placement)
        {
            string line = $"[CorpseRun] {end} gate for player {playerId} near {anchor.x:F1},{anchor.y:F1},{anchor.z:F1}: {placement.Describe()}";
            if (placement.IsGood)
            {
                PortalDebug.LogAlways(line);
            }
            else
            {
                PortalDebug.LogWarning(line + " - nowhere within the widened search radius had even MinRoomMeters of room; consider raising SearchRadiusMeters or lowering MinRoomMeters in section 41");
            }
        }

        /// <summary>
        /// Where the bed-side end belongs (1.1.0). First choice: where the game really woke the player - their new character's
        /// first position after the death. Through 1.0.x this was "the most recently first-seen bed this player owns", and
        /// vanilla never clears a bed's owner, so a player with several claimed beds got whichever the sweep saw last.
        /// Without a wake point (an offline player, a grave found after a restart): that bed guess, then the Start Temple.
        /// With none of them: false, and the raise is retried - never (0,0,0), which is open ocean on most seeds.
        /// </summary>
        private static bool ResolveOrigin(long playerId, float queuedAt, out Vector3 anchor, out bool isBed)
        {
            isBed = false;
            anchor = Vector3.zero;
            if (_wakePoints.TryGetValue(playerId, out WakePoint wake) && wake.At >= queuedAt - WakeLeadSeconds)
            {
                anchor = wake.Position;
                isBed = OwnsBedNear(playerId, wake.Position);
                return true;
            }
            if (TargetedBedEngine.TryGetMostRecentBed(playerId, out ZDOID bedId))
            {
                ZDO bed = ZDOMan.instance.GetZDO(bedId);
                if (bed != null && bed.IsValid() && bed.GetLong(ZDOVars.s_owner, 0L) == playerId)
                {
                    isBed = true;
                    anchor = bed.GetPosition();
                    return true;
                }
            }
            if (TargetedLocationRegistry.TryGetStartTemple(out Vector3 templePos))
            {
                anchor = templePos;
                return true;
            }
            PortalDebug.LogWarning($"[CorpseRun] player {playerId}: no wake point, no claimed bed and no Start Temple yet - not placing the bed-side gate blind; retrying.");
            return false;
        }

        private static bool OwnsBedNear(long playerId, Vector3 pos)
        {
            foreach (ZDO zdo in ZdoSpatialQuery.FindNear(pos, WakeBedRadius))
            {
                if (zdo != null && zdo.IsValid() && System.Linq.Enumerable.Contains(TargetedPrefabDiscovery.BedHashes, zdo.GetPrefab())
                    && zdo.GetLong(ZDOVars.s_owner, 0L) == playerId)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>A fresh death with the player online waits (up to WakeWaitSeconds) for their respawn to show the wake point.</summary>
        private static bool ShouldWaitForWake(long playerId, PendingGate pending)
        {
            if (pending.WaitedForWake >= WakeWaitSeconds)
            {
                return false;
            }
            if (_wakePoints.TryGetValue(playerId, out WakePoint wake) && wake.At >= pending.QueuedAt - WakeLeadSeconds)
            {
                return false;
            }
            if (!FindConnected(playerId).HasValue)
            {
                return false;
            }
            System.TimeSpan age = TargetedTombstoneEngine.AgeOf(ZDOMan.instance.GetZDO(pending.Tombstone));
            return age != System.TimeSpan.MaxValue && age.TotalSeconds < FreshDeathSeconds;
        }

        // -------------------------------------------------------------------------------- grave ward

        /// <summary>
        /// The grave ward (1.1.0). TortalPortal's ward runs inside each player's game; Lite has no client mod, so it grants
        /// vanilla's own Staff of Protection shield through SEMan's routed RPC_AddStatusEffect (the server-side grant
        /// Wonderland proved live). The shield zeroes every hit that goes through Character.RPC_Damage (blows, arrows,
        /// falls, drowning) until its absorb is spent; burning and poison already ticking apply damage directly and are
        /// not stopped. It lasts 60 s per item level and cannot be removed early: there is no remove RPC.
        /// </summary>
        private static void GrantWard(ConnectedCharacter cc, long playerId)
        {
            int minutes = TargetedConfig.CorpseRunArrivalWardMinutes?.Value ?? 0;
            if (minutes <= 0 || ZRoutedRpc.instance == null || cc.Peer == null)
            {
                return;
            }
            if (_wardGrantedAt.TryGetValue(playerId, out float last) && Time.time - last < WardRepeatSeconds)
            {
                return;
            }
            _wardGrantedAt[playerId] = Time.time;
            float absorb = TargetedConfig.CorpseRunArrivalWardAbsorb?.Value ?? 10000f;
            float skill = Mathf.Max(0f, (absorb - ShieldBaseAbsorb) / ShieldAbsorbPerSkill);
            ZRoutedRpc.instance.InvokeRoutedRPC(cc.Peer.m_uid, cc.Zdo.m_uid, "RPC_AddStatusEffect",
                StaffShieldHash, true, Mathf.Clamp(minutes, 1, 5), skill, -1);
            PlayerNotify.Toast(cc, $"Grave ward: a shield holds for {minutes} min. Gear up.", center: true);
            PortalDebug.LogAlways($"[CorpseRun] grave ward for player {playerId}: Staff_shield, {minutes} min, absorbs {absorb:0}.");
        }

        // ------------------------------------------------------------------------------- switched off

        /// <summary>
        /// Off means off (1.1.0): every standing gate is torn down when the feature is switched off, and leftovers from
        /// earlier runs are still reaped. Through 1.0.x the engine simply returned, so gates stayed up for good, the
        /// reconciler kept re-linking them and after a restart they were permanent dead frames.
        /// </summary>
        private static void RunWhileOff(float dt)
        {
            if (!_wasOff)
            {
                _wasOff = true;
                if (_activeGates.Count > 0 || _pendingGates.Count > 0)
                {
                    PortalDebug.LogAlways($"[CorpseRun] switched off: tearing down {_activeGates.Count} gate(s) and dropping {_pendingGates.Count} pending.");
                }
                foreach (Gate gate in _activeGates.Values)
                {
                    TearDown(gate);
                }
                _activeGates.Clear();
                _pendingGates.Clear();
                _raise = null;
                _pendingAnnounce.Clear();
                _announceAfter.Clear();
                _handledTombstone.Clear();   // switched back on, a grave still standing gets its gate again
                _retryAfter.Clear();
            }
            _offReapTimer += dt;
            if (_offReapTimer >= OffReapSeconds)
            {
                _offReapTimer = 0f;
                ReapUnknownGates();
            }
        }

        // --------------------------------------------------------------------------------- maintenance

        private static void MaintainGates(float dt)
        {
            ReapUnknownGates();
            if (_activeGates.Count == 0)
            {
                return;
            }
            float ttlSeconds = (TargetedConfig.CorpseRunGateTtlMinutes?.Value ?? 0f) * 60f;

            List<long> toRemove = null;
            var keys = new List<long>(_activeGates.Keys);
            foreach (long playerId in keys)
            {
                Gate gate = _activeGates[playerId];
                gate.Age += dt;

                ZDO tomb = ZDOMan.instance.GetZDO(gate.Tombstone);
                bool tombGone = tomb == null || !tomb.IsValid();
                bool expired = ttlSeconds > 0f && gate.Age >= ttlSeconds;

                if (tombGone || expired)
                {
                    TearDown(gate);
                    (toRemove ??= new List<long>()).Add(playerId);
                    if (tombGone)
                    {
                        NotifyIfConnected(playerId, "Your grave has been recovered - the corpse gate has closed.");
                    }
                    else
                    {
                        NotifyIfConnected(playerId, "Your corpse gate has expired.");
                    }
                    continue;
                }

                if (!EnsureBothEnds(gate))
                {
                    TearDown(gate);
                    (toRemove ??= new List<long>()).Add(playerId);
                    _handledTombstone[playerId] = gate.Tombstone;
                    PortalDebug.LogError($"[CorpseRun] player {playerId}'s gate lost an end {gate.Remints} times - something keeps destroying it; closed (re-mint cap {MaxRemints}).");
                    NotifyIfConnected(playerId, "Your corpse gate could not be kept standing and has closed.");
                }
            }

            if (toRemove != null)
            {
                foreach (long id in toRemove)
                {
                    _activeGates.Remove(id);
                    _pendingAnnounce.Remove(id);
                }
            }
        }

        /// <summary>
        /// The "always on both ends" guarantee, enforced rather than assumed: whichever end is missing is
        /// re-minted at the position it was placed at, the one-way link is re-established, and both ends'
        /// health and server ownership are re-asserted. Under the protection layers nothing here should
        /// ever have to act - Remints and TargetedPortalProtection's counters are how we find out
        /// otherwise instead of guessing.
        /// </summary>
        private static bool EnsureBothEnds(Gate gate)
        {
            ZDO origin = ZDOMan.instance.GetZDO(gate.Origin);
            ZDO destination = ZDOMan.instance.GetZDO(gate.Destination);
            bool originGone = origin == null || !origin.IsValid();
            bool destinationGone = destination == null || !destination.IsValid();
            if ((originGone || destinationGone) && gate.Remints >= MaxRemints)
            {
                return false;
            }

            if (originGone)
            {
                TargetedPortalProtection.Release(gate.Origin);
                origin = TargetedPhantomPortalFactory.MintEngineOwned(gate.OriginPos, gate.OriginRot, gate.Tag, OriginKind, indestructible: true);
                gate.Remints++;   // a failed mint counts too, or a broken prefab retries every 2 s for ever
                if (origin != null)
                {
                    gate.Origin = origin.m_uid;
                    TargetedPortalProtection.Protect(gate.Origin);
                    PortalDebug.LogWarning($"[CorpseRun] the origin end of player {gate.PlayerId}'s gate had gone missing - re-minted at {gate.OriginPos.x:F0},{gate.OriginPos.y:F0},{gate.OriginPos.z:F0} (re-mints for this gate: {gate.Remints}).");
                }
            }
            if (destinationGone)
            {
                TargetedPortalProtection.Release(gate.Destination);
                destination = TargetedPhantomPortalFactory.MintEngineOwned(gate.GravePos, gate.GraveRot, gate.Tag, DestinationKind, indestructible: true);
                gate.Remints++;
                if (destination != null)
                {
                    gate.Destination = destination.m_uid;
                    TargetedPortalProtection.Protect(gate.Destination);
                    PortalDebug.LogWarning($"[CorpseRun] the grave end of player {gate.PlayerId}'s gate had gone missing - re-minted at {gate.GravePos.x:F0},{gate.GravePos.y:F0},{gate.GravePos.z:F0} (re-mints for this gate: {gate.Remints}).");
                }
            }

            if (origin == null || destination == null)
            {
                return true;   // the next pass tries again, inside the cap
            }
            if (originGone || destinationGone || origin.GetConnectionZDOID(ZDOExtraData.ConnectionType.Portal) != destination.m_uid)
            {
                TargetedPhantomPortalFactory.LinkOneWay(origin, destination);
            }
            TargetedPortalProtection.Reassert(origin);
            TargetedPortalProtection.Reassert(destination);
            return true;
        }

        /// <summary>
        /// Vanilla's Game.ConnectPortals clears the origin's connection on every pass, because a one-way
        /// gate's destination points at None and that is exactly the shape its phase-1 reconciler treats
        /// as a broken link (:100474-100481). Restoring it from the POSTFIX of that same call puts it back
        /// synchronously, before ZDOMan's own send pass runs, so the intermediate state is never observed
        /// by any client.
        /// </summary>
        private static void OnVanillaReconcilePass()
        {
            if (_activeGates.Count == 0 || ZDOMan.instance == null)
            {
                return;
            }
            foreach (Gate gate in _activeGates.Values)
            {
                ZDO origin = ZDOMan.instance.GetZDO(gate.Origin);
                ZDO destination = ZDOMan.instance.GetZDO(gate.Destination);
                if (origin == null || !origin.IsValid() || destination == null || !destination.IsValid())
                {
                    // The next maintenance pass re-mints; nothing useful to link this frame.
                    continue;
                }
                if (origin.GetConnectionZDOID(ZDOExtraData.ConnectionType.Portal) != destination.m_uid)
                {
                    TargetedPhantomPortalFactory.LinkOneWay(origin, destination);
                }
            }
        }

        /// <summary>
        /// Any corpse-run portal (by Kind) that no active gate accounts for is a leftover - from a
        /// previous server run (gate bookkeeping lives only in memory, the ZDOs are persistent) or a
        /// mint that failed halfway - and is destroyed. A tombstone still standing after a restart
        /// gets a fresh gate through DetectNewDeaths' own rule, so nothing is lost.
        /// </summary>
        private static void ReapUnknownGates()
        {
            if (ZDOMan.instance == null)
            {
                return;
            }
            HashSet<ZDOID> known = null;
            foreach (PortalRecord rec in PortalCensus.Latest)
            {
                ZDO zdo = ZDOMan.instance.GetZDO(rec.Uid);
                if (zdo == null || !zdo.IsValid())
                {
                    continue;
                }
                string kind = TargetedPhantomPortalFactory.GetKind(zdo);
                if (kind != OriginKind && kind != DestinationKind)
                {
                    continue;
                }
                if (known == null)
                {
                    known = new HashSet<ZDOID>();
                    foreach (Gate gate in _activeGates.Values)
                    {
                        known.Add(gate.Origin);
                        known.Add(gate.Destination);
                    }
                }
                if (known.Contains(zdo.m_uid))
                {
                    continue;
                }
                PortalDebug.LogAlways($"[CorpseRun] reaping stray {kind} portal {zdo.m_uid} at {zdo.GetPosition()} (not raised by this server run)");
                // Protection is dropped first so this mod's own reap is not refused by its own veto.
                TargetedPortalProtection.Release(zdo.m_uid);
                TargetedPhantomPortalFactory.DestroyStandalone(zdo);
            }
        }

        private static void TearDown(Gate gate)
        {
            TargetedPortalProtection.Release(gate.Origin);
            TargetedPortalProtection.Release(gate.Destination);

            ZDO origin = ZDOMan.instance?.GetZDO(gate.Origin);
            ZDO destination = ZDOMan.instance?.GetZDO(gate.Destination);
            if (origin != null)
            {
                TargetedPhantomPortalFactory.DestroyStandalone(origin);
            }
            if (destination != null)
            {
                TargetedPhantomPortalFactory.DestroyStandalone(destination);
            }
        }

        /// <summary>
        /// While any gate is up, one line every StatusSeconds saying both ends are still there and what
        /// the protection layers had to refuse. Silent when nothing is up, so an idle server stays quiet.
        /// </summary>
        private static void Heartbeat(float dt)
        {
            if (_activeGates.Count == 0)
            {
                _statusTimer = 0f;
                return;
            }
            _statusTimer += dt;
            if (_statusTimer < StatusSeconds)
            {
                return;
            }
            _statusTimer = 0f;

            var counters = TargetedPortalProtection.Counters;
            foreach (Gate gate in _activeGates.Values)
            {
                bool originUp = ZDOMan.instance?.GetZDO(gate.Origin)?.IsValid() == true;
                bool destUp = ZDOMan.instance?.GetZDO(gate.Destination)?.IsValid() == true;
                PortalDebug.LogAlways($"[CorpseRun] gate for player {gate.PlayerId}: origin {(originUp ? "up" : "MISSING")}, grave end {(destUp ? "up" : "MISSING")}, {gate.Age / 60f:F0} min old, {gate.Remints} re-mint(s).");
            }
            PortalDebug.LogAlways($"[CorpseRun] protection refused {counters.damage} damage call(s), {counters.removals} removal(s), {counters.steals} ownership steal(s); watchdog restored health {counters.healthRestores}x and ownership {counters.ownerRestores}x.");
        }

        private static string DescribePosition(ZDOID uid)
        {
            ZDO zdo = ZDOMan.instance?.GetZDO(uid);
            if (zdo == null || !zdo.IsValid())
            {
                return "(gone)";
            }
            Vector3 p = zdo.GetPosition();
            return $"{p.x:F0},{p.y:F0},{p.z:F0}";
        }

        private static void NotifyIfConnected(long playerId, string message)
        {
            ConnectedCharacter? who = FindConnected(playerId);
            if (who.HasValue)
            {
                PlayerNotify.Toast(who.Value, message);
            }
        }

        private static ConnectedCharacter? FindConnected(long playerId)
        {
            foreach (ConnectedCharacter cc in ConnectedCharacters.All())
            {
                if (cc.PlayerId == playerId)
                {
                    return cc;
                }
            }
            return null;
        }
    }
}

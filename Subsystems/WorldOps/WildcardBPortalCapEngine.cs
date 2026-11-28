using System.Collections.Generic;
using TortalPortalLite.Core;
using TortalPortalLite.Core.Data;
using TortalPortalLite.Core.Hooks;
using TortalPortalLite.Subsystems.Foundations;

namespace TortalPortalLite.Subsystems.WorldOps
{
    /// <summary>
    /// #148 "Server-Enforced Portal Caps Via The ZDO Arrival Hook". The catalog's own verified recipe is
    /// a two-hook pair - a postfix on the PRIVATE `ZDOMan.CreateNewZDO(ZDOID, Vector3, int)` (which can
    /// only remember the ZDOID, since the network-receive path's prefabHashIn is 0/-1 at that point) plus
    /// a postfix on `ZDO.Deserialize(ZPackage)` (the first moment the real prefab hash exists). Neither
    /// of those two specific methods is covered by any existing Core/Hooks/ broker, and this mod's rule
    /// is to flag a missing broker rather than add a competing Harmony patch on a hot vanilla method
    /// (four agents are editing this codebase concurrently this wave; Core/Hooks/'s whole reason to
    /// exist is exactly to prevent that).
    ///
    /// This engine gets the SAME observable result - a genuinely unbypassable-by-an-unmodded-client,
    /// per-creator portal cap enforced on arrival - without needing either hook, by combining two things
    /// this mod already has: (1) Subsystems.Foundations.PortalCensus already re-scans
    /// `ZDOMan.GetPortalList()` on its own timer and already carries `Creator` (`ZDOVars.s_creator`) per
    /// record, so a fresh snapshot is the moment a new portal becomes visible here; (2)
    /// Core/Hooks/RpcZdoDataHook - already installed, postfix-only, fires after EVERY incoming
    /// `ZDOMan.RPC_ZDOData` call, which is exactly the network-receive path the catalog's own two-hook
    /// recipe targets - is registered here purely as a fast-path trigger that shortens this engine's next
    /// sweep to (effectively) the next frame rather than waiting out the full sweep interval, WITHOUT
    /// this engine trusting the hook's own peeked ZDOID for anything (it only flips a "recheck soon"
    /// flag - the actual enforcement always re-derives from PortalCensus, the same authoritative source
    /// every other Foundations-dependent engine in this mod already reads).
    ///
    /// Enforcement (the rules live in PortalCapTracker): each census snapshot is judged once. A portal
    /// that first appears while its creator already holds `cap` portals from before it is the one that
    /// goes - the portal just built, never an older one - via the same owner-then-destroy recipe every
    /// other reap path in this mod uses (`SetOwner(GetSessionID())` + `DestroyZDO` - ZDOMan.DestroyZDO is
    /// a silent no-op without ownership, SERVER decompile :76976-76982), and the creator is told if they
    /// are connected (s_creator is confirmed, by reading `Player.PlacePiece`'s own call site at :12516,
    /// to be the SAME persistent id `ConnectedCharacter.PlayerId` reads off a character ZDO's
    /// `s_playerID` - both trace to `Player.GetPlayerID()`, :10144). A stock client cannot be stopped
    /// from placing the piece - it instantiates it locally and the server only ever sees the ZDO arrive
    /// - so removing it a moment later is the server-side form of "can't build another".
    ///
    /// Portals that already exist are never removed. Earlier builds ranked each creator's portals by
    /// `ZDO.DataRevision` and destroyed the highest, believing it to be a creation-time proxy; it is a
    /// per-ZDO write counter (`IncreaseDataRevision` is `DataRevision++`, :73879; `ZDO.Load` resets it to
    /// 0, :74601), so a tagged and re-paired portal outranked one placed a second ago and a player at
    /// the cap lost old portals instead of the new one. Because nothing here ranks, there is no way for
    /// it to happen again - and a cap that is switched on, or lowered, on a world where someone already
    /// holds more simply stops that player building until they are back under it.
    /// </summary>
    public static class WildcardBPortalCapEngine
    {
        /// <summary>
        /// An OnUpdate gap longer than this means the engine was not being called (its subsystem was
        /// switched off, or the server stalled): anything built in the gap was never watched, so the next
        /// snapshot is absorbed rather than judged.
        /// </summary>
        private const float ContinuityGapSeconds = 15f;

        private static readonly PortalCapTracker<ZDOID> Tracker = new PortalCapTracker<ZDOID>();

        private static bool _installed;
        private static float _timer;
        private static bool _recheckSoon;
        private static System.DateTime _lastScanProcessed;
        private static float _lastUpdateAt = -1f;

        public static void Initialize()
        {
            if (_installed)
            {
                return;
            }
            _installed = true;
            // Fast-path trigger only - see class remarks. Never used to identify WHICH zdo arrived.
            RpcZdoDataHook.RegisterPostfix(100, OnAnyZdoArrived);
        }

        private static void OnAnyZdoArrived(ZNetPeer? sender, ZDOID zdoid)
        {
            _recheckSoon = true;
        }

        public static void OnUpdate(float dt)
        {
            float now = UnityEngine.Time.realtimeSinceStartup;
            if (_lastUpdateAt >= 0f && now - _lastUpdateAt > ContinuityGapSeconds)
            {
                Tracker.Rebaseline();
            }
            _lastUpdateAt = now;

            if (WildcardBConfig.PortalCapEnabled?.Value != true)
            {
                // Portals built while the cap is off are never the cap's business once it comes back on.
                Tracker.Rebaseline();
                return;
            }

            _timer += dt;
            float interval = WildcardBConfig.PortalCapSweepSeconds?.Value ?? 2f;
            if (!_recheckSoon && _timer < interval)
            {
                return;
            }
            _timer = 0f;
            _recheckSoon = false;
            Sweep();
        }

        private static void Sweep()
        {
            if (ZDOMan.instance == null)
            {
                return;
            }
            int cap = WildcardBConfig.PortalCapPerCreator?.Value ?? 6;
            if (cap <= 0)
            {
                Tracker.Rebaseline();
                return;
            }

            // One look per census snapshot: a snapshot is only ever judged once, and an empty list from
            // before the census has scanned must never be mistaken for the world's starting state.
            System.DateTime scan = PortalCensus.LastScanUtc;
            if (scan == default(System.DateTime) || scan == _lastScanProcessed)
            {
                return;
            }
            _lastScanProcessed = scan;

            IReadOnlyList<PortalRecord> census = PortalCensus.Latest;
            var snapshot = new List<PortalCapTracker<ZDOID>.Item>(census.Count);
            foreach (PortalRecord rec in census)
            {
                snapshot.Add(new PortalCapTracker<ZDOID>.Item(rec.Uid, rec.Creator, rec.Uid.UserID, rec.Uid.ID));
            }

            // Nobody connected means nobody can have just placed a portal: whatever the snapshot holds
            // was already there, so it is absorbed, never judged (also covers a world still loading in).
            List<ConnectedCharacter> players = ConnectedCharacters.All();
            PortalCapTracker<ZDOID>.Result result = Tracker.Evaluate(snapshot, cap, players.Count > 0);

            if (result.BaselineEstablished)
            {
                LogBaseline(census, cap);
            }

            foreach (PortalCapTracker<ZDOID>.Verdict verdict in result.Verdicts)
            {
                int removed = 0;
                foreach (ZDOID uid in verdict.Victims)
                {
                    if (TryRemove(uid, verdict.Creator, cap))
                    {
                        removed++;
                    }
                    else
                    {
                        Tracker.Forget(uid); // judged again on the next snapshot
                    }
                }
                if (removed > 0)
                {
                    NotifyCreator(players, verdict.Creator, verdict.Kept, cap, removed);
                }
            }
        }

        private static bool TryRemove(ZDOID uid, long creatorId, int cap)
        {
            ZDO zdo = ZDOMan.instance.GetZDO(uid);
            if (zdo == null || !zdo.IsValid())
            {
                return true; // already gone
            }

            string where = "";
            if (PortalCensus.TryGet(uid, out PortalRecord rec))
            {
                where = $" at {rec.Position:F0}, tag '{rec.Tag}'";
            }

            try
            {
                zdo.SetOwner(ZDOMan.GetSessionID());
                ZDOMan.instance.DestroyZDO(zdo);
                PortalDebug.LogAlways($"[WildcardBPortalCapEngine] destroyed excess portal {uid} (creator {creatorId}, cap {cap}){where}.");
                return true;
            }
            catch (System.Exception ex)
            {
                PortalDebug.LogWarning($"[WildcardBPortalCapEngine] destroy failed for {uid}: {ex.Message}");
                return false;
            }
        }

        private static void NotifyCreator(List<ConnectedCharacter> players, long creatorId, int kept, int cap, int removed)
        {
            string text = removed == 1
                ? $"Portal limit reached ({kept} of {cap}). The portal you just built was removed - dismantle an old one to make room."
                : $"Portal limit reached ({kept} of {cap}). The {removed} portals you just built were removed - dismantle old ones to make room.";

            foreach (ConnectedCharacter who in players)
            {
                if (who.PlayerId == creatorId)
                {
                    PlayerNotify.Toast(who, text, center: true);
                    break;
                }
            }
        }

        /// <summary>
        /// Said once whenever the tracker starts watching afresh (server start, cap switched on, engine
        /// resumed), so an admin can see that nothing was removed and who, if anyone, is already over.
        /// </summary>
        private static void LogBaseline(IReadOnlyList<PortalRecord> census, int cap)
        {
            var perCreator = new Dictionary<long, int>();
            foreach (PortalRecord rec in census)
            {
                if (rec.Creator == 0L)
                {
                    continue;
                }
                perCreator.TryGetValue(rec.Creator, out int n);
                perCreator[rec.Creator] = n + 1;
            }

            int total = 0;
            foreach (int n in perCreator.Values)
            {
                total += n;
            }
            PortalDebug.LogAlways($"[WildcardBPortalCapEngine] watching {total} existing portal(s) from {perCreator.Count} creator(s) with a cap of {cap}; none of them will be removed.");

            foreach (KeyValuePair<long, int> kv in perCreator)
            {
                if (kv.Value > cap)
                {
                    PortalDebug.LogAlways($"[WildcardBPortalCapEngine] creator {kv.Key} already holds {kv.Value} (cap {cap}); they keep them, and any portal they build before dropping under the cap is removed.");
                }
            }
        }
    }
}

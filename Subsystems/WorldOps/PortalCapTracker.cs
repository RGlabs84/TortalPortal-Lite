using System;
using System.Collections.Generic;

namespace TortalPortalLite.Subsystems.WorldOps
{
    /// <summary>
    /// The decision core of #148 Server-Enforced Portal Caps, with no Valheim types in it so the
    /// arrival and baseline rules can be exercised outside the game (see WildcardBPortalCapEngine for
    /// the glue that feeds it PortalCensus snapshots and carries out its verdicts).
    ///
    /// The rule is the one a client-side placement cap would have: a portal is judged ONCE, the first
    /// time a snapshot contains it, and it is removed only if its creator already holds `cap` portals
    /// that were there before it. A portal that was already known is never a victim, whatever the cap
    /// is later set to. That is the whole point of keeping a known-set instead of re-ranking every
    /// creator's portals each sweep: vanilla stores no creation time on a ZDO, and the one number that
    /// looks like an age, ZDO.DataRevision, is a per-ZDO write counter (ZDO.IncreaseDataRevision is
    /// `DataRevision++`, reset to 0 by ZDO.Load) - a portal that has been tagged and paired outranks one
    /// placed a second ago, so ranking on it destroys old portals first.
    ///
    /// Fails safe: whenever the tracker cannot be sure it has been watching continuously (first
    /// snapshot, cap switched off and on, engine not called for a while, nobody connected so nobody can
    /// have just built anything) it ABSORBS the snapshot - everything in it becomes known, nothing is
    /// removed. Over-removing is the failure that costs a player their builds; under-removing costs the
    /// admin one extra portal.
    /// </summary>
    internal sealed class PortalCapTracker<TKey> where TKey : IEquatable<TKey>
    {
        /// <summary>How many snapshots a condemned portal may still be listed in before it is judged afresh.</summary>
        private const int RetryAfterSnapshots = 3;

        internal readonly struct Item
        {
            public readonly TKey Key;
            public readonly long Creator;
            /// <summary>Orders portals the same creator placed in one snapshot; a ZDOID's UserID.</summary>
            public readonly long OrderMajor;
            /// <summary>A ZDOID's ID - increases with creation within the session that minted it.</summary>
            public readonly long OrderMinor;

            public Item(TKey key, long creator, long orderMajor, long orderMinor)
            {
                Key = key;
                Creator = creator;
                OrderMajor = orderMajor;
                OrderMinor = orderMinor;
            }
        }

        internal sealed class Verdict
        {
            public long Creator;
            /// <summary>How many portals this creator holds once the victims are gone.</summary>
            public int Kept;
            public readonly List<TKey> Victims = new List<TKey>();
        }

        internal sealed class Result
        {
            /// <summary>True when this call consumed a Rebaseline() request - for logging it once.</summary>
            public bool BaselineEstablished;
            public readonly List<Verdict> Verdicts = new List<Verdict>();
        }

        private HashSet<TKey> _known = new HashSet<TKey>();
        private readonly Dictionary<TKey, int> _condemned = new Dictionary<TKey, int>();
        private bool _baselinePending = true;

        public int KnownCount => _known.Count;

        /// <summary>The next Evaluate absorbs its snapshot instead of judging it.</summary>
        public void Rebaseline() => _baselinePending = true;

        /// <summary>A victim that could not be removed: judge it again on the next snapshot.</summary>
        public void Forget(TKey key)
        {
            _known.Remove(key);
            _condemned.Remove(key);
        }

        /// <param name="enforce">False when nobody can have just placed a portal (no player connected).</param>
        public Result Evaluate(IReadOnlyList<Item> snapshot, int cap, bool enforce)
        {
            var result = new Result();

            if (_baselinePending || !enforce)
            {
                result.BaselineEstablished = _baselinePending;
                _baselinePending = false;
                _condemned.Clear();
                _known = new HashSet<TKey>();
                foreach (Item item in snapshot)
                {
                    if (item.Creator != 0L)
                    {
                        _known.Add(item.Key);
                    }
                }
                return result;
            }

            var present = new HashSet<TKey>();
            var totals = new Dictionary<long, int>();
            foreach (Item item in snapshot)
            {
                if (item.Creator == 0L)
                {
                    continue; // 0 = no recorded creator (world-generated, admin or server-minted): the uncapped bucket
                }
                present.Add(item.Key);
                totals.TryGetValue(item.Creator, out int n);
                totals[item.Creator] = n + 1;
            }

            _known.IntersectWith(present);

            // A victim still listed several snapshots after it was condemned never actually went.
            if (_condemned.Count > 0)
            {
                var stale = new List<TKey>();
                var gone = new List<TKey>();
                var keys = new List<TKey>(_condemned.Keys);
                foreach (TKey key in keys)
                {
                    if (!present.Contains(key))
                    {
                        gone.Add(key);
                    }
                    else if (++_condemned[key] >= RetryAfterSnapshots)
                    {
                        stale.Add(key);
                    }
                }
                foreach (TKey key in gone)
                {
                    _condemned.Remove(key);
                }
                foreach (TKey key in stale)
                {
                    _condemned.Remove(key);
                    _known.Remove(key);
                }
            }

            var arrivals = new Dictionary<long, List<Item>>();
            foreach (Item item in snapshot)
            {
                if (item.Creator == 0L || _known.Contains(item.Key))
                {
                    continue;
                }
                if (!arrivals.TryGetValue(item.Creator, out List<Item> list))
                {
                    arrivals[item.Creator] = list = new List<Item>();
                }
                list.Add(item);
            }

            foreach (KeyValuePair<long, List<Item>> kv in arrivals)
            {
                List<Item> fresh = kv.Value;
                fresh.Sort((a, b) => a.OrderMajor != b.OrderMajor ? a.OrderMajor.CompareTo(b.OrderMajor) : a.OrderMinor.CompareTo(b.OrderMinor));

                int total = totals[kv.Key];
                int room = Math.Max(0, cap - (total - fresh.Count)); // portals this creator already held, before these

                foreach (Item item in fresh)
                {
                    _known.Add(item.Key);
                }

                if (fresh.Count <= room)
                {
                    continue;
                }

                var verdict = new Verdict { Creator = kv.Key, Kept = total - (fresh.Count - room) };
                for (int i = room; i < fresh.Count; i++)
                {
                    verdict.Victims.Add(fresh[i].Key);
                    _condemned[fresh[i].Key] = 0;
                }
                result.Verdicts.Add(verdict);
            }

            return result;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace TortalPortalLite.Subsystems.Topology
{
    /// <summary>
    /// "Where, near this point, can a phantom portal stand" - the placement scanner behind #207
    /// Corpse-Run Gate's two ends (grave side and bed side).
    ///
    /// Pure data only - deliberately never touches ZoneSystem.GetGroundHeight/FindFloor/IsBlocked or any
    /// Physics.* call: those raycast against a live terrain collider, and Game.FixedUpdate pins the
    /// dedicated server's own reference position at (1e6,0,1e6) every physics tick (SERVER decompile
    /// :100340), so no collider ever exists near a real player coordinate server-side - every one of
    /// those calls would silently return its no-hit fallback. Ground comes from TargetedGroundProbe
    /// (the client's own heightmap recipe re-run headless, terraforming included) and obstacles from
    /// TargetedObstacleField (collider footprints off the prefab assets, plus generated locations).
    ///
    /// The configured clearance is a PREFERENCE, scanned in descending tiers, not an all-or-nothing
    /// requirement - which is the lesson of the 1.0.4/1.0.7 live logs, where 40 of 40 gates came back
    /// "Compromise": at ClearanceMeters=15 (and at the 10 m default) there is simply nowhere in a Valheim
    /// forest with that much room from every tree, rock and building piece, so every single gate fell
    /// through to the "most open spot" fallback. That fallback sorts by room and treats a metre of room as
    /// worth thirty metres of walking, so gates landed 26-40 m from the bed they were supposed to be
    /// beside, and the warning it logs fired every time and therefore meant nothing.
    ///
    /// Search order, each stage only reached when the previous found nothing:
    ///  1. Tiered clearance: the configured clearance first, then progressively smaller requirements down
    ///     to MinRoomMeters - the hard floor of real edge-to-edge room the frame must have. At every tier
    ///     the scan is the same one: rings outward on dry, level, contiguous ground, first hit wins its
    ///     neighbourhood, best-scored spot in it settles it - so the result is the CLOSEST spot that meets
    ///     the best requirement this patch of map can actually offer. Each tier is tried with strict then
    ///     relaxed ground rules.
    ///  2. Widen and repeat: if not even the hard floor is met anywhere inside the search radius, the
    ///     radius is widened and stage 1 runs again. A gate 80 m away that the player can walk into beats
    ///     one 20 m away wedged inside a boulder.
    ///  3. Most open spot: nowhere in the widened radius clears the hard floor, so take the candidate with
    ///     the largest room that still stands on dry ground. Logged as a compromise - now a genuinely rare
    ///     signal worth acting on.
    ///  4. Water surface, only when the anchor itself is in water (an ocean death): float the gate.
    ///  5. Last resort: the most open candidate on the ground regardless of slope.
    ///
    /// 1.1.2: a search is a <see cref="Search"/>, cut into short steps, so its caller can spread it over frames. Through 1.1.1 it ran
    /// in one go on the server's main thread: 160 to 470 ms for the two ends of a gate on a small server, a hitch every player
    /// felt. The spot it chooses is the one 1.1.1 chose. What made it cheaper as well, without changing any answer: a spot is only
    /// measured when the scan reaches it, its ground is worked out once for all tiers and both rule sets, lava is asked last,
    /// and each spot is held against the few obstacles that can be its nearest instead of all of them.
    ///
    /// A death inside a dungeon (interior stacked at y &gt; 1000) is re-anchored to the dungeon's
    /// exterior entrance location, so the gate opens outside the crypt rather than inside a wall.
    /// </summary>
    public static class TargetedWorldGenValidation
    {
        /// <summary>Half-width of the playable map along one axis, beyond which WorldGenerator.GetHeight returns the fixed -400 ocean-edge value (SERVER decompile :151978-151981, waterEdgeSqr :151122).</summary>
        private const float WaterEdgeRadius = 10500f;
        /// <summary>Anything above this is an interior (dungeons are assembled ~5000 m up); no surface terrain reaches it.</summary>
        private const float InteriorHeight = 1000f;
        /// <summary>Radial spacing between rings and target arc spacing between candidates on a ring.</summary>
        private const float RingStep = 1f;
        private const float ArcSpacing = 2f;
        private const int MinBearings = 8;
        private const int MaxBearings = 64;
        /// <summary>After the first ring with a hit at the tier being tried, how many further rings are still scored before settling.</summary>
        private const int ExtraRingsAfterHit = 3;
        /// <summary>Cap on ground evaluations spent in the "most open spot" stage.</summary>
        private const int MaxCompromiseChecks = 400;
        /// <summary>Portal pivot sits on the ground; a couple of centimetres of lift only avoids z-fighting on a perfectly flat mesh.</summary>
        private const float GroundLift = 0.03f;
        /// <summary>Base corners of a portal frame, in its own space: +-x across the frame, +-z through it.</summary>
        private const float FrameHalfWidth = 1.2f;
        private const float FrameHalfDepth = 0.5f;
        /// <summary>Ground must sit at least this far above the water surface.</summary>
        private const float DryMargin = 0.3f;
        /// <summary>How much wider each escalation looks when the hard floor is unmet everywhere, and how many times.</summary>
        private const float RadiusEscalationFactor = 2f;
        private const int MaxRadiusEscalations = 1;
        /// <summary>Absolute ceiling on an escalated search radius - past this the walk is worse than a poor spot.</summary>
        private const float MaxEscalatedRadius = 100f;
        /// <summary>Fallback hard floor of real edge-to-edge room, when a caller does not pass one.</summary>
        public const float DefaultMinRoom = 2f;

        public enum Quality
        {
            /// <summary>Configured clearance honoured against everything, level dry ground.</summary>
            Clear,
            /// <summary>The configured clearance was not available here, but a reduced requirement was honoured in full - still genuinely clear of everything, just with less room to spare.</summary>
            Reduced,
            /// <summary>Not even the hard floor of room was available anywhere in the widened radius; this is the most open dry spot found.</summary>
            Compromise,
            /// <summary>Anchor is in open water; gate floats on the surface.</summary>
            WaterSurface,
            /// <summary>Only steep or otherwise poor ground was available.</summary>
            LastResort,
            /// <summary>WorldGenerator not ready; fixed offset from the anchor.</summary>
            Unplaced,
        }

        public readonly struct Placement
        {
            public readonly Vector3 Position;
            public readonly Quaternion Rotation;
            public readonly Quality Quality;
            /// <summary>Real edge-to-edge room the frame has here, from its own edge to the nearest obstacle's edge. 1000 when nothing was in reach.</summary>
            public readonly float Room;
            /// <summary>The clearance requirement this spot actually satisfied (the tier that won), or the hard floor it failed to reach.</summary>
            public readonly float Required;
            /// <summary>Horizontal distance from the anchor actually scanned around (the entrance location for an interior death).</summary>
            public readonly float Distance;
            public readonly float NormalY;
            public readonly string Nearest;
            /// <summary>True when the anchor was an interior point re-anchored to its exterior location.</summary>
            public readonly bool ReanchoredFromInterior;
            /// <summary>Obstacle census the search ran against - for log diagnostics.</summary>
            public readonly string Obstacles;
            /// <summary>Anchor's own height minus the modelled ground under it - a sanity readout of the ground model (a tombstone on open ground reads within ~0.5 m; a bed on a raised floor reads its floor height).</summary>
            public readonly float AnchorAboveGround;

            public Placement(Vector3 position, Quaternion rotation, Quality quality, float room, float required, float distance, float normalY, string nearest, bool reanchored, string obstacles = "", float anchorAboveGround = 0f)
            {
                Position = position;
                Rotation = rotation;
                Quality = quality;
                Room = room;
                Required = required;
                Distance = distance;
                NormalY = normalY;
                Nearest = nearest;
                ReanchoredFromInterior = reanchored;
                Obstacles = obstacles;
                AnchorAboveGround = anchorAboveGround;
            }

            /// <summary>A spot that honours a clearance requirement in full - the frame is genuinely clear of everything. Reduced counts: it met a smaller requirement, it did not overlap anything.</summary>
            public bool IsGood => Quality == Quality.Clear || Quality == Quality.Reduced;

            public string Describe()
            {
                string room = Room >= 999f
                    ? "nothing in range"
                    : $"{Room:0.0}m room" + (Nearest.Length > 0 ? $" vs {Nearest}" : "") + $" (needed {Required:0.0}m)";
                string extra = (ReanchoredFromInterior ? ", re-anchored from interior" : $", anchor {AnchorAboveGround:+0.00;-0.00}m above modelled ground") + (Obstacles.Length > 0 ? ", " + Obstacles : "");
                return $"{Quality} at {Position.x:F1},{Position.y:F1},{Position.z:F1} ({Distance:F1}m out, slope normal {NormalY:F2}, {room}{extra})";
            }
        }

        private struct Candidate
        {
            public float X;
            public float Z;
            public float R;
            /// <summary>Edge-to-edge room to the nearest ordinary obstacle / nearest sub-metre prop. float.MaxValue when none in reach.</summary>
            public float NormalEdge;
            public float SmallEdge;
            public string NearestNormal;
            public string NearestSmall;

            /// <summary>Room to spare beyond <paramref name="clearance"/> here (negative = short by that much) - O(1), the obstacles were already measured once.</summary>
            public float MarginAt(float clearance) => TargetedObstacleField.MarginFrom(NormalEdge, SmallEdge, clearance);

            /// <summary>The real room here, against no requirement at all.</summary>
            public float Room(out string nearest) =>
                TargetedObstacleField.RoomFrom(NormalEdge, SmallEdge, NearestNormal, NearestSmall, out nearest);
        }

        /// <summary>Rotation facing FROM the offset position back TOWARD the centre it was offset from - the gate faces the grave / the bed.</summary>
        public static Quaternion FacingTowards(Vector3 from, Vector3 towards)
        {
            Vector3 dir = towards - from;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f)
            {
                return Quaternion.identity;
            }
            return Quaternion.LookRotation(dir.normalized, Vector3.up);
        }

        /// <summary>
        /// Finds where to stand a portal near <paramref name="anchor"/>: between <paramref name="minRadius"/>
        /// and <paramref name="maxRadius"/> out, with as close to <paramref name="clearance"/> metres
        /// edge-to-edge from every solid thing as this patch of map allows but never less than
        /// <paramref name="minRoom"/>, on the real ground. Always returns a position; Quality says how good
        /// it is, and IsGood is true whenever the frame is genuinely clear of everything.
        /// In one go: on a server with players on, step a <see cref="Search"/> instead.
        /// </summary>
        public static Placement FindPortalPlacement(Vector3 anchor, float minRadius, float maxRadius, float clearance, ZDOID ignoreZdo, IReadOnlyList<Vector3>? avoid = null, float minRoom = DefaultMinRoom)
        {
            var search = new Search(anchor, minRadius, maxRadius, clearance, ignoreZdo, avoid, minRoom);
            while (search.Step())
            {
            }
            return search.Result;
        }

        /// <summary>The no-information fallback: a fixed step from the anchor at the anchor's own height. Only for when the world is not ready or the scan itself faulted.</summary>
        public static Placement FixedOffset(Vector3 anchor, float radius)
        {
            Vector3 pos = anchor + (Vector3.forward * Mathf.Max(0.5f, radius));
            return new Placement(pos, FacingTowards(pos, anchor), Quality.Unplaced, 0f, 0f, radius, 1f, "", false);
        }

        /// <summary>
        /// The clearance requirements to try, largest first, always ending at the hard floor. Geometric
        /// rather than a fixed step so the shape holds whether an admin asks for 3 m or 30.
        /// </summary>
        private static List<float> Tiers(float clearance, float minRoom)
        {
            var tiers = new List<float>(5);
            void Add(float value)
            {
                value = Mathf.Max(value, minRoom);
                if (tiers.Count == 0 || value < tiers[tiers.Count - 1] - 0.05f)
                {
                    tiers.Add(value);
                }
            }
            Add(clearance);
            Add(clearance * 0.7f);
            Add(clearance * 0.5f);
            Add(clearance * 0.35f);
            Add(minRoom);
            return tiers;
        }

        /// <summary>
        /// One search, in steps (see <see cref="FindPortalPlacement"/> for what it looks for). Call <see cref="Step"/> until it
        /// returns false, as many times a frame as there is time for, then read <see cref="Result"/>. It holds no lock and writes
        /// nothing to the world: a search that is no longer wanted is simply dropped.
        /// </summary>
        public sealed class Search
        {
            /// <summary>New ground vertices worked out between two stops.</summary>
            private const int VerticesPerStep = 8;
            /// <summary>Spots gone through between two stops where only numbers already known are compared.</summary>
            private const int SpotsPerStep = 256;

            private readonly Vector3 _anchor;
            private readonly float _minRadius;
            private readonly float _maxRadius;
            private readonly float _clearance;
            private readonly float _minRoom;
            private readonly ZDOID _ignoreZdo;
            private readonly IReadOnlyList<Vector3>? _avoid;
            private readonly IEnumerator<string> _steps;

            private readonly TargetedGroundProbe _probe = new TargetedGroundProbe();
            private readonly float _water = TargetedGroundProbe.WaterLevel;
            private Vector3 _scanAnchor;
            /// <summary>The spots reached so far, ring by ring outward, and what is known of the ground under each (null = not asked yet).</summary>
            private Candidate[] _candidates = new Candidate[1024];
            private Ground?[] _grounds = new Ground?[1024];
            private int _count;
            private IEnumerator<Candidate>? _rings;
            private int _won;

            public Search(Vector3 anchor, float minRadius, float maxRadius, float clearance, ZDOID ignoreZdo, IReadOnlyList<Vector3>? avoid = null, float minRoom = DefaultMinRoom)
            {
                _anchor = anchor;
                _scanAnchor = anchor;
                _minRadius = Mathf.Max(0.5f, minRadius);
                _maxRadius = Mathf.Max(_minRadius + RingStep, maxRadius);
                _clearance = Mathf.Max(0f, clearance);
                _minRoom = Mathf.Clamp(minRoom, 0f, _clearance);
                _ignoreZdo = ignoreZdo;
                _avoid = avoid;
                _steps = Run();
            }

            /// <summary>The answer. Only valid once Step has returned false.</summary>
            public Placement Result { get; private set; }

            /// <summary>What the last step worked on, for the log.</summary>
            public string Phase => _steps.Current ?? "";

            /// <summary>Does the next short piece of the work. False when the answer stands.</summary>
            public bool Step() => _steps.MoveNext();

            private IEnumerator<string> Run()
            {
                if (!TargetedGroundProbe.Ready)
                {
                    Result = FixedOffset(_anchor, _minRadius);
                    yield break;
                }

                // Interior death: scan around the exterior entrance instead, on the real ground there.
                bool reanchored = false;
                if (_anchor.y > InteriorHeight)
                {
                    reanchored = true;
                    if (TargetedObstacleField.TryFindLocationInZoneOf(_anchor, out Vector3 exterior, out _))
                    {
                        _scanAnchor = exterior;
                    }
                    yield return "entrance";
                    _scanAnchor.y = _probe.HeightAt(_scanAnchor.x, _scanAnchor.z);
                }

                float anchorAbove = reanchored ? 0f : _anchor.y - _probe.HeightAt(_anchor.x, _anchor.z);
                List<float> tiers = Tiers(_clearance, _minRoom);
                yield return "anchor";

                // Stages 1 + 2: the tiered scan, widening the radius only if not even the hard floor is met.
                string census = "";
                float radius = _maxRadius;
                for (int attempt = 0; ; attempt++)
                {
                    var field = new TargetedObstacleField();
                    foreach (string step in field.Gather(_scanAnchor, radius, _clearance, _ignoreZdo, _avoid))
                    {
                        yield return step;
                    }
                    census = $"{field.ZdoObstacles} objects + {field.LocationObstacles} locations in reach" + (field.UnreadablePrefabs > 0 ? $", {field.UnreadablePrefabs} with assumed footprints" : "");
                    System.Array.Clear(_grounds, 0, _count);
                    _count = 0;
                    _rings = EnumerateCandidates(_scanAnchor, _minRadius, field.EffectiveSearchRadius, field).GetEnumerator();

                    for (int t = 0; t < tiers.Count; t++)
                    {
                        _won = -1;
                        foreach (string step in Tier(tiers[t]))
                        {
                            yield return step;
                        }
                        if (_won >= 0)
                        {
                            Candidate won = _candidates[_won];
                            Ground ground = _grounds[_won]!;
                            float room = won.Room(out string nearest);
                            Quality quality = t == 0 ? Quality.Clear : Quality.Reduced;
                            Result = new Placement(ground.Position, ground.Rotation, quality, room, tiers[t], won.R, ground.NormalY, nearest, reanchored, census, anchorAbove);
                            yield break;
                        }
                    }

                    if (attempt >= MaxRadiusEscalations)
                    {
                        break;
                    }
                    float widened = Mathf.Min(radius * RadiusEscalationFactor, MaxEscalatedRadius);
                    if (widened <= radius + 0.001f)
                    {
                        break;
                    }
                    // 1.1.0 (from TortalPortal): one widening, to at most 100 m. Each attempt rebuilds the obstacle field and
                    // re-walks every ring, so its cost grows with the square of the radius, twice per death; the second doubling
                    // bought a rarely-needed answer for several times the cost. And when the field already searched past the
                    // widened radius (a death inside a big location), a re-scan finds nothing new.
                    if (field.EffectiveSearchRadius >= widened - 0.001f)
                    {
                        break;
                    }
                    radius = widened;
                }

                // Every tier failed, so every candidate has been reached. Their real room, once, for the stages below.
                var rooms = new float[_count];
                var crowded = new List<Ranked>(_count);
                bool anyLeft = false;
                for (int i = 0; i < rooms.Length; i++)
                {
                    rooms[i] = _candidates[i].Room(out _);
                    crowded.Add(new Ranked { Index = i, Score = rooms[i] - (_candidates[i].R * 0.03f) });
                    anyLeft |= !(_grounds[i]?.Never(false) ?? false);
                    if (i % SpotsPerStep == SpotsPerStep - 1)
                    {
                        yield return "rooms";
                    }
                }

                // 3: most open dry spot. Nothing in the widened radius clears even the hard floor. Skipped when the tiers already
                // found every candidate's ground unfit (a death far out at sea).
                if (anyLeft)
                {
                    // Most open first; a metre of room is worth roughly thirty metres of extra walk. The one step that cannot be
                    // cut: spots of equal score must come out in the order this very sort has always left them in.
                    yield return "rooms";
                    crowded.Sort((a, b) => b.Score.CompareTo(a.Score));
                    yield return "ranking";
                    for (int pass = 0; pass < 2; pass++)
                    {
                        bool strict = pass == 0;
                        for (int i = 0; i < crowded.Count && i < MaxCompromiseChecks; i++)
                        {
                            Candidate c = _candidates[crowded[i].Index];
                            Ground ground = GroundOf(crowded[i].Index);
                            while (ground.Work(_probe, _water, _scanAnchor, strict))
                            {
                                if (_probe.Fresh >= VerticesPerStep)
                                {
                                    _probe.Fresh = 0;
                                    yield return "ground";
                                }
                            }
                            if (ground.Fits(strict))
                            {
                                float room = c.Room(out string nearest);
                                Result = new Placement(ground.Position, ground.Rotation, Quality.Compromise, room, _minRoom, c.R, ground.NormalY, nearest, reanchored, census, anchorAbove);
                                yield break;
                            }
                        }
                        yield return "ground";
                    }
                }

                // 4: anchor in open water and no dry ground in range - float on the surface.
                float anchorGround = _probe.HeightAt(_scanAnchor.x, _scanAnchor.z);
                if (anchorGround < _water && _count > 0)
                {
                    Candidate best = _candidates[MostOpen(rooms)];
                    Vector3 pos = new Vector3(best.X, _water + 0.1f, best.Z);
                    Result = new Placement(pos, FacingTowards(pos, _scanAnchor), Quality.WaterSurface, best.Room(out string nearest), _minRoom, best.R, 1f, nearest, reanchored, census, anchorAbove);
                    yield break;
                }

                // 5: whatever is most open, on the ground, slope be damned.
                if (_count > 0)
                {
                    Candidate best = _candidates[MostOpen(rooms)];
                    float h = Mathf.Max(_probe.HeightAt(best.X, best.Z), _water + 0.1f);
                    Vector3 pos = new Vector3(best.X, h + GroundLift, best.Z);
                    Result = new Placement(pos, FacingTowards(pos, _scanAnchor), Quality.LastResort, best.Room(out string nearest), _minRoom, best.R, _probe.NormalYAt(best.X, best.Z), nearest, reanchored, census, anchorAbove);
                    yield break;
                }

                Vector3 edge = _scanAnchor + (Vector3.forward * _minRadius);
                edge.y = Mathf.Max(_probe.HeightAt(edge.x, edge.z), _water + 0.1f) + GroundLift;
                Result = new Placement(edge, FacingTowards(edge, _scanAnchor), Quality.LastResort, 0f, _minRoom, _minRadius, 1f, "", reanchored, census, anchorAbove);
            }

            /// <summary>
            /// One tier of the clearance ladder, strict ground rules then relaxed: the closest ring holding a
            /// candidate that honours <paramref name="required"/> wins its neighbourhood, and the best-scored
            /// spot within ExtraRingsAfterHit of it settles it. The winner's index is left in _won.
            /// </summary>
            private IEnumerable<string> Tier(float required)
            {
                for (int pass = 0; pass < 2; pass++)
                {
                    bool strict = pass == 0;
                    float bestScore = float.MinValue;
                    float lastRing = float.MaxValue;
                    for (int i = 0; ; i++)
                    {
                        // On to the next spot that may do; past the last one known, to the next on the rings.
                        while (true)
                        {
                            if (i >= _count)
                            {
                                if (!NextCandidate())
                                {
                                    break;
                                }
                                yield return "spots";
                            }
                            int end = Mathf.Min(_count, i + SpotsPerStep);
                            i = NextWorthALook(i, end, required, strict, lastRing);
                            if (i < end)
                            {
                                break;
                            }
                            if (end < _count)
                            {
                                yield return "spots";
                            }
                        }
                        if (i >= _count || _candidates[i].R > lastRing)
                        {
                            break;
                        }
                        Candidate c = _candidates[i];
                        Ground ground = GroundOf(i);
                        while (ground.Work(_probe, _water, _scanAnchor, strict))
                        {
                            if (_probe.Fresh >= VerticesPerStep)
                            {
                                _probe.Fresh = 0;
                                yield return "ground";
                            }
                        }
                        if (!ground.Fits(strict))
                        {
                            continue;
                        }
                        if (_won < 0)
                        {
                            lastRing = c.R + (ExtraRingsAfterHit * RingStep) + 0.001f;
                        }
                        float margin = c.MarginAt(required);
                        float score = (ground.NormalY * 20f) + (Mathf.Min(margin, 5f) * 0.6f) + (ground.OpenSides(strict) * 0.5f) - (c.R * 0.35f) - (ground.Deviation * 4f);
                        if (_won < 0 || score > bestScore)
                        {
                            _won = i;
                            bestScore = score;
                        }
                    }
                    if (_won >= 0)
                    {
                        yield break;
                    }
                }
            }

            /// <summary>
            /// The next known spot with enough room whose ground is not known to be unfit, or the first one past
            /// <paramref name="lastRing"/>, where nothing can win any more. <paramref name="end"/> when there is neither.
            /// </summary>
            private int NextWorthALook(int from, int end, float required, bool strict, float lastRing)
            {
                for (int i = from; i < end; i++)
                {
                    if (_candidates[i].R > lastRing || (_candidates[i].MarginAt(required) >= 0f && !(_grounds[i]?.Never(strict) ?? false)))
                    {
                        return i;
                    }
                }
                return end;
            }

            /// <summary>Measures the next spot on the rings and adds it to the list. False when the rings are walked.</summary>
            private bool NextCandidate()
            {
                if (_rings == null || !_rings.MoveNext())
                {
                    _rings = null;
                    return false;
                }
                if (_count == _candidates.Length)
                {
                    System.Array.Resize(ref _candidates, _count * 2);
                    System.Array.Resize(ref _grounds, _count * 2);
                }
                _candidates[_count++] = _rings.Current;
                return true;
            }

            private Ground GroundOf(int i) => _grounds[i] ??= new Ground(_candidates[i].X, _candidates[i].Z);

            private int MostOpen(float[] rooms)
            {
                int best = 0;
                for (int i = 1; i < rooms.Length; i++)
                {
                    // Ties (typically "nothing in range" everywhere) resolve toward the anchor.
                    if (rooms[i] > rooms[best] + 0.01f || (Mathf.Abs(rooms[i] - rooms[best]) <= 0.01f && _candidates[i].R < _candidates[best].R))
                    {
                        best = i;
                    }
                }
                return best;
            }

            private struct Ranked
            {
                public int Index;
                public float Score;
            }
        }

        private static IEnumerable<Candidate> EnumerateCandidates(Vector3 anchor, float minRadius, float maxRadius, TargetedObstacleField field)
        {
            int ring = 0;
            for (float r = minRadius; r <= maxRadius + 0.001f; r += RingStep, ring++)
            {
                int bearings = Mathf.Clamp(Mathf.RoundToInt(2f * Mathf.PI * r / ArcSpacing), MinBearings, MaxBearings);
                float phase = (ring & 1) == 1 ? 0.5f : 0f;
                for (int i = 0; i < bearings; i++)
                {
                    float angle = (i + phase) * (2f * Mathf.PI / bearings);
                    float x = anchor.x + (Mathf.Cos(angle) * r);
                    float z = anchor.z + (Mathf.Sin(angle) * r);
                    if ((x * x) + (z * z) > WaterEdgeRadius * WaterEdgeRadius)
                    {
                        continue;
                    }
                    field.Probe(x, z, out float normalEdge, out float smallEdge, out string normalName, out string smallName);
                    yield return new Candidate
                    {
                        X = x,
                        Z = z,
                        R = r,
                        NormalEdge = normalEdge,
                        SmallEdge = smallEdge,
                        NearestNormal = normalName,
                        NearestSmall = smallName,
                    };
                }
            }
        }

        /// <summary>
        /// Is this dry, level, contiguous ground a portal frame can sit on? Checks the pivot, the four
        /// base corners of the frame (oriented to face the anchor) and a 2 m ring of surroundings so
        /// the frame neither floats off a downhill edge, sinks into an uphill one, nor wedges against
        /// a terrain cliff or hole.
        ///
        /// Worked out one point at a time and kept (1.1.2), because the same spot is asked again by every further tier, and by
        /// the relaxed rules after the strict ones. A spot the strict rules refuse early is carried on from there if the relaxed
        /// ones ask. Lava comes last: it needs the biome at the spot, the dearest question of all, and only a spot that
        /// passes everything else has to be asked.
        /// </summary>
        private sealed class Ground
        {
            private const int Pivot = 0;
            private const int Slope = 1;
            private const int Corners = 2;
            private const int Sides = 6;
            private const int Lava = 14;
            private const int Done = 15;

            private readonly float _x;
            private readonly float _z;
            private int _next;
            private bool _never;
            private float _h;
            private int _openStrict;
            private int _openRelaxed;

            public Ground(float x, float z)
            {
                _x = x;
                _z = z;
            }

            public Vector3 Position => new Vector3(_x, _h + GroundLift, _z);
            public Quaternion Rotation { get; private set; }
            public float NormalY { get; private set; }
            /// <summary>Largest height difference between a frame corner and the pivot.</summary>
            public float Deviation { get; private set; }
            /// <summary>Of 8 points at 2 m, how many the ground runs on to without a step.</summary>
            public int OpenSides(bool strict) => strict ? _openStrict : _openRelaxed;

            /// <summary>Known to be unfit under these rules, whatever is still to be worked out.</summary>
            public bool Never(bool strict) => _never
                || (_next > Slope && NormalY < (strict ? 0.87f : 0.72f))         // 30 / 44 degrees
                || Deviation > (strict ? 0.45f : 0.9f)                           // frame corner vs pivot height; it only ever grows
                || (_next >= Lava && OpenSides(strict) < (strict ? 6 : 4));      // of 8, at 2 m

            public bool Fits(bool strict) => _next >= Done && !Never(strict);

            /// <summary>Works out the next point. False when there is nothing left to work out under these rules.</summary>
            public bool Work(TargetedGroundProbe probe, float water, Vector3 faceTarget, bool strict)
            {
                if (_next >= Done || Never(strict))
                {
                    return false;
                }
                if (_next == Pivot)
                {
                    _h = probe.HeightAt(_x, _z);
                    _never = _h < water + DryMargin;
                }
                else if (_next == Slope)
                {
                    NormalY = probe.NormalYAt(_x, _z);
                }
                else if (_next < Sides)
                {
                    int corner = _next - Corners;
                    int sx = corner < 2 ? -1 : 1;
                    int sz = (corner & 1) == 0 ? -1 : 1;
                    if (corner == 0)
                    {
                        Rotation = FacingTowards(new Vector3(_x, _h, _z), faceTarget);
                    }
                    Vector3 right = Rotation * Vector3.right;
                    Vector3 fwd = Rotation * Vector3.forward;
                    float cx = _x + (right.x * FrameHalfWidth * sx) + (fwd.x * FrameHalfDepth * sz);
                    float cz = _z + (right.z * FrameHalfWidth * sx) + (fwd.z * FrameHalfDepth * sz);
                    float hc = probe.HeightAt(cx, cz);
                    _never = hc < water + (DryMargin * 0.5f);
                    Deviation = Mathf.Max(Deviation, Mathf.Abs(hc - _h));
                }
                else if (_next < Lava)
                {
                    float a = (_next - Sides) * (Mathf.PI / 4f);
                    float hs = probe.HeightAt(_x + (Mathf.Cos(a) * 2f), _z + (Mathf.Sin(a) * 2f));
                    if (hs >= water)
                    {
                        float step = Mathf.Abs(hs - _h);
                        _openStrict += step <= 1.0f ? 1 : 0;
                        _openRelaxed += step <= 1.8f ? 1 : 0;
                    }
                }
                else
                {
                    _never = TargetedGroundProbe.IsLava(new Vector3(_x, _h, _z));
                }
                _next++;
                return true;
            }
        }
    }
}

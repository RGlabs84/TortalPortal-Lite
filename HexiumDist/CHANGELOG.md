# Changelog

## [1.1.2] - A Death No Longer Freezes the Server

### Fixed
- **When a player died, the whole server stood still for a moment.** To open a corpse gate the server looks for two good spots, one
  where the player wakes and one at the grave, and it did all of that in a single frame. On a small server that was a freeze
  of 160 to 470 ms, felt by everybody who was playing. Now the search takes about 2 ms of each frame and carries on in the next
  one until both spots are known, and the search itself costs a sixth to an eighth of what it did.
- **The gates stand exactly where they stood before.** The old and the new search were asked for the same 435 placements on a copy
  of a real world (beds, graves, bases, coasts, cliffs, deep sea, dungeons, lava, every biome): 435 of 435 are the same spot.

### Changed
- **The gate opens a little later than it did**: a fraction of a second on a fast machine, about a second and a half on a small server, two to
  three seconds for a grave far out at sea. Players rarely notice, because the search starts while they are still on
  the death screen. Both ends still appear together, in one moment.
- **What happens while the server is still looking:** the grave is emptied: no gate opens. The player dies again: it starts over for the new
  grave. The corpse run is switched off, or the server stops: the search is dropped, and the grave gets its gate when the corpse
  run or the server is back. The player logs off or walks away: the gate opens all the same.
- **Several graves at once** (after a restart, for example) get their gates one after another instead of all in one frame. Players
  who are on the server go first.

### Added
- **`SearchMsPerFrame`** (section `41 - Targeted: Corpse Run`, default 2, range 0.5 to 50): how many milliseconds of each frame the
  search may use. Higher opens the gate sooner, lower is lighter on the server. The spots are the same whatever it is set to.
- One log line per gate says what looking for the two spots cost.

### Package
- The files in the zip carry the time the package was made instead of 1 January 1980. With the old stamp, an update unzipped over the previous
  version could be listed by BepInEx under the previous version's number.

## [1.1.1]

### Changed
- **Valheim 1.0.32 is a verified build.** The reassert and repair passes run on 1.0.30, 1.0.31 and now 1.0.32. On 1.1.0 they
  refused on a 1.0.32 server, with one `[VersionMigration]` warning at boot, unless `AcceptUnverifiedBuild` was on; the census,
  health check and export kept running. Iron Gate's 1.0.32 hotfix changes no game code except its version number (checked on the
  Linux dedicated server's own files); the Peaceful and Dark Meadows fix is in the alt-biome data, which nothing in this mod reads.
  So the portal, ZDO and terrain data the mod works on are unchanged from 1.0.31. Nothing else in TortalPortal Lite changed.

## [1.1.0]

The corpse run catches up with the full TortalPortal (1.5.x to 1.6.5), cut down to what a server can do for the plain game.

### Added
- **The grave ward.** When a player lands at their grave through the corpse gate, the server puts vanilla's own Staff of
  Protection shield (`Staff_shield`) on them: `ArrivalWardMinutes` long (default 1, 0 = off; vanilla shields last whole
  minutes), soaking `ArrivalWardAbsorb` damage (default 10,000, so effectively unbreakable). It stops every blow, arrow, fall
  and drowning hit. It cannot end on a swing (no server can see one), and burning or poison already ticking still lands.
  Granted through the game's own `RPC_AddStatusEffect`, so players need nothing.

### Changed
- **The bed-side gate opens where the player really wakes.** The server waits (up to 60 s) for the respawn and anchors the
  gate at the new character's first position. Through 1.0.x it took "the most recently seen bed this player owns", and the
  game never clears a bed's owner, so a player with several claimed beds got whichever the sweep saw last.
- **The placement search widens once, to at most 100 m** (was twice, to 200 m), and skips a widening that would re-scan the
  same ground: shorter server hitches on a death in dense terrain.
- The toast now says to step into the arch, and "where you woke" instead of "at the world spawn".
- **Verified on Valheim 1.0.30 and 1.0.31.** Every patch target was checked against the 1.0.30 and 1.0.31 change notes; the
  only touched types are a private-to-public move and a network constant. Repairs refused on these builds until now.

### Fixed
- **Switching the corpse run off left its gates standing for good**: the engine just stopped, nothing tore them down, and
  after a restart they were permanent dead frames. Off now takes every gate down, and leftovers are still reaped.
- **The "most open spot" fallback ranked a flower as worse than a boulder** (the 2 m floor for small props dropped out when
  ranking), so a crowded spot could steer a gate into rocks. Ranking now keeps the floor.
- **A gate could be placed at the world origin** (usually open ocean) when no bed, temple or position was known. Now the
  raise waits and retries instead.
- **Re-mints were unlimited and a failed mint cost nothing**, so a broken prefab or a client sending destroys could loop for
  ever. Now at most 6 per gate, then it closes and the player is told.
- **A raise that failed 15 times was given up for the rest of the run.** Now 5 tries (2, 4, 6, 8 s apart), then the same
  grave is tried again a minute later.
- **The "gate opened" toast could go to the dying body** before respawn. It now waits until the player is up.

### Package
- The store page is rebuilt to README schema v3.1, and the package now carries `TortalPortalLite.pdb` (matching the DLL).
- One zip for Hexium and Thunderstore.

## [1.0.11]

### Changed
- **`1.0.21` added to the verified-build list.** An asmdiff of the 1.0.17 and 1.0.21 server assemblies (60 types changed, 7
  methods removed) was read against every Harmony target and game call this mod makes: none of them is a changed member. The
  only change on a type the mod patches is `ZNet.RPC_PeerInfo` (network version 40 to 41, which is what ServerSync's prefix sits
  on); `WearNTear` changed only its support cache, which the mod does not patch. `1.0.20` was never checked and is not on the list,
  so on 1.0.20 the reassert/repair passes still refuse unless `AcceptUnverifiedBuild` is on. See
  `Subsystems/Foundations/VersionMigration.cs`.
- **Rebuilt and checked against Valheim 1.0.21** (network version 41): a static reference check against both the client and
  dedicated-server assemblies, plus a headless 1.0.21 dedicated-server boot.
- Website link moved to https://www.rossgilsonlabs.dev.
- Needs BepInExPack Valheim 5.4.2360.
- No behaviour change on 1.0.17 or earlier.

## [1.0.10]

### Changed
- **`1.0.17` added to the verified-build list.** On 1.0.17 the version gate refused the reassert/repair
  passes ("outside this mod's verified build list") until it was added. An asmdiff of the 1.0.16 and
  1.0.17 server assemblies shows six changed types (`ItemDrop`, `ItemDrop.ItemData`, `Inventory`,
  `VariantDialog`, `Version`, `ZDOMan`) and no removed or re-signed member. The only one this mod calls into
  is `ZDOMan`, and its single change is the body of the private save helper `AddObjectsPerChunk`, which this
  mod neither patches nor calls; `Version` changed only in its `.cctor` (`CurrentVersion` = 1.0.17). See
  `Subsystems/Foundations/VersionMigration.cs`.
- **Rebuilt against Valheim 1.0.17** (client build 25730771 / dedicated server build 25730807, network
  version 40, unchanged from 1.0.16) and re-verified: a static reference check against both the client and
  dedicated-server assemblies, plus a headless 1.0.17 dedicated-server boot.
- No behaviour change on 1.0.16 or earlier. Includes the 1.0.9 portal-cap fix below for any server still
  on 1.0.8.

## [1.0.9]

Server-Enforced Portal Caps (feature 10) now removes the portal that was just built, never an older
one, and never touches a portal that already exists.

### Fixed

- **A player at the cap lost their *other* portals and kept the new one.** The engine chose its victims
  by sorting each creator's portals on `ZDO.DataRevision` and taking the highest, on the belief that it
  is a creation-time proxy. It is a per-ZDO write counter - `ZDO.IncreaseDataRevision` is
  `DataRevision++` (`:73879`) and `ZDO.Load` resets it to 0 (`:74601`) - so a portal that has been
  tagged and paired outranks one placed a second ago. On the live server a player already holding 12
  who built three more in a few seconds lost a portal built 14 minutes earlier, then one built about two
  hours earlier, and only then the portal they had just placed. The players' report was exactly this:
  "it destroys your other portals rather than preventing you from building".

### Changed

- **A portal is judged once, when it first appears.** `PortalCapTracker` keeps the set of portals it
  has already seen. A portal that first shows up while its creator already holds `cap` of them is the
  one removed; when several arrive together the first-built is kept. Nothing is ranked any more, so an
  existing portal can never be picked. (A stock client still cannot be stopped from placing the piece -
  it builds locally and the server only sees the ZDO arrive - so removing it about a second later is
  the server-side form of "you can't build another".)
- **Existing portals are never removed.** Switching the cap on, lowering it, or restarting with
  someone already over it used to destroy the excess; now that player just can't build more until they
  are back under the cap. Everything present when watching starts counts as already existing: the first
  census snapshot after startup, a cap switched off and on again, a gap of 15 s or more between engine
  updates, and any snapshot taken while no player is connected. The log says how many portals it is
  watching and names any creator already over the cap.
- **The message says what happened:** "Portal limit reached (12 of 12). The portal you just built was
  removed - dismantle an old one to make room." (was "Your newest extra portal was removed."). One
  message per burst, and the removal log line now carries the portal's tag.
- **Each census snapshot is evaluated once** instead of re-tallied on nearly every frame (the
  `RpcZdoDataHook` fast path fires after every incoming ZDO packet, and the old sweep rebuilt its
  per-creator lists each time). Counting is unchanged: every portal in the census, charged to its
  `s_creator`; a linked pair is two; portals with no creator are not counted.

## [1.0.8]

Corpse-Run Gate (feature 11) hardened on both of its promises: both ends always appear, and neither
end can be destroyed.

### Fixed

- **The bed-side gate was being destroyed within seconds of every death, by this mod and vanilla
  working against each other.** Vanilla's own `Game.ConnectPortals` reconciler tears down any portal
  link whose partner points at `None` (`:100474-100481`), and a one-way gate's grave-side end points at
  `None` *by design* - so within 5 s of every raise vanilla cleared the origin's connection, and the
  phantom factory's generic "connection target is gone, reap the phantom" rule then deleted the
  bed-side portal outright. Both halves are fixed: the ends are minted `TPL_engineowned` so the generic
  sweep leaves them to the engine that owns them, and the one-way link is re-asserted from a
  `Game.ConnectPortals` **postfix** - synchronously, inside vanilla's own call, so the intermediate
  disconnected state is never sent to a client.
- **Only the grave-side end was protected.** The bed-side end was an ordinary phantom, so
  `ZDOMan.ReleaseNearbyZDOS` handed it to whichever player was nearby every 2 s and it took damage like
  any other piece. Both ends are now registered with the new `TargetedPortalProtection`.
- **Nothing stopped a client from deleting a gate.** `ZDOMan.RPC_DestroyZDO` applies whatever ZDOIDs a
  client sends it with no sender check, and `ZDOMan.DestroyZDO` broadcasts a removal to every client
  whenever the server itself owns the ZDO - either one deleted a corpse-run portal outright, with health
  and ownership irrelevant. The mod already had the right primitive (`Core/Hooks/HandleDestroyedZdoHook`)
  but only `AuditEngine` was registered against it, observe-only. Both removal paths are now vetoed for a
  protected portal, and a blocked removal force-sends the ZDO so the client that had already dropped its
  local copy gets the portal back.
- **A death could be dropped silently and never retried.** `RaiseGate` returned without a word if the
  tombstone had gone invalid in the 3 s settle window, and a failed mint logged an error and gave up -
  in both cases after the death had already been recorded as seen, so it was never reconsidered. Raises
  are now retried with backoff, and a death is only marked handled once a gate genuinely stands.
- **A death was only noticed while the player was connected.** Detection now runs off the tombstone
  table instead of the connected-player list, so dying and immediately disconnecting still produces a
  gate - standing and waiting, with the notification deferred until the player is back.
- **Nothing re-built an end that went missing.** The maintenance pass only ever looked at the
  destination, and only when its ZDO was still valid. It now checks both ends every pass and re-mints
  whichever one is gone, at the position it was placed at, re-linking and re-asserting afterwards.
- **`ResolveOrigin` could return `(0,0,0)`** - open ocean on most seeds - for a player with no claimed
  bed when the Start Temple could not be resolved. It now falls back to the player's last known
  position, and says so.
- **Gates expired mid-run.** `TtlMinutes` defaulted to 30, which is shorter than a deep Mistlands or
  Ashlands corpse run. Replaced by `GateTtlMinutes`, default `0` = no limit, so a gate lives exactly as
  long as the grave does. (A new key rather than a new default: BepInEx keeps whatever value an existing
  `.cfg` already holds, so a changed default never reaches a server that has run before.)

### Changed

- **Damage immunity is now argued from where damage is actually arbitrated, and enforced in four
  independent places.** Every damage source in the game - melee, arrows, a troll's AoE swing, an `Aoe`
  component's fire damage-over-time - ends at `WearNTear.Damage(HitData)`, whose entire body is
  `m_nview.InvokeRPC("RPC_Damage", hit)` (`:150275`), and `ZNetView.InvokeRPC` routes to
  `m_zdo.GetOwner()` (`:82901`). `ZRoutedRpc.HandleRoutedRPC` then drops the call outright when
  `ZNetScene.FindInstance` finds no object (`:83692-83711`). A dedicated server pins its reference
  position at `(1e6,0,1e6)` every physics tick (`:100340`) and so never instantiates anything at a real
  player coordinate: a portal ZDO the server owns receives every damage call aimed at it and discards
  100% of them, with no health threshold involved. So the mod (1) holds server ownership against
  `ReleaseNearbyZDOS`, (2) vetoes both removal paths, (3) no-ops every `WearNTear` entry point that can
  lower health or destroy the piece, for the case where a server does hold an instance, and (4) keeps the
  1e9 health and wear-immunity field overrides for the window where a client holds a copy. De-targeting
  (`Piece.m_randomTarget`/`m_primaryTarget`) is retained but is now documented as a courtesy, not a
  defence - it never stopped area damage.
- **A watchdog now counts what it had to fix**, and a status line every 5 minutes reports both ends
  standing plus every damage call, removal and ownership steal the protection refused. "Is anything
  getting through" is an answerable question instead of a guess.
- **`ClearanceMeters` is a preference, scanned in descending tiers, instead of all-or-nothing.** On the
  live server 40 of 40 logged placements came back `Compromise` and not one reached `Clear`: at
  `ClearanceMeters=15` (and at the 10 m default) nowhere in a Valheim forest has that much room from
  every tree, rock and building piece, so every gate fell through to a last-ditch "most open spot" that
  weighs a metre of room against thirty metres of walking - which is how gates ended up 26-40 m from the
  bed they were meant to stand beside, and why the warning it logged every single time carried no signal.
  The search now tries the configured clearance, then progressively smaller requirements, and takes the
  closest spot honouring the best one available, never accepting less than the new `MinRoomMeters` hard
  floor while any spot in range can meet it - widening the search radius (up to 4x, capped at 200 m)
  first. New `Reduced` quality for "met a smaller requirement in full", so a warning again means
  something. Log lines now read as room actually obtained versus room needed.
- **Death-detection latency cut from tens of seconds to a tick or two.** Respawning destroys the
  player's character ZDO and mints a new one (`Game._RequestRespawn` :100278-100293), so a character that
  is replaced or disappears opens a short watch that scans the player's last known position - which is
  where a fresh tombstone is - instead of waiting for the paced background sweep's cursor to come round.
  That sweep's own budget went from 20 to 48 sectors per tick.
- New config in section `41 - Targeted: Corpse Run`: `MinRoomMeters` (default 2), `MaxGraveAgeMinutes`
  (default 0 = no limit), `GateTtlMinutes` (default 0 = no limit, replaces `TtlMinutes`).

### Known gaps

- `Core/Hooks/RpcZdoDataHook`'s leading-ZDOID capture reads the `int` count field that
  `ZDOMan.RPC_ZDOData` writes first (`:77133`), not a ZDOID, so the value it hands its postfix handlers is
  garbage. Nothing in the corpse-run path depends on it; `AuditEngine` is the only consumer. Left alone
  in this release rather than changed blind.
- Older `Subsystems/Foundations/` doc comments still cite 1.0.12 decompile line numbers, now ~32-43
  lines low against 1.0.15/1.0.16.

## [1.0.7]

### Changed
- **`1.0.16` added to the verified-build list.** An asmdiff of the 1.0.15 and 1.0.16 server assemblies
  shows every type this mod patches or calls (`Game`, `ZDOMan`, `ZDO`, `ZDOExtraData`, `ZDOVars`,
  `ZRoutedRpc`, `ZRpc`, `ZNetScene`, `ZNetView`, `TeleportWorld`, `ZDOID`, `ZPackage`, `ZNet`,
  `FejdStartup`) is unchanged; of the 19 types that did change, only `TerrainComp` is one this mod has
  any relationship with (`TargetedGroundProbe` reads the `_TerrainCompiler` wire format directly rather
  than calling the class), and the changed members (`Awake`, `ApplyOperation`, `PaintCleared`, `.cctor`)
  are not `Load`/`Save`/`ApplyToHeightmap`, the ones that format depends on. See
  `Subsystems/Foundations/VersionMigration.cs`.
- **Rebuilt against Valheim 1.0.16** (client build 25527674 / dedicated server build 25527701, network
  version 40, unchanged from 1.0.15) and re-verified: a static reference check against both the client
  and dedicated-server assemblies, and a headless 1.0.16 dedicated-server boot.

## [1.0.6]

### Fixed
- **A modded client was kicked for not having TortalPortalLite installed — a server-only mod.**
  (`Plugin.cs` `ConfigSync` initializer.) The plugin set `DisplayName`, `CurrentVersion` and
  `MinimumRequiredVersion` on its `ConfigSync` but never `ModRequired`, which ServerSync defaults
  to `true` (`ServerSync.cs:1148`). `GetFailedServer` fails every check where
  `ModRequired && !ValidatedClients.Contains(rpc)` (`ServerSync.cs:1248`), and a client without
  the DLL never validates, so it was disconnected with `ConnectionStatus.ErrorVersion` naming this
  mod. A vanilla client has no ServerSync and sends no version list, so the check never ran and
  the bug stayed invisible on vanilla servers; it only bites a modded client whose pack correctly
  omits the server-side mods. `ModRequired = false` is now set explicitly. `MinimumRequiredVersion`
  stays: not required, but a client that does load it must match versions.

## [1.0.5]

### Fixed
- **Automatic repair never ran on Valheim 1.0.15 — and said so every five minutes.** `1.0.15` was
  outside the verified-build list, so with `AutoRepair = true` every scheduled `--apply` pass was
  refused by the Version Migration gate and the identical refusal line was logged each interval
  (230 times on one server). `1.0.15` is now verified: a per-class diff of the decompiled 1.0.12 and
  1.0.15 server assemblies shows the entire portal write path (`Game`, `ZDOMan`, `ZDO`,
  `ZDOExtraData`, `ZDOVars`, `ZRoutedRpc`, `ZNetScene`, `TeleportWorld`) is byte-identical, and the
  classes that did change (`Terminal`, `ZNet`, `TerrainComp`, `Inventory`, `Piece`, `Player`,
  `Character`) changed outside every member this mod patches or calls.

### Changed
- **The automatic repair pass now idles quietly while the destructive gate is closed.** It logs one
  warning explaining why (and what to do about it) the first time a scheduled `--apply` pass would
  be refused, skips silently after that, and logs a "resumed" line the moment the gate opens —
  whether by `AcceptUnverifiedBuild` hot-reloading, `DryRunDefault` flipping to report-only, or a
  future build being verified. The console/RemoteCommand `repair --apply` verb still refuses with
  its full message every time it's asked.

## [1.0.4]

### Fixed
- **Corpse-run gates no longer spawn inside rocks, trees or buildings.** The 1.0.3 scanner measured
  clearance 1.3 m from each object's ZDO *pivot*, so a black-forest boulder whose pivot sat 4 m away
  but whose mesh spanned 8 m passed as "clear" and gates were planted inside rock walls. Every
  obstacle is now a disc sized from the prefab's real collider extents (read off the prefab asset
  and scaled by the object's stored scale), generated locations count with their exterior radius
  (their static geometry has no ZDOs), and clearance is measured edge-to-edge from the portal
  frame. Creatures, items, projectiles and the tombstone itself are not obstacles.
- **Gates sit on the real ground.** Height now comes from a headless re-run of the client's own
  heightmap build — `HeightmapBuilder.Build`'s corner-biome blending plus the zone's
  `_TerrainCompiler` terraforming deltas — instead of `WorldGenerator.GetHeight`, which returns the
  un-blended single-biome height and knows nothing about hoe/pickaxe work; at biome borders and on
  levelled bases that was metres off. The pivot, the frame's four base corners and a 2 m ring of
  surroundings must all be dry, lava-free, level and contiguous.
- **A death inside a dungeon** re-anchors the grave-side gate to the dungeon's exterior entrance
  (same 64 m zone as the interior) instead of inside a room wall; the player is told.
- **Stray gates after a restart** — gate bookkeeping lived only in memory while the portal ZDOs
  persist, so every restart with an unrecovered tombstone left the old pair standing and raised a
  second. Any corpse-run portal the running server did not raise is now reaped.
- **Both ends of one gate can no longer share a clearing** when a player dies beside their own bed.
- A new tombstone now gets 3 s to stop falling/sliding before its position is used.

### Added
- `ClearanceMeters` (section `41 - Targeted: Corpse Run`, default `10`, range `1`–`30`): edge-to-edge
  room every gate (both ends) must have from every tree, rock, building piece, portal and location.
  Sub-metre props (mushrooms, flowers, berry bushes) only need 2 m. When nothing inside the search
  radius honours it, the most open dry spot found is used and the server log says so — with
  distance, nearest obstacle and shortfall — so you can widen the search.
- `SearchRadiusMeters` (same section, default `40`, range `5`–`150`) **replaces** 1.0.3's
  `MaxOffsetMeters` (default 8, which could never satisfy a 10 m clearance; the rename stops a saved
  `MaxOffsetMeters = 8` from silently capping the new search). The scan is rings outward, so the gate
  still lands as close to the grave as the clearance allows; the search also auto-extends past any
  obstacle that covers the anchor itself (a death inside the start temple or a ruin).
- One `[CorpseRun]` log line per gate end on every death: quality (`Clear` / `Compromise` /
  `WaterSurface` / `LastResort`), position, distance, slope, margin vs nearest obstacle, the
  obstacle census, and the anchor's height above the modelled ground as a sanity readout.

### Changed
- `28 - Targeted: Bed` / `OffsetMeters` and `41` / `OffsetMeters` are now the *minimum* distance
  from the bed / tombstone (ranges widened to 1–20); the maximum is `SearchRadiusMeters`.
- Bed-side gates no longer accept underwater ground; an over-water bed gets a shoreline spot or a
  surface-floating gate like any ocean death.
- The death toast reads "near your bed" / "at the world spawn" and mentions when the grave gate
  exits at a dungeon entrance.

## [1.0.3]

### Added
- **Configurable Corpse-Run Offset (`CorpseRunMaxOffsetMeters`).** Added `CorpseRunMaxOffsetMeters`
  (default `8.0`, range `3.0`–`25.0` meters) to config section `41 - Targeted: Corpse Run`, governing
  the outer radius searched when seeking unobstructed ground for the recovery gate.

### Improved
- **Intelligent Corpse-Run Gate Placement.** Replaced simple fixed-offset positioning with an
  adaptive concentric-ring clearance algorithm adapted from Wonderland's starting grant placement:
  - Concentric scanning rings (2.5m, 4.0m, 6.0m, up to `CorpseRunMaxOffsetMeters`) testing angular
    candidate points around the tombstone or player bed.
  - Multi-directional slope and clearance checks rejecting steep drop-offs, cliffs, and walls.
  - Proximity collision checks against trees, rocks, buildings, and existing structures via
    `ZdoSpatialQuery.FindNear` ensuring a 2.5m clear buffer.
  - Shoreline and water handling ensuring the portal never spawns submerged under water while
    gracefully accommodating coastal beach ground above the waterline.
  - Interior dungeon detection: preserves elevated interior elevations (`y > 1000m`) without
    snapping down to exterior world heightmap levels.
  - Automatic yaw alignment orienting the destination portal to face directly toward the tombstone
    upon arrival.

### Changed
- **Indestructible Tombstone Recovery Portal.** Prevented monsters and world damage from destroying
  the corpse-run destination portal at the grave before the player can retrieve their gear:
  - Mob AI de-targeting: sets Piece `m_randomTarget = false` and `m_primaryTarget = false` so mobs
    ignore the portal and do not agro or attack it.
  - Full client damage immunity: configures `WearNTear` fields on the portal ZDO with immune damage
    modifiers across all physical and elemental damage types, disables structural support wear, and
    sets health to 1,000,000,000 HP.
  - Server ownership pinning: patches `ZDO.SetOwner` and `ZDO.SetOwnerInternal` to keep the destination
    portal pinned to the dedicated server (ZDO owner 0L). Because Valheim clients only execute and
    broadcast damage to objects they own, unowned server pieces drop client-side monster attack damage.
  - Autonomous health watchdog: a 2-second background check ensures any transient damage is
    immediately healed until the grave is claimed or the TTL expires.

## [1.0.2]

### Fixed
- **Version Migration falsely flagged verified builds as unverified.** The running-build check
  compared `Version.GetVersionString()` — which carries a platform prefix on some builds (`l-1.0.12`
  on Steam Linux, `dw-`/`dl-` on Deck, `ms-` on Microsoft Store) — against the bare `1.0.12` in the
  verified list, so it never matched. Now compares `Version.CurrentVersion` (bare major.minor.patch);
  the prefixed string is still logged for humans.
- **Version Migration always reported the portal-prefab registry as empty.** The
  `Game.instance.PortalPrefabHash` check ran during the plugin's own Awake, before the game's `Game`
  object exists — so it always failed, and `repair --apply` was permanently refused regardless of
  `AcceptUnverifiedBuild`. The check now runs once on the first tick `Game.instance` exists (which
  `Game.Awake` populates synchronously), logs the verified prefab count, and only errors on a
  genuinely empty registry.

## [1.0.1]

### Added
- **BarrkBOT Portal Export.** Writes `barrkbot_portals.json` — per-player portal counts, cap/over-cap
  flags, and world totals — atomically to `BepInEx/config/TortalPortalLite/`, on a floor of once
  every 60 seconds, built directly against BarrkBOT's own published ingestion contract (no HTTP, no
  webhook, no auth — file-only; BarrkBOT reads, it never writes). Force an immediate rewrite with
  `removekey tpl barrkbot`. Config section `84 - Ops: BarrkBot Export` (`Enabled`, `IntervalSeconds`).

## [1.0.0]

### Added
- **Phantom Anchor Fabrication.** An admin declares a named "phantom anchor" — a destination point
  with no real player-built portal behind it — in `routing.json`'s `phantomAnchors` section (fields:
  `Name`, `Position` `{X,Y,Z}`, `RotationY`, `Void`). `Void:true` makes it invisible and non-portal;
  `Void:false` makes it a real, visible portal anchor. The server creates and maintains it
  automatically, so Sealed Gates and Parked Terminals have somewhere to point that nobody has to
  physically build.
- **Progression-Gated Sealed Gate.** A portal that resolves to nothing until a named global key (a
  boss defeat, or a custom flag) becomes true, then opens to its declared destination. Declared in
  `routing.json`'s `sealedGates` section (`Name`, `Position`, `GlobalKey`, `Destination`,
  `SealedTag`, `OpenTag`). Config section `11 - Routing: Schedules and Conditions`, key
  `SealedGateEvalSeconds` controls how often the global key is re-checked (default 1s).
- **HealthScan.** A background pass (config section `4 - Foundations: Health`,
  `HealthIntervalSeconds`, default 30s) that flags odd-count same-tag portal groups — which always
  leave one permanently orphaned by vanilla's own pairwise-only pairing — and stale dangling
  connections. It deliberately does not flag a portal whose one-way connection is intentional, like
  the Corpse-Run Gate below; those are a designed feature, not a defect, and are excluded from this
  report.
- **Repair.** Turns HealthScan's findings into safe, bounded, reversible fixes — retag an orphaned
  portal, clear a dangling link. Dry-run by default (config section `5 - Foundations: Repair`,
  `RepairDryRunDefault`), reporting what it would do; run `removekey tpl repair --apply` to actually
  write the fixes. It automatically snapshots the world's portal state first, so `restore` can
  always undo the whole batch.
- **Metrics.** Portal counts (total/connected/managed), per-tag/per-biome/per-builder breakdowns,
  and a position-based heuristic for transit counts and "top routes," read via
  `removekey tpl metrics`. Config section `7 - Foundations: Metrics`.
- **Version Migration.** A boot-time safety check: is this a Valheim build the mod has actually been
  verified against, and does the game's own portal-prefab registry look intact. If either check
  fails, destructive passes (`repair --apply`) refuse to run rather than risk corrupting the world,
  unless an admin explicitly opts in via `GlobalConfig.AcceptUnverifiedBuild`.
- **Compat.** `removekey tpl compat` reports which Harmony patches exist on the handful of vanilla
  methods this mod also touches, so "my portals keep unpairing" support questions have one command's
  worth of answer. It also runs an explicit, named check against two specific sibling mods this
  server is expected to run alongside — Wonderland and GetOffMyLawn. Both were read directly: both
  patch `ZDO.SetOwner`, but both vetoes are scoped only to their own tracked objects (Wonderland's
  buoyant water items, GetOffMyLawn's ward-held building pieces) and never fire on a portal ZDO —
  confirmed no interference.
- **Architecture.** Not a player-facing feature — this is the subsystem/registry/tick-order design
  the whole mod is built on: Census first, then Audit, then HealthScan, and so on, each with disjoint
  write ownership over the portal data it touches.
- **The Ore Gate.** A per-portal upgrade, declared in `economy.json`'s `oreGates` section (`Portal`
  position, `AllowAllItems` bool, default `true`, optional `ExitDistance` float) that lets
  ore/metal actually pass through that specific gate and/or extends how far in front of it a
  traveller steps out. A real, vanilla-client-honoured gameplay perk written directly onto that one
  portal's data, not a global setting.
- **Server-Enforced Portal Caps.** An optional per-player portal limit (config section
  `155 - WildcardB: Portal Caps`, `PortalCapEnabled`, off by default, `PortalCapPerCreator`, default
  6). Once a player's live portal count exceeds the cap, their newest excess portals are destroyed
  automatically and they're toasted about it — genuinely unbypassable by an unmodified client,
  unlike a client-side placement limit.
- **Corpse-Run Gate.** On a tracked player's death, the server automatically raises a private,
  temporary portal near their claimed bed (or the world spawn if they have none) leading straight to
  their tombstone, so gear recovery doesn't mean a bare-handed run back into danger. This is a
  genuine one-way trip by design, not a round-trip pair — there is no automatic portal back from the
  grave to the bed. The gate self-destroys once the grave is emptied/despawned or after a
  configurable TTL (config section `41 - Targeted: Corpse Run`, `CorpseRunTtlMinutes`, default 30).
- **DestinationPrewarm.** An always-on safety net: the instant any managed portal's destination
  changes, nearby players' clients are immediately force-sent the new destination data, so a
  re-point is never followed by someone walking through into a "dead" transit because their client
  hadn't received the update yet. Config section `16 - Routing: Delivery Pipeline`, `PrewarmRadius`,
  default 30m.
- **Fast-Transit Mode (and Parked Terminal).** A managed portal kept permanently "unconnected" on
  purpose; instead of the normal portal-connection walk-through, the server itself detects a player
  stepping up to it and teleports them directly. Fast-Transit is the quicker variant (roughly 2-4
  second fade instead of vanilla's roughly 8 second swirl), used once the destination zone is
  confirmed already generated and safe to land in — otherwise it automatically falls back to the
  normal, slower transit rather than risking a bad landing. Declared in `routing.json`'s
  `parkedTerminals` section (`Distant:false` = Fast-Transit, `Distant:true` = the plain Parked
  Terminal base mechanism).
- **Live Portal Markers.** Any portal named with a leading `#` in vanilla's own rename box gets a
  removable, labelled marker on every connected player's map, via vanilla's own persistent-event
  system — the marker disappears the moment the portal is renamed away from it. Off by default
  (`LiveMarkersEnabled`, config section `40 - Ux: Advanced Schemes`).

### Notes
- This release is the result of narrowing a much larger internal research catalog — 263 candidate
  portal mechanisms explored during R&D — down to exactly the 14 features above for the shipped
  product. Everything else was removed from the codebase entirely, not merely disabled.

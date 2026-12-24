<!--
  SOURCE of the store README (README schema v3.1). Edit THIS file, then run:  python3 tools/fold.py
  The fold forges HexiumDist/README.md from it with ../libs-Tools/readme-forge/forge_readme.py. Never edit that output.
  Numbers that live in the code come from readme_gen.py ({{gen ...}}); every setting goes through {{key ...}}.
-->
# 🌀 TortalPortal Lite

{{rune ᛉ | TORTALPORTAL LITE | THE SERVER GUARDS EVERY GATE | 16a34a}}
{{badge VERSION | {{version}} | 8b1e1e}}
{{badge SERVER ONLY | NOTHING FOR PLAYERS TO INSTALL | 1f4e79}}

| 💀 **Corpse run** | 🛡️ **Grave ward** | 🎮 **Crossplay** | 🧰 **0 installs** |
|:-:|:-:|:-:|:-:|
| a gate to your grave | a shield as you land | PC, Xbox, PlayStation | players add nothing |

> *"The dead do not choose where they wake, and they do not choose how far the walk back is. The keeper of the gates does. He was never asked to be kind. He was asked to be there."*

### Portals that work for everyone on your server, and nobody installs a thing.

TortalPortal Lite runs entirely on the dedicated server. It works on the world's own data, so Steam, Xbox and PlayStation players in a crossplay world all get the same gates with the plain game.

Die, and a gate to your grave opens where you wake up, with a shield waiting at the other end. Seal gates until a boss falls, give one gate the right to carry ore, cap how many portals a player may build, and let the server check and repair its own portal network.

---

{{rune ᛞ | NEW IN 1.1.0 | THE GRAVE WARD | 8b1e1e}}

**Step out of your corpse gate and a shield is already on you. Gear up before what killed you gets a second go.**

| You | It |
|---|---|
| **land at your grave** through your corpse gate | the server puts the Staff of Protection's shield on you for {{key ArrivalWardMinutes}} minute(s), soaking {{key ArrivalWardAbsorb}} damage: blows, arrows, falls and drowning |
| **woke at a different bed than last time** | the gate now opens where you really woke, not at whichever of your beds the server saw last |
| **play on a small server** | since 1.1.2 a death no longer freezes the game for everyone: the server looks for the gate's two spots a little at a time instead of all in one go |
| **run a server that switches the corpse run off** | every standing gate comes down at once; none are left behind as dead frames |
| **run Valheim 1.0.30, 1.0.31 or 1.0.32** | the health check and repairs run: all three are on the verified list (1.0.32 since 1.1.1) |

🔹 Also: placement no longer steers a gate into rocks to dodge flowers, the search widens once instead of twice (shorter hitches on a death), and a gate is never placed at the world origin.

---

{{rune ᚾ | BEFORE YOU INSTALL | READ THIS | b8860b}}

| | If… | Then… |
|---|---|---|
| 🏰 | you run a **dedicated server** | install it there only. Players install nothing, on any platform. |
| ⚠️ | you also run the full **TortalPortal** | pick one. Both raise corpse gates and both take over portals. |
| 🛡️ | you want the grave ward | it is vanilla's own shield, granted by the server: it lasts whole minutes, it does not end when you swing, and burning or poison already on you keeps ticking |
| 🚦 | a Valheim update lands before this mod's next release | repairs refuse to write on a build the mod has not been checked against (verified up to 1.0.32). {{key AcceptUnverifiedBuild}} overrides it, at your own risk. |

---

{{rune ᛇ | I | THE CORPSE RUN | 16a34a}}

**Die, and a gate to your grave opens where you wake up.**

| You | It |
|---|---|
| 💀 **die** | the server raises a gate where you wake (your bed, or the start temple) leading straight to your tombstone |
| 🚶 **step into the arch** | you are sent to your grave; the trip is one way, so there is no free ride home |
| 🛡️ **land at the grave** | the grave ward shield is on you for {{key ArrivalWardMinutes}} minute(s) |
| ⚰️ **empty your grave** | both ends close |
| 🔌 **log off before the gate opens** | it still opens, and you are told when you come back |
| 🌊 **die at sea or in a dungeon** | the grave end floats on the water, or opens at the dungeon's entrance |

<details>
<summary>📖 <b>Read the saga</b> — how both ends find room, and why nothing breaks them</summary>

**Placed with real clearance.** The server scans outward in 1 m rings for a spot with {{key ClearanceMeters}} of room, measured edge to edge from every tree, boulder, building piece, portal and generated location, using each object's real size rather than its centre. That figure is a preference: in a forest it steps down and takes the closest spot with the most room that patch of map can give, never below {{key MinRoomMeters}}, and it widens the search once before it settles for less.

**A little at a time.** The search takes only a small slice of each server frame ({{key SearchMsPerFrame}}) and carries on in the next, so nobody feels a death. The gate opens when both spots are known, usually before you have woken up.

**On the real ground.** The height comes from the game's own terrain recipe, terraforming included, re-run on the server, so a gate beside a bed on a levelled base stands on the floor. The frame's corners and surroundings are checked so it neither floats off a slope nor wedges against a cliff.

**Where you really wake.** A player with several claimed beds wakes at one of them, and the gate goes there: the server waits for your respawn and reads where you appeared.

**Nothing can destroy them.** The server owns both ends and keeps them: every hit, a troll's swing or a fire included, is sent to the server and thrown away. Both ways of deleting a portal are refused, hammer removal is blocked, and a watchdog puts health and ownership back and counts every time it had to. Every 5 minutes the log says both ends still stand.

**Never left behind.** A gate from an earlier run is reaped at startup, an end that goes missing is rebuilt where it stood, and switching the corpse run off takes every gate down.

</details>

---

{{rune ᚱ | II | ROADS THE SERVER BUILDS | 16a34a}}

**Gates declared in a file, kept by the server, honoured by the plain game.**

| You | It |
|---|---|
| ⚓ **declare a phantom anchor** in `routing.json` | the server raises and keeps a gate there, or an invisible destination point, with nobody carrying stone out to build it |
| 🔒 **declare a sealed gate** | it leads nowhere until a world key is set (a boss defeated, or any flag you choose), then opens to its destination |
| 🚄 **declare a parked terminal** | the server walks players through it: a fast 2 to 4 s fade when the far side is ready, the normal trip when it is not |
| 🪨 **give one gate an ore permit** in `economy.json` | ore and metal pass through that gate only, with an optional longer step-out |
| 📡 **re-point a gate** | the new destination is pushed to nearby players at once ({{key PrewarmRadius}}), so nobody walks into a dead gate |

---

{{rune ᚨ | III | MARKS ON THE MAP | 16a34a}}

**Name a portal with a leading `#` and it gets a marker on every player's map.**

| You | It |
|---|---|
| 📍 **rename a gate `#Market`** in vanilla's own rename box | every connected player sees a labelled marker there |
| ✏️ **rename it without the `#`** | the marker goes away again |
| ⚙️ **turn it on** | {{key LiveMarkersEnabled}} (off by default); it rides the game's own event system, so keep {{key LiveMarkersRadius}} small |

---

{{rune ᛏ | IV | THE SERVER KEEPS THE LAW | 16a34a}}

**Limits a plain client cannot dodge, and a portal network that checks itself.**

| The law | What it means |
|---|---|
| 🚧 **Portal caps** | section 155 {{key Enabled}} + {{key PerCreatorCap}}: a portal built over the cap is removed a second later and the builder is told; standing portals are never touched |
| 🩺 **A health check** | every 30 s the server looks for gates vanilla leaves broken: odd groups that share a tag, and links pointing at nothing |
| 🩹 **Undoable repairs** | a dry run unless you say apply; a snapshot is taken first so a restore puts it all back |
| 📊 **Metrics** | portal counts by tag, biome and builder, and the busiest routes |
| 📤 **A feed for your bot** | `barrkbot_portals.json`: portals per player, who is over the cap, world totals |

---

{{rune ᛃ | THE LEDGER | CORPSE RUN DEFAULTS | 3d3d3d}}

**What the corpse run is set to out of the box.** All set on the server.

{{gen ledger}}

---

{{rune ᚠ | THE TOOLBOX | QUICK START · COMMANDS | 1b1b1b | 8b1e1e | e8c35a}}

**First ten minutes:** drop `TortalPortalLite.dll` into the server's `BepInEx/plugins` → restart → die somewhere safe and walk into the gate by your bed → run `removekey tpl status` as an admin to see what it is doing.

<details>
<summary>🛠️ <b>Admin commands</b> — typed in the in-game console (F5) or chat as an admin</summary>

Every command is `removekey tpl <verb>`, which rides vanilla's own remote-command channel, so no client mod is needed to drive it.

| Verb | Does |
|---|---|
| `status` · `list` · `help` | the mod's state, every portal it manages, every verb |
| `health` | runs the health check now |
| `repair` · `repair --apply` | lists what a repair would do; does it, after a snapshot |
| `snapshot [name]` · `snapshots` · `restore <name> [--recreate]` | save, list and restore the portal network |
| `lock <x> <y> <z>` · `unlock <x> <y> <z>` | keep one gate out of automated passes |
| `report <x> <y> <z>` | everything about one gate |
| `metrics` · `compat` · `barrkbot` | counts and routes; which other mods patch the same methods; rewrite the bot feed now |
| `uninstall --clean-keys` | clears the mod's own data before you remove it |

</details>

<details>
<summary>🛠️ <b>Declare gates in a file</b> — routing.json and economy.json</summary>

Both sit beside the server's config and are read live.

| File | Section | Declares |
|---|---|---|
| `routing.json` | `phantomAnchors` | `Name`, `Position`, `RotationY`, `Void` (true = an invisible point, false = a real gate) |
| `routing.json` | `sealedGates` | `Name`, `Position`, `GlobalKey`, `Destination`, `SealedTag`, `OpenTag` |
| `routing.json` | `parkedTerminals` | `Distant: false` = fast transit, `true` = the plain parked terminal |
| `economy.json` | `oreGates` | `AllowAllItems`, optional `ExitDistance`, against one gate's position |

</details>

---

{{rune ᚷ | MULTIPLAYER | WHO NEEDS WHAT | 1f4e79}}

| 🌍 Works with vanilla players | 🏰 Needs it on the server | 🤝 Needs it on both ends |
|---|---|---|
| everything: every player, PC or console, uses the plain game | everything: it is a server-only mod | nothing |

**Versions:** players never need it, so there is nothing to match. Keep the server on a build the mod has been checked against.

---

{{rune ᛗ | COMPATIBILITY | OTHER MODS | 2e5e3a}}

| Mod | How they get on |
|---|---|
| ⚠️ **TortalPortal (the full mod)** | do not run both: two corpse runs and two takeovers of every portal |
| **Wonderland**, **GetOffMyLawn** | read and checked: both touch portal ownership only for their own objects; `removekey tpl compat` shows it |
| **Client mods** | none needed; players with mods are unaffected |

---

{{rune ᛚ | SETTINGS | SERVER CONFIG | b8860b}}

`BepInEx/config/wubarrk.tortalportallite.cfg` **on the server**, read live (checked every 5 s, no restart). `routing.json` and `economy.json` sit beside it.

<details>
<summary>🔒 <b>Server</b> — every setting lives on the server</summary>

| Section | Settings |
|---|---|
| 1 - General | {{key Enabled}} · {{key AcceptUnverifiedBuild}} · {{key VerboseLogging}} · {{key HeartbeatEnabled}} · {{key HeartbeatIntervalMinutes}} |
| 41 - Corpse Run | {{key Enabled}} · {{key ArrivalWardMinutes}} · {{key ArrivalWardAbsorb}} · {{key ClearanceMeters}} · {{key MinRoomMeters}} · {{key SearchRadiusMeters}} · {{key SearchMsPerFrame}} · {{key OffsetMeters}} · {{key GateTtlMinutes}} · {{key MaxGraveAgeMinutes}} |
| 28 - Bed | {{key OffsetMeters}}: how close to the bed the gate may stand |
| 20 - Gate build | {{key MaintenanceIntervalSeconds}} · {{key LockPhantomPieceRemoval}} · {{key PhantomHealthOverride}} · {{key PhantomExitDistance}} |
| 4 / 5 - Health and repair | {{key IntervalSeconds}} · {{key AutoRepair}} · {{key DryRunDefault}} · {{key MaxActionsPerRun}} |
| 11 / 16 - Routing | {{key SealedGateEvalSeconds}} · {{key PrewarmRadius}} · {{key FastTransitTriggerRadius}} |
| 40 - Map markers | {{key LiveMarkersEnabled}} · {{key LiveMarkersRadius}} · {{key LiveMarkersReassertSeconds}} |
| 155 - Portal caps | {{key Enabled}} · {{key PerCreatorCap}} · {{key SweepSeconds}} |
| 83 / 84 - Snapshots and bot feed | {{key Retain}} · {{key OnRepairApply}} · {{key Enabled}} · {{key IntervalSeconds}} |

Every entry carries its own description and range in the file.

</details>

---

{{rune ᛟ | CREDITS | THANK YOU | 1b1b1b | c9a227 | 1b1b1b}}

**Needs:** BepInExPack for Valheim · **Carries:** ServerSync by blaxxun · **Sibling:** *TortalPortal*, the full client + server mod · *Made by Wubarrk.*

<details>
<summary>ᛟ <b>The runes on this page</b> — every banner is sealed with one</summary>

{{runes}}

</details>

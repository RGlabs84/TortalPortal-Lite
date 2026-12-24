<!-- README schema v3 -->
<!-- README schema v3.1 -->
# 🌀 TortalPortal Lite

![ᛉ TORTALPORTAL LITE · THE SERVER GUARDS EVERY GATE](https://img.shields.io/badge/TORTALPORTAL_LITE-THE_SERVER_GUARDS_EVERY_GATE-16a34a?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNNSAxM1YxTTUgNkwxIDJNNSA2TDkgMiIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjN2VjYzliIiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B)
![VERSION · 1.1.2](https://img.shields.io/badge/VERSION-1.1.2-8b1e1e?style=for-the-badge&labelColor=1b1b1b)
![SERVER ONLY · NOTHING FOR PLAYERS TO INSTALL](https://img.shields.io/badge/SERVER_ONLY-NOTHING_FOR_PLAYERS_TO_INSTALL-1f4e79?style=for-the-badge&labelColor=1b1b1b)

| 💀 **Corpse run** | 🛡️ **Grave ward** | 🎮 **Crossplay** | 🧰 **0 installs** |
|:-:|:-:|:-:|:-:|
| a gate to your grave | a shield as you land | PC, Xbox, PlayStation | players add nothing |

> *"The dead do not choose where they wake, and they do not choose how far the walk back is. The keeper of the gates does. He was never asked to be kind. He was asked to be there."*

### Portals that work for everyone on your server, and nobody installs a thing.

TortalPortal Lite runs entirely on the dedicated server. It works on the world's own data, so Steam, Xbox and PlayStation players in a crossplay world all get the same gates with the plain game.

Die, and a gate to your grave opens where you wake up, with a shield waiting at the other end. Seal gates until a boss falls, give one gate the right to carry ore, cap how many portals a player may build, and let the server check and repair its own portal network.

---

![ᛞ NEW IN 1.1.0 · THE GRAVE WARD](https://img.shields.io/badge/NEW_IN_1.1.0-THE_GRAVE_WARD-8b1e1e?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMSAyVjEyTDkgMlYxMkwxIDIiIGZpbGw9Im5vbmUiIHN0cm9rZT0iI2JmODM4MyIgc3Ryb2tlLXdpZHRoPSIyLjQiIHN0cm9rZS1saW5lY2FwPSJyb3VuZCIgc3Ryb2tlLWxpbmVqb2luPSJyb3VuZCIvPjwvc3ZnPg%3D%3D)

**Step out of your corpse gate and a shield is already on you. Gear up before what killed you gets a second go.**

| You | It |
|---|---|
| **land at your grave** through your corpse gate | the server puts the Staff of Protection's shield on you for `ArrivalWardMinutes` minute(s), soaking `ArrivalWardAbsorb` damage: blows, arrows, falls and drowning |
| **woke at a different bed than last time** | the gate now opens where you really woke, not at whichever of your beds the server saw last |
| **play on a small server** | since 1.1.2 a death no longer freezes the game for everyone: the server looks for the gate's two spots a little at a time instead of all in one go |
| **run a server that switches the corpse run off** | every standing gate comes down at once; none are left behind as dead frames |
| **run Valheim 1.0.30, 1.0.31 or 1.0.32** | the health check and repairs run: all three are on the verified list (1.0.32 since 1.1.1) |

🔹 Also: placement no longer steers a gate into rocks to dodge flowers, the search widens once instead of twice (shorter hitches on a death), and a gate is never placed at the world origin.

---

![ᚾ BEFORE YOU INSTALL · READ THIS](https://img.shields.io/badge/BEFORE_YOU_INSTALL-READ_THIS-b8860b?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNNSAxVjEzTTIgNUw4IDkiIGZpbGw9Im5vbmUiIHN0cm9rZT0iI2Q3YmM3OCIgc3Ryb2tlLXdpZHRoPSIyLjQiIHN0cm9rZS1saW5lY2FwPSJyb3VuZCIgc3Ryb2tlLWxpbmVqb2luPSJyb3VuZCIvPjwvc3ZnPg%3D%3D)

| | If… | Then… |
|---|---|---|
| 🏰 | you run a **dedicated server** | install it there only. Players install nothing, on any platform. |
| ⚠️ | you also run the full **TortalPortal** | pick one. Both raise corpse gates and both take over portals. |
| 🛡️ | you want the grave ward | it is vanilla's own shield, granted by the server: it lasts whole minutes, it does not end when you swing, and burning or poison already on you keeps ticking |
| 🚦 | a Valheim update lands before this mod's next release | repairs refuse to write on a build the mod has not been checked against (verified up to 1.0.32). `AcceptUnverifiedBuild` overrides it, at your own risk. |

---

![ᛇ I · THE CORPSE RUN](https://img.shields.io/badge/I-THE_CORPSE_RUN-16a34a?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNNSAxVjEzTTUgMUw4IDRNNSAxM0wyIDEwIiBmaWxsPSJub25lIiBzdHJva2U9IiM3ZWNjOWIiIHN0cm9rZS13aWR0aD0iMi40IiBzdHJva2UtbGluZWNhcD0icm91bmQiIHN0cm9rZS1saW5lam9pbj0icm91bmQiLz48L3N2Zz4%3D)

**Die, and a gate to your grave opens where you wake up.**

| You | It |
|---|---|
| 💀 **die** | the server raises a gate where you wake (your bed, or the start temple) leading straight to your tombstone |
| 🚶 **step into the arch** | you are sent to your grave; the trip is one way, so there is no free ride home |
| 🛡️ **land at the grave** | the grave ward shield is on you for `ArrivalWardMinutes` minute(s) |
| ⚰️ **empty your grave** | both ends close |
| 🔌 **log off before the gate opens** | it still opens, and you are told when you come back |
| 🌊 **die at sea or in a dungeon** | the grave end floats on the water, or opens at the dungeon's entrance |

<details>
<summary>📖 <b>Read the saga</b> — how both ends find room, and why nothing breaks them</summary>

**Placed with real clearance.** The server scans outward in 1 m rings for a spot with `ClearanceMeters` of room, measured edge to edge from every tree, boulder, building piece, portal and generated location, using each object's real size rather than its centre. That figure is a preference: in a forest it steps down and takes the closest spot with the most room that patch of map can give, never below `MinRoomMeters`, and it widens the search once before it settles for less.

**A little at a time.** The search takes only a small slice of each server frame (`SearchMsPerFrame`) and carries on in the next, so nobody feels a death. The gate opens when both spots are known, usually before you have woken up.

**On the real ground.** The height comes from the game's own terrain recipe, terraforming included, re-run on the server, so a gate beside a bed on a levelled base stands on the floor. The frame's corners and surroundings are checked so it neither floats off a slope nor wedges against a cliff.

**Where you really wake.** A player with several claimed beds wakes at one of them, and the gate goes there: the server waits for your respawn and reads where you appeared.

**Nothing can destroy them.** The server owns both ends and keeps them: every hit, a troll's swing or a fire included, is sent to the server and thrown away. Both ways of deleting a portal are refused, hammer removal is blocked, and a watchdog puts health and ownership back and counts every time it had to. Every 5 minutes the log says both ends still stand.

**Never left behind.** A gate from an earlier run is reaped at startup, an end that goes missing is rebuilt where it stood, and switching the corpse run off takes every gate down.

</details>

---

![ᚱ II · ROADS THE SERVER BUILDS](https://img.shields.io/badge/II-ROADS_THE_SERVER_BUILDS-16a34a?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMyAxM1YxTDggNEwzIDdMOCAxMyIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjN2VjYzliIiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B)

**Gates declared in a file, kept by the server, honoured by the plain game.**

| You | It |
|---|---|
| ⚓ **declare a phantom anchor** in `routing.json` | the server raises and keeps a gate there, or an invisible destination point, with nobody carrying stone out to build it |
| 🔒 **declare a sealed gate** | it leads nowhere until a world key is set (a boss defeated, or any flag you choose), then opens to its destination |
| 🚄 **declare a parked terminal** | the server walks players through it: a fast 2 to 4 s fade when the far side is ready, the normal trip when it is not |
| 🪨 **give one gate an ore permit** in `economy.json` | ore and metal pass through that gate only, with an optional longer step-out |
| 📡 **re-point a gate** | the new destination is pushed to nearby players at once (`PrewarmRadius`), so nobody walks into a dead gate |

---

![ᚨ III · MARKS ON THE MAP](https://img.shields.io/badge/III-MARKS_ON_THE_MAP-16a34a?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMyAxM1YxTTMgMUw4IDVNMyA1TDggOSIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjN2VjYzliIiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B)

**Name a portal with a leading `#` and it gets a marker on every player's map.**

| You | It |
|---|---|
| 📍 **rename a gate `#Market`** in vanilla's own rename box | every connected player sees a labelled marker there |
| ✏️ **rename it without the `#`** | the marker goes away again |
| ⚙️ **turn it on** | `LiveMarkersEnabled` (off by default); it rides the game's own event system, so keep `LiveMarkersRadius` small |

---

![ᛏ IV · THE SERVER KEEPS THE LAW](https://img.shields.io/badge/IV-THE_SERVER_KEEPS_THE_LAW-16a34a?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNNSAxM1YxTTEgNUw1IDFMOSA1IiBmaWxsPSJub25lIiBzdHJva2U9IiM3ZWNjOWIiIHN0cm9rZS13aWR0aD0iMi40IiBzdHJva2UtbGluZWNhcD0icm91bmQiIHN0cm9rZS1saW5lam9pbj0icm91bmQiLz48L3N2Zz4%3D)

**Limits a plain client cannot dodge, and a portal network that checks itself.**

| The law | What it means |
|---|---|
| 🚧 **Portal caps** | section 155 `Enabled` + `PerCreatorCap`: a portal built over the cap is removed a second later and the builder is told; standing portals are never touched |
| 🩺 **A health check** | every 30 s the server looks for gates vanilla leaves broken: odd groups that share a tag, and links pointing at nothing |
| 🩹 **Undoable repairs** | a dry run unless you say apply; a snapshot is taken first so a restore puts it all back |
| 📊 **Metrics** | portal counts by tag, biome and builder, and the busiest routes |
| 📤 **A feed for your bot** | `barrkbot_portals.json`: portals per player, who is over the cap, world totals |

---

![ᛃ THE LEDGER · CORPSE RUN DEFAULTS](https://img.shields.io/badge/THE_LEDGER-CORPSE_RUN_DEFAULTS-3d3d3d?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNNCAyTDEgNUw0IDhNNiA2TDkgOUw2IDEyIiBmaWxsPSJub25lIiBzdHJva2U9IiM5NDk0OTQiIHN0cm9rZS13aWR0aD0iMi40IiBzdHJva2UtbGluZWNhcD0icm91bmQiIHN0cm9rZS1saW5lam9pbj0icm91bmQiLz48L3N2Zz4%3D)

**What the corpse run is set to out of the box.** All set on the server.

| Dial | Setting | Default | Range |
|---|---|---|---|
| corpse run on | `Enabled` (41) | **true** | on / off |
| grave ward, minutes | `ArrivalWardMinutes` (41) | **1** | 0 to 5 |
| damage the ward soaks | `ArrivalWardAbsorb` (41) | **10,000** | 200 to 1,000,000 |
| room a gate prefers, m | `ClearanceMeters` (41) | **10** | 1 to 30 |
| room it will accept, m | `MinRoomMeters` (41) | **2** | 0.5 to 10 |
| search radius, m | `SearchRadiusMeters` (41) | **40** | 5 to 150 |
| time the search may take, ms per frame | `SearchMsPerFrame` (41) | **2** | 0.5 to 50 |
| nearest to the grave, m | `OffsetMeters` (41) | **2** | 1 to 20 |
| nearest to the bed, m | `OffsetMeters` (28) | **3** | 1 to 20 |
| gate lifetime, minutes (0 = while the grave stands) | `GateTtlMinutes` (41) | **0** | 0 to 240 |
| oldest grave gated, minutes (0 = any) | `MaxGraveAgeMinutes` (41) | **0** | 0 to 10,080 |

---

![ᚠ THE TOOLBOX · QUICK START · COMMANDS](https://img.shields.io/badge/THE_TOOLBOX-QUICK_START_%C2%B7_COMMANDS-1b1b1b?style=for-the-badge&labelColor=8b1e1e&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMyAxM1YxTTMgNUw4IDFNMyA5TDggNSIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjZThjMzVhIiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B)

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

![ᚷ MULTIPLAYER · WHO NEEDS WHAT](https://img.shields.io/badge/MULTIPLAYER-WHO_NEEDS_WHAT-1f4e79?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMSAxTDkgMTNNOSAxTDEgMTMiIGZpbGw9Im5vbmUiIHN0cm9rZT0iIzgzOWRiNSIgc3Ryb2tlLXdpZHRoPSIyLjQiIHN0cm9rZS1saW5lY2FwPSJyb3VuZCIgc3Ryb2tlLWxpbmVqb2luPSJyb3VuZCIvPjwvc3ZnPg%3D%3D)

| 🌍 Works with vanilla players | 🏰 Needs it on the server | 🤝 Needs it on both ends |
|---|---|---|
| everything: every player, PC or console, uses the plain game | everything: it is a server-only mod | nothing |

**Versions:** players never need it, so there is nothing to match. Keep the server on a build the mod has been checked against.

---

![ᛗ COMPATIBILITY · OTHER MODS](https://img.shields.io/badge/COMPATIBILITY-OTHER_MODS-2e5e3a?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMSAxM1YxTDkgN005IDEzVjFMMSA3IiBmaWxsPSJub25lIiBzdHJva2U9IiM4Y2E2OTIiIHN0cm9rZS13aWR0aD0iMi40IiBzdHJva2UtbGluZWNhcD0icm91bmQiIHN0cm9rZS1saW5lam9pbj0icm91bmQiLz48L3N2Zz4%3D)

| Mod | How they get on |
|---|---|
| ⚠️ **TortalPortal (the full mod)** | do not run both: two corpse runs and two takeovers of every portal |
| **Wonderland**, **GetOffMyLawn** | read and checked: both touch portal ownership only for their own objects; `removekey tpl compat` shows it |
| **Client mods** | none needed; players with mods are unaffected |

---

![ᛚ SETTINGS · SERVER CONFIG](https://img.shields.io/badge/SETTINGS-SERVER_CONFIG-b8860b?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMyAxM1YxTDggNSIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjZDdiYzc4IiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B)

`BepInEx/config/wubarrk.tortalportallite.cfg` **on the server**, read live (checked every 5 s, no restart). `routing.json` and `economy.json` sit beside it.

<details>
<summary>🔒 <b>Server</b> — every setting lives on the server</summary>

| Section | Settings |
|---|---|
| 1 - General | `Enabled` · `AcceptUnverifiedBuild` · `VerboseLogging` · `HeartbeatEnabled` · `HeartbeatIntervalMinutes` |
| 41 - Corpse Run | `Enabled` · `ArrivalWardMinutes` · `ArrivalWardAbsorb` · `ClearanceMeters` · `MinRoomMeters` · `SearchRadiusMeters` · `SearchMsPerFrame` · `OffsetMeters` · `GateTtlMinutes` · `MaxGraveAgeMinutes` |
| 28 - Bed | `OffsetMeters`: how close to the bed the gate may stand |
| 20 - Gate build | `MaintenanceIntervalSeconds` · `LockPhantomPieceRemoval` · `PhantomHealthOverride` · `PhantomExitDistance` |
| 4 / 5 - Health and repair | `IntervalSeconds` · `AutoRepair` · `DryRunDefault` · `MaxActionsPerRun` |
| 11 / 16 - Routing | `SealedGateEvalSeconds` · `PrewarmRadius` · `FastTransitTriggerRadius` |
| 40 - Map markers | `LiveMarkersEnabled` · `LiveMarkersRadius` · `LiveMarkersReassertSeconds` |
| 155 - Portal caps | `Enabled` · `PerCreatorCap` · `SweepSeconds` |
| 83 / 84 - Snapshots and bot feed | `Retain` · `OnRepairApply` · `Enabled` · `IntervalSeconds` |

Every entry carries its own description and range in the file.

</details>

---

![ᛟ CREDITS · THANK YOU](https://img.shields.io/badge/CREDITS-THANK_YOU-1b1b1b?style=for-the-badge&labelColor=c9a227&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMiAxM0w4IDZMNSAyTDIgNkw4IDEzIiBmaWxsPSJub25lIiBzdHJva2U9IiMxYjFiMWIiIHN0cm9rZS13aWR0aD0iMi40IiBzdHJva2UtbGluZWNhcD0icm91bmQiIHN0cm9rZS1saW5lam9pbj0icm91bmQiLz48L3N2Zz4%3D)

**Needs:** BepInExPack for Valheim · **Carries:** ServerSync by blaxxun · **Sibling:** *TortalPortal*, the full client + server mod · *Made by Wubarrk.*

<details>
<summary>ᛟ <b>The runes on this page</b> — every banner is sealed with one</summary>

| Rune | Means | Seals |
|---|---|---|
| ![ᛉ Algiz](https://img.shields.io/badge/-ALGIZ-16a34a?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNNSAxM1YxTTUgNkwxIDJNNSA2TDkgMiIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjN2VjYzliIiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B) | the elk, protection | the name: the server guards every gate |
| ![ᛞ Dagaz](https://img.shields.io/badge/-DAGAZ-8b1e1e?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMSAyVjEyTDkgMlYxMkwxIDIiIGZpbGw9Im5vbmUiIHN0cm9rZT0iI2JmODM4MyIgc3Ryb2tlLXdpZHRoPSIyLjQiIHN0cm9rZS1saW5lY2FwPSJyb3VuZCIgc3Ryb2tlLWxpbmVqb2luPSJyb3VuZCIvPjwvc3ZnPg%3D%3D) | dawn, a new day | what is new |
| ![ᚾ Nauthiz](https://img.shields.io/badge/-NAUTHIZ-b8860b?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNNSAxVjEzTTIgNUw4IDkiIGZpbGw9Im5vbmUiIHN0cm9rZT0iI2Q3YmM3OCIgc3Ryb2tlLXdpZHRoPSIyLjQiIHN0cm9rZS1saW5lY2FwPSJyb3VuZCIgc3Ryb2tlLWxpbmVqb2luPSJyb3VuZCIvPjwvc3ZnPg%3D%3D) | need, what must be | what you need to know first |
| ![ᛇ Eihwaz](https://img.shields.io/badge/-EIHWAZ-16a34a?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNNSAxVjEzTTUgMUw4IDRNNSAxM0wyIDEwIiBmaWxsPSJub25lIiBzdHJva2U9IiM3ZWNjOWIiIHN0cm9rZS13aWR0aD0iMi40IiBzdHJva2UtbGluZWNhcD0icm91bmQiIHN0cm9rZS1saW5lam9pbj0icm91bmQiLz48L3N2Zz4%3D) | the yew, endurance | the corpse run |
| ![ᚱ Raidho](https://img.shields.io/badge/-RAIDHO-16a34a?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMyAxM1YxTDggNEwzIDdMOCAxMyIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjN2VjYzliIiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B) | the ride, the road | the roads the server builds |
| ![ᚨ Ansuz](https://img.shields.io/badge/-ANSUZ-16a34a?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMyAxM1YxTTMgMUw4IDVNMyA1TDggOSIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjN2VjYzliIiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B) | Odin's word, a message | marks on the map |
| ![ᛏ Tiwaz](https://img.shields.io/badge/-TIWAZ-16a34a?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNNSAxM1YxTTEgNUw1IDFMOSA1IiBmaWxsPSJub25lIiBzdHJva2U9IiM3ZWNjOWIiIHN0cm9rZS13aWR0aD0iMi40IiBzdHJva2UtbGluZWNhcD0icm91bmQiIHN0cm9rZS1saW5lam9pbj0icm91bmQiLz48L3N2Zz4%3D) | Tyr, law and justice | the server's law: caps, health, repair |
| ![ᛃ Jera](https://img.shields.io/badge/-JERA-3d3d3d?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNNCAyTDEgNUw0IDhNNiA2TDkgOUw2IDEyIiBmaWxsPSJub25lIiBzdHJva2U9IiM5NDk0OTQiIHN0cm9rZS13aWR0aD0iMi40IiBzdHJva2UtbGluZWNhcD0icm91bmQiIHN0cm9rZS1saW5lam9pbj0icm91bmQiLz48L3N2Zz4%3D) | the harvest, the year's reckoning | the ledger of defaults |
| ![ᚠ Fehu](https://img.shields.io/badge/-FEHU-1b1b1b?style=for-the-badge&labelColor=8b1e1e&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMyAxM1YxTTMgNUw4IDFNMyA5TDggNSIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjZThjMzVhIiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B) | cattle, wealth earned | the toolbox |
| ![ᚷ Gebo](https://img.shields.io/badge/-GEBO-1f4e79?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMSAxTDkgMTNNOSAxTDEgMTMiIGZpbGw9Im5vbmUiIHN0cm9rZT0iIzgzOWRiNSIgc3Ryb2tlLXdpZHRoPSIyLjQiIHN0cm9rZS1saW5lY2FwPSJyb3VuZCIgc3Ryb2tlLWxpbmVqb2luPSJyb3VuZCIvPjwvc3ZnPg%3D%3D) | the gift, give and take | multiplayer |
| ![ᛗ Mannaz](https://img.shields.io/badge/-MANNAZ-2e5e3a?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMSAxM1YxTDkgN005IDEzVjFMMSA3IiBmaWxsPSJub25lIiBzdHJva2U9IiM4Y2E2OTIiIHN0cm9rZS13aWR0aD0iMi40IiBzdHJva2UtbGluZWNhcD0icm91bmQiIHN0cm9rZS1saW5lam9pbj0icm91bmQiLz48L3N2Zz4%3D) | humankind, the folk | other mods |
| ![ᛚ Laguz](https://img.shields.io/badge/-LAGUZ-b8860b?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMyAxM1YxTDggNSIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjZDdiYzc4IiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B) | water, the flow | the settings |
| ![ᛟ Othala](https://img.shields.io/badge/-OTHALA-1b1b1b?style=for-the-badge&labelColor=c9a227&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMiAxM0w4IDZMNSAyTDIgNkw4IDEzIiBmaWxsPSJub25lIiBzdHJva2U9IiMxYjFiMWIiIHN0cm9rZS13aWR0aD0iMi40IiBzdHJva2UtbGluZWNhcD0icm91bmQiIHN0cm9rZS1saW5lam9pbj0icm91bmQiLz48L3N2Zz4%3D) | the homestead, heritage | the credits |

</details>

using System;
using System.Collections.Generic;
using TortalPortalLite.Core;

namespace TortalPortalLite.Subsystems.Foundations
{
    /// <summary>
    /// #81 Version migration. Three independent versions logged at boot and recorded in every
    /// persisted file: this mod's own schema version (PortalKeys.SchemaVersion, bumped when a
    /// persisted format changes), the running Valheim build (Version.GetVersionString(), SERVER
    /// decompile :112112), and whether that build is one this mod has actually verified against.
    /// Structural self-check: Game.instance.PortalPrefabHash non-empty (:100021) - if this mod ever
    /// runs against a build where the Inspector-configured portal-prefab list is missing/empty, that
    /// alone should downgrade to read-only before anything else notices. The version half runs at
    /// plugin Awake; the registry half is deferred to the first tick Game.instance exists, since the
    /// game's own Game object has not been created yet when BepInEx runs a plugin's Awake.
    /// </summary>
    public static class VersionMigration
    {
        public const int CurrentSchemaVersion = 1;

        /// <summary>
        /// Builds this mod has actually been checked against - grow this list as it's verified against newer
        /// patches, never assume forward compatibility silently. 1.0.15 (2026-09-20): per-class diff of the
        /// ilspycmd decompiles of the 1.0.12 and 1.0.15 server assemblies - Game, ZDOMan, ZDO, ZDOExtraData,
        /// ZDOVars, ZRoutedRpc, ZRpc, ZNetScene, ZNetView, TeleportWorld, ZDOID and ZPackage are byte-identical,
        /// and the classes that did change (Terminal, ZNet, TerrainComp, Inventory, Piece, Player, Character)
        /// changed outside every member this mod patches or calls. 1.0.16 (2026-09-25): asmdiff of the 1.0.15
        /// and 1.0.16 server assemblies - Game, ZDOMan, ZDO, ZDOExtraData, ZDOVars, ZRoutedRpc, ZRpc, ZNetScene,
        /// ZNetView, TeleportWorld, ZDOID, ZPackage, ZNet and FejdStartup (every type this mod patches or calls)
        /// are unchanged; the 19 changed types changed outside every member this mod patches or calls -
        /// including TerrainComp, whose changes (Awake, ApplyOperation, PaintCleared, .cctor) miss
        /// Load/Save/ApplyToHeightmap, the only TerrainComp members TargetedGroundProbe's wire-format reader
        /// depends on. 1.0.17 (2026-10-06): asmdiff of the 1.0.16 and 1.0.17 server assemblies - six types
        /// changed (ItemDrop, ItemDrop.ItemData, Inventory, VariantDialog, Version, ZDOMan), no member was
        /// removed or re-signed. The only one this mod calls into is ZDOMan, and its single change is the body
        /// of the private save helper AddObjectsPerChunk, which this mod neither patches nor calls (it uses
        /// GetZDO, CreateNewZDO, DestroyZDO, GetPortals/GetPortalList/SetDirtyPortals, ForceSendZDO, the
        /// RPC_ZDOData/RPC_DestroyZDO/HandleDestroyedZDO patch targets and m_objectsBySector, all unchanged).
        /// Version changed only in its .cctor (CurrentVersion = 1.0.17), which is what this check reads.
        /// 1.0.21 (2026-11-01; 1.0.20 was never checked here and is not listed): asmdiff of the 1.0.17 and 1.0.21 server
        /// assemblies - 60 types changed, 7 methods removed, none of them a member this mod patches or calls. Checked against every
        /// patch target: Game.ConnectPortals/FindRandomUnconnectedPortal/SetConnection/RPC_SetConnection, ZDOMan.RPC_ZDOData/
        /// RPC_DestroyZDO/HandleDestroyedZDO/DestroyZDO, ZDO.SetOwner/SetOwnerInternal, ZRoutedRpc.RPC_RoutedRPC, ZRpc.HandlePackage,
        /// Terminal.TryRunCommand/commands, ZNetScene.Awake, FejdStartup.ShowConnectError, ZNet.Awake/OnNewConnection/Shutdown/Disconnect
        /// and the WearNTear Damage/ApplyDamage/UpdateWear/Remove/RPC_Remove/Destroy set are all unchanged. ZNet.RPC_PeerInfo (ServerSync's
        /// prefix target) changed only its network-version constant 40 -> 41; WearNTear changed UpdateSupport/ClearCachedSupport/.ctor, none
        /// patched; ZDOMan changed SaveChunk/ConvertInventories, neither used. The portal registry (ZDOMan portal list, ZDOVars keys,
        /// TerrainComp, ZoneSystem.GetZone, ZDOMan.FindSectorObjects) is unchanged; the cheat flag (ZDOVars.s_cheated -> int 2) is not read here.
        /// </summary>
        /// 1.0.30 and 1.0.31 (2026-11-27, read from libs-Tools VALHEIM-1.0.30/1.0.31-CHANGES-AND-VETTING-FACTS.md against every
        /// patch target listed above): 1.0.30 moved ZDOMan.ZDOPeer private -> public (used here by RoutingReadinessGate; a widening,
        /// compiles unchanged), re-signed ZDOExtraData.GetData/ZDO.Update/ZDO.SetSector (none used here), changed WearNTear.UpdateSupport
        /// (not patched) and ZNet.RPC_PeerInfo's network constant 41 -> 42 (ServerSync's prefix only). 1.0.31 removed no public member
        /// and touched none of these types. Built against the 1.0.31 server assemblies with 0 errors.
        /// 1.0.32 (2026-11-30): ilspycmd decompile diff of the Linux 1.0.31 and 1.0.32 server assembly_valheim (md5 f81591ec -> 9dd7bf16,
        /// the files Scoop of Vanilla ran) differs in one line, Version.CurrentVersion 31 -> 32; the other 7 server DLLs this mod
        /// references are byte-identical. 1.0.32's data change (4 alt-biome values) does not reach WorldGenerator.GetBiome/
        /// GetBiomeHeight/GetHeight, the only world-gen calls made here (none of them reads the alt-biome table). See libs-Tools
        /// VALHEIM-1.0.32-CHANGES-AND-VETTING-FACTS.md.
        private static readonly HashSet<string> VerifiedBuilds = new HashSet<string> { "1.0.7", "1.0.12", "1.0.15", "1.0.16", "1.0.17", "1.0.21", "1.0.30", "1.0.31", "1.0.32" };

        public static bool IsVerifiedBuild { get; private set; }
        public static bool PortalPrefabHashSane { get; private set; }
        public static string RunningVersion { get; private set; } = "(unknown)";

        private static bool _prefabCheckDone;

        /// <summary>True if a destructive pass (reassert/repair) is allowed to run. PortalPrefabHashSane is a hard gate - AcceptUnverifiedBuild only overrides the build-version check, never a genuinely broken portal registry.</summary>
        public static bool DestructivePassesAllowed => PortalPrefabHashSane && (IsVerifiedBuild || GlobalConfig.AcceptUnverifiedBuild?.Value == true);

        public static void RunBootChecks()
        {
            string bareVersion = "(unknown)";
            try
            {
                // GetVersionString() carries a platform prefix on some builds - "l-1.0.12" on Steam
                // Linux, "dw-"/"dl-" on Deck, "ms-" on Microsoft Store (Version.GetPlatformPrefix,
                // :112158) - so it is logged for humans but never compared. CurrentVersion.ToString()
                // is the bare major.minor.patch the verified list is keyed by.
                RunningVersion = Version.GetVersionString();
                bareVersion = Version.CurrentVersion.ToString();
            }
            catch (Exception ex)
            {
                PortalDebug.LogWarning($"[VersionMigration] could not read the game version: {ex.Message}");
            }

            IsVerifiedBuild = VerifiedBuilds.Contains(bareVersion);
            if (!IsVerifiedBuild)
            {
                PortalDebug.LogWarning($"[VersionMigration] running Valheim '{RunningVersion}' (build {bareVersion}), which is outside this mod's verified build list ({string.Join(", ", VerifiedBuilds)}). Census/health/export still run; reassert/repair will refuse unless AcceptUnverifiedBuild=true.");
            }
            // The portal-prefab registry check lives in OnUpdate: Game.instance does not exist yet
            // during a BepInEx plugin's own Awake (Game.Awake, :100026, runs when the scene loads).
        }

        /// <summary>
        /// Game.Awake (:100026-100032) sets Game.instance and fills PortalPrefabHash from m_portalPrefabs
        /// in the same synchronous pass, so "instance exists" is exactly "the registry is as populated as
        /// it will ever be" - evaluated once on the first tick that's true, never re-polled after.
        /// </summary>
        public static void OnUpdate()
        {
            if (_prefabCheckDone || Game.instance == null)
            {
                return;
            }
            _prefabCheckDone = true;

            int count = Game.instance.PortalPrefabHash?.Count ?? 0;
            PortalPrefabHashSane = count > 0;
            if (PortalPrefabHashSane)
            {
                PortalDebug.LogAlways($"[VersionMigration] portal-prefab registry verified ({count} prefab hash(es)). Destructive passes {(DestructivePassesAllowed ? "allowed" : "still gated by the unverified-build check")}.");
            }
            else
            {
                PortalDebug.LogError("[VersionMigration] Game.instance.PortalPrefabHash is empty - the game's own portal-prefab registry looks wrong on this build. Destructive passes refused regardless of AcceptUnverifiedBuild.");
            }
        }
    }
}

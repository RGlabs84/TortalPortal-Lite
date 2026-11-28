using BepInEx.Configuration;
using ServerSync;
using TortalPortalLite.Core;

namespace TortalPortalLite.Subsystems.WorldOps
{
    /// <summary>
    /// Config surface for the "wildcard cluster B" domain, trimmed to this build's wanted set: #148
    /// Server-Enforced Portal Caps.
    /// </summary>
    public static class WildcardBConfig
    {
        public static ConfigEntry<bool>? Enabled;

        // --- #148 Server-Enforced Portal Caps ---
        public static ConfigEntry<bool>? PortalCapEnabled;
        public static ConfigEntry<int>? PortalCapPerCreator;
        public static ConfigEntry<float>? PortalCapSweepSeconds;

        public static void Bind(ConfigFile config, ConfigSync configSync)
        {
            const string sGeneral = "150 - WildcardB: General";
            const string sCap = "155 - WildcardB: Portal Caps";

            Enabled = ConfigBinder.BindSynced(config, configSync, sGeneral, "Enabled", true,
                "Master switch for the whole wildcard cluster B domain.");

            PortalCapEnabled = ConfigBinder.BindSynced(config, configSync, sCap, "Enabled", false,
                "Master switch for #148 Server-Enforced Portal Caps - once a creator holds the configured number of portals, any further portal they place is removed a moment after it appears. An unmodified client cannot be stopped from placing it, but cannot keep it either. Portals that already exist are never removed, so switching this on or lowering the cap only affects what is built afterwards.");
            PortalCapPerCreator = ConfigBinder.BindSyncedInt(config, configSync, sCap, "PerCreatorCap", 6,
                "Maximum live portals a single s_creator (character id) may hold; the next one they place is removed. Existing portals are never removed, even if this is lowered below what someone already has.", 1, 999);
            PortalCapSweepSeconds = ConfigBinder.BindLocal(config, sCap, "SweepSeconds", 2f,
                "How often (seconds) the engine looks for newly placed portals to judge. A new portal cannot be seen sooner than the census interval (section 2 - Foundations: Census).");
        }
    }
}

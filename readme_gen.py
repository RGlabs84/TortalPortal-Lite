"""Generated blocks for README.src.md (called by libs-Tools/readme-forge/forge_readme.py).

The Ledger is read from the code (Subsystems/Topology/TargetedConfig.cs, the corpse-run section), so the store page always
shows the defaults and ranges the DLL ships with.
"""
import os
import re

HERE = os.path.dirname(os.path.abspath(__file__))

# What each rune seals on this page (the rune legend's last column).
RUNE_SEALS = {
    "ᛉ": "the name: the server guards every gate",
    "ᛞ": "what is new",
    "ᚾ": "what you need to know first",
    "ᛇ": "the corpse run",
    "ᚱ": "the roads the server builds",
    "ᚨ": "marks on the map",
    "ᛏ": "the server's law: caps, health, repair",
    "ᛃ": "the ledger of defaults",
    "ᚠ": "the toolbox",
    "ᚷ": "multiplayer",
    "ᛗ": "other mods",
    "ᛚ": "the settings",
    "ᛟ": "the credits",
}

# Corpse-run dials in the order the ledger shows them, with a plain-words label.
LEDGER = [
    ("41 - Targeted: Corpse Run", "Enabled", "corpse run on"),
    ("41 - Targeted: Corpse Run", "ArrivalWardMinutes", "grave ward, minutes"),
    ("41 - Targeted: Corpse Run", "ArrivalWardAbsorb", "damage the ward soaks"),
    ("41 - Targeted: Corpse Run", "ClearanceMeters", "room a gate prefers, m"),
    ("41 - Targeted: Corpse Run", "MinRoomMeters", "room it will accept, m"),
    ("41 - Targeted: Corpse Run", "SearchRadiusMeters", "search radius, m"),
    ("41 - Targeted: Corpse Run", "SearchMsPerFrame", "time the search may take, ms per frame"),
    ("41 - Targeted: Corpse Run", "OffsetMeters", "nearest to the grave, m"),
    ("28 - Targeted: Bed", "OffsetMeters", "nearest to the bed, m"),
    ("41 - Targeted: Corpse Run", "GateTtlMinutes", "gate lifetime, minutes (0 = while the grave stands)"),
    ("41 - Targeted: Corpse Run", "MaxGraveAgeMinutes", "oldest grave gated, minutes (0 = any)"),
]


def _binds():
    """(section, key) -> (default, min, max) for every Bind call in TargetedConfig.cs."""
    with open(os.path.join(HERE, "Subsystems", "Topology", "TargetedConfig.cs"), encoding="utf-8-sig") as fh:
        src = fh.read()
    sections = dict(re.findall(r'const string (\w+) = "([^"]+)";', src))
    out = {}
    for m in re.finditer(r'ConfigBinder\.Bind\w*\(config, configSync, (\w+), "(\w+)", ([^,]+),(.*?)\);', src, re.S):
        sec, key, default, rest = sections.get(m.group(1), m.group(1)), m.group(2), m.group(3).strip(), m.group(4)
        rng = re.search(r',\s*([-0-9.e]+)f?,\s*([-0-9.e]+)f?\s*$', rest)
        out[(sec, key)] = (default, rng.group(1) if rng else "", rng.group(2) if rng else "")
    return out


def _num(v):
    v = v.rstrip("f")
    try:
        f = float(v)
    except ValueError:
        return v
    return f"{int(f):,}" if f == int(f) else f"{f:g}"


def ledger(forge=None):
    binds = _binds()
    rows = ["| Dial | Setting | Default | Range |", "|---|---|---|---|"]
    for sec, key, label in LEDGER:
        if (sec, key) not in binds:
            raise SystemExit(f"readme_gen: {sec} / {key} is not bound in TargetedConfig.cs")
        default, lo, hi = binds[(sec, key)]
        shown = default if default in ("true", "false") else _num(default)
        rng = f"{_num(lo)} to {_num(hi)}" if lo else "on / off"
        rows.append(f"| {label} | `{key}` ({sec.split(' - ')[0]}) | **{shown}** | {rng} |")
    return "\n".join(rows)

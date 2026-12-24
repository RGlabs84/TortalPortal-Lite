#!/usr/bin/env python3
"""Hex fold script for TortalPortal Lite.

Builds and packages the local HexiumDist release archive.
Adheres strictly to the HexiumPublishing specification:
- Forward slashes only in zip entries (plugins/TortalPortalLite.dll)
- Every entry carries the time the fold started (owner, 2026-12-13: "The build time"). Through 1.1.1 it was 1980-01-01, and an
  update unzipped over the old version kept that time, so BepInEx, whose plugin cache goes by path and write time, listed the
  new DLL under the old version. The zip that was tested is the zip that ships: never fold it again after its test.
- Older zips are moved to HexiumDist/_superseded, never deleted
- Verification of version consistency and DLL SHA256 matching
"""

import datetime
import hashlib
import json
import pathlib
import re
import subprocess
import sys
import zipfile

# Taken once per fold; the zip format keeps local time to 2 s, so the seconds are made even.
_now = datetime.datetime.now()
BUILD_TIME = (_now.year, _now.month, _now.day, _now.hour, _now.minute, _now.second - _now.second % 2)
PACKAGE_FILES = ["manifest.json", "README.md", "CHANGELOG.md", "icon.png"]


def main() -> int:
    repo_root = pathlib.Path(__file__).resolve().parent.parent
    dist_dir = repo_root / "HexiumDist"
    manifest_path = dist_dir / "manifest.json"
    plugin_cs_path = repo_root / "Plugin.cs"
    csproj_path = repo_root / "TortalPortalLite.csproj"
    features_doc = repo_root / "docs" / "FEATURES.md"
    release_dll = repo_root / "bin" / "Release" / "net472" / "TortalPortalLite.dll"
    staged_dll = dist_dir / "plugins" / "TortalPortalLite.dll"

    print("=== Hex Fold: TortalPortal Lite ===")

    # 0. Forge the store README from README.src.md (README schema v3.1). Never edit HexiumDist/README.md.
    libs = next((p for p in (repo_root.parent / "libs-Tools", repo_root.parent.parent / "libs-Tools") if (p / "readme-forge").is_dir()), None)
    if libs is None:
        print("ERROR: libs-Tools/readme-forge not found beside this repo", file=sys.stderr)
        return 1
    forge = [sys.executable, "-I", str(libs / "readme-forge" / "forge_readme.py"), str(repo_root / "README.src.md"),
             str(dist_dir / "README.md"), "--manifest", str(manifest_path), "--code-root", str(repo_root)]
    if "--check-badges" in sys.argv:
        forge.append("--check-badges")
    print("[0/5] Forging README.md from README.src.md...")
    if subprocess.run(forge).returncode != 0:
        print("ERROR: the README did not forge - fix README.src.md", file=sys.stderr)
        return 1
    if not (dist_dir / "README.md").read_text(encoding="utf-8").startswith("<!-- README schema v3 -->"):
        print("ERROR: README.md line 1 is not the schema v3 marker", file=sys.stderr)
        return 1

    # 1. Read and verify version from manifest.json
    if not manifest_path.is_file():
        print(f"ERROR: Missing manifest at {manifest_path}", file=sys.stderr)
        return 1

    manifest_data = json.loads(manifest_path.read_text(encoding="utf-8"))
    ver = manifest_data.get("version_number", "").strip()
    if not ver:
        print("ERROR: manifest.json has no version_number", file=sys.stderr)
        return 1

    print(f"[1/5] Target version: v{ver}")

    # Check Plugin.cs
    plugin_match = re.search(r'public const string ModVersion = "([^"]+)";', plugin_cs_path.read_text(encoding="utf-8"))
    if not plugin_match or plugin_match.group(1) != ver:
        print(f"ERROR: Plugin.cs ModVersion ({plugin_match.group(1) if plugin_match else 'None'}) != {ver}", file=sys.stderr)
        return 1

    # Check csproj
    csproj_match = re.search(r'<Version>([^<]+)</Version>', csproj_path.read_text(encoding="utf-8"))
    if not csproj_match or csproj_match.group(1) != ver:
        print(f"ERROR: csproj Version ({csproj_match.group(1) if csproj_match else 'None'}) != {ver}", file=sys.stderr)
        return 1

    # Check docs/FEATURES.md
    if features_doc.is_file():
        feat_match = re.search(r'\*\*Version:\*\*\s*([0-9\.]+)', features_doc.read_text(encoding="utf-8"))
        if not feat_match or feat_match.group(1) != ver:
            print(f"WARNING: docs/FEATURES.md version ({feat_match.group(1) if feat_match else 'None'}) != {ver}")

    print("      Version consistency verified across all project files.")

    # 2. Stage DLL
    print("[2/5] Staging Release DLL...")
    if not release_dll.is_file():
        print(f"ERROR: Built DLL not found at {release_dll}. Run dotnet build -c Release first.", file=sys.stderr)
        return 1

    staged_dll.parent.mkdir(parents=True, exist_ok=True)
    dll_bytes = release_dll.read_bytes()
    if not staged_dll.is_file() or staged_dll.read_bytes() != dll_bytes:
        staged_dll.write_bytes(dll_bytes)
        print("      Copied built DLL to HexiumDist/plugins/TortalPortalLite.dll")
    else:
        print("      HexiumDist/plugins/TortalPortalLite.dll is already up to date.")

    dll_sha256 = hashlib.sha256(dll_bytes).hexdigest()
    print(f"      DLL SHA256: {dll_sha256}")

    # The matching PDB ships with every package (studio rule 2026-11-20), checked by libs-Tools/pdb_match.py.
    release_pdb = release_dll.with_suffix(".pdb")
    staged_pdb = staged_dll.with_suffix(".pdb")
    if not release_pdb.is_file():
        print(f"ERROR: Built PDB not found at {release_pdb}", file=sys.stderr)
        return 1
    staged_pdb.write_bytes(release_pdb.read_bytes())
    if subprocess.run([sys.executable, "-I", str(libs / "pdb_match.py"), str(staged_dll)]).returncode != 0:
        print("ERROR: pdb_match.py: the PDB does not match the DLL, or it records a home path", file=sys.stderr)
        return 1

    # 3. Move superseded zip files out of the way (they are what a server owner goes back to)
    print("[3/5] Moving superseded archives to _superseded...")
    zip_name = f"TortalPortalLite-v{ver}.zip"   # one zip for Hexium AND Thunderstore
    zip_path = dist_dir / zip_name
    for old_zip in sorted(dist_dir.glob("TortalPortalLite-v*.zip")):
        if old_zip == zip_path:
            continue
        kept = dist_dir / "_superseded" / old_zip.name
        if kept.exists() and kept.read_bytes() != old_zip.read_bytes():
            print(f"ERROR: {kept} exists and differs from {old_zip}: not touching either", file=sys.stderr)
            return 1
        kept.parent.mkdir(exist_ok=True)
        old_zip.replace(kept)
        print(f"      {old_zip.name}")

    # 4. Pack the release zip
    print(f"[4/5] Packing {zip_name}...")

    entries = []
    for fname in PACKAGE_FILES:
        fpath = dist_dir / fname
        if not fpath.is_file():
            print(f"ERROR: Missing package file: {fpath}", file=sys.stderr)
            return 1
        entries.append((fname, fpath))
    entries.append(("plugins/TortalPortalLite.dll", staged_dll))
    entries.append(("plugins/TortalPortalLite.pdb", staged_pdb))

    with zipfile.ZipFile(zip_path, "w", zipfile.ZIP_DEFLATED) as zf:
        for arcname, fpath in entries:
            assert "\\" not in arcname, f"Backslash detected in arcname: {arcname}"
            info = zipfile.ZipInfo(arcname, date_time=BUILD_TIME)
            info.compress_type = zipfile.ZIP_DEFLATED
            info.external_attr = 0o644 << 16
            zf.writestr(info, fpath.read_bytes())

    print(f"      Wrote {len(entries)} entries, all stamped {'%04d-%02d-%02d %02d:%02d:%02d' % BUILD_TIME} (the build time).")

    # 5. Verify packed zip
    print(f"[5/5] Verifying archive {zip_name}...")
    with zipfile.ZipFile(zip_path, "r") as zf:
        namelist = zf.namelist()
        for name in namelist:
            if "\\" in name:
                print(f"ERROR: Backslash in zip entry: {name}", file=sys.stderr)
                return 1

        if "plugins/TortalPortalLite.dll" not in namelist:
            print("ERROR: plugins/TortalPortalLite.dll missing from archive!", file=sys.stderr)
            return 1

        packed_dll_bytes = zf.read("plugins/TortalPortalLite.dll")
        packed_sha256 = hashlib.sha256(packed_dll_bytes).hexdigest()
        if packed_sha256 != dll_sha256:
            print(f"ERROR: Packed DLL SHA256 mismatch! {packed_sha256} != {dll_sha256}", file=sys.stderr)
            return 1

        if {info.date_time for info in zf.infolist()} != {BUILD_TIME}:
            print("ERROR: an entry does not carry this fold's build time", file=sys.stderr)
            return 1

        zip_size = zip_path.stat().st_size
        print(f"      Verified {len(namelist)} entries. Size: {zip_size:,} bytes.")
        print(f"      Packed DLL hash matches bin/Release ({packed_sha256[:16]}...)")

    # Both stores' rules for the two texts (README schema v4.1.2, rules 3 and 4), on the zip itself.
    if subprocess.run([sys.executable, "-I", "-X", "utf8", str(libs / "readme-forge" / "check_store_texts.py"), str(zip_path)]).returncode != 0:
        print("ERROR: README.md or CHANGELOG.md in the zip breaks the stores' rules (see above)", file=sys.stderr)
        return 1

    print(f"\nHex fold complete: {zip_path}")
    print(f"zip sha256 {hashlib.sha256(zip_path.read_bytes()).hexdigest()}")
    print("Nothing was published. hex web is a separate, explicit step.")
    return 0


if __name__ == "__main__":
    sys.exit(main())

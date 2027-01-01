"""Install this build into the selected RimSort instance without changing other instances."""

import datetime
import json
import os
import pathlib
import shutil
import xml.etree.ElementTree as ET

ROOT = pathlib.Path(__file__).resolve().parents[1]
DATA_HOME = pathlib.Path(os.environ.get("XDG_DATA_HOME", pathlib.Path.home() / ".local" / "share"))
SETTINGS = DATA_HOME / "RimSort" / "settings.json"
PACKAGE_ID = "oddbunny.warrenworldoptimize"
FOLDER_NAME = "WarrenWorldOptimize"


def main() -> None:
    settings = json.loads(SETTINGS.read_text())
    active_name = settings["current_instance"]
    instance = settings["instances"][active_name]
    config = pathlib.Path(instance["config_folder"]) / "ModsConfig.xml"
    local_mods = pathlib.Path(instance["local_folder"])
    game_mods = pathlib.Path(instance["game_folder"]) / "Mods"
    data = config.read_bytes()
    tree = ET.fromstring(data)
    active = tree.find("activeMods")
    if active is None:
        raise RuntimeError("Active mod list is missing")
    ids = [item.text for item in active.findall("li")]
    already_active = PACKAGE_ID in ids

    source_about = ROOT / "About" / "About.xml"
    source_dll = ROOT / "1.7" / "Assemblies" / "WarrenWorldOptimize.dll"
    if not source_about.is_file() or not source_dll.is_file():
        raise RuntimeError("Compiled mod files are missing")
    for mods_root in dict.fromkeys([local_mods, game_mods]):
        target = mods_root / FOLDER_NAME
        if target.exists():
            installed_about = target / "About" / "About.xml"
            if not installed_about.is_file() or ET.parse(installed_about).getroot().findtext("packageId") != PACKAGE_ID:
                raise RuntimeError(f"Installation folder contains another mod: {target}")
    close_tag = b"  </activeMods>"
    if not already_active and data.count(close_tag) != 1:
        raise RuntimeError("Unexpected activeMods formatting")

    for mods_root in dict.fromkeys([local_mods, game_mods]):
        target = mods_root / FOLDER_NAME
        (target / "About").mkdir(parents=True, exist_ok=True)
        (target / "1.7" / "Assemblies").mkdir(parents=True, exist_ok=True)
        shutil.copy2(source_about, target / "About" / "About.xml")
        shutil.copy2(source_dll, target / "1.7" / "Assemblies" / source_dll.name)

    if not already_active:
        stamp = datetime.datetime.now(datetime.timezone.utc).strftime("%Y%m%dT%H%M%SZ")
        backup = config.with_name(config.name + f".before-wwo-{stamp}")
        shutil.copy2(config, backup)
        updated = data.replace(close_tag, b"    <li>" + PACKAGE_ID.encode() + b"</li>\n" + close_tag)
        temporary = config.with_name(config.name + ".wwo-tmp")
        temporary.write_bytes(updated)
        ET.parse(temporary)
        os.replace(temporary, config)
        print(f"Backup: {backup}")
    print(f"{'Updated' if already_active else 'Installed'} {PACKAGE_ID} in RimSort instance {active_name}")
    print(f"Profile: {config}")
    print(f"Local mods: {local_mods / FOLDER_NAME}")
    print(f"Game mods: {game_mods / FOLDER_NAME}")


if __name__ == "__main__":
    main()

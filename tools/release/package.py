"""Validate the official Unity package and build a reproducible UPM tarball."""

from collections import Counter
from gzip import GzipFile
from hashlib import sha256
from io import BytesIO
import json
from pathlib import Path
import re
import tarfile


NAME = "com.pixelfx.unity"
PACKAGE = f"Packages/{NAME}"
CATALOG = "docs/migration.md"
MANIFEST = "package.json"
VARIANT = "Runtime/Core/PixelFxVariant.cs"
REGISTRY = "Runtime/Core/PixelFxLibrary.cs"
VERSION = re.compile(r"(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)")
# These GUIDs identify the original project example, even when referenced by YAML.
ORIGINAL = re.compile(rb"shuriken|af4161b303ad4cd6976e63628fc4ff17|78bb49fc631d48ceb00346664cbe8189", re.I)
PROJECT_CODE = re.compile(rb"original/[a-z0-9_-]+|class\s+\w+\s*:\s*(?:PixelFx\.)?PixelFxCustomEffect\b", re.I)


def require(condition, message):
    if not condition:
        raise ValueError(message)


def series(files):
    manifest = json.loads(files[MANIFEST])
    require(manifest["name"] == NAME, "Unexpected UPM package name")
    match = VERSION.fullmatch(manifest["version"])
    require(match and match[3] == "0" and int(match[1]) >= 1,
            "Set package.json version to MAJOR.MINOR.0, starting at 1.0.0")
    return int(match[1]), int(match[2])


def validate(files, migration):
    series(files)
    catalog = migration.split("## Upstream catalog", 1)[-1]
    ids = re.findall(r"^- \[x\] \x60([a-z0-9-]+/[a-z0-9-]+)\x60", catalog, re.M)
    require(len(ids) == len(set(ids)) == 244 and "- [ ]" not in catalog,
            "Expected 244 unique accepted IDs in docs/migration.md")
    for required in ("LICENSE.txt", "NOTICE.txt", REGISTRY, VARIANT, "Samples~/Demo/PixelFxDemo.cs"):
        require(files.get(required), f"Missing {required}")

    guids = {}
    folders = set()
    for path, data in files.items():
        parts = path.split("/")
        require(all(part and part not in (".", "..") and "\\" not in part for part in parts),
                f"Invalid package path {path}")
        # Editor templates may show how to implement a new project effect.
        if (any(part.lower() in {"original", "original.meta", "originals", "assets"} for part in parts)
                or ORIGINAL.search(path.encode()) or ORIGINAL.search(data)
                or (parts[0] != "Editor" and PROJECT_CODE.search(data))):
            raise ValueError(f"Project content or dependency in {path}")
        if path.endswith(".meta"):
            match = re.search(rb"^guid: ([0-9a-fA-F]{32})\s*$", data, re.M)
            require(match, f"Missing Unity GUID in {path}")
            guid = match[1].lower()
            require(guid not in guids, f"Duplicate GUID in {path} and {guids.get(guid)}")
            guids[guid] = path
        elif not any(part.endswith("~") for part in parts):
            require(path + ".meta" in files, f"Missing .meta for {path}")
            folders.update("/".join(parts[:n]) for n in range(1, len(parts)))
    for folder in folders:
        require(folder + ".meta" in files, f"Missing .meta for {folder}")

    registry = files[REGISTRY].decode("utf-8-sig")
    constants = dict(re.findall(r'const\s+string\s+(\w+)\s*=\s*"([a-z0-9-]+/[a-z0-9-]+)"', registry))
    registered = re.findall(r"new\s+PixelFxDefinition\s*\(\s*(\w+)\s*,", registry)
    require(Counter(constants.get(key) for key in registered) == Counter(ids),
            "Built-in registry does not match the upstream catalog")
    assets = {f"Runtime/Effects/{key}/{key.split('/')[1]}.asset": key for key in ids}
    actual = {path for path in files if path.endswith(".asset")}
    require(actual == assets.keys(), f"Unexpected or missing assets: {sorted(actual ^ assets.keys())}")
    script = next(g for g, path in guids.items() if path == VARIANT + ".meta")
    renderers = {path.rsplit("/", 1)[0] for path in files if path.endswith(".cs")}
    for path, key in assets.items():
        data = files[path]
        require(re.search(rb"^  effectId: " + key.encode() + rb"\s*$", data, re.M)
                and re.search(rb"^  useLibraryDefaults: 1\s*$", data, re.M)
                and b"m_Script: {fileID: 11500000, guid: " + script + b", type: 3}" in data,
                f"Incorrect PixelFxVariant binding in {path}")
        require(path.rsplit("/", 1)[0] in renderers, f"No implementation for {key}")
    print(f"Verified {len(ids)} official IDs, {len(assets)} assets and {len(guids)} Unity GUIDs")


def versioned(files, version):
    manifest = json.loads(files[MANIFEST])
    manifest["version"] = version
    encoded = (json.dumps(manifest, ensure_ascii=False, indent=2) + "\n").encode()
    return {**files, MANIFEST: encoded}


def build(files, version, output):
    output = Path(output)
    output.mkdir(parents=True, exist_ok=True)
    package = output / f"{NAME}-{version}.tgz"
    with package.open("wb") as stream, GzipFile(filename="", mode="wb", fileobj=stream, mtime=0) as gz:
        with tarfile.open(mode="w", fileobj=gz) as archive:
            for name, data in sorted(files.items()):
                entry = tarfile.TarInfo("package/" + name)
                entry.size = len(data)
                archive.addfile(entry, BytesIO(data))
    checksum = package.with_suffix(".tgz.sha256")
    checksum.write_text(f"{sha256(package.read_bytes()).hexdigest()}  {package.name}\n",
                        encoding="ascii", newline="\n")
    return package, checksum

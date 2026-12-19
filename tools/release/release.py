"""Run from the Unity project root. Only 'publish' on GitHub Actions can push a tag."""

import argparse
from io import BytesIO
import json
import os
from pathlib import Path
import subprocess
import tarfile
import tempfile

from package import CATALOG, MANIFEST, PACKAGE, VERSION, build, require, series, validate, versioned


def run(*args, data=None):
    return subprocess.check_output(args, input=data).decode("utf-8").strip()


def git(*args, data=None):
    return run("git", *args, data=data)


def snapshot(ref):
    # Read committed bytes in CI. No untracked files, checkout filters or line ending conversions.
    raw = subprocess.check_output(["git", "-c", "core.autocrlf=false", "archive",
                                   "--format=tar", f"{ref}:{PACKAGE}"])
    files = {}
    with tarfile.open(fileobj=BytesIO(raw)) as archive:
        for member in archive:
            if member.isdir():
                continue
            require(member.isfile(), f"Unexpected link: {member.name}")
            files[member.name] = archive.extractfile(member).read()
    listing = git("ls-tree", "-r", f"{ref}:{PACKAGE}").splitlines()
    require(len(listing) == len(files) and all(line.startswith("100644 blob ") for line in listing),
            "Only regular package files are supported")
    return files


def workspace():
    root = Path(PACKAGE)
    files = {}
    for path in root.rglob("*"):
        require(not path.is_symlink(), f"Unexpected link: {path}")
        if path.is_file():
            files[path.relative_to(root).as_posix()] = path.read_bytes()
    return files


def latest(tags):
    versions = [tuple(map(int, m.groups())) for tag in tags
                if tag.startswith("v") and (m := VERSION.fullmatch(tag[1:])) and int(m[1]) >= 1]
    return max(versions, default=None)


def number(major_minor, previous):
    if previous:
        require(major_minor >= previous[:2], "Refusing to roll the release series backwards")
    patch = previous[2] + 1 if previous and major_minor == previous[:2] else 0
    return ".".join(map(str, (*major_minor, patch)))


def notes(repo, tag, source):
    base = f"https://github.com/{repo}"
    docs = f"{base}/blob/{source}"
    url = f"{base}.git?path=/{PACKAGE}#{tag}"
    return (f"PixelFX for Unity {tag} · 244 effects · Unity 2022.3\n\n"
            f"Unity Package Manager → Add package from git URL\n\n"
            f"    {url}\n\n"
            f"[中文使用说明]({docs}/README.md) · [English guide]({docs}/README.en.md) · "
            f"[Authoring]({docs}/docs/authoring.md)\n\n"
            f"Source [{source}]({base}/commit/{source})\n")


def release_tree(source, manifest, readme):
    # Construct a tag-only tree without staging files or writing a commit to main.
    def blob(data, name):
        oid = git("hash-object", "-w", "--stdin", data=data)
        return f"100644 blob {oid}\t{name}"

    def tree(entries):
        return git("mktree", data=("\n".join(entries) + "\n").encode())

    entries = git("ls-tree", f"{source}:{PACKAGE}").splitlines()
    entries = [e for e in entries if not e.endswith("\t" + MANIFEST)]
    package = tree(entries + [blob(manifest, MANIFEST)])
    packages = tree([f"040000 tree {package}\t{PACKAGE.split('/')[1]}"])
    return tree([f"040000 tree {packages}\tPackages", blob(readme.encode(), "README.md")])


def finish(tag, source, files, body, output):
    # A run interrupted after pushing the tag or uploading one file must be restartable.
    version = tag[1:]
    assets = build(files, version, output)
    query = f'.[] | select(.tag_name == "{tag}")'
    result = run("gh", "api", "--paginate", "repos/{owner}/{repo}/releases?per_page=100", "--jq", query)
    release = json.loads(result) if result else None
    if release:
        require(source in release["body"], f"Unexpected release owner for {tag}")
        if not release["draft"]:
            names = {a["name"] for a in release["assets"] if a["state"] == "uploaded"}
            require(all(p.name in names for p in assets), f"Incomplete published release {tag}")
            print(f"{tag} is already published")
            return
    else:
        run("gh", "release", "create", tag, "--verify-tag", "--draft", "--generate-notes",
            "--title", f"PixelFX for Unity {tag}", "--notes", body)
    # Only the verified draft can be resumed. Published assets are never replaced.
    run("gh", "release", "upload", tag, *map(str, assets), "--clobber")
    print(run("gh", "release", "edit", tag, "--draft=false", "--latest"))


def publish(files, output, env):
    source = git("rev-parse", "HEAD")
    require(env.get("GITHUB_ACTIONS") == "true" and env.get("GITHUB_REF") == "refs/heads/main"
            and env.get("GITHUB_EVENT_NAME") in ("push", "workflow_dispatch")
            and source == env.get("GITHUB_SHA"), "Publishing requires a GitHub Actions checkout of main")
    repo = env["GITHUB_REPOSITORY"]
    previous = latest(git("tag", "--list", "v*").splitlines())
    if previous:
        old_version = ".".join(map(str, previous))
        old_tag = "v" + old_version
        old_source = git("show", "-s", "--format=%P", old_tag + "^{commit}")
        require(len(old_source.split()) == 1, f"Unexpected parent for {old_tag}")
        old_body = notes(repo, old_tag, old_source)
        tagged = versioned(snapshot(old_source), old_version)
        expected = release_tree(old_source, tagged[MANIFEST], old_body)
        require(git("rev-parse", old_tag + "^{tree}") == expected, f"Conflicting tag {old_tag}")
        base = git("merge-base", old_source, source)
        if base == source and old_source != source:
            print(f"Skipping older workflow run, already at {old_tag}")
            return
        require(base == old_source, "Latest release is outside the main branch history")
        finish(old_tag, old_source, tagged, old_body, output)
        if git("rev-parse", f"{source}:{PACKAGE}") == git("rev-parse", f"{old_source}:{PACKAGE}"):
            return

    version = number(series(files), previous)
    tag = "v" + version
    body = notes(repo, tag, source)
    tagged = versioned(files, version)
    tree = release_tree(source, tagged[MANIFEST], body)
    commit = git("commit-tree", tree, "-p", source, "-m", f"Release {tag} from {source}")
    require(snapshot(commit) == tagged, "Tag and UPM tarball contents differ")
    # The remote rejects a conflicting tag. No force-push is used, including on a retry.
    git("push", "origin", f"{commit}:refs/tags/{tag}")
    finish(tag, source, tagged, body, output)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("command", choices=["check", "dry-run", "publish"])
    parser.add_argument("--output", help="Optional directory for dry-run artifacts")
    args = parser.parse_args()
    committed = args.command == "publish"
    files = snapshot("HEAD") if committed else workspace()
    migration = git("show", "HEAD:" + CATALOG) if committed else Path(CATALOG).read_text(encoding="utf-8-sig")
    validate(files, migration)
    with tempfile.TemporaryDirectory() as temp:
        if committed:
            publish(files, temp, os.environ)
        elif args.command == "dry-run":
            previous = latest(git("tag", "--list", "v*").splitlines())
            version = number(series(files), previous)
            _, checksum = build(versioned(files, version), version, args.output or temp)
            print(f"Candidate for changed package: {checksum.read_text().strip()}")


if __name__ == "__main__":
    main()

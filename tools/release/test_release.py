"""Offline fixtures. No GitHub access, git staging, commits or tags."""

import hashlib
import json
from pathlib import Path
import tarfile
import tempfile
import unittest
from unittest.mock import patch

from package import CATALOG, MANIFEST, REGISTRY, build, validate, versioned
import release


class PackageTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.package = release.workspace()
        cls.migration = Path(CATALOG).read_text(encoding="utf-8-sig")

    def test_official_package(self):
        validate(self.package, self.migration)

    def test_reject_broken_catalog_and_project_content(self):
        asset = "Runtime/Effects/melee/heavy-cleave/heavy-cleave.asset"
        changes = [
            (asset, self.package[asset].replace(b"melee/heavy-cleave", b"melee/missing")),
            (asset + ".meta", self.package[REGISTRY + ".meta"]),
            (REGISTRY, self.package[REGISTRY].replace(b"melee/heavy-cleave", b"melee/unknown")),
            ("Samples~/Demo/PixelFxDemo.cs", b"player.Play(PixelFxLibrary.Shuriken)"),
            ("Samples~/Demo/PixelFxDemo.cs", b"class Secret : PixelFxCustomEffect {}"),
            ("Samples~/Demo/Private.asset", b"effectId: original/secret"),
            ("Runtime/Effects/original/private.cs", b""),
        ]
        for name, content in changes:
            with self.subTest(name=name), self.assertRaises(ValueError):
                validate({**self.package, name: content}, self.migration)

    def test_archive(self):
        files = versioned(self.package, "1.0.7")
        with tempfile.TemporaryDirectory() as directory:
            archive, checksum = build(files, "1.0.7", directory)
            digest = hashlib.sha256(archive.read_bytes()).hexdigest()
            self.assertEqual(checksum.read_text(), f"{digest}  {archive.name}\n")
            with tarfile.open(archive) as bundle:
                self.assertEqual(set(bundle.getnames()), {"package/" + path for path in files})
                self.assertEqual(json.load(bundle.extractfile("package/package.json"))["version"], "1.0.7")
            build(files, "1.0.7", directory)
            self.assertEqual(hashlib.sha256(archive.read_bytes()).hexdigest(), digest)


class ReleaseTests(unittest.TestCase):
    def test_versions(self):
        old = release.latest(["v0.1.0", "v1.0.1-preview", "unrelated"])
        self.assertEqual(release.number((1, 0), old), "1.0.0")
        current = release.latest(["v1.0.10", "v1.0.9", "v0.1.0"])
        self.assertEqual(release.number((1, 0), current), "1.0.11")
        self.assertEqual(release.number((1, 1), current), "1.1.0")
        self.assertEqual(release.number((2, 0), current), "2.0.0")
        with self.assertRaises(ValueError):
            release.number((1, 0), (1, 1, 4))

    def test_draft_retry_and_published_release(self):
        with tempfile.TemporaryDirectory() as output, patch.object(release, "run") as run:
            def finish():
                release.finish("v1.0.0", "abc", {}, "Source abc", output)

            run.side_effect = ["", "draft", "uploaded", "published"]
            finish()
            self.assertIn("--generate-notes", run.call_args_list[1].args)
            assets = [{"name": p.name, "state": "uploaded"} for p in Path(output).iterdir()]
            release_info = {"body": "Source abc", "draft": True, "assets": assets[:1]}
            run.reset_mock()
            run.side_effect = [json.dumps(release_info), "uploaded", "published"]
            finish()
            self.assertEqual(run.call_args_list[1].args[:3], ("gh", "release", "upload"))
            run.reset_mock()
            run.side_effect = [json.dumps({**release_info, "draft": False, "assets": assets})]
            finish()
            self.assertEqual(run.call_count, 1)
            run.side_effect = [json.dumps({**release_info, "body": "unrelated"})]
            with self.assertRaises(ValueError):
                finish()

    env = dict(GITHUB_ACTIONS="true", GITHUB_REF="refs/heads/main", GITHUB_EVENT_NAME="workflow_dispatch",
               GITHUB_SHA="current", GITHUB_REPOSITORY="test/pixelfx")

    def test_initial_publication_is_tag_only(self):
        files = {MANIFEST: b'{"name":"com.pixelfx.unity","version":"1.0.0"}'}
        with patch.object(release, "git") as git, patch.object(release, "snapshot", return_value=versioned(files, "1.0.0")), \
                patch.object(release, "release_tree", return_value="tree"), patch.object(release, "finish") as finish:
            git.side_effect = ["current", "v0.1.0", "commit", ""]
            release.publish(files, None, self.env)
            self.assertEqual(git.call_args.args, ("push", "origin", "commit:refs/tags/v1.0.0"))
            self.assertIn("?path=/Packages/com.pixelfx.unity#v1.0.0", finish.call_args.args[3])
            git.side_effect = ["current"]
            with self.assertRaisesRegex(ValueError, "checkout of main"):
                release.publish(files, None, {**self.env, "GITHUB_EVENT_NAME": "pull_request"})

    def test_retry_stale_run_and_conflicting_tag(self):
        files = {MANIFEST: b'{"name":"com.pixelfx.unity","version":"1.0.0"}'}
        with patch.object(release, "git") as git, patch.object(release, "snapshot", return_value=files), \
                patch.object(release, "release_tree", return_value="tree"), patch.object(release, "finish") as finish:
            previous = ["current", "v1.0.0", "source"]
            git.side_effect = previous + ["tree", "source", "same package", "same package"]
            release.publish(files, None, self.env)
            self.assertEqual(finish.call_count, 1)
            self.assertEqual(finish.call_args.args[0], "v1.0.0")
            finish.reset_mock()
            git.side_effect = previous + ["tree", "current"]
            release.publish(files, None, self.env)
            finish.assert_not_called()
            git.side_effect = previous + ["conflicting tree"]
            with self.assertRaisesRegex(ValueError, "Conflicting tag"):
                release.publish(files, None, self.env)
            finish.assert_not_called()

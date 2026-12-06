"""Publish a tested preview ZIP and Dalamud manifest to the dedicated feed branch."""
import json
import os
import pathlib
import shutil
import subprocess
import time
import zipfile

REPO = os.environ["GITHUB_REPOSITORY"]
BRANCH = "dev-feed"
DIST = pathlib.Path(os.environ["RUNNER_TEMP"]) / "preview-dist"
ASSET = "latest.zip"
INTERNAL_NAME = "ARealmRepopulatedIshgardPreview"
MANIFEST = f"{INTERNAL_NAME}.json"

def git(*args, **kwargs):
    return subprocess.run(["git", *args], check=True, text=True, **kwargs)

packages = list(DIST.rglob(ASSET))
if len(packages) != 1:
    raise SystemExit(f"Expected exactly one packaged {ASSET}, found {packages}")
package = packages[0]
with zipfile.ZipFile(package) as archive:
    names = archive.namelist()
    if f"{INTERNAL_NAME}.dll" not in names:
        raise SystemExit("The package is missing the root plugin DLL.")
    if MANIFEST in names:
        manifest = json.loads(archive.read(MANIFEST).decode("utf-8-sig"))
    else:
        candidates = list(DIST.rglob(MANIFEST))
        if len(candidates) != 1:
            raise SystemExit("Could not find an unambiguous packaged manifest.")
        manifest = json.loads(candidates[0].read_text(encoding="utf-8-sig"))
assert manifest["InternalName"] == INTERNAL_NAME
version = manifest["AssemblyVersion"]
assert version.split(".")[-1] == os.environ["GITHUB_RUN_NUMBER"], version

git("config", "user.name", "github-actions[bot]")
git("config", "user.email", "41898282+github-actions[bot]@users.noreply.github.com")
remote = git("ls-remote", "--heads", "origin", f"refs/heads/{BRANCH}", capture_output=True).stdout
if remote.strip():
    git("fetch", "--depth=1", "origin", f"refs/heads/{BRANCH}")
    git("switch", "-c", BRANCH, "FETCH_HEAD")
    # Never replace a newer build when an older workflow finishes late.
    manifest_path = pathlib.Path("pluginmaster.json")
    if manifest_path.exists():
        previous = json.loads(manifest_path.read_text(encoding="utf-8"))[0]["AssemblyVersion"]
        if tuple(map(int, previous.split("."))) >= tuple(map(int, version.split("."))):
            print(f"Skipping {version}; feed already has {previous}.")
            raise SystemExit(0)
else:
    git("switch", "--orphan", BRANCH)

shutil.copyfile(package, ASSET)
git("add", "--", ASSET)
git("commit", "-m", f"Package Ishgard preview {version}")
payload = git("rev-parse", "HEAD", capture_output=True).stdout.strip()
download = f"https://raw.githubusercontent.com/{REPO}/{payload}/{ASSET}"
manifest.update(
    DownloadLinkInstall=download,
    DownloadLinkUpdate=download,
    DownloadLinkTesting=download,
    LastUpdate=int(time.time()),
    IsTestingExclusive=False,
)
for key in ("TestingAssemblyVersion", "TestingDalamudApiLevel", "TestingChangelog"):
    manifest.pop(key, None)
pathlib.Path("pluginmaster.json").write_text(
    json.dumps([manifest], ensure_ascii=False, indent=2) + "\n", encoding="utf-8"
)
git("add", "--", "pluginmaster.json")
git("commit", "-m", f"Update Dalamud preview feed to {version}")
git("push", "origin", f"HEAD:refs/heads/{BRANCH}")
print(f"Feed published: https://raw.githubusercontent.com/{REPO}/{BRANCH}/pluginmaster.json")

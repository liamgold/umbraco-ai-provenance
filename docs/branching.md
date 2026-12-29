# AI Provenance: branches, merge-ups and releases

This guide explains which branch holds which Umbraco version, how a change reaches every version, and how to release.

The package follows the model that Umbraco CMS uses: one branch per supported Umbraco version, and changes merge **up** from the oldest version to the newest.

## Branches

| Branch | Umbraco version | Package versions | Receives |
|---|---|---|---|
| `v17/main` | 17, Long Term Support (LTS) | `17.x` | Fixes and features |
| `v18/main` | 18, Short Term Support (STS) | `18.x` | Fixes and features, until Umbraco 18 support ends in June 2027 |
| `main` | 19, the newest version | `19.x` | Everything, through merge-ups |

- `main` is always the newest supported Umbraco version, and is the default branch.
- Every older supported version has a `vN/main` branch, where `N` is the Umbraco major version.
- The package's major version is the Umbraco major version. Minor and patch numbers are separate for each line, so `17.2.0` and `18.1.0` can hold the same feature.
- Each branch's `src/Directory.Packages.props` limits the Umbraco dependency to its own version, for example `[18.0.0, 18.999.999)`. NuGet then refuses to install the package on another Umbraco version.

## Where a change starts

Start a change on the **oldest** branch that needs it. It then merges up to every newer version.

| Change | Start on |
|---|---|
| A fix | The oldest supported branch that has the bug |
| A feature for all versions | `v17/main` |
| A feature that needs an API from a newer Umbraco version | The oldest branch that has the API |
| Work for one version only, such as an Umbraco upgrade | That version's branch |

1. Create a branch from the version branch, for example `fix/copy-marks` from `v17/main`.
2. Open a pull request into the same version branch.
3. Merge it. Squash or merge commit both work here.
4. Merge up, as the next section describes.

Never merge a newer branch into an older one. That brings the newer Umbraco version's code into the older package.

## Merge up

A merge-up takes everything new on one version branch into the next one. The order is `v17/main` → `v18/main` → `main`. Do one step at a time.

1. Create a branch from the **target**, and merge the **source** into it:

   ```bash
   git fetch origin
   git switch -c merge/v17-to-v18 origin/v18/main
   git merge --no-ff origin/v17/main
   ```

2. Resolve any conflicts. See the table below.
3. Run `npm run build` in `src/Umbraco.Community.AIProvenance/Client`, then `dotnet test` from `src`.
4. Push the branch and open a pull request into the target, titled `Merge v17/main into v18/main`.
5. Merge the pull request with **Create a merge commit**. Do not squash or rebase it.
6. Repeat for the next step, with `merge/v18-to-main`.

A merge commit records which commits the target already has, so the next merge-up brings only new changes. A squash loses that record, and the same changes then conflict on every later merge-up.

### Conflicts

Most conflicts are in files that differ between versions on purpose. In those files, keep the **target** branch's version, then apply the incoming change by hand if it still applies.

| File or folder | Keep |
|---|---|
| `src/Directory.Packages.props` | The target's Umbraco and Umbraco.AI versions |
| `TargetFramework` in the project files, and `dotnet-version` in `.github/workflows/` | The target's .NET version. Umbraco 19 needs .NET 11, and Umbraco 17 and 18 use .NET 10 |
| `src/Umbraco.Community.AIProvenance/Api/` | The target's Management API code. Port the incoming change to it |
| `src/Umbraco.Community.AIProvenance.TestSite` | The target's Umbraco version and settings |
| `src/Umbraco.Community.AIProvenance/Client/package.json`, `package-lock.json` and `src/api/` | The target's `@umbraco-cms/backoffice` version and generated client. Regenerate the client if the API changed |
| The test site's `uSync/vN` folder | The target's folder. uSync names it after the Umbraco version, so apply a schema change from the source's folder to the target's by hand |
| `tests/Umbraco.Community.AIProvenance.Tests/TestAssemblySetup.cs` | The target's content root setting. Umbraco 19 names it after the test assembly |
| `AGENTS.md`, `docs/design.md` (Umbraco versions) and `docs/discovery.md` | The target's Umbraco.AI branch, versions and findings |
| The supported versions in `.github/README.md` and `docs/README_nuget*.md` | The target's versions |

If a change does not apply to the newer version at all, still merge it up. Resolve the merge so the target's code stays as it was. Git then records the change as merged, and it does not come back.

### A change that landed on a newer branch first

1. Cherry-pick it to the older branch, through a pull request: `git cherry-pick -x <commit>`.
2. Merge up as normal. The change is already on the newer branch, so the merge has little or nothing to resolve.

## Builds

`.github/workflows/build.yml` builds, tests and packs. It runs on every pull request, and on every push to `main` or a `vN/main` branch. It does not publish anything.

## Releases

A merge does not release anything. Each version releases on its own, when a GitHub release is published.

1. Check that the branch's last build passed, and that no merge-up from the older branch is waiting.
2. Choose the version number. The major version is the branch's Umbraco version. Raise the minor version for a feature and the patch version for a fix.
3. Draft a GitHub release with the tag `v<version>`, for example `v18.0.1`. Set the **target** to the version's branch. GitHub's default target is `main`, which is wrong for every other version.
4. Publish the release. `.github/workflows/release.yml` then builds the tagged commit, tests it, and pushes both packages to NuGet.
5. Merge up, then release the next version if it needs the same change.

The workflow compares the tag's major version with the Umbraco version in the tagged commit's `src/Directory.Packages.props`. If they differ, it fails before it publishes. A `v17.1.1` tag on `main` therefore cannot publish Umbraco 19 code as a `17.x` package.

A pre-release uses a suffix, for example `v18.0.0-beta.1`. Tick **Set as a pre-release** on the GitHub release.

## Add a new Umbraco version

When a new Umbraco major version needs support, `main` moves to it. In this example, `main` holds Umbraco 19 and Umbraco 20 is new.

1. Merge everything up, so `main` has every change.
2. Create `v19/main` from `main`. Add it to the repository's branch ruleset.
3. On a branch from `main`, upgrade to Umbraco 20 and the matching Umbraco.AI version. Change the dependency ranges, the test site, `AGENTS.md` and the supported versions in the READMEs.
4. Record the findings about the new version in [discovery.md](discovery.md).
5. Release `20.0.0-beta.1` from `main`, then `20.0.0`.
6. Update the tables in this guide. The merge-up order gains a step: `v19/main` → `main`.

## Retire a version

Retire a version branch when Umbraco ends security support for that version.

1. Make a last release if the branch has unreleased changes.
2. Remove the branch from the merge-up order. The branch below it now merges into the branch above it.
3. Remove the version from the supported versions in the READMEs and from the tables in this guide.
4. Keep the branch. Its tags and history stay useful.

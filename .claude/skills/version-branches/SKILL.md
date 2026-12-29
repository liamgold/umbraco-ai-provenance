---
name: version-branches
description: Work with this repository's Umbraco version branches (v17/main, v18/main, main). Use to choose the branch a change starts on, to merge a version branch up into the next one, to draft a release for one Umbraco version, or to add a branch for a new Umbraco version. Use when the user says "merge up", "upmerge", "release 17.x / 18.x / 19.x", "which branch does this go on", "backport this" or "add support for Umbraco N".
---

# Version branches

`docs/branching.md` holds the rules. Read it first, and follow it. This skill adds the checks and the order of work. If the two differ, the guide is right: tell the user, and fix the skill.

## Limits

- Never push to `main` or a `vN/main` branch. Every change goes through a pull request.
- Never merge a pull request unless the user asks in this conversation.
- Never publish a GitHub release. Publishing sends packages to NuGet, and a NuGet version cannot be replaced. Create a draft, and the user publishes it.
- Never merge a newer version branch into an older one.
- Stop at the first git command that fails. Do not run the next step on whatever branch is checked out.

## Start

1. Run `git fetch origin --tags`.
2. Read the Branches table in `docs/branching.md` for the current branches and the merge-up order.
3. Check that each branch in the table exists on `origin`. If one is missing, say so and stop.
4. Check that `git status` shows no changes. A build can leave changed files, and they block a branch switch. Show the user any change you did not make before discarding it.

## Open a pull request

This applies to every pull request the skill opens.

1. Check the current branch is the one you mean to send: `git branch --show-current`.
2. Name both ends: `gh pr create --head <work branch> --base <version branch>`. Without `--head`, the pull request comes from whatever branch is checked out.
3. Read the pull request back: `gh pr view <number> --json headRefName,baseRefName`. If the head is `main` or a `vN/main` branch, and the base is an older version, close the pull request at once and tell the user.

## Choose the branch for a change

Use the "Where a change starts" table in the guide. For a fix, find the oldest branch that has the bug: check the code on each version branch, oldest first. Tell the user the branch and the reason, then create the work branch from it.

## Merge up

Do one step of the order at a time, oldest first.

1. Check for something to merge: `git log --oneline origin/<target>..origin/<source>`. If it is empty, say so and move to the next step.
2. Check that no merge-up pull request is already open for this step: `gh pr list --base <target> --search "Merge in:title"`.
3. Create the branch from the target and merge the source, as the guide shows. Name it `merge/v17-to-v18` or `merge/v18-to-main`.
4. Resolve conflicts with the guide's Conflicts table. For a conflict in a file that is not in the table, show the user both sides and recommend one.
5. Check the version-specific files after the merge, even without conflicts. Git can merge a line cleanly and still be wrong:
   - `src/Directory.Packages.props` still has the target's Umbraco and Umbraco.AI ranges.
   - `AGENTS.md` still names the target's Umbraco.AI branch.
   - The READMEs still show the target's supported versions.
6. Run `npm run build` in `src/Umbraco.Community.AIProvenance/Client`, then `dotnet test` from `src`. Fix failures on the merge branch.
7. Push, and open a pull request into the target titled `Merge <source> into <target>`, as "Open a pull request" describes. List the merged pull requests and each conflict with its resolution in the description. State that it needs **Create a merge commit**.
8. When the user asks for the merge, use `gh pr merge <number> --merge`. Never use `--squash` or `--rebase` for a merge-up.
9. Offer the next step of the order.

## Draft a release

1. Ask which version line to release, if the user did not say.
2. Check the branch:
   - The last `Build and test` run on the branch passed: `gh run list --branch <branch> --workflow build.yml --limit 1`.
   - No merge-up from the older branch is waiting: `git log --oneline origin/<branch>..origin/<older branch>` is empty. If it is not, offer the merge-up first.
   - There is something to release: `git log --oneline <last tag of this line>..origin/<branch>`.
3. Work out the version:
   - The major version is the Umbraco major version in the branch's `src/Directory.Packages.props`.
   - Find the line's last tag: `git tag --list "v<major>.*" --sort=-v:refname`.
   - Raise the minor version if the changes include a feature. Otherwise raise the patch version.
   - Confirm the number with the user. Ask whether it is a pre-release.
4. Create the draft, with the target set to the branch:

   ```bash
   gh release create v<version> --target <branch> --draft --generate-notes --notes-start-tag <last tag of this line> --title "<version>"
   ```

   Add `--prerelease` for a pre-release. Without `--notes-start-tag`, the notes compare against the newest tag in the repository, which can belong to another version line.
5. Give the user the draft's link. Remind them that publishing it pushes to NuGet.
6. After the user publishes, watch the `Publish to NuGet` run with `gh run watch`. If it fails, show the failing step. The version check fails when the tag and the target branch belong to different Umbraco versions.
7. Check both packages show the new version on NuGet. The index can take a few minutes.
8. Offer the merge-up, then the next line's release if it needs the same change.

## Add a branch for a new Umbraco version

Follow "Add a new Umbraco version" in the guide. Check each new Umbraco and Umbraco.AI API in its source before using it, and record the findings in `docs/discovery.md`, as `AGENTS.md` requires. The branch ruleset is a repository setting: tell the user the change it needs, and make it only if they ask.

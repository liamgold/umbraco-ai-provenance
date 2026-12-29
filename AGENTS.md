# Umbraco.Community.AIProvenance

Umbraco package that records AI involvement in content, per property. `docs/design.md` holds the decisions and data model, `docs/roadmap.md` the build phases, and `docs/development.md` how to run and test. This branch, `v18/main`, is the Umbraco 18 build.

- Build the roadmap phases in order. Meet each phase's acceptance criteria before the next one starts.
- Ask the user before changing a decision in `docs/design.md`.
- Check an Umbraco or Umbraco.AI API in its source, its docs or the running test site before using it. Record findings in `docs/discovery.md`.
- Use Umbraco.AI's `v18/main` branch, the Umbraco-CMS `release-18.x` tags and the Umbraco 18 docs. The default branches and docs.umbraco.com show newer versions.
- Write all code from scratch. Don't copy code, samples or API names from the products under Prior art in `docs/design.md`.
- Only the `Umbraco.Community.AIProvenance.UmbracoAI` add-on (Phase 4) references Umbraco.AI. The main package must work without it.
- Each supported Umbraco version has its own branch. Follow `docs/branching.md` for branches, merge-ups and releases, and use the `version-branches` skill for them.
- Keep Management API code in one folder. It differs between Umbraco 17 and 18, so that folder is where merge-ups from `v17/main` conflict.
- After a change in `Client/`, run `npm run build` there. The test site serves the built files from `wwwroot`, so unbuilt changes don't show.

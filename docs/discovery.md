# AI Provenance: discovery

These notes answer the Phase 0 questions in the [roadmap](roadmap.md). Every finding links to the source it comes from.

- **Umbraco CMS:** tag `release-17.8.1`. Links use `https://github.com/umbraco/Umbraco-CMS/blob/release-17.8.1/`.
- **Umbraco.AI:** branch `v17/main` at commit `bca4f24` (11 Nov 2026). Links use that commit, so they don't move.
- `C/` in a CMS path means `src/Umbraco.Web.UI.Client/src/packages/`.

Checked on 13 Nov 2026.

## Summary

| Question | Answer | Effect on the design |
|---|---|---|
| 1. Versions | Umbraco.AI 17.8.0 needs Umbraco 17.5.0 or later | Code that references Umbraco.AI needs 17.5. The core package can stay at 17.0 |
| 2. Applied suggestions | No event or hook when an editor applies a suggestion | Automatic marking of editor-applied suggestions is not possible in a supported way |
| 3. Agent writes | Server-side, with a detectable AI context that includes the provider and model | Automatic marking of agent writes is workable |
| 4. Backoffice | Property actions work. No supported place for a badge by the label | The indicator needs an alternative |
| 5. Notifications | All present. Publish reports cultures, but not segments | No change |
| 6. Delivery API | Extending the content response builder works, but only one replacement can be active. A package controller can reuse Umbraco's content controller base | The marks have their own endpoints |
| 7. Management API | Standard package pattern, with the document update permission check | No change |
| 8. Rollback | The rollback notification does not say which version | Rollback needs version snapshots, or stays a known gap |

## 1. Versions

- Umbraco.AI's 17 line on NuGet is **Umbraco.AI 17.8.0**, Prompt 17.4.x and Agent 17.4.x. The 18.x versions are for Umbraco 18.
- Umbraco.AI depends on Umbraco **`[17.5.0, 17.999.999)`** ([`Directory.Packages.props#L17-L21`](https://github.com/umbraco/Umbraco.AI/blob/bca4f24c19ca1d2c4fea82dd955ee0b3f3416b23/Directory.Packages.props#L17-L21)).
- Each product folder splits into `.Core`, `.Web`, `.Web.StaticAssets`, persistence and `.Startup` projects. Package IDs match the project names, for example `Umbraco.AI.Core`.

## 2. Applied suggestions

**Umbraco.AI fires nothing when an editor applies a suggestion.** The whole apply path runs in the browser.

- **Prompt property action.** The action opens the preview modal, waits for the result, and calls the entity adapter's `applyValueChange` ([`prompt-insert.property-action.ts#L187-L197`](https://github.com/umbraco/Umbraco.AI/blob/bca4f24c19ca1d2c4fea82dd955ee0b3f3416b23/Umbraco.AI.Prompt/src/Umbraco.AI.Prompt.Web.StaticAssets/Client/src/prompt/property-actions/prompt-insert.property-action.ts#L187-L197)).
- **Document adapter.** `applyValueChange` reads the existing value, prepares the new one and calls `setPropertyValue` on the document workspace ([`document.adapter.ts#L313-L358`](https://github.com/umbraco/Umbraco.AI/blob/bca4f24c19ca1d2c4fea82dd955ee0b3f3416b23/Umbraco.AI/src/Umbraco.AI.Web.StaticAssets/Client/src/entity-adapter/adapters/document.adapter.ts#L313-L358)). The editor then saves the document as usual.
- **Rich text toolbar.** The TipTap prompt button inserts the text straight into the editor, without the adapter ([`prompts-tiptap-toolbar.element.ts#L336-L351`](https://github.com/umbraco/Umbraco.AI/blob/bca4f24c19ca1d2c4fea82dd955ee0b3f3416b23/Umbraco.AI.Prompt/src/Umbraco.AI.Prompt.Web.StaticAssets/Client/src/prompt/tiptap/prompts-tiptap-toolbar.element.ts#L336-L351)).
- **No event.** A search of the Prompt client, the entity adapters and Copilot found no event, callback, observable or context for an applied value. The only `dispatchEvent` calls are in unrelated tag-input components.
- **Data available at apply time:** document key, property alias, culture, segment, block element key and the previous value. The provider and model are not available in the browser. The prompt execution response has only the content, usage and result options.
- **Server side.** `AIPromptExecutedNotification` carries the document, property alias, culture and segment. It fires when Umbraco.AI generates a suggestion, not when the editor accepts it.

**Options without an upstream change:**

| Option | Problem |
|---|---|
| Replace Umbraco.AI's `document` entity adapter with a wrapper | Depends on Umbraco.AI internals. Misses the rich text toolbar |
| Compare the property value before and after the prompt modal | Misses the rich text toolbar. Fragile |
| Match `AIPromptExecutedNotification` with the next save | Records that AI generated a suggestion, not that the editor used it |

None of these is reliable enough to set a mark the editor did not ask for. The extension point that Umbraco.AI needs is in [Proposed Umbraco.AI extension points](#proposed-umbracoai-extension-points).

## 3. Agent writes

**Agent writes run on the server, and they are detectable.**

- **Write tools** live in `Umbraco.AI.Core/Tools/Umbraco/`: `set_umbraco_content_value`, `update_umbraco_content`, `create_umbraco_content`, publish, unpublish, delete and others. They save through `IContentEditingService` with the current user's key ([`UmbracoWriteAuthorizer.cs`](https://github.com/umbraco/Umbraco.AI/blob/bca4f24c19ca1d2c4fea82dd955ee0b3f3416b23/Umbraco.AI/src/Umbraco.AI.Core/Tools/Umbraco/UmbracoWriteAuthorizer.cs)). Nothing on the save itself marks it as AI.
- **Tool notifications.** Every server-side tool call publishes `AIToolExecutingNotification` and `AIToolExecutedNotification`. They carry the tool, its arguments (document, alias, culture, segment) and the runtime context ([`AIToolNotificationInvoker.cs#L44-L114`](https://github.com/umbraco/Umbraco.AI/blob/bca4f24c19ca1d2c4fea82dd955ee0b3f3416b23/Umbraco.AI/src/Umbraco.AI.Core/Tools/AIToolNotificationInvoker.cs#L44-L114)).
- **Runtime context.** `IAIRuntimeContextAccessor.Context` is public, and it is not null while a tool runs ([`IAIRuntimeContextAccessor.cs`](https://github.com/umbraco/Umbraco.AI/blob/bca4f24c19ca1d2c4fea82dd955ee0b3f3416b23/Umbraco.AI/src/Umbraco.AI.Core/RuntimeContext/IAIRuntimeContextAccessor.cs)). It flows through the async call, so a `ContentSavingNotification` handler in the same flow sees it. **Confirmed on 13 Nov 2026**: an agent on Azure `gpt-5-nano` changed two properties, and the add-on marked both, with the provider and model.
- **Provider and model.** `ScopedProfileChatClient` stores the profile, provider and model in the runtime context ([`ScopedProfileChatClient.cs#L124`](https://github.com/umbraco/Umbraco.AI/blob/bca4f24c19ca1d2c4fea82dd955ee0b3f3416b23/Umbraco.AI/src/Umbraco.AI.Core/Chat/ScopedProfileChatClient.cs#L124)), under the keys `Umbraco.AI.ProviderId` and `Umbraco.AI.ModelId` ([`Constants.cs#L105-L120`](https://github.com/umbraco/Umbraco.AI/blob/bca4f24c19ca1d2c4fea82dd955ee0b3f3416b23/Umbraco.AI/src/Umbraco.AI.Core/Constants.cs#L105-L120)).
- **Automate** runs agents on the server with the same tools, under a service account. The same detection applies.
- **Copilot browser tools** apply values in the browser through the entity adapter, like prompts. They have the same gap as section 2.

**Approach:** handle `ContentSavingNotification`. When `IAIRuntimeContextAccessor.Context` is not null, compare the old and new property values, and mark each changed property with the rules in [`design.md`](design.md#automatic-marking-covers-agent-writes). This needs a reference to `Umbraco.AI.Core`.

The AI disclosure notice from Umbraco.AI PRs #440 and #441 is a global UI setting. It stores nothing per content item.

## 4. Backoffice extension points

### Property actions

- **Manifest:** `type: 'propertyAction'`, with a required `forPropertyEditorUis` list and optional conditions ([`property-action.extension.ts`](https://github.com/umbraco/Umbraco-CMS/blob/release-17.8.1/src/Umbraco.Web.UI.Client/src/packages/core/property-action/property-action.extension.ts)).
- **API:** extend `UmbPropertyActionBase` and implement `execute()`.
- **Property data:** consume `UMB_PROPERTY_CONTEXT` for the alias, value and variant (`getAlias()`, `getValue()`, `getVariantId()`). The built-in clear action does the same ([`property-action-clear.controller.ts`](https://github.com/umbraco/Umbraco-CMS/blob/release-17.8.1/src/Umbraco.Web.UI.Client/src/packages/core/property-action/kinds/clear/property-action-clear.controller.ts)). For the document key, consume `UMB_DOCUMENT_WORKSPACE_CONTEXT` and call `getUnique()`.
- **No wildcard.** The menu matches `forPropertyEditorUis.includes(alias)` ([`property-action-menu.element.ts#L34`](https://github.com/umbraco/Umbraco-CMS/blob/release-17.8.1/src/Umbraco.Web.UI.Client/src/packages/core/property-action/components/property-action-menu/property-action-menu.element.ts#L34)). The package has to list every property editor UI alias it supports. A third-party editor needs adding to the list.
- **Show and hide.** Conditions re-evaluate, as `UmbPropertyHasValueCondition` shows ([`has-value.condition.ts`](https://github.com/umbraco/Umbraco-CMS/blob/release-17.8.1/src/Umbraco.Web.UI.Client/src/packages/core/property/conditions/has-value/has-value.condition.ts)). A custom condition can show only the actions that apply to the current mark.

### A badge by the label

**There is no supported extension point.** `umb-property-layout` has three fixed slots (`action-menu`, `description`, `editor`), and the label itself is not pluggable ([`property-layout.element.ts#L71-L91`](https://github.com/umbraco/Umbraco-CMS/blob/release-17.8.1/src/Umbraco.Web.UI.Client/src/packages/core/property/components/property-layout/property-layout.element.ts#L71-L91)). `umb-property` fills those slots itself ([`property.element.ts#L470-L489`](https://github.com/umbraco/Umbraco-CMS/blob/release-17.8.1/src/Umbraco.Web.UI.Client/src/packages/core/property/components/property/property.element.ts#L470-L489)).

- The `propertyContext` extension type runs code for each property, but it has no rendering hook. Adding an element to the property's description slot from there would rely on Umbraco's internal markup.
- **Supported alternatives:**
  - the property action menu, which shows the current mark
  - a `workspaceInfoApp` that lists the marked properties in the document's Info view (example: [`audit-log/info-app/manifests.ts`](https://github.com/umbraco/Umbraco-CMS/blob/release-17.8.1/src/Umbraco.Web.UI.Client/src/packages/documents/documents/audit-log/info-app/manifests.ts))
  - a workspace view or a workspace footer app

### Blocks

- Properties inside Block List and Block Grid items render through the same `umb-property`, so the property actions appear there too.
- Inside a block, the inner alias comes from `UMB_PROPERTY_CONTEXT`, the block's element key from `UMB_BLOCK_WORKSPACE_CONTEXT`, and the outer property alias from `UMB_BLOCK_MANAGER_CONTEXT`.
- `UMB_DOCUMENT_WORKSPACE_CONTEXT` still resolves inside a block modal. The generic `UMB_WORKSPACE_CONTEXT` returns the block workspace, so don't use it.
- The `blockAction` extension type exists in 17.8.1 ([`block-action.extension.ts`](https://github.com/umbraco/Umbraco-CMS/blob/release-17.8.1/src/Umbraco.Web.UI.Client/src/packages/block/block/action/block-action.extension.ts)). Property actions already cover block properties, so the package does not need it.
- **Effect on the data model:** a block property needs the block's element key as well as the property alias. See [Design changes](#design-changes-to-agree).

### Culture and segment

- `UMB_PROPERTY_DATASET_CONTEXT` gives the culture and segment of the pane that a property is in.
- `UMB_VARIANT_CONTEXT` gives the workspace's active variant.

## 5. Notifications

All in `src/Umbraco.Core/Notifications/`.

| Event | Notification | Notes |
|---|---|---|
| Save | `ContentSavingNotification`, `ContentSavedNotification` | |
| Publish | `ContentPublishingNotification`, `ContentPublishedNotification` | `PublishedCultures` lists the published cultures per document, with `*` for invariant ([`ContentPublishedNotification.cs#L98-L112`](https://github.com/umbraco/Umbraco-CMS/blob/release-17.8.1/src/Umbraco.Core/Notifications/ContentPublishedNotification.cs#L98-L112)). It can be null for descendants. Unpublishing one culture also arrives here, in `UnpublishedCultures` |
| Unpublish | `ContentUnpublishedNotification` | Whole document |
| Copy | `ContentCopiedNotification` | `Original` and `Copy`, so the new key is `Copy.Key` |
| Recycle bin | `ContentMovedToRecycleBinNotification` | Marks stay, in case the document is restored |
| Delete | `ContentDeletedNotification` | Raised for each item, including descendants and an emptied recycle bin |
| Rollback | `ContentRolledBackNotification` | Carries the content only. See section 8 |

No notification carries segments. On publish, the package copies all segment marks for each published culture.

Publishing a branch raises one `ContentPublishedNotification` for the whole branch ([`ContentService.cs#L2056`](https://github.com/umbraco/Umbraco-CMS/blob/release-17.8.1/src/Umbraco.Core/Services/ContentService.cs#L2056)), so the package publishes the branch's marks in one batch. Deleting raises one `ContentDeletedNotification` per document ([`ContentService.cs#L2712`](https://github.com/umbraco/Umbraco-CMS/blob/release-17.8.1/src/Umbraco.Core/Services/ContentService.cs#L2712)), so deletes stay per document. The timing tests in `tests/.../Performance` measure both. With 1,001 documents on SQL Server LocalDB, the package adds no measurable time to a branch publish, and about 0.6 seconds to deleting the branch.

### Caching published marks

- `ContentCacheRefresherNotification` runs on every server after content changes, including the server that made the change. Its payloads are `ContentCacheRefresher.JsonPayload` items with the document's `Key` and `ChangeTypes` ([`ContentCacheRefresher.cs#L564-L589`](https://github.com/umbraco/Umbraco-CMS/blob/release-17.8.1/src/Umbraco.Core/Cache/Refreshers/Implement/ContentCacheRefresher.cs#L564-L589)). `Key` can be null, and `RefreshBranch` or `RefreshAll` covers more than one document.
- **Approach:** cache each document's published marks in an isolated runtime cache. The refresher handler clears one document, or everything for a branch, a full refresh or a missing key. The publish, unpublish, copy and delete handler clears the document again after it changes the marks, because the two notifications can run in either order. Entries expire after five minutes as a safety net.
- **Tests:** integration tests run with `AppCaches.NoCache` ([`UmbracoBuilderExtensions.cs#L47`](https://github.com/umbraco/Umbraco-CMS/blob/release-17.8.1/tests/Umbraco.Tests.Integration/DependencyInjection/UmbracoBuilderExtensions.cs#L47)), so the cache tests register real caches.

## 6. Content Delivery API

- `IApiContentResponseBuilder` is a singleton. Its default implementation, `ApiContentResponseBuilder`, has a virtual `Create` method ([`ApiContentResponseBuilder.cs#L29`](https://github.com/umbraco/Umbraco-CMS/blob/release-17.8.1/src/Umbraco.Core/DeliveryApi/ApiContentResponseBuilder.cs#L29)).
- A new response type would fail serialization. The JSON type resolver only accepts `ApiContentResponse` ([`ContentJsonTypeResolverBase.cs#L49-L77`](https://github.com/umbraco/Umbraco-CMS/blob/release-17.8.1/src/Umbraco.Infrastructure/Serialization/ContentJsonTypeResolverBase.cs#L49-L77)).
- **First approach:** subclass `ApiContentResponseBuilder`, override `Create`, and add an `aiProvenance` entry to `properties`. It worked, but the builder is registered once. A package that replaces it clashes with any other replacement, so the package moved to its own endpoints.
- Umbraco's content controllers get their behaviour from attributes on `ContentApiControllerBase` ([`ContentApiControllerBase.cs#L15-L22`](https://github.com/umbraco/Umbraco-CMS/blob/release-17.8.1/src/Umbraco.Cms.Api.Delivery/Controllers/Content/ContentApiControllerBase.cs#L15-L22)): the API key check, the `Accept-Language`, `Accept-Segment` and `Preview` headers, the start item, the `Vary` header and the output cache.
- Two of those attributes are internal: `ContextualizeFromAcceptHeadersAttribute` ([`#L9`](https://github.com/umbraco/Umbraco-CMS/blob/release-17.8.1/src/Umbraco.Cms.Api.Delivery/Filters/ContextualizeFromAcceptHeadersAttribute.cs#L9)) and `ValidateStartItemAttribute` ([`#L8`](https://github.com/umbraco/Umbraco-CMS/blob/release-17.8.1/src/Umbraco.Cms.Api.Delivery/Filters/ValidateStartItemAttribute.cs#L8)). A package can't apply them itself.
- `ContentApiItemControllerBase` is public and abstract ([`ContentApiItemControllerBase.cs#L8`](https://github.com/umbraco/Umbraco-CMS/blob/release-17.8.1/src/Umbraco.Cms.Api.Delivery/Controllers/Content/ContentApiItemControllerBase.cs#L8)). A package controller that inherits it gets all the attributes, the member access check and `SetOutputCacheContent`. Route attributes add up rather than replace, so the controller's routes sit under `content`.
- **Approach:** the package's `AiProvenanceDeliveryApiController` inherits `ContentApiItemControllerBase`, with `item/{id}/ai-provenance` and `items/ai-provenance`. Tested on the test site: cultures, segments, several ids, a missing id, the `Vary` header, and the routes in Umbraco's Delivery API Swagger document.
- In preview, the Delivery API serves draft content, so the package reads draft marks there.
- **Tests:** the integration test server swaps the server messenger for one that ignores cache refreshes ([`UmbracoBuilderExtensions.cs#L63`](https://github.com/umbraco/Umbraco-CMS/blob/release-17.8.1/tests/Umbraco.Tests.Integration/DependencyInjection/UmbracoBuilderExtensions.cs#L63)), and leaves out the `ContentTreeChangeNotification` cache handler. Published content then never reaches the Delivery API. The tests register the handler and a local messenger, as Umbraco's own Delivery API tests do.

## 7. Management API

- Controllers extend `ManagementApiControllerBase` ([`ManagementApiControllerBase.cs`](https://github.com/umbraco/Umbraco-CMS/blob/release-17.8.1/src/Umbraco.Cms.Api.Management/Controllers/ManagementApiControllerBase.cs)) and use `[VersionedApiBackOfficeRoute]`.
- The package registers its own Swagger document and uses `[MapToApi]` with its name. The template's example controller and composer already do this.
- **Permission:** the document update endpoint checks `ContentPermissionResource.WithKeys(ActionUpdate.ActionLetter, id)` against `AuthorizationPolicies.ContentPermissionByResource` ([`UpdateDocumentControllerBase.cs#L30-L37`](https://github.com/umbraco/Umbraco-CMS/blob/release-17.8.1/src/Umbraco.Cms.Api.Management/Controllers/Document/UpdateDocumentControllerBase.cs#L30-L37)). A culture-aware overload exists. The package's endpoints use the same check.

## 8. Migrations and rollback

### Migrations

- Use `PackageMigrationPlan` with `To<TMigration>(...)`.
- **`MigrationBase` is obsolete** and goes in Umbraco 18 ([`MigrationBase.cs#L4`](https://github.com/umbraco/Umbraco-CMS/blob/release-17.8.1/src/Umbraco.Infrastructure/Migrations/MigrationBase.cs#L4)). Use `AsyncMigrationBase`, which also eases the move to 18.
- Core example: [`AddRepositoryCacheVersionTable.cs`](https://github.com/umbraco/Umbraco-CMS/blob/release-17.8.1/src/Umbraco.Infrastructure/Migrations/Upgrade/V_17_0_0/AddRepositoryCacheVersionTable.cs), with the DTO attributes in [`RepositoryCacheVersionDto.cs`](https://github.com/umbraco/Umbraco-CMS/blob/release-17.8.1/src/Umbraco.Infrastructure/Persistence/Dtos/RepositoryCacheVersionDto.cs).

### Rollback

- `ContentService.Rollback` copies the old version's values, saves, and publishes `ContentRolledBackNotification` with the content only ([`ContentService.cs#L253-L297`](https://github.com/umbraco/Umbraco-CMS/blob/release-17.8.1/src/Umbraco.Core/Services/ContentService.cs#L253-L297)). Nothing says which version the editor rolled back to.
- `IContentBase.VersionId` exists, so the package could store a snapshot of the marks for each version.
- Restoring a snapshot needs the target version. The package would have to wrap `IContentVersionService.RollBackAsync` or filter the rollback endpoint to capture it.

## Proposed Umbraco.AI extension points

These would make automatic marking reliable. They are the basis for an issue on the Umbraco.AI repo.

1. **A browser hook when an AI value is applied.** One event or extension type, used by the prompt property action, the rich text toolbar and Copilot's browser tools. It carries the entity type and key, property alias, culture, segment, block element key, previous value, and the prompt, profile, provider and model.
2. **Provider and model in the prompt execution response,** so the browser knows which model produced a suggestion.
3. **A server notification for AI content writes,** such as `AIContentWrittenNotification`, with the document key, changed property aliases, culture, segment, tool, profile, provider and model. Section 3's approach works without it, but relies on the runtime context flowing into the save.

## Umbraco.AI behaviour found in testing

- **Approval policy.** Write tools such as `set_umbraco_content_value` do not need approval (`RequiresApproval = false`). The interactive AG-UI stream, which the Copilot chat uses, runs them straight away. The non-interactive `/run` endpoint and Automate use `AIApprovalPolicy.DenyAll` by default, so they skip every write tool unless an agent or automation allows it ([`AIApprovalPolicy.cs`](https://github.com/umbraco/Umbraco.AI/blob/bca4f24c19ca1d2c4fea82dd955ee0b3f3416b23/Umbraco.AI.Agent/src/Umbraco.AI.Agent.Core/Agents/AIApprovalPolicy.cs)).
- **The Copilot changes the page in the browser.** When a page is open, the Copilot registers browser tools, such as `set_value`, `save` and `save_and_publish`, from the agent's `entity-write`, `entity-save` and `entity-publish` scopes ([`manifests.ts`](https://github.com/umbraco/Umbraco.AI/blob/3f36696/Umbraco.AI.Agent.Copilot/src/Umbraco.AI.Agent.Copilot/Client/src/copilot/tools/entity/manifests.ts)). The model prefers them to `set_umbraco_content_value`, even when told otherwise. The browser applies the value in the editor, and the save has no AI runtime context. Without those scopes, a small model kept reading the page and never wrote.
- **Seeing `set_value` on the server.** The model's `set_value` call passes through Umbraco.AI's chat pipeline, with its `path`, `value`, `culture` and `segment` arguments. A package can add to that pipeline with `IAIChatMiddleware` and `builder.AIChatMiddleware().Append<T>()` ([`IAIChatMiddleware.cs`](https://github.com/umbraco/Umbraco.AI/blob/3f36696/Umbraco.AI/src/Umbraco.AI.Core/Chat/IAIChatMiddleware.cs)). During the run, the runtime context holds the document (`EntityId`, `EntityType`, and `SerializedEntity` with the viewed culture and segment), the provider and the model. The add-on uses this to remember proposals, and matches them when the editor saves. `path` alternates property aliases and `{ blockKey }` objects. The tool's name and arguments belong to the Copilot, and have changed shape once already.
- **Umbraco.AI.Core on its own.** A site with only `Umbraco.AI.Core` installed fails to start. Umbraco finds Core's property value converters, but their services, such as `IAIContextService`, are only registered by the full `Umbraco.AI` package. The add-on therefore depends on `Umbraco.AI`.
- **Section access.** The Umbraco.AI management API requires the AI section in the access token's allowed-applications claim. Umbraco.AI adds the section to the Admin group on install, but users signed in before that get 403 until they sign out and in again.

## Umbraco 18

These findings come from the move to Umbraco 18, on 29 Dec 2026. The sources are Umbraco-CMS at the `release-18.4.0` tag and the test site on Umbraco 18.4.0 with Umbraco.AI 18.11.0.

- **OpenAPI documents.** Umbraco 18 generates them with `Microsoft.AspNetCore.OpenApi`. Umbraco 17 uses Swashbuckle. A package registers its document with `builder.AddBackOfficeOpenApiDocument(name, ...)` ([`UmbracoBuilderOpenApiExtensions.cs`](https://github.com/umbraco/Umbraco-CMS/blob/release-18.4.0/src/Umbraco.Cms.Api.Common/OpenApi/UmbracoBuilderOpenApiExtensions.cs), [`BackOfficeOpenApiDocumentBuilder.cs`](https://github.com/umbraco/Umbraco-CMS/blob/release-18.4.0/src/Umbraco.Cms.Api.Common/OpenApi/BackOfficeOpenApiDocumentBuilder.cs)). Umbraco's extension template shows the pattern ([`UmbracoExtensionApiComposer.cs`](https://github.com/umbraco/Umbraco-CMS/blob/release-18.4.0/templates/UmbracoExtension/Composers/UmbracoExtensionApiComposer.cs)).
- **What the builder replaces.** `WithBackOfficeAuthentication()` replaces the security requirements filter. The builder adds Umbraco's operation ID transformer itself, so the package's own operation ID handler is gone. The operation IDs did not change: `GetConfiguration`, `GetDocumentByIdMarks` and `PutDocumentByIdMarks`.
- **Controllers.** `[MapToApi]`, `[JsonOptionsName]` and `[BackOfficeRoute]` work as before. The builder includes an action in the document when its `[MapToApi]` name matches, without regard to case. The controllers did not change.
- **Document URL.** The document moved from `/umbraco/swagger/<name>/swagger.json` to `/umbraco/openapi/<name>.json`. It is now OpenAPI 3.1.1.
- **Generated client.** The regenerated TypeScript client differs in small ways. A 404 response is typed as `ProblemDetails`, and the request body of the set-mark operation is required.
- **Packages.** The package references `Microsoft.AspNetCore.OpenApi` 10.0.14 directly, the version Umbraco 18.4.0 resolves, as the template does. `Umbraco.Cms.Tests.Integration` 18.4.0 needs `Microsoft.NET.Test.Sdk` 18.11.0 or later.
- **Upgrade.** The test site's Umbraco 17 database upgraded unattended. The package's tables and marks needed no migration.
- **uSync.** uSync 18 writes the test site's schema to `uSync/v18`, where uSync 17 used `uSync/v17`.
- **Tests.** All 85 automated tests pass without changes. Marking a property, the Info view list and removing a mark work in the Umbraco 18 backoffice.
- **Clean install.** Both packages were packed and installed from a local feed into a new Umbraco 18.4.0 site. The package migration ran, the OpenAPI document appeared, and the backoffice files were served. The site resolved `Microsoft.AspNetCore.OpenApi` 10.0.14, the version the package references.
- **The Copilot's `set_value` tool.** Its definition is the same on Umbraco.AI's `v17/main` and `v18/main` branches ([`manifests.ts`](https://github.com/umbraco/Umbraco.AI/blob/v18/main/Umbraco.AI.Agent.Copilot/src/Umbraco.AI.Agent.Copilot/Client/src/copilot/tools/entity/manifests.ts), [`set-value.api.ts`](https://github.com/umbraco/Umbraco.AI/blob/v18/main/Umbraco.AI.Agent.Copilot/src/Umbraco.AI.Agent.Copilot/Client/src/copilot/tools/entity/set-value.api.ts), compared on 29 Dec 2026). The tool name and the `path`, `value`, `culture` and `segment` arguments that the add-on reads did not change.
- **Copilot run with a real model.** On 30 Dec 2026, the Copilot (`Umbraco.AI.Agent.Copilot` 18.2.5, model `gpt-5.1` on Microsoft Foundry) rewrote a property with one `set_value` call. After the editor saved, the property was marked AI modified, with the source `UmbracoAI`, the provider `microsoft-foundry` and the model `gpt-5.1`. After publishing, the website label and the Delivery API endpoints showed the mark.
- **Published package.** `18.0.0-beta.1` from nuget.org installs and runs on a new Umbraco 18.4.0 site.

## Umbraco 19

These findings come from the move to Umbraco 19, on 29 Dec 2026. The sources are Umbraco-CMS at the `release-19.0.0` tag and the test site on Umbraco 19.0.0 with Umbraco.AI 19.2.0.

- **.NET 11.** Umbraco 19 targets `net11.0`, so every project and both workflows moved to .NET 11.
- **No package code changes.** The package and the add-on build against Umbraco 19 without changes to their code. The OpenAPI registration from Umbraco 18 works as it is. `Microsoft.AspNetCore.OpenApi` is 11.0.1, the version Umbraco 19.0.0 resolves.
- **Generated client.** Regenerating the TypeScript client from the Umbraco 19 document changes only the trailing slash of the default base URL.
- **Test server content root.** Umbraco 19 creates its HTTP test server's `WebApplicationFactory` for the test fixture's own type, where Umbraco 17 and 18 use Umbraco's test assembly ([`UmbracoTestServerTestBase.cs`](https://github.com/umbraco/Umbraco-CMS/blob/release-19.0.0/tests/Umbraco.Tests.Integration/TestServerTest/UmbracoTestServerTestBase.cs)). The content root setting is named after that assembly, so `TestAssemblySetup` now sets `ASPNETCORE_TEST_CONTENTROOT_UMBRACO_COMMUNITY_AIPROVENANCE_TESTS`. Without it, the 21 HTTP tests fail with "Solution root could not be located".
- **Packages.** `Umbraco.Cms.Tests.Integration` 19.0.0 needs `Microsoft.NET.Test.Sdk` 18.11.1 or later.
- **Upgrade.** The test site's Umbraco 18 database upgraded unattended. The package's tables and marks needed no migration. uSync 19 writes to `uSync/v19`.
- **Tests.** All 85 automated tests pass. Marking a property, the Info view list and removing a mark work in the Umbraco 19 backoffice.
- **Clean install.** Both packages were packed and installed from a local feed into a new Umbraco 19.0.0 site. The package migration ran, the OpenAPI document appeared, and the backoffice files were served. The site resolved `Microsoft.AspNetCore.OpenApi` 11.0.1, the version the package references.
- **Copilot run with a real model.** On 30 Dec 2026, the Copilot (`Umbraco.AI.Agent.Copilot` 19.0.2, model `gpt-5.1` on Microsoft Foundry) rewrote a property with one `set_value` call. After the editor saved, the property was marked AI modified, with the source `UmbracoAI`, the provider `microsoft-foundry` and the model `gpt-5.1`. After publishing, the website label and the Delivery API endpoints showed the mark.
- **Editor marking.** Marking and removing a mark worked on an invariant page and on a page with culture variants and blocks.
- **Published package.** `19.0.0-beta.1` from nuget.org installs and runs on a new Umbraco 19.0.0 site.
- **The connection test can pass with a rejected key.** In Umbraco.AI 19.2.0, **Test Connection** on a Microsoft Foundry connection reported success when Azure rejected the API key with a 401. The site log shows the 401. Check the log, or the model list in a profile, when setting up the test site.

## Community feedback

- **Umbraco builder day call, 13 Nov 2026.** The idea was discussed on the call, and the feedback was positive.

## Design changes

These findings changed [`design.md`](design.md) on 13 Nov 2026:

| Finding | Decision |
|---|---|
| No supported badge by the label (section 4) | Show the mark in the property action menu, and list marked properties in the Info view |
| Editor-applied suggestions cannot be detected. Agent writes can (sections 2 and 3) | Automatic marking covers agent writes only. Editors mark applied suggestions themselves |
| Marking agent writes needs `Umbraco.AI.Core` and Umbraco 17.5 (sections 1 and 3) | Put the Umbraco.AI integration in a separate add-on package. The main package stays on 17.0 |
| Rollback does not say which version (section 8) | Rollback does not restore marks. The README lists it as a limitation |
| A block property needs its element key (section 4) | Add `elementKey` to the data model |
| The Delivery API rejects extra fields beside `properties`, and only one package can replace its response builder (section 6) | Serve the marks from separate endpoints |

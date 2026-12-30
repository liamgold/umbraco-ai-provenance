# AI Provenance for Umbraco

[![Downloads](https://img.shields.io/nuget/dt/Umbraco.Community.AIProvenance?color=cc9900)](https://www.nuget.org/packages/Umbraco.Community.AIProvenance/)
[![NuGet](https://img.shields.io/nuget/vpre/Umbraco.Community.AIProvenance?color=0273B3)](https://www.nuget.org/packages/Umbraco.Community.AIProvenance)
[![GitHub license](https://img.shields.io/github/license/liamgold/umbraco-ai-provenance?color=8AB803)](../LICENSE)

AI Provenance records where AI was involved in your Umbraco content, one property at a time. Editors mark properties as **AI generated** or **AI modified**. With Umbraco.AI, agents' changes are marked automatically. Your website and the Content Delivery API can then show an AI label next to marked content.

![AI Provenance for Umbraco: editors mark properties in the backoffice, Umbraco.AI agents' changes are marked automatically, and readers see an AI label](https://raw.githubusercontent.com/liamgold/umbraco-ai-provenance/main/docs/screenshots/hero.png)

## What it does

- Editors mark any property as AI generated or AI modified, change the mark, or remove it. This works per culture and for properties inside blocks.
- Editors see the marks in each property's action menu and in the document's Info view.
- Publishing copies the marks to the published content, so the website shows them when it shows the content.
- Razor views read the marks with `GetAiOrigin()`, and the `<ai-label>` tag helper renders an accessible label.
- Headless sites read the marks from the Content Delivery API.
- An optional add-on marks properties automatically when an Umbraco.AI agent changes them, and records the AI provider and model.

## What it does not do

- **It does not detect AI.** It records what editors mark and what Umbraco.AI agents write. Text pasted in from another AI tool stays unmarked until an editor marks it. An unmarked property does not prove that a person wrote it.
- **It does not make your site compliant** with the EU AI Act or any other law. It gives you information that can help with compliance.
- **It does not watermark content.** It does not add C2PA Content Credentials or other machine-readable marks to the content itself.
- **It does not cover media.** For images, use [AI Image Disclosure](https://github.com/thebuilder/umbraco-ai-image-disclosure).

## Packages

| Package | Install it when | Needs |
|---|---|---|
| `Umbraco.Community.AIProvenance` | Always | Umbraco 18.4.0 or later |
| `Umbraco.Community.AIProvenance.UmbracoAI` | You use Umbraco.AI agents and want their changes marked automatically | Umbraco.AI 18.11 or later, which it installs |

```sh
dotnet add package Umbraco.Community.AIProvenance
dotnet add package Umbraco.Community.AIProvenance.UmbracoAI
```

Restart the site after you install. The package creates its database table on startup.

## Mark content in the backoffice

Open a property's action menu (the **…** next to its label) and choose **Mark as AI generated** or **Mark as AI modified**. The menu then shows the property's mark, and lets you change it or remove it.

![The property action menu for a Title property marked AI modified, offering to change it to AI generated or remove the mark](https://raw.githubusercontent.com/liamgold/umbraco-ai-provenance/main/docs/screenshots/property-actions.png)

The document's **Info** view lists every marked property.

![The AI provenance box in the Info view, listing Body text and Summary as AI generated and Title as AI modified](https://raw.githubusercontent.com/liamgold/umbraco-ai-provenance/main/docs/screenshots/info-view.png)

The actions appear on text, rich text, Markdown, tags, code, block, media, upload and link properties. To add them to other property editors, such as a third-party editor, list the editors' UI aliases in the `AIProvenance:AdditionalPropertyEditorUis` setting (see [Configuration](#configuration)).

The backoffice text is in English, Danish, Dutch, French and German, following each user's backoffice language. Other languages show English. To add or correct a translation, edit the files in [`Client/src/localization`](../src/Umbraco.Community.AIProvenance/Client/src/localization).

## Show AI labels on your website

![AI labels on a website: a heading marked AI modified, and a summary and body text marked AI generated](https://raw.githubusercontent.com/liamgold/umbraco-ai-provenance/main/docs/screenshots/website-labels.png)

Register the tag helper in `Views/_ViewImports.cshtml`:

```cshtml
@addTagHelper *, Umbraco.Community.AIProvenance
```

Then wrap a property's output in `<ai-label>`:

```cshtml
<ai-label for="summary" position="after">
    <p>@Model.Value("summary")</p>
</ai-label>
```

- When the property has a mark, the tag helper renders a label before the content, or after it with `position="after"`.
- When the property has no mark, it renders only the content.
- For a property inside a block, pass the block's content with `item="@block.Content"`.

The label is a `<details>` element. The explanation opens on click, tap or keyboard, with no JavaScript, and screen readers announce it. The package adds no styles, so style the label to suit your site. These are the classes:

| Class | Element |
|---|---|
| `ai-label` | The label |
| `ai-label--generated`, `ai-label--modified` | The label, by origin |
| `ai-label__text` | The short text, such as "AI generated" |
| `ai-label__description` | The explanation |

The test site's template has [example styles](../src/Umbraco.Community.AIProvenance.TestSite/Views/aipTestPage.cshtml).

### Change the text

Create dictionary items with these keys. Empty or missing items use the English default.

| Key | Default |
|---|---|
| `AIProvenance.AiGenerated` | AI generated |
| `AIProvenance.AiGeneratedDescription` | AI generated this content. |
| `AIProvenance.AiModified` | AI modified |
| `AIProvenance.AiModifiedDescription` | Our editors wrote this content and edited it with AI. |

### Change the markup

Create your own `Views/Partials/AIProvenance/Label.cshtml`. It replaces the package's view. Its model is `Umbraco.Community.AIProvenance.Rendering.AiLabelViewModel`, with the `Origin`, `Text`, `Description` and `PropertyAlias`.

The European Commission offers [optional icons for AI-generated and AI-modified content](https://digital-strategy.ec.europa.eu/en/policies/eu-icons-labelling-ai-generated-content). The package does not include them, because their licence is unclear. You can download them and use them in your own label view.

## Read marks in Razor

```cshtml
@if (Model.GetAiOrigin("summary") == AiOrigin.AiGenerated)
{
    ...
}
```

`GetAiOrigin` returns `AiOrigin.AiGenerated`, `AiOrigin.AiModified` or `AiOrigin.None`, for the current culture. Pass a culture to read another one. For a property inside a block, call `block.Content.GetAiOrigin(Model, "alias")`. Add `@using Umbraco.Community.AIProvenance.Models` to use `AiOrigin`.

The website reads the published marks. Preview reads the draft marks.

## Content Delivery API

The endpoints need Umbraco's Delivery API. Add `.AddDeliveryApi()` to the Umbraco builder in `Program.cs`, and set `Umbraco:CMS:DeliveryApi:Enabled` to `true`. Without them, the endpoints return an error, as Umbraco's own content endpoints do.

The package adds two endpoints beside Umbraco's content endpoints. They return the marked properties of published content:

| Endpoint | Returns |
|---|---|
| `GET /umbraco/delivery/api/v2/content/item/{id}/ai-provenance` | One content item's marks, or 404 when the item isn't published in the requested culture |
| `GET /umbraco/delivery/api/v2/content/items/ai-provenance?id={id}&id={id}` | Several items' marks. Ids that match no item published in the requested culture are left out |

```json
{
  "id": "7633a476-b155-426c-a8bc-de5bd6c66efa",
  "properties": {
    "title": "aiModified",
    "summary": "aiGenerated"
  }
}
```

Only marked properties appear. The endpoints work like Umbraco's own content endpoints:

- They use the `Accept-Language` and `Accept-Segment` headers to choose the culture and segment.
- With the `Preview` header and an API key, they return draft marks.
- They need the API key when the Delivery API is not public, and they check member access to protected content.
- They share the Delivery API output cache, and publishing clears it.

Umbraco's own content responses don't change. Properties inside blocks are not included.

## Automatic marking with Umbraco.AI

With `Umbraco.Community.AIProvenance.UmbracoAI` installed, the package marks each property that an Umbraco.AI agent changes:

- A value that was empty becomes **AI generated**.
- A value that had content becomes **AI modified**.
- An AI generated mark never changes to AI modified automatically.

The mark records the AI provider and model. It covers two ways that Umbraco.AI changes content:

- **The Copilot chat.** When a page is open, the Copilot usually changes it in the editor with its `set_value` tool, and the page is then saved, by the editor or by the Copilot. The add-on remembers each value the Copilot proposes, and marks the property when that value is saved. The mark shows as soon as the page is saved.
- **Agents that save content on the server,** such as Automate workflows that are allowed to change content, and agents called from code. Every value such an agent changes is marked.

For the Copilot, the add-on only marks a value that was saved as the AI wrote it:

- A value the editor rewrote before saving is the editor's, so it isn't marked.
- Rich text is compared on its text, so formatting changes don't stop a match.
- A proposal waits up to one hour for the save. A site restart in between forgets it.
- Only `set_value` is covered. Adding, removing or moving blocks with the Copilot isn't marked.
- The add-on reads the Copilot's `set_value` tool, which belongs to Umbraco.AI. It was tested with `Umbraco.AI.Agent.Copilot` 18.2.5.

Prompt suggestions that an editor applies, from a property action or the rich text toolbar, aren't marked yet. Editors mark these properties themselves. See [#2](https://github.com/liamgold/umbraco-ai-provenance/issues/2).

## Notifications

The package publishes two Umbraco notifications, so your code can react to marks, for example to log changes for an audit or alert a reviewer:

| Notification | When | Contains |
|---|---|---|
| `AiProvenanceMarkSavedNotification` | A draft mark is set or changed, by an editor or by the Umbraco.AI add-on | `Mark` (the property, origin, source, provider, model and user) and `PreviousOrigin` |
| `AiProvenanceMarkRemovedNotification` | A draft mark is removed | `Mark`, the removed mark |

Register a handler in a composer, as for any Umbraco notification:

```csharp
builder.AddNotificationAsyncHandler<AiProvenanceMarkSavedNotification, MyMarkHandler>();
```

They are published when the database transaction completes, so a handler never sees a change that was rolled back. Publishing, unpublishing, copying and deleting documents do not publish them, because Umbraco already raises notifications for those operations.

## Configuration

```json
{
  "AIProvenance": {
    "DeliveryApiEnabled": true,
    "AdditionalPropertyEditorUis": [ "My.PropertyEditorUi.Headline" ],
    "UmbracoAI": {
      "AutomaticMarking": true
    }
  }
}
```

| Setting | Default | Effect |
|---|---|---|
| `AIProvenance:DeliveryApiEnabled` | `true` | Turns on the Delivery API endpoints. When it is `false`, they return 404 |
| `AIProvenance:AdditionalPropertyEditorUis` | `[]` | Property editor UI aliases that also get the mark actions, on top of Umbraco's own content editors |
| `AIProvenance:UmbracoAI:AutomaticMarking` | `true` | Marks properties that Umbraco.AI agents change (add-on only) |

## Known limitations

- **Rollback** does not restore marks. After a rollback, the draft keeps its current marks, and editors adjust them.
- **Editor-applied prompt suggestions** are not marked automatically (see above).
- **Copying a document** copies its marks, except marks on properties inside blocks, because Umbraco gives copied blocks new keys.
- **Automatic marking inside blocks** marks the block property as a whole.
- **Moving content between environments** with uSync does not move its marks, because uSync exports the content but not the package's table. Umbraco Deploy has not been tested and most likely has the same gap. Mark content on each environment, or follow [#28](https://github.com/liamgold/umbraco-ai-provenance/issues/28) for a fix.
- **Media** is not covered.

## How it works

The package stores marks in its own database table, so it works with every document type, with no schema changes. [docs/design.md](../docs/design.md) explains the design and the reasons for it. [docs/discovery.md](../docs/discovery.md) records how Umbraco and Umbraco.AI work, with links to their source.

## Contributing

Contributions are welcome. Read the [contributing guidelines](CONTRIBUTING.md) and [docs/development.md](../docs/development.md).

## Acknowledgements

- The package follows the model of the AI content marking in Xperience by Kentico.
- The repository started from Lotte Pitcher's [Opinionated Package Starter](https://github.com/LottePitcher/opinionated-package-starter).

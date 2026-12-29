using Microsoft.AspNetCore.OpenApi;
using Umbraco.Cms.Api.Common.OpenApi;
using Umbraco.Cms.Api.Management.OpenApi;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;

namespace Umbraco.Community.AIProvenance.Api;

/// <summary>
/// Registers the OpenAPI document for the package's backoffice API.
/// </summary>
/// <remarks>
/// Umbraco 18 generates OpenAPI documents with Microsoft.AspNetCore.OpenApi. Umbraco 17 uses Swashbuckle,
/// so this file differs between the version branches.
/// </remarks>
public sealed class AiProvenanceApiComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder) =>
        builder.AddBackOfficeOpenApiDocument(
            Constants.ApiName,
            document => document
                .WithTitle("AI Provenance Backoffice API")
                .WithBackOfficeAuthentication()
                .WithJsonOptions(Umbraco.Cms.Core.Constants.JsonOptionsNames.BackOffice)
                .ConfigureOpenApiOptions(options =>
                    options.AddDocumentTransformer((openApiDocument, _, _) =>
                    {
                        openApiDocument.Info.Version = "1.0";
                        return Task.CompletedTask;
                    })));
}

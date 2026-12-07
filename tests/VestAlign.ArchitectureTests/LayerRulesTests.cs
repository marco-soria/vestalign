using VestAlign.Application.Abstractions.Authentication;
using static ArchUnitNET.Fluent.ArchRuleDefinition;
using static VestAlign.ArchitectureTests.VestAlignArchitecture;

namespace VestAlign.ArchitectureTests;

// Layer rules from AGENTS.md (architecture rules 1 and 2). Rules on endpoints and handlers: BuildingBlockRulesTests.
public sealed class LayerRulesTests
{
    [Fact]
    public void Domain_Types_DependOnNoOtherLayerOrPackage()
    {
        Check(Types().That().Are(TypesIn(DomainAssembly)).Should()
            .NotDependOnAny(TypesIn(ApplicationAssembly)).AndShould()
            .NotDependOnAny(TypesIn(InfrastructureAssembly)).AndShould()
            .NotDependOnAny(TypesIn(ApiAssembly)).AndShould()
            .NotDependOnAny(TypesUnder("Microsoft.EntityFrameworkCore")).AndShould()
            .NotDependOnAny(TypesUnder("Npgsql")).AndShould()
            .NotDependOnAny(TypesUnder("Microsoft.AspNetCore")).AndShould()
            .NotDependOnAny(TypesUnder("Microsoft.Extensions")).AndShould()
            .NotDependOnAny(TypesUnder("System.Text.Json.Serialization"))
            .WithoutRequiringPositiveResults());
    }

    [Fact]
    public void RecommendationDomain_Types_DependOnlyOnDomainAndTheBcl()
    {
        // Eligibility and ranking are pure (ADR-0002, Brief #14): Domain types and the System namespaces only.
        Check(Types().That().ResideInNamespaceMatching(@"^VestAlign\.Domain\.Recommendations$").Should()
            .NotDependOnAny(Types(true).That().AreNot(TypesIn(DomainAssembly)).And().DoNotResideInNamespaceMatching(@"^System(\..+)?$")
                .As("types outside Domain and System")));
    }

    [Fact]
    public void Application_Types_DependOnNoOuterLayerOrInfrastructurePackage()
    {
        Check(Types().That().Are(TypesIn(ApplicationAssembly)).Should()
            .NotDependOnAny(TypesIn(InfrastructureAssembly)).AndShould()
            .NotDependOnAny(TypesIn(ApiAssembly)).AndShould()
            .NotDependOnAny(TypesUnder("Microsoft.EntityFrameworkCore")).AndShould()
            .NotDependOnAny(TypesUnder("Npgsql")).AndShould()
            .NotDependOnAny(TypesUnder("Microsoft.AspNetCore")).AndShould()
            .NotDependOnAny(TypesUnder("System.Security.Claims")).AndShould()
            // Manifest and response records stay plain; JSON shapes are set by options in Infrastructure and the Api.
            .NotDependOnAny(TypesUnder("System.Text.Json.Serialization"))
            .WithoutRequiringPositiveResults());
    }

    [Fact]
    public void CurrentUser_Implementations_LiveInInfrastructure()
    {
        // Claims and HttpContext stay outside Application (Brief #6): the port is read from the token in Infrastructure.
        Check(Classes().That().ImplementInterface(typeof(ICurrentUser)).Should().ResideInAssembly(InfrastructureAssembly));
    }

    [Fact]
    public void Infrastructure_Types_DoNotDependOnApi()
    {
        Check(Types().That().Are(TypesIn(InfrastructureAssembly)).Should().NotDependOnAny(TypesIn(ApiAssembly))
            .WithoutRequiringPositiveResults());
    }

    [Fact]
    public void PdfPigAndHttpClient_AreUsedOnlyByInfrastructure()
    {
        // The PDF library and the outbound HTTP stack stay behind IPdfTextExtractor and IProspectusFetcher (Brief #12).
        Check(Types().That().AreNot(TypesIn(InfrastructureAssembly)).Should()
            .NotDependOnAny(TypesUnder("UglyToad.PdfPig")).AndShould()
            .NotDependOnAny(TypesUnder("System.Net.Http"))
            .WithoutRequiringPositiveResults());
    }

    [Fact]
    public void EntityFrameworkCore_IsUsedOnlyByInfrastructure()
    {
        Check(Types().That().AreNot(TypesIn(InfrastructureAssembly)).Should()
            .NotDependOnAny(TypesUnder("Microsoft.EntityFrameworkCore"))
            .WithoutRequiringPositiveResults());
    }

    [Fact]
    public void Pgvector_IsUsedOnlyByInfrastructure()
    {
        // ADR-0009: the vector type and its EF Core mapping stay behind IEmbeddingSeedRepository.
        Check(Types().That().AreNot(TypesIn(InfrastructureAssembly)).Should()
            .NotDependOnAny(TypesUnder("Pgvector"))
            .WithoutRequiringPositiveResults());
    }
}

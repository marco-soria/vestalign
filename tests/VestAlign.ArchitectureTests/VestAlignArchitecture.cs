using ArchUnitNET.Domain;
using ArchUnitNET.Fluent;
using ArchUnitNET.Loader;
using static ArchUnitNET.Fluent.ArchRuleDefinition;
using Assembly = System.Reflection.Assembly;

namespace VestAlign.ArchitectureTests;

/// <summary>The production assemblies the layer rules run over, loaded once per test run.</summary>
internal static class VestAlignArchitecture
{
    public static readonly Assembly DomainAssembly = typeof(Domain.AssemblyMarker).Assembly;
    public static readonly Assembly ApplicationAssembly = typeof(Application.AssemblyMarker).Assembly;
    public static readonly Assembly InfrastructureAssembly = typeof(Infrastructure.AssemblyMarker).Assembly;
    public static readonly Assembly ApiAssembly = typeof(Program).Assembly;

    public static Architecture Architecture { get; } =
        new ArchLoader().LoadAssemblies(DomainAssembly, ApplicationAssembly, InfrastructureAssembly, ApiAssembly).Build();

    public static IObjectProvider<IType> TypesIn(Assembly assembly) =>
        Types().That().ResideInAssembly(assembly).As(assembly.GetName().Name);

    /// <summary>Types, referenced ones included, whose namespace is <paramref name="root"/> or below it.</summary>
    public static IObjectProvider<IType> TypesUnder(string root) =>
        Types(true).That().ResideInNamespaceMatching($@"^{Regex(root)}(\..*)?$").As(root);

    /// <summary>
    /// Asserts the rule with xUnit's own <c>Assert</c> (the ArchUnitNET.xUnit adapter is not needed for this). Each rule
    /// also calls <c>WithoutRequiringPositiveResults()</c>: Domain and Application have no types yet, and a rule over
    /// an empty set must pass, not fail.
    /// </summary>
    public static void Check(IArchRule rule)
    {
        var violations = rule.Evaluate(Architecture).Where(r => !r.Passed).Select(r => r.Description).ToList();
        Assert.True(violations.Count == 0, $"{rule.Description}:{Environment.NewLine}{string.Join(Environment.NewLine, violations)}");
    }

    private static string Regex(string ns) => System.Text.RegularExpressions.Regex.Escape(ns);
}

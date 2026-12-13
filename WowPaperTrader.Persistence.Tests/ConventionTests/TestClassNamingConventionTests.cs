using AwesomeAssertions;
using WowPaperTrader.Persistence.Tests.TestBases;

namespace WowPaperTrader.Persistence.Tests.ConventionTests;

public sealed class TestClassNamingConventionTests
{
    [Fact]
    public void Given_PersistenceTestClasses_When_MatchingThemToPersistenceClasses_Then_EveryTestClassNamesAPersistenceClass()
    {
        // Given
        const string testClassSuffix = "Tests";
        string[] exemptNamespaceSuffixes = [".SchemaTests", ".ConventionTests"];

        var persistenceClassNames = typeof(ApplicationDbContext).Assembly
            .GetTypes()
            .Select(type => type.Name)
            .ToHashSet();

        var testClasses = typeof(MarketSnapshotIntegrationTestBase).Assembly
            .GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false, IsNested: false })
            .Where(type => type.Name.EndsWith(testClassSuffix))
            .Where(type => !exemptNamespaceSuffixes.Any(suffix => type.Namespace?.EndsWith(suffix) == true));

        // When
        var testClassesWithoutAPersistenceClass = testClasses
            .Where(type => !persistenceClassNames.Contains(type.Name[..^testClassSuffix.Length]))
            .Select(type => type.Name)
            .ToList();

        // Then
        testClassesWithoutAPersistenceClass.Should().BeEmpty();
    }
}

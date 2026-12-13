using Core.Domain;

namespace Core.Tests;

public class ArchitectureTests
{
    [Fact]
    public void CoreDoesNotReferenceEntityFramework()
    {
        var references = typeof(Order).Assembly.GetReferencedAssemblies();

        Assert.DoesNotContain(references, reference =>
            reference.Name?.StartsWith(
                "Microsoft.EntityFrameworkCore",
                StringComparison.Ordinal) == true);
    }
}

using TaskBoard.Rules;

namespace TaskBoard.UnitTests;

public class RulesModuleTests
{
    [Fact]
    public void The_rules_depend_on_neither_web_nor_database()
    {
        var references = typeof(RulesModule).Assembly.GetReferencedAssemblies().Select(assembly => assembly.Name!);

        Assert.DoesNotContain(references, name =>
            name.StartsWith("Microsoft.AspNetCore") || name.StartsWith("Microsoft.EntityFrameworkCore") || name.StartsWith("Npgsql"));
    }
}

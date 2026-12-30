using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;

namespace TaskBoard.Server.Data;

public sealed class ClientGeneratedGuidKeys : IModelFinalizingConvention
{
    public void ProcessModelFinalizing(IConventionModelBuilder builder, IConventionContext<IConventionModelBuilder> context)
    {
        var ids = builder.Metadata.GetEntityTypes()
            .Select(type => type.FindProperty("Id"))
            .Where(id => id?.ClrType == typeof(Guid));
        foreach (var id in ids)
        {
            id!.Builder.ValueGenerated(ValueGenerated.Never);
        }
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace TaskBoard.Server.Data;

/// <summary>A signed-in browser. Its cookie only names this row, so it stops working when the row is gone.</summary>
public class Session
{
    public required string Id { get; set; }

    /// <summary>The serialized authentication ticket.</summary>
    public required byte[] Ticket { get; set; }

    public DateTimeOffset SignedInAt { get; set; }

    public DateTimeOffset LastSeenAt { get; set; }
}

public partial class AppDbContext
{
    public DbSet<Session> Sessions => Set<Session>();
}

internal sealed class SessionConfiguration : IEntityTypeConfiguration<Session>
{
    public void Configure(EntityTypeBuilder<Session> session) => session.HasKey(s => s.Id);
}

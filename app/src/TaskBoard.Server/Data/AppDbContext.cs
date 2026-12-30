using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;

namespace TaskBoard.Server.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityUserContext<User, Guid>(options)
{
    public DbSet<Board> Boards => Set<Board>();
    public DbSet<Membership> Memberships => Set<Membership>();
    public DbSet<BoardList> Lists => Set<BoardList>();
    public DbSet<Card> Cards => Set<Card>();
    public DbSet<Label> Labels => Set<Label>();
    public DbSet<Session> Sessions => Set<Session>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<User>(user =>
        {
            user.Property(u => u.Name).HasMaxLength(Limits.Name);
            user.HasIndex(u => u.NormalizedEmail).IsUnique();
        });
        builder.Entity<Board>(board =>
        {
            board.Property(b => b.Name).HasMaxLength(Limits.Name);
            board.HasOne<User>().WithMany().HasForeignKey(b => b.OwnerId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<Membership>(membership =>
        {
            membership.HasKey(m => new { m.BoardId, m.UserId });
            membership.HasOne(m => m.User).WithMany().HasForeignKey(m => m.UserId);
        });
        builder.Entity<BoardList>(list =>
        {
            list.Property(l => l.Name).HasMaxLength(Limits.Name);
            list.HasMany(l => l.Cards).WithOne().HasForeignKey(c => c.ListId);
        });
        builder.Entity<Card>(card =>
        {
            card.Property(c => c.Title).HasMaxLength(Limits.Title);
            card.Property(c => c.Description).HasMaxLength(Limits.Description);
            card.HasOne<Board>().WithMany().HasForeignKey(c => c.BoardId);
        });
        builder.Entity<ChecklistItem>(item => item.Property(i => i.Text).HasMaxLength(Limits.Title));
        builder.Entity<Label>(label =>
        {
            label.Property(l => l.Name).HasMaxLength(Limits.Name);
            // Upper case can be longer than the name it comes from.
            label.Property(l => l.Key).HasMaxLength(Limits.Name * 3);
            label.HasIndex(l => new { l.BoardId, l.Key }).IsUnique();
        });
        builder.Entity<CardLabel>(cardLabel =>
        {
            cardLabel.HasKey(c => new { c.CardId, c.LabelId });
            cardLabel.HasOne<Label>().WithMany().HasForeignKey(c => c.LabelId);
        });
        builder.Entity<CardAssignee>(assignee =>
        {
            assignee.HasKey(a => new { a.CardId, a.UserId });
            assignee.HasOne<User>().WithMany().HasForeignKey(a => a.UserId);
        });
    }

    /// <summary>Ids come from the application, so that a new child of a tracked entity is seen as new.</summary>
    protected override void ConfigureConventions(ModelConfigurationBuilder builder) =>
        builder.Conventions.Add(_ => new ClientGeneratedGuidKeys());
}

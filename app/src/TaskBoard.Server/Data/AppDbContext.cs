using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Server.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityUserContext<AppUser, Guid>(options)
{
    public DbSet<Board> Boards => Set<Board>();

    public DbSet<BoardMember> BoardMembers => Set<BoardMember>();

    public DbSet<UserSession> Sessions => Set<UserSession>();

    public DbSet<BoardList> Lists => Set<BoardList>();

    public DbSet<Card> Cards => Set<Card>();

    public DbSet<Label> Labels => Set<Label>();

    public DbSet<CardLabel> CardLabels => Set<CardLabel>();

    public DbSet<ChecklistItem> ChecklistItems => Set<ChecklistItem>();

    public DbSet<CardAssignee> CardAssignees => Set<CardAssignee>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<UserSession>().HasOne<AppUser>().WithMany().HasForeignKey(s => s.UserId);

        builder.Entity<BoardMember>(member =>
        {
            member.HasKey(m => new { m.BoardId, m.UserId });
            member.Property(m => m.Role).HasConversion<string>();
            member.HasOne(m => m.Board).WithMany(b => b.Members).HasForeignKey(m => m.BoardId);
            member.HasOne(m => m.User).WithMany().HasForeignKey(m => m.UserId);

            // A board has one Owner.
            member.HasIndex(m => m.BoardId)
                .IsUnique()
                .HasFilter($"\"{nameof(BoardMember.Role)}\" = '{nameof(BoardRole.Owner)}'")
                .HasDatabaseName("IX_BoardMembers_OneOwner");
            member.HasIndex(m => m.UserId);
        });

        builder.Entity<BoardList>(list =>
        {
            list.HasOne<Board>().WithMany(b => b.Lists).HasForeignKey(l => l.BoardId);
            list.HasIndex(l => new { l.BoardId, l.Position });
        });

        builder.Entity<Card>(card =>
        {
            card.HasOne<BoardList>().WithMany(l => l.Cards).HasForeignKey(c => c.ListId);
            card.HasIndex(c => new { c.ListId, c.Position });
        });

        builder.Entity<Label>(label =>
        {
            label.Property(l => l.Color).HasConversion<string>();
            label.HasOne<Board>().WithMany(b => b.Labels).HasForeignKey(l => l.BoardId);
        });

        builder.Entity<CardLabel>(cardLabel =>
        {
            cardLabel.HasKey(l => new { l.CardId, l.LabelId });
            cardLabel.HasOne<Card>().WithMany(c => c.Labels).HasForeignKey(l => l.CardId);
            cardLabel.HasOne(l => l.Label).WithMany().HasForeignKey(l => l.LabelId);
        });

        builder.Entity<ChecklistItem>()
            .HasOne<Card>().WithMany(c => c.Checklist).HasForeignKey(i => i.CardId);

        builder.Entity<CardAssignee>(assignee =>
        {
            assignee.HasKey(a => new { a.CardId, a.UserId });
            assignee.HasOne<Card>().WithMany(c => c.Assignees).HasForeignKey(a => a.CardId);
            assignee.HasOne(a => a.User).WithMany().HasForeignKey(a => a.UserId);
        });

        // Nothing is deleted permanently (ADR 0002): no delete takes other rows along. Keep this last.
        foreach (var key in builder.Model.GetEntityTypes().SelectMany(entity => entity.GetForeignKeys()))
        {
            key.DeleteBehavior = DeleteBehavior.Restrict;
        }
    }
}

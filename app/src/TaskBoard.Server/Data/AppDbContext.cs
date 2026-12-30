using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;

namespace TaskBoard.Server.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityUserContext<AppUser, Guid>(options)
{
    public DbSet<Board> Boards => Set<Board>();
    public DbSet<BoardMember> BoardMembers => Set<BoardMember>();
    public DbSet<BoardList> Lists => Set<BoardList>();
    public DbSet<Card> Cards => Set<Card>();
    public DbSet<ChecklistItem> ChecklistItems => Set<ChecklistItem>();
    public DbSet<Label> Labels => Set<Label>();
    public DbSet<CardLabel> CardLabels => Set<CardLabel>();
    public DbSet<CardAssignee> CardAssignees => Set<CardAssignee>();
    public DbSet<EndedSession> EndedSessions => Set<EndedSession>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AppUser>().Property(u => u.DisplayName).HasMaxLength(100);

        builder.Entity<Board>().Property(b => b.Name).HasMaxLength(Limits.BoardName);

        builder.Entity<BoardMember>(member =>
        {
            member.HasKey(m => new { m.BoardId, m.UserId });
            member.Property(m => m.Role).HasConversion<string>().HasMaxLength(10);
            member.HasOne<Board>().WithMany(b => b.Members).HasForeignKey(m => m.BoardId);
            member.HasOne(m => m.User).WithMany().HasForeignKey(m => m.UserId);

            // A board has exactly one owner.
            member.HasIndex(m => m.BoardId).IsUnique().HasFilter("\"Role\" = 'Owner'").HasDatabaseName("IX_BoardMembers_OneOwner");
            member.HasIndex(m => m.UserId);
        });

        builder.Entity<BoardList>(list =>
        {
            list.ToTable("Lists");
            list.Property(l => l.Name).HasMaxLength(Limits.ListName);
            list.HasOne<Board>().WithMany(b => b.Lists).HasForeignKey(l => l.BoardId);
        });

        builder.Entity<Card>(card =>
        {
            card.Property(c => c.Title).HasMaxLength(Limits.CardTitle);
            card.Property(c => c.Description).HasMaxLength(Limits.Description);
            card.HasOne(c => c.List).WithMany(l => l.Cards).HasForeignKey(c => c.ListId);
        });

        builder.Entity<ChecklistItem>(item =>
        {
            item.Property(i => i.Text).HasMaxLength(Limits.ChecklistText);
            item.HasOne<Card>().WithMany(c => c.Checklist).HasForeignKey(i => i.CardId);
        });

        builder.Entity<Label>(label =>
        {
            label.Property(l => l.Name).HasMaxLength(Limits.LabelName);
            label.Property(l => l.NormalizedName).HasMaxLength(Limits.LabelName);
            label.Property(l => l.Colour).HasConversion<string>().HasMaxLength(10);
            label.HasOne<Board>().WithMany(b => b.Labels).HasForeignKey(l => l.BoardId);
            label.HasIndex(l => new { l.BoardId, l.NormalizedName }).IsUnique();
        });

        builder.Entity<CardLabel>(cardLabel =>
        {
            cardLabel.HasKey(c => new { c.CardId, c.LabelId });
            cardLabel.HasOne<Card>().WithMany(c => c.Labels).HasForeignKey(c => c.CardId);
            cardLabel.HasOne<Label>().WithMany().HasForeignKey(c => c.LabelId);
        });

        builder.Entity<CardAssignee>(assignee =>
        {
            assignee.HasKey(a => new { a.CardId, a.UserId });
            assignee.HasOne<Card>().WithMany(c => c.Assignees).HasForeignKey(a => a.CardId);
            assignee.HasOne<AppUser>().WithMany().HasForeignKey(a => a.UserId);
        });

        builder.Entity<EndedSession>().Property(s => s.Id).ValueGeneratedNever();

        // Ids are set by the application, never by the database.
        foreach (var type in new[] { typeof(Board), typeof(BoardList), typeof(Card), typeof(ChecklistItem), typeof(Label) })
        {
            builder.Entity(type).Property<Guid>("Id").ValueGeneratedNever();
        }
    }
}

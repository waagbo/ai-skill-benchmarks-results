using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;

namespace TaskBoard.Web.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityUserContext<AppUser, Guid>(options)
{
    public DbSet<Session> Sessions => Set<Session>();
    public DbSet<Board> Boards => Set<Board>();
    public DbSet<BoardMember> BoardMembers => Set<BoardMember>();
    public DbSet<BoardList> Lists => Set<BoardList>();
    public DbSet<Card> Cards => Set<Card>();
    public DbSet<ChecklistItem> ChecklistItems => Set<ChecklistItem>();
    public DbSet<Label> Labels => Set<Label>();
    public DbSet<CardLabel> CardLabels => Set<CardLabel>();
    public DbSet<CardAssignee> CardAssignees => Set<CardAssignee>();
    public DbSet<Comment> Comments => Set<Comment>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);

        model.Entity<AppUser>().Property(u => u.DisplayName).HasMaxLength(100);
        model.Entity<AppUser>().HasIndex(u => u.NormalizedEmail).IsUnique();

        model.Entity<Session>(session =>
        {
            session.HasOne<AppUser>().WithMany().HasForeignKey(s => s.UserId);
        });

        model.Entity<Board>(board =>
        {
            board.Property(b => b.Name).HasMaxLength(Limits.BoardName);
            board.HasOne<AppUser>().WithMany().HasForeignKey(b => b.OwnerId).OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<BoardMember>(member =>
        {
            member.HasKey(m => new { m.BoardId, m.UserId });
            member.HasOne(m => m.User).WithMany().HasForeignKey(m => m.UserId);
        });

        model.Entity<BoardList>().Property(l => l.Name).HasMaxLength(Limits.ListName);

        model.Entity<Card>(card =>
        {
            card.Property(c => c.Title).HasMaxLength(Limits.CardTitle);
            card.Property(c => c.Description).HasMaxLength(Limits.Description);
            card.HasOne(c => c.List).WithMany(l => l.Cards).HasForeignKey(c => c.ListId).OnDelete(DeleteBehavior.Restrict);
            card.HasOne<Board>().WithMany().HasForeignKey(c => c.BoardId).OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<Comment>(comment =>
        {
            comment.Property(c => c.Text).HasMaxLength(Limits.Comment);
            comment.HasOne(c => c.Card).WithMany().HasForeignKey(c => c.CardId).OnDelete(DeleteBehavior.Restrict);
            comment.HasOne(c => c.Author).WithMany().HasForeignKey(c => c.AuthorId).OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<ChecklistItem>().Property(i => i.Text).HasMaxLength(Limits.ChecklistItem);

        model.Entity<Label>(label =>
        {
            label.Property(l => l.Name).HasMaxLength(Limits.LabelName);
            label.Property(l => l.NormalizedName).HasMaxLength(Limits.LabelName * 2);
            label.HasIndex(l => new { l.BoardId, l.NormalizedName }).IsUnique();
        });

        model.Entity<CardLabel>(cardLabel =>
        {
            cardLabel.HasKey(l => new { l.CardId, l.LabelId });
            cardLabel.HasOne<Label>().WithMany().HasForeignKey(l => l.LabelId);
        });

        model.Entity<CardAssignee>(assignee =>
        {
            assignee.HasKey(a => new { a.CardId, a.UserId });
            assignee.HasOne<AppUser>().WithMany().HasForeignKey(a => a.UserId);
        });
    }
}

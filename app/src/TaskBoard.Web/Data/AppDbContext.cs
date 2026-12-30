using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;

namespace TaskBoard.Web.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityUserContext<AppUser, Guid>(options)
{
    public DbSet<Board> Boards => Set<Board>();
    public DbSet<BoardMember> BoardMembers => Set<BoardMember>();
    public DbSet<BoardList> Lists => Set<BoardList>();
    public DbSet<Card> Cards => Set<Card>();
    public DbSet<Label> Labels => Set<Label>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AppUser>().Property(u => u.DisplayName).HasMaxLength(100);

        builder.Entity<Board>().Property(b => b.Name).HasMaxLength(Limits.BoardName);

        builder.Entity<BoardMember>(member =>
        {
            member.HasKey(m => new { m.BoardId, m.UserId });
            member.Property(m => m.Role).HasConversion<string>().HasMaxLength(20);
            member.HasOne<Board>().WithMany(b => b.Members).HasForeignKey(m => m.BoardId);
            member.HasOne(m => m.User).WithMany().HasForeignKey(m => m.UserId);
        });

        builder.Entity<BoardList>(list =>
        {
            list.ToTable("Lists");
            list.Property(l => l.Name).HasMaxLength(Limits.ListName);
            list.HasOne(l => l.Board).WithMany(b => b.Lists).HasForeignKey(l => l.BoardId);
        });

        builder.Entity<Card>(card =>
        {
            card.Property(c => c.Title).HasMaxLength(Limits.CardTitle);
            card.Property(c => c.Description).HasMaxLength(Limits.CardDescription);
            card.HasOne(c => c.List).WithMany(l => l.Cards).HasForeignKey(c => c.ListId);
        });

        builder.Entity<ChecklistItem>(item =>
        {
            item.ToTable("ChecklistItems");
            item.Property(i => i.Text).HasMaxLength(Limits.ChecklistItemText);
            item.HasOne<Card>().WithMany(c => c.Checklist).HasForeignKey(i => i.CardId);
        });

        builder.Entity<Label>(label =>
        {
            label.Property(l => l.Name).HasMaxLength(Limits.LabelName);
            label.Property(l => l.Color).HasConversion<string>().HasMaxLength(20);
            label.HasOne<Board>().WithMany(b => b.Labels).HasForeignKey(l => l.BoardId);
        });

        builder.Entity<CardLabel>(cardLabel =>
        {
            cardLabel.ToTable("CardLabels");
            cardLabel.HasKey(l => new { l.CardId, l.LabelId });
            cardLabel.HasOne<Card>().WithMany(c => c.Labels).HasForeignKey(l => l.CardId);
            cardLabel.HasOne(l => l.Label).WithMany().HasForeignKey(l => l.LabelId);
        });

        builder.Entity<CardAssignee>(assignee =>
        {
            assignee.ToTable("CardAssignees");
            assignee.HasKey(a => new { a.CardId, a.UserId });
            assignee.HasOne<Card>().WithMany(c => c.Assignees).HasForeignKey(a => a.CardId);
            assignee.HasOne(a => a.User).WithMany().HasForeignKey(a => a.UserId);
        });
    }
}

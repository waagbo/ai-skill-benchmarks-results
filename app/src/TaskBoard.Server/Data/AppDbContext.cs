using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;

namespace TaskBoard.Server.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityUserContext<AppUser, Guid>(options)
{
    public DbSet<Board> Boards => Set<Board>();
    public DbSet<BoardMember> BoardMembers => Set<BoardMember>();
    public DbSet<BoardList> Lists => Set<BoardList>();
    public DbSet<Card> Cards => Set<Card>();
    public DbSet<ChecklistItem> ChecklistItems => Set<ChecklistItem>();
    public DbSet<Label> Labels => Set<Label>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AppUser>(user =>
        {
            user.Property(u => u.DisplayName).HasMaxLength(100);
            user.Property(u => u.AvatarColor).HasMaxLength(20);
        });

        // Ids are assigned by the application, so EF must treat new entities as new.
        builder.Entity<Board>(board =>
        {
            board.Property(b => b.Id).ValueGeneratedNever();
            board.Property(b => b.Name).HasMaxLength(Limits.BoardName);
        });

        builder.Entity<BoardMember>(member =>
        {
            member.HasKey(m => new { m.BoardId, m.UserId });
            member.HasOne<Board>().WithMany(b => b.Members).HasForeignKey(m => m.BoardId);
            member.HasOne(m => m.User).WithMany().HasForeignKey(m => m.UserId);
        });

        builder.Entity<BoardList>(list =>
        {
            list.ToTable("Lists");
            list.Property(l => l.Id).ValueGeneratedNever();
            list.Property(l => l.Name).HasMaxLength(Limits.ListName);
            list.HasOne<Board>().WithMany(b => b.Lists).HasForeignKey(l => l.BoardId);
        });

        builder.Entity<Card>(card =>
        {
            card.Property(c => c.Id).ValueGeneratedNever();
            card.Property(c => c.Title).HasMaxLength(Limits.CardTitle);
            card.Property(c => c.Description).HasMaxLength(Limits.CardDescription);
            card.HasOne(c => c.List).WithMany(l => l.Cards).HasForeignKey(c => c.ListId);
        });

        builder.Entity<ChecklistItem>(item =>
        {
            item.Property(i => i.Id).ValueGeneratedNever();
            item.Property(i => i.Text).HasMaxLength(Limits.ChecklistItemText);
            item.HasOne<Card>().WithMany(c => c.Checklist).HasForeignKey(i => i.CardId);
        });

        builder.Entity<Label>(label =>
        {
            label.Property(l => l.Id).ValueGeneratedNever();
            label.Property(l => l.Name).HasMaxLength(Limits.LabelName);
            label.Property(l => l.Color).HasMaxLength(20);
            label.HasIndex(l => new { l.BoardId, l.Name }).IsUnique();
            label.HasOne<Board>().WithMany(b => b.Labels).HasForeignKey(l => l.BoardId);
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
    }
}

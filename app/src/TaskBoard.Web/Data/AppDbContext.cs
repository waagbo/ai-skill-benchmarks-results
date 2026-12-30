using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;

namespace TaskBoard.Web.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityUserContext<AppUser, Guid>(options)
{
    public DbSet<Board> Boards => Set<Board>();

    public DbSet<BoardMember> BoardMembers => Set<BoardMember>();

    public DbSet<Label> Labels => Set<Label>();

    public DbSet<BoardList> Lists => Set<BoardList>();

    public DbSet<Card> Cards => Set<Card>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AppUser>(user =>
        {
            user.Property(u => u.DisplayName).HasMaxLength(Limits.PersonName);
            user.Property(u => u.Color).HasConversion<string>().HasMaxLength(16);
            // Identity only indexes the normalised email; make it unique in the database too.
            user.HasIndex(u => u.NormalizedEmail).IsUnique().HasDatabaseName("EmailIndex");
        });

        builder.Entity<Board>(board => board.Property(b => b.Name).HasMaxLength(Limits.BoardName));

        builder.Entity<BoardMember>(member =>
        {
            member.HasKey(m => new { m.BoardId, m.UserId });
            member.Property(m => m.Role).HasConversion<string>().HasMaxLength(16);
            member.HasOne(m => m.User).WithMany().HasForeignKey(m => m.UserId);
        });

        builder.Entity<Label>(label =>
        {
            label.Property(l => l.Name).HasMaxLength(Limits.LabelName);
            label.Property(l => l.Color).HasConversion<string>().HasMaxLength(16);
            label.HasIndex(l => new { l.BoardId, l.Name }).IsUnique();
        });

        builder.Entity<BoardList>(list =>
        {
            list.ToTable("Lists");
            list.Property(l => l.Name).HasMaxLength(Limits.ListName);
        });

        builder.Entity<Card>(card =>
        {
            card.Property(c => c.Title).HasMaxLength(Limits.CardTitle);
            card.Property(c => c.Description).HasMaxLength(Limits.CardDescription);
        });

        builder.Entity<CardLabel>(cardLabel =>
        {
            cardLabel.ToTable("CardLabels");
            cardLabel.HasKey(c => new { c.CardId, c.LabelId });
            cardLabel.HasOne(c => c.Label).WithMany().HasForeignKey(c => c.LabelId);
        });

        builder.Entity<ChecklistItem>(item =>
        {
            item.ToTable("ChecklistItems");
            item.Property(i => i.Text).HasMaxLength(Limits.ChecklistText);
            // Ids are assigned in code, so EF must not guess from a set id that the row exists.
            item.Property(i => i.Id).ValueGeneratedNever();
        });

        builder.Entity<CardAssignee>(assignee =>
        {
            assignee.ToTable("CardAssignees");
            assignee.HasKey(a => new { a.CardId, a.UserId });
            assignee.HasOne(a => a.User).WithMany().HasForeignKey(a => a.UserId);
        });

        // Ids of the other entities are assigned in code as well.
        builder.Entity<Board>().Property(b => b.Id).ValueGeneratedNever();
        builder.Entity<Label>().Property(l => l.Id).ValueGeneratedNever();
        builder.Entity<BoardList>().Property(l => l.Id).ValueGeneratedNever();
        builder.Entity<Card>().Property(c => c.Id).ValueGeneratedNever();
    }
}

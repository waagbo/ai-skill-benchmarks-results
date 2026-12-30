using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Data.Entities;
using TaskBoard.Shared;

namespace TaskBoard.Data;

/// <summary>
/// The users and the boards. Roles are per board, so there are no Identity roles.
/// <para>
/// Nothing that a user made is deleted: see <see cref="Board.DeletedAt"/>, <see cref="Card.ArchivedAt"/>,
/// <see cref="ChecklistItem.RemovedAt"/> and <see cref="BoardMember.RemovedAt"/>. There are no query filters,
/// so each query has to leave these rows out itself.
/// </para>
/// </summary>
public class TaskBoardDbContext(DbContextOptions<TaskBoardDbContext> options)
    : IdentityUserContext<User, Guid>(options)
{
    // Some ways of registering Identity set IdentityOptions.Stores.MaxLengthForKeys and others do not.
    // The length is fixed here, so that the model matches the migrations either way. The options also
    // hold the schema version, which cannot be fixed here: it has to stay at its default.
    private const int IdentityKeyLength = 128;

    public DbSet<Board> Boards => Set<Board>();

    public DbSet<BoardMember> BoardMembers => Set<BoardMember>();

    public DbSet<BoardList> Lists => Set<BoardList>();

    public DbSet<Label> Labels => Set<Label>();

    public DbSet<Card> Cards => Set<Card>();

    public DbSet<CardLabel> CardLabels => Set<CardLabel>();

    public DbSet<CardAssignee> CardAssignees => Set<CardAssignee>();

    public DbSet<ChecklistItem> ChecklistItems => Set<ChecklistItem>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        ConfigureUsers(builder);

        builder.Entity<Board>().Property(b => b.Name).HasMaxLength(FieldLimits.BoardName);

        builder.Entity<BoardMember>(member =>
        {
            member.HasKey(m => new { m.BoardId, m.UserId });
            member.Property(m => m.Role).HasConversion<string>().HasMaxLength(16);
            member.HasOne(m => m.Board).WithMany(b => b.Members)
                .HasForeignKey(m => m.BoardId)
                .OnDelete(DeleteBehavior.Restrict);
            member.HasOne(m => m.User).WithMany()
                .HasForeignKey(m => m.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // At most one owner, who cannot be removed.
            member.HasIndex(m => m.BoardId).IsUnique().HasFilter("\"Role\" = 'Owner'");
            member.ToTable(table =>
            {
                table.HasCheckConstraint("CK_BoardMembers_Role", OneOf<BoardRole>("Role"));
                table.HasCheckConstraint("CK_BoardMembers_OwnerStays", "\"Role\" <> 'Owner' OR \"RemovedAt\" IS NULL");
            });
        });

        // The (BoardId, Id) alternate keys below let foreign keys carry the board, so that the
        // database rejects a card, label or assignee that belongs to another board.
        builder.Entity<BoardList>(list =>
        {
            list.Property(l => l.Name).HasMaxLength(FieldLimits.ListName);
            list.HasAlternateKey(l => new { l.BoardId, l.Id });
            list.HasOne(l => l.Board).WithMany(b => b.Lists)
                .HasForeignKey(l => l.BoardId)
                .OnDelete(DeleteBehavior.Restrict);
            list.HasIndex(l => new { l.BoardId, l.Position });
        });

        builder.Entity<Label>(label =>
        {
            label.Property(l => l.Name).HasMaxLength(FieldLimits.LabelName);
            label.Property(l => l.Color).HasConversion<string>().HasMaxLength(16);
            label.HasAlternateKey(l => new { l.BoardId, l.Id });
            label.HasOne(l => l.Board).WithMany(b => b.Labels)
                .HasForeignKey(l => l.BoardId)
                .OnDelete(DeleteBehavior.Restrict);
            label.HasIndex(l => new { l.BoardId, l.Name }).IsUnique();
            label.ToTable(table =>
            {
                table.HasCheckConstraint("CK_Labels_Color", OneOf<LabelColor>("Color"));
                table.HasCheckConstraint("CK_Labels_Name", "btrim(\"Name\") <> ''");
            });
        });

        builder.Entity<Card>(card =>
        {
            card.Property(c => c.Title).HasMaxLength(FieldLimits.CardTitle);
            card.Property(c => c.Description).HasMaxLength(FieldLimits.CardDescription);
            card.Property(c => c.Version).IsConcurrencyToken();
            card.HasAlternateKey(c => new { c.BoardId, c.Id });
            card.HasOne(c => c.List).WithMany(l => l.Cards)
                .HasForeignKey(c => new { c.BoardId, c.ListId })
                .HasPrincipalKey(l => new { l.BoardId, l.Id })
                .OnDelete(DeleteBehavior.Restrict);
            card.HasIndex(c => new { c.ListId, c.Position });
        });

        // Taking a label or a person off a card deletes the link row. ClientCascade lets EF do
        // that when the link leaves the card's collection, without a cascade in the database.
        builder.Entity<CardLabel>(cardLabel =>
        {
            cardLabel.HasKey(cl => new { cl.CardId, cl.LabelId });
            cardLabel.HasOne(cl => cl.Card).WithMany(c => c.Labels)
                .HasForeignKey(cl => new { cl.BoardId, cl.CardId })
                .HasPrincipalKey(c => new { c.BoardId, c.Id })
                .OnDelete(DeleteBehavior.ClientCascade);
            cardLabel.HasOne(cl => cl.Label).WithMany()
                .HasForeignKey(cl => new { cl.BoardId, cl.LabelId })
                .HasPrincipalKey(l => new { l.BoardId, l.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<CardAssignee>(assignee =>
        {
            assignee.HasKey(a => new { a.CardId, a.UserId });
            assignee.HasOne(a => a.Card).WithMany(c => c.Assignees)
                .HasForeignKey(a => new { a.BoardId, a.CardId })
                .HasPrincipalKey(c => new { c.BoardId, c.Id })
                .OnDelete(DeleteBehavior.ClientCascade);
            assignee.HasOne(a => a.Member).WithMany()
                .HasForeignKey(a => new { a.BoardId, a.UserId })
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ChecklistItem>(item =>
        {
            item.Property(i => i.Text).HasMaxLength(FieldLimits.ChecklistItemText);
            item.HasOne(i => i.Card).WithMany(c => c.Checklist)
                .HasForeignKey(i => i.CardId)
                .OnDelete(DeleteBehavior.Restrict);
            item.HasIndex(i => new { i.CardId, i.Position });
        });
    }

    private static void ConfigureUsers(ModelBuilder builder)
    {
        builder.Entity<User>(user =>
        {
            user.Property(u => u.DisplayName).HasMaxLength(FieldLimits.DisplayName);

            // The owner adds members by email address, so an address must identify one user.
            user.HasIndex(u => u.NormalizedEmail).HasDatabaseName("EmailIndex").IsUnique();
        });

        builder.Entity<IdentityUserLogin<Guid>>(login =>
        {
            login.Property(l => l.LoginProvider).HasMaxLength(IdentityKeyLength);
            login.Property(l => l.ProviderKey).HasMaxLength(IdentityKeyLength);
        });

        builder.Entity<IdentityUserToken<Guid>>(token =>
        {
            token.Property(t => t.LoginProvider).HasMaxLength(IdentityKeyLength);
            token.Property(t => t.Name).HasMaxLength(IdentityKeyLength);
        });
    }

    private static string OneOf<TEnum>(string column)
        where TEnum : struct, Enum =>
        $"\"{column}\" IN ({string.Join(", ", Enum.GetNames<TEnum>().Select(name => $"'{name}'"))})";
}

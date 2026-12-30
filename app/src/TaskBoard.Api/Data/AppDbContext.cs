using Microsoft.EntityFrameworkCore;

namespace TaskBoard.Api.Data;

public sealed class AppUser
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string AvatarColor { get; set; } = Shared.AvatarColors.Blue;

    public ICollection<BoardMember> BoardMemberships { get; set; } = new List<BoardMember>();
    public ICollection<CardAssignee> CardAssignments { get; set; } = new List<CardAssignee>();
}

public enum BoardRole
{
    Owner,
    Member,
}

public sealed class Board
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public ICollection<BoardMember> Members { get; set; } = new List<BoardMember>();
    public ICollection<BoardList> Lists { get; set; } = new List<BoardList>();
    public ICollection<Label> Labels { get; set; } = new List<Label>();
}

public sealed class BoardMember
{
    public Guid BoardId { get; set; }
    public Board Board { get; set; } = null!;

    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;

    public BoardRole Role { get; set; }
}

public sealed class BoardList
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public Board Board { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public int Position { get; set; }

    public ICollection<Card> Cards { get; set; } = new List<Card>();
}

public sealed class Card
{
    public Guid Id { get; set; }
    public Guid ListId { get; set; }
    public BoardList List { get; set; } = null!;

    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateOnly? DueDate { get; set; }
    public int Position { get; set; }
    public DateTime CreatedAt { get; set; }

    public ICollection<CardLabel> Labels { get; set; } = new List<CardLabel>();
    public ICollection<ChecklistItem> Checklist { get; set; } = new List<ChecklistItem>();
    public ICollection<CardAssignee> Assignees { get; set; } = new List<CardAssignee>();
}

public sealed class Label
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public Board Board { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public string ColorKey { get; set; } = string.Empty;
    public int Position { get; set; }

    public ICollection<CardLabel> Cards { get; set; } = new List<CardLabel>();
}

public sealed class CardLabel
{
    public Guid CardId { get; set; }
    public Card Card { get; set; } = null!;

    public Guid LabelId { get; set; }
    public Label Label { get; set; } = null!;

    public int Position { get; set; }
}

public sealed class ChecklistItem
{
    public Guid Id { get; set; }
    public Guid CardId { get; set; }
    public Card Card { get; set; } = null!;

    public string Text { get; set; } = string.Empty;
    public bool IsCompleted { get; set; }
    public int Position { get; set; }
}

public sealed class CardAssignee
{
    public Guid CardId { get; set; }
    public Card Card { get; set; } = null!;

    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;
}

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Board> Boards => Set<Board>();
    public DbSet<BoardMember> BoardMembers => Set<BoardMember>();
    public DbSet<BoardList> Lists => Set<BoardList>();
    public DbSet<Card> Cards => Set<Card>();
    public DbSet<Label> Labels => Set<Label>();
    public DbSet<CardLabel> CardLabels => Set<CardLabel>();
    public DbSet<ChecklistItem> ChecklistItems => Set<ChecklistItem>();
    public DbSet<CardAssignee> CardAssignees => Set<CardAssignee>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppUser>(user =>
        {
            user.HasKey(x => x.Id);
            user.Property(x => x.Name).HasMaxLength(120).IsRequired();
            user.Property(x => x.Email).HasMaxLength(320).IsRequired();
            user.Property(x => x.PasswordHash).IsRequired();
            user.Property(x => x.AvatarColor).HasMaxLength(40).IsRequired();
            user.HasIndex(x => x.Email).IsUnique();
        });

        modelBuilder.Entity<Board>(board =>
        {
            board.HasKey(x => x.Id);
            board.Property(x => x.Name).HasMaxLength(160).IsRequired();
        });

        modelBuilder.Entity<BoardMember>(member =>
        {
            member.HasKey(x => new { x.BoardId, x.UserId });
            member.HasOne(x => x.Board).WithMany(x => x.Members).HasForeignKey(x => x.BoardId).OnDelete(DeleteBehavior.Cascade);
            member.HasOne(x => x.User).WithMany(x => x.BoardMemberships).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            member.Property(x => x.Role).HasConversion<string>().HasMaxLength(20);
        });

        modelBuilder.Entity<BoardList>(list =>
        {
            list.HasKey(x => x.Id);
            list.Property(x => x.Name).HasMaxLength(160).IsRequired();
            list.HasOne(x => x.Board).WithMany(x => x.Lists).HasForeignKey(x => x.BoardId).OnDelete(DeleteBehavior.Cascade);
            list.HasIndex(x => new { x.BoardId, x.Position });
        });

        modelBuilder.Entity<Card>(card =>
        {
            card.HasKey(x => x.Id);
            card.Property(x => x.Title).HasMaxLength(300).IsRequired();
            card.Property(x => x.Description).IsRequired();
            card.HasOne(x => x.List).WithMany(x => x.Cards).HasForeignKey(x => x.ListId).OnDelete(DeleteBehavior.Cascade);
            card.HasIndex(x => new { x.ListId, x.Position });
        });

        modelBuilder.Entity<Label>(label =>
        {
            label.HasKey(x => x.Id);
            label.Property(x => x.Name).HasMaxLength(80).IsRequired();
            label.Property(x => x.ColorKey).HasMaxLength(40).IsRequired();
            label.HasOne(x => x.Board).WithMany(x => x.Labels).HasForeignKey(x => x.BoardId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CardLabel>(cardLabel =>
        {
            cardLabel.HasKey(x => new { x.CardId, x.LabelId });
            cardLabel.HasOne(x => x.Card).WithMany(x => x.Labels).HasForeignKey(x => x.CardId).OnDelete(DeleteBehavior.Cascade);
            cardLabel.HasOne(x => x.Label).WithMany(x => x.Cards).HasForeignKey(x => x.LabelId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ChecklistItem>(item =>
        {
            item.HasKey(x => x.Id);
            item.Property(x => x.Text).HasMaxLength(300).IsRequired();
            item.HasOne(x => x.Card).WithMany(x => x.Checklist).HasForeignKey(x => x.CardId).OnDelete(DeleteBehavior.Cascade);
            item.HasIndex(x => new { x.CardId, x.Position });
        });

        modelBuilder.Entity<CardAssignee>(assignee =>
        {
            assignee.HasKey(x => new { x.CardId, x.UserId });
            assignee.HasOne(x => x.Card).WithMany(x => x.Assignees).HasForeignKey(x => x.CardId).OnDelete(DeleteBehavior.Cascade);
            assignee.HasOne(x => x.User).WithMany(x => x.CardAssignments).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}

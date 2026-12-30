using Microsoft.EntityFrameworkCore;

namespace TaskBoard.Server.Data;

public sealed class TaskBoardDbContext(DbContextOptions<TaskBoardDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Board> Boards => Set<Board>();
    public DbSet<TaskList> Lists => Set<TaskList>();
    public DbSet<Card> Cards => Set<Card>();
    public DbSet<Label> Labels => Set<Label>();
    public DbSet<ChecklistItem> ChecklistItems => Set<ChecklistItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(user => user.Id);
            entity.Property(user => user.Email).HasMaxLength(256).IsRequired();
            entity.Property(user => user.NormalizedEmail).HasMaxLength(256).IsRequired();
            entity.Property(user => user.Name).HasMaxLength(100).IsRequired();
            entity.Property(user => user.PasswordHash).HasMaxLength(512).IsRequired();
            entity.HasIndex(user => user.NormalizedEmail).IsUnique();
            entity.HasMany(user => user.Boards).WithMany(board => board.Members);
            entity.HasMany(user => user.AssignedCards).WithMany(card => card.Assignees);
        });

        modelBuilder.Entity<Board>(entity =>
        {
            entity.HasKey(board => board.Id);
            entity.Property(board => board.Name).HasMaxLength(100).IsRequired();
            entity.HasOne(board => board.Owner).WithMany().HasForeignKey(board => board.OwnerId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(board => board.Lists).WithOne(list => list.Board).HasForeignKey(list => list.BoardId).OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(board => board.Labels).WithOne(label => label.Board).HasForeignKey(label => label.BoardId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(board => board.OwnerId);
        });

        modelBuilder.Entity<TaskList>(entity =>
        {
            entity.HasKey(list => list.Id);
            entity.Property(list => list.Name).HasMaxLength(100).IsRequired();
            entity.HasMany(list => list.Cards).WithOne(card => card.List).HasForeignKey(card => card.ListId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(list => new { list.BoardId, list.Position });
        });

        modelBuilder.Entity<Card>(entity =>
        {
            entity.HasKey(card => card.Id);
            entity.Property(card => card.Title).HasMaxLength(200).IsRequired();
            entity.Property(card => card.Description).HasMaxLength(4000).IsRequired();
            entity.HasMany(card => card.Checklist).WithOne(item => item.Card).HasForeignKey(item => item.CardId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(card => new { card.ListId, card.Position });
        });

        modelBuilder.Entity<Label>(entity =>
        {
            entity.HasKey(label => label.Id);
            entity.Property(label => label.Name).HasMaxLength(50).IsRequired();
            entity.Property(label => label.Color).HasMaxLength(20).IsRequired();
            entity.HasIndex(label => new { label.BoardId, label.Name }).IsUnique();
        });

        modelBuilder.Entity<ChecklistItem>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Text).HasMaxLength(500).IsRequired();
            entity.HasIndex(item => new { item.CardId, item.Position });
        });
    }
}

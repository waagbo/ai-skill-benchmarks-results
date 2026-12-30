using TaskBoard.Shared;

namespace TaskBoard.Client.Tests;

/// <summary>A small board as the server would send it. Today is 29 December 2026.</summary>
public static class SampleBoard
{
    public static readonly Guid Id = Guid.NewGuid();
    public static readonly UserDto Alice = new(Guid.NewGuid(), "Alice Berg");
    public static readonly UserDto Bob = new(Guid.NewGuid(), "Bob Lind");
    public static readonly LabelDto Design = new(Guid.NewGuid(), "Design", LabelColor.Amber);
    public static readonly LabelDto Content = new(Guid.NewGuid(), "Content", LabelColor.Purple);
    public static readonly Guid Todo = Guid.NewGuid();
    public static readonly Guid Done = Guid.NewGuid();
    public static readonly Guid Pricing = Guid.NewGuid();
    public static readonly Guid Blog = Guid.NewGuid();
    public static readonly Guid Staging = Guid.NewGuid();

    public static string BoardUrl => $"/api/boards/{Id}";

    public static CardSummaryDto PricingCard { get; } = new(
        Pricing, "Design the pricing page", "Yearly price first.", new DateOnly(2026, 12, 30), [Design.Id], [Alice.Id], 3, 5, 7);

    public static CardSummaryDto BlogCard { get; } = new(
        Blog, "Move the blog", "", new DateOnly(2026, 12, 28), [Content.Id], [Alice.Id, Bob.Id], 0, 0, 1);

    public static CardSummaryDto StagingCard { get; } = new(
        Staging, "Set up staging", "On the new host.", new DateOnly(2026, 12, 29), [], [], 3, 3, 1);

    public static BoardDto Board(bool isOwner = true) => new(
        Id,
        "Website relaunch",
        isOwner,
        [new(Alice.Id, Alice.Name, true), new(Bob.Id, Bob.Name, false)],
        [Content, Design],
        [
            new(Todo, "To do", [PricingCard, BlogCard]),
            new(Done, "Done", [StagingCard]),
        ]);
}

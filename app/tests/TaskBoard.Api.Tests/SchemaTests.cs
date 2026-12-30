namespace TaskBoard.Api.Tests;

public class SchemaTests(TaskBoardApp app)
{
    /// <summary>Nothing is deleted permanently (ADR 0002), so no delete may take other rows along.</summary>
    [Fact]
    public async Task No_delete_takes_other_rows_with_it()
    {
        var takingRowsAlong = await app.SqlAsync(
            "select count(*) from pg_constraint where contype = 'f' and confdeltype in ('c', 'n', 'd')");

        Assert.Equal(0L, takingRowsAlong);
    }
}

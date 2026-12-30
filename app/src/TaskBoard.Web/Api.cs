using TaskBoard.Web.Auth;
using TaskBoard.Web.Boards;
using TaskBoard.Web.Cards;
using TaskBoard.Web.Labels;
using TaskBoard.Web.Lists;
using TaskBoard.Web.Members;

namespace TaskBoard.Web;

internal static class Api
{
    /// <summary>Everything under /api needs a signed-in user unless an endpoint says otherwise.</summary>
    public static void MapApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api").RequireAuthorization();
        api.MapAuth();
        api.MapBoardOverview();
        api.MapBoardRead();
        api.MapCards();
        api.MapLabels();
        api.MapLists();
        api.MapMembers();
        api.Map("/{**rest}", () => Results.NotFound());
    }
}

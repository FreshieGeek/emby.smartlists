using Emby.Plugin.SmartLists.Notifications;

namespace Emby.Plugin.SmartLists.Tests.Notifications;

public class HomeRowRefreshNotifierTests
{
    [Fact]
    public void Unchanged_members_send_nothing()
    {
        Assert.Null(HomeRowRefreshNotifier.BuildPayload(17, new long[] { 1, 2 }, new long[] { 1, 2 }));
    }

    [Fact]
    public void Next_up_swap_names_the_removed_and_added_items_and_the_list()
    {
        var payload = HomeRowRefreshNotifier.BuildPayload(17, new long[] { 8 }, new long[] { 9 });

        Assert.NotNull(payload);
        Assert.Equal(new[] { "17" }, payload!.ItemsUpdated);
        Assert.Equal(new[] { "8" }, payload.ItemsRemoved);
        Assert.Equal(new[] { "9" }, payload.ItemsAdded);
        Assert.Equal(new[] { "17" }, payload.FoldersAddedTo);
        Assert.Equal(new[] { "17" }, payload.FoldersRemovedFrom);
    }

    [Fact]
    public void Only_adding_items_does_not_claim_a_removal()
    {
        var payload = HomeRowRefreshNotifier.BuildPayload(17, new long[] { 1 }, new long[] { 1, 2 });

        Assert.NotNull(payload);
        Assert.Empty(payload!.ItemsRemoved);
        Assert.Empty(payload.FoldersRemovedFrom);
        Assert.Equal(new[] { "2" }, payload.ItemsAdded);
        Assert.Equal(new[] { "17" }, payload.FoldersAddedTo);
    }

    [Fact]
    public void A_reorder_still_reports_the_list_as_updated()
    {
        var payload = HomeRowRefreshNotifier.BuildPayload(17, new long[] { 1, 2 }, new long[] { 2, 1 });

        Assert.NotNull(payload);
        Assert.Equal(new[] { "17" }, payload!.ItemsUpdated);
        Assert.Empty(payload.ItemsAdded);
        Assert.Empty(payload.ItemsRemoved);
    }

    [Fact]
    public void Emptied_list_reports_every_old_member_removed()
    {
        var payload = HomeRowRefreshNotifier.BuildPayload(17, new long[] { 5, 6 }, Array.Empty<long>());

        Assert.NotNull(payload);
        Assert.Equal(new[] { "5", "6" }, payload!.ItemsRemoved);
        Assert.Empty(payload.ItemsAdded);
    }

    [Fact]
    public void Notify_without_Emby_connected_does_nothing()
    {
        var ex = Record.Exception(() => HomeRowRefreshNotifier.NotifyPlaylistChanged(1, 17, new long[] { 1 }, new long[] { 2 }));
        Assert.Null(ex);
    }
}

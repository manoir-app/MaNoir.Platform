using Home.Common.Messages;
using MaNoir.Core.ActionItems;
using MaNoir.Core.Contracts.Models.ActionItems;
using MaNoir.Core.FunctionalTests.Infrastructure;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MaNoir.Core.FunctionalTests.ActionItems;

[TestClass]
[DoNotParallelize]
public sealed class ActionItemPersistenceTests
{
    [TestMethod]
    [TestCategory("Functional")]
    public async Task UpsertItemAsync_ShouldPersistFilterAndPublishChanges()
    {
        await using MongoDbFunctionalTestHost host = new MongoDbFunctionalTestHost();
        await host.StartAsync();
        using ProcessEnvironmentVariableScope connectionScope = new ProcessEnvironmentVariableScope("MONGODB_CONNECTIONSTRING", host.ConnectionString);

        List<ActionItemChangedMessage> messages = [];
        ActionItemLogic logic = new ActionItemLogic(messages.Add);

        DateTimeOffset due = new DateTimeOffset(2026, 12, 10, 8, 0, 0, TimeSpan.FromHours(1));
        ActionItem todo = await logic.UpsertItemAsync(new ActionItem()
        {
            Label = "Buy bread",
            DueDate = due,
            ExternalRefs = { new ActionExternalRef() { ServiceId = "MSTODOS", ItemId = "ms-1" } }
        });
        await logic.UpsertItemAsync(new ActionItem() { Label = "Dentist", Type = ActionItemType.Event, DueDate = due.AddDays(30) });

        ActionItem reloaded = await logic.GetItemAsync(todo.Id);
        Assert.AreEqual("Buy bread", reloaded.Label);
        Assert.AreEqual(due.ToUniversalTime(), reloaded.DueDate.Value.ToUniversalTime());

        List<ActionItem> inWindow = await logic.QueryItemsAsync(new ActionItemQuery() { DueTo = due.AddDays(1) });
        Assert.AreEqual(1, inWindow.Count);

        List<ActionItem> external = await logic.QueryItemsAsync(new ActionItemQuery() { ExternalServiceId = "MSTODOS", ExternalItemId = "ms-1" });
        Assert.AreEqual(1, external.Count);

        ActionItem done = await logic.SetDoneAsync(todo.Id, true);
        Assert.AreEqual(ActionItemStatus.Done, done.Status);

        Assert.IsTrue(await logic.DeleteItemAsync(todo.Id));
        Assert.IsNull(await logic.GetItemAsync(todo.Id));

        Assert.AreEqual(ActionItemChangeKind.Created, messages[0].Kind);
        Assert.AreEqual(ActionItemChangeKind.Updated, messages[2].Kind);
        Assert.AreEqual(ActionItemChangeKind.Deleted, messages[messages.Count - 1].Kind);
    }

    [TestMethod]
    [TestCategory("Functional")]
    public async Task DeleteListAsync_ShouldKeepSystemListsAndRemoveItemsOfOtherLists()
    {
        await using MongoDbFunctionalTestHost host = new MongoDbFunctionalTestHost();
        await host.StartAsync();
        using ProcessEnvironmentVariableScope connectionScope = new ProcessEnvironmentVariableScope("MONGODB_CONNECTIONSTRING", host.ConnectionString);

        ActionItemLogic logic = new ActionItemLogic();
        await logic.EnsureSystemListsAsync();
        Assert.IsFalse(await logic.DeleteListAsync(ActionItemLogic.HouseholdListId));

        ActionList groceries = await logic.UpsertListAsync(new ActionList() { Label = "Groceries" });
        await logic.UpsertItemAsync(new ActionItem() { Label = "Milk", ListId = groceries.Id });

        Assert.IsTrue(await logic.DeleteListAsync(groceries.Id));
        Assert.AreEqual(0, (await logic.QueryItemsAsync(new ActionItemQuery() { ListId = groceries.Id })).Count);
        Assert.AreEqual(1, (await logic.GetListsAsync()).Count);
    }
}

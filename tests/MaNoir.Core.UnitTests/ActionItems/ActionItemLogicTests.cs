using MaNoir.Core.ActionItems;
using MaNoir.Core.Contracts.Models.ActionItems;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace MaNoir.Core.UnitTests.ActionItems;

[TestClass]
public sealed class ActionItemLogicTests
{
    [TestMethod]
    [TestCategory("Unit")]
    public void Validate_ShouldRejectItemWithoutLabel()
    {
        Assert.AreEqual(1, ActionItemLogic.Validate(new ActionItem() { Label = " " }).Count);
    }

    [TestMethod]
    [TestCategory("Unit")]
    public void Validate_ShouldRequireDateForEvents()
    {
        ActionItem item = new ActionItem() { Label = "Dentist", Type = ActionItemType.Event };
        Assert.AreEqual(1, ActionItemLogic.Validate(item).Count);

        item.DueDate = DateTimeOffset.UtcNow;
        Assert.AreEqual(0, ActionItemLogic.Validate(item).Count);
    }

    [TestMethod]
    [TestCategory("Unit")]
    public void Validate_ShouldRejectItemBeingItsOwnParent()
    {
        ActionItem item = new ActionItem() { Id = "A", ParentId = "a", Label = "Loop" };
        Assert.AreEqual(1, ActionItemLogic.Validate(item).Count);
    }

    [TestMethod]
    [TestCategory("Unit")]
    public void PrepareForSave_ShouldGenerateIdentifierDefaultListAndCleanCategories()
    {
        DateTimeOffset now = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.FromHours(1));
        ActionItem item = new ActionItem()
        {
            Label = "  Buy bread ",
            DueDate = now,
            Categories = { "Food", "food", " ", "Home" }
        };

        ActionItemLogic.PrepareForSave(item, now);

        Assert.IsFalse(string.IsNullOrWhiteSpace(item.Id));
        Assert.AreEqual(item.Id.ToLowerInvariant(), item.Id);
        Assert.AreEqual(ActionItemLogic.HouseholdListId, item.ListId);
        Assert.AreEqual("Buy bread", item.Label);
        CollectionAssert.AreEqual(new[] { "Food", "Home" }, item.Categories);
        Assert.AreEqual(TimeSpan.Zero, item.DueDate.Value.Offset);
        Assert.AreEqual(now.ToUniversalTime(), item.CreatedAt);
        Assert.AreEqual(now.ToUniversalTime(), item.UpdatedAt);
    }

    [TestMethod]
    [TestCategory("Unit")]
    public void PrepareForSave_ShouldKeepCreationTimeOfExistingItem()
    {
        DateTimeOffset created = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        DateTimeOffset now = created.AddDays(10);
        ActionItem existing = new ActionItem() { Id = "a", CreatedAt = created };
        ActionItem item = new ActionItem() { Id = "A", Label = "x" };

        ActionItemLogic.PrepareForSave(item, now, existing);

        Assert.AreEqual("a", item.Id);
        Assert.AreEqual(created, item.CreatedAt);
        Assert.AreEqual(now, item.UpdatedAt);
    }

    [TestMethod]
    [TestCategory("Unit")]
    public void SetDone_ShouldToggleStatus()
    {
        ActionItem item = new ActionItem() { Label = "x" };
        ActionItemLogic.SetDone(item, true);
        Assert.AreEqual(ActionItemStatus.Done, item.Status);
        ActionItemLogic.SetDone(item, false);
        Assert.AreEqual(ActionItemStatus.Todo, item.Status);
    }

    [TestMethod]
    [TestCategory("Unit")]
    public void CanDeleteList_ShouldRefuseSystemLists()
    {
        Assert.IsFalse(ActionItemLogic.CanDeleteList(new ActionList() { IsSystem = true }));
        Assert.IsTrue(ActionItemLogic.CanDeleteList(new ActionList()));
        Assert.IsFalse(ActionItemLogic.CanDeleteList(null));
    }

    [TestMethod]
    [TestCategory("Unit")]
    public void IsVisibleTo_ShouldHidePrivateItemsFromOtherUsers()
    {
        Assert.IsTrue(ActionItemLogic.IsVisibleTo(null, ActionPrivacyLevel.SharedWithUsers, "u2"));
        Assert.IsTrue(ActionItemLogic.IsVisibleTo("u1", ActionPrivacyLevel.Private, "u1"));
        Assert.IsFalse(ActionItemLogic.IsVisibleTo("u1", ActionPrivacyLevel.Private, "u2"));
        Assert.IsFalse(ActionItemLogic.IsVisibleTo(null, ActionPrivacyLevel.Private, "u2"));
    }
}

using Home.Common.Messages;
using MaNoir.Core.Contracts.Models.ActionItems;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MaNoir.Core.ActionItems;

/// <summary>
/// Provides business logic for action items (todos and calendar events) and action lists.
/// </summary>
/// <remarks>
/// <para>Example:</para>
/// <code>
/// ActionItemLogic logic = new ActionItemLogic(ActionItemLogic.PublishToNats);
/// ActionItem item = await logic.UpsertItemAsync(new ActionItem() { Label = "Buy bread" });
/// </code>
/// <para>
/// The Core owns the CRUD of the objects only. Synchronization with external services, reminders and recurrence belong to the domains.
/// </para>
/// </remarks>
public sealed partial class ActionItemLogic
{
    /// <summary>
    /// The identifier of the system list holding household todos.
    /// </summary>
    public const string HouseholdListId = "household";

    private readonly ActionItemMongoOperations _mongoOperations;
    private readonly Action<ActionItemChangedMessage> _changePublisher;

    /// <summary>
    /// Initializes a new instance of the <see cref="ActionItemLogic"/> class without change notifications.
    /// </summary>
    public ActionItemLogic() : this(null)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ActionItemLogic"/> class.
    /// </summary>
    /// <param name="changePublisher">Called after each item change. Null disables notifications.</param>
    public ActionItemLogic(Action<ActionItemChangedMessage> changePublisher)
    {
        _mongoOperations = new ActionItemMongoOperations();
        _changePublisher = changePublisher;
    }

    /// <summary>
    /// Publishes an item change over NATS, ignoring failures: a notification must never fail the write.
    /// </summary>
    public static void PublishToNats(ActionItemChangedMessage message)
    {
        try
        {
            Home.Common.NatsInterprocess.Push(message);
        }
        catch (Exception)
        {
        }
    }

    /// <summary>
    /// Normalizes an identifier to its canonical lower-case form.
    /// </summary>
    public static string NormalizeId(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return null;

        return id.Trim().ToLowerInvariant();
    }

    /// <summary>
    /// Returns validation errors of an item, or an empty list when it can be saved.
    /// </summary>
    public static List<string> Validate(ActionItem item)
    {
        List<string> errors = [];
        if (item == null)
        {
            errors.Add("The item is required.");
            return errors;
        }

        if (string.IsNullOrWhiteSpace(item.Label))
            errors.Add("The label is required.");

        if (item.Type != ActionItemType.Todo && !item.DueDate.HasValue)
            errors.Add("An event requires a date.");

        if (item.Duration.HasValue && item.Duration.Value < TimeSpan.Zero)
            errors.Add("The duration cannot be negative.");

        string normalizedId = NormalizeId(item.Id);
        if (normalizedId != null && normalizedId == NormalizeId(item.ParentId))
            errors.Add("An item cannot be its own parent.");

        return errors;
    }

    /// <summary>
    /// Prepares an item for persistence: identifiers, defaults and timestamps.
    /// </summary>
    /// <param name="item">The item to prepare.</param>
    /// <param name="now">The current time.</param>
    /// <param name="existing">The stored item being replaced, if any, to keep its creation time.</param>
    public static void PrepareForSave(ActionItem item, DateTimeOffset now, ActionItem existing = null)
    {
        if (item == null)
            return;

        item.Id = NormalizeId(item.Id) ?? Guid.NewGuid().ToString("D").ToLowerInvariant();
        item.ListId = NormalizeId(item.ListId) ?? HouseholdListId;
        item.ParentId = NormalizeId(item.ParentId);
        item.OwnerUserId = string.IsNullOrWhiteSpace(item.OwnerUserId) ? null : item.OwnerUserId.Trim();
        item.Label = item.Label?.Trim();

        item.Categories = (item.Categories ?? [])
            .Where(category => !string.IsNullOrWhiteSpace(category))
            .Select(category => category.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        item.Participants = item.Participants ?? [];
        item.ExternalRefs = item.ExternalRefs ?? [];
        item.Extensions = item.Extensions ?? [];

        if (item.DueDate.HasValue)
            item.DueDate = item.DueDate.Value.ToUniversalTime();

        item.CreatedAt = existing != null ? existing.CreatedAt : now.ToUniversalTime();
        item.UpdatedAt = now.ToUniversalTime();
    }

    /// <summary>
    /// Marks an item done or reopens it.
    /// </summary>
    public static void SetDone(ActionItem item, bool done)
    {
        if (item == null)
            return;

        item.Status = done ? ActionItemStatus.Done : ActionItemStatus.Todo;
    }

    /// <summary>
    /// Returns validation errors of a list.
    /// </summary>
    public static List<string> ValidateList(ActionList list)
    {
        List<string> errors = [];
        if (list == null)
        {
            errors.Add("The list is required.");
            return errors;
        }

        if (string.IsNullOrWhiteSpace(list.Label))
            errors.Add("The label is required.");

        return errors;
    }

    /// <summary>
    /// Prepares a list for persistence.
    /// </summary>
    public static void PrepareListForSave(ActionList list)
    {
        if (list == null)
            return;

        list.Id = NormalizeId(list.Id) ?? Guid.NewGuid().ToString("D").ToLowerInvariant();
        list.Label = list.Label?.Trim();
        list.OwnerUserId = string.IsNullOrWhiteSpace(list.OwnerUserId) ? null : list.OwnerUserId.Trim();
        list.ExternalRefs = list.ExternalRefs ?? [];
    }

    /// <summary>
    /// Returns whether a list can be deleted. System lists cannot.
    /// </summary>
    public static bool CanDeleteList(ActionList list)
    {
        return list != null && !list.IsSystem;
    }

    /// <summary>
    /// Returns whether a user can see an item or list given its owner and privacy level.
    /// </summary>
    public static bool IsVisibleTo(string ownerUserId, ActionPrivacyLevel privacyLevel, string userId)
    {
        if (privacyLevel != ActionPrivacyLevel.Private)
            return true;

        return !string.IsNullOrWhiteSpace(ownerUserId) && string.Equals(ownerUserId, userId, StringComparison.OrdinalIgnoreCase);
    }

    private void Publish(ActionItem item, ActionItemChangeKind kind)
    {
        if (_changePublisher == null || item == null)
            return;

        _changePublisher(new ActionItemChangedMessage()
        {
            ItemId = item.Id,
            ListId = item.ListId,
            OwnerUserId = item.OwnerUserId,
            Kind = kind
        });
    }
}

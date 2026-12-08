using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;
using System.Collections.Generic;

namespace MaNoir.Core.Contracts.Models.ActionItems;

/// <summary>
/// Identifies the kind of an action item. Todos and calendar events are the same object.
/// </summary>
public enum ActionItemType
{
    Todo = 0,
    Event = 1,
    FullDayEvent = 2
}

/// <summary>
/// Identifies the progress of an action item.
/// </summary>
public enum ActionItemStatus
{
    Todo = 1,
    InProgress = 2,
    Done = 16
}

/// <summary>
/// Identifies who may see an action item or an action list.
/// </summary>
public enum ActionPrivacyLevel
{
    /// <summary>
    /// Visible by everyone.
    /// </summary>
    Public = 0,

    /// <summary>
    /// Visible by the users of the household.
    /// </summary>
    SharedWithUsers = 2,

    /// <summary>
    /// Visible by the owner only.
    /// </summary>
    Private = 16
}

/// <summary>
/// Links an action item or list to an item of an external service (Microsoft To Do, Azure DevOps, ...).
/// </summary>
/// <remarks>
/// The Core stores and returns these references without interpreting them. The synchronization logic belongs to the domain that owns the connector.
/// </remarks>
public sealed class ActionExternalRef
{
    /// <summary>
    /// Gets or sets the external service identifier, for example MSTODOS.
    /// </summary>
    public string ServiceId { get; set; }

    /// <summary>
    /// Gets or sets the identifier of the item in the external service.
    /// </summary>
    public string ItemId { get; set; }

    /// <summary>
    /// Gets or sets the user the external account belongs to.
    /// </summary>
    public string ForUserId { get; set; }

    /// <summary>
    /// Gets or sets the optional URL of the item in the external service.
    /// </summary>
    public string Url { get; set; }

    /// <summary>
    /// Gets or sets the last synchronization time, in UTC.
    /// </summary>
    [BsonRepresentation(BsonType.DateTime)]
    public DateTimeOffset? LastSync { get; set; }
}

/// <summary>
/// Represents a user attached to an action item.
/// </summary>
public sealed class ActionItemParticipant
{
    /// <summary>
    /// Gets or sets the user identifier. Empty for a guest.
    /// </summary>
    public string UserId { get; set; }

    /// <summary>
    /// Gets or sets the guest display name.
    /// </summary>
    public string GuestName { get; set; }

    /// <summary>
    /// Gets or sets the guest email address.
    /// </summary>
    public string GuestEmail { get; set; }
}

/// <summary>
/// Represents a todo or a calendar event.
/// </summary>
public sealed class ActionItem
{
    public ActionItem()
    {
        Status = ActionItemStatus.Todo;
        Categories = [];
        Participants = [];
        ExternalRefs = [];
        Extensions = [];
    }

    /// <summary>
    /// Gets or sets the item identifier.
    /// </summary>
    [BsonId]
    public string Id { get; set; }

    /// <summary>
    /// Gets or sets the item type.
    /// </summary>
    public ActionItemType Type { get; set; }

    /// <summary>
    /// Gets or sets the list the item belongs to.
    /// </summary>
    public string ListId { get; set; }

    /// <summary>
    /// Gets or sets the owner. Empty means the household.
    /// </summary>
    public string OwnerUserId { get; set; }

    /// <summary>
    /// Gets or sets the label.
    /// </summary>
    public string Label { get; set; }

    /// <summary>
    /// Gets or sets the description.
    /// </summary>
    public string Description { get; set; }

    /// <summary>
    /// Gets or sets the status.
    /// </summary>
    public ActionItemStatus Status { get; set; }

    /// <summary>
    /// Gets or sets the privacy level.
    /// </summary>
    public ActionPrivacyLevel PrivacyLevel { get; set; }

    /// <summary>
    /// Gets or sets the due date, or the start of an event, in UTC.
    /// </summary>
    [BsonRepresentation(BsonType.DateTime)]
    public DateTimeOffset? DueDate { get; set; }

    /// <summary>
    /// Gets or sets the duration of an event.
    /// </summary>
    public TimeSpan? Duration { get; set; }

    /// <summary>
    /// Gets or sets the parent item identifier.
    /// </summary>
    public string ParentId { get; set; }

    /// <summary>
    /// Gets or sets the categories.
    /// </summary>
    public List<string> Categories { get; set; }

    /// <summary>
    /// Gets or sets the users attached to the item.
    /// </summary>
    public List<ActionItemParticipant> Participants { get; set; }

    /// <summary>
    /// Gets or sets the origin of the item, for example the plugin that created it.
    /// </summary>
    public string Origin { get; set; }

    /// <summary>
    /// Gets or sets the origin specific data.
    /// </summary>
    public string OriginItemData { get; set; }

    /// <summary>
    /// Gets or sets the references to external services.
    /// </summary>
    public List<ActionExternalRef> ExternalRefs { get; set; }

    /// <summary>
    /// Gets or sets opaque data owned by a domain, such as reminders or recurrence. Keys are prefixed by the owning domain.
    /// </summary>
    public Dictionary<string, string> Extensions { get; set; }

    /// <summary>
    /// Gets or sets the creation time, in UTC.
    /// </summary>
    [BsonRepresentation(BsonType.DateTime)]
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>
    /// Gets or sets the last update time, in UTC.
    /// </summary>
    [BsonRepresentation(BsonType.DateTime)]
    public DateTimeOffset UpdatedAt { get; set; }
}

/// <summary>
/// Represents a list of action items.
/// </summary>
public sealed class ActionList
{
    public ActionList()
    {
        ExternalRefs = [];
    }

    /// <summary>
    /// Gets or sets the list identifier.
    /// </summary>
    [BsonId]
    public string Id { get; set; }

    /// <summary>
    /// Gets or sets the label.
    /// </summary>
    public string Label { get; set; }

    /// <summary>
    /// Gets or sets the list kind, for example mesh, home or notif for system lists.
    /// </summary>
    public string ListType { get; set; }

    /// <summary>
    /// Gets or sets the owner. Empty means the household.
    /// </summary>
    public string OwnerUserId { get; set; }

    /// <summary>
    /// Gets or sets the privacy level.
    /// </summary>
    public ActionPrivacyLevel PrivacyLevel { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the list is a system list that cannot be deleted.
    /// </summary>
    public bool IsSystem { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the list is deleted.
    /// </summary>
    public bool IsDeleted { get; set; }

    /// <summary>
    /// Gets or sets the references to external services.
    /// </summary>
    public List<ActionExternalRef> ExternalRefs { get; set; }
}

/// <summary>
/// Represents the filters of an action item query. Empty filters are ignored.
/// </summary>
public sealed class ActionItemQuery
{
    public string ListId { get; set; }
    public string OwnerUserId { get; set; }
    public string ParentId { get; set; }
    public ActionItemType? Type { get; set; }
    public ActionItemStatus? Status { get; set; }
    public DateTimeOffset? DueFrom { get; set; }
    public DateTimeOffset? DueTo { get; set; }
    public string ExternalServiceId { get; set; }
    public string ExternalItemId { get; set; }
}

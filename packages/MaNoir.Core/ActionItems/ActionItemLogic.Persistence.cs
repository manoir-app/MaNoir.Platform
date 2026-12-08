using MaNoir.Core.Contracts.Models.ActionItems;
using Home.Common.Messages;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace MaNoir.Core.ActionItems;

public sealed partial class ActionItemLogic
{
    /// <summary>
    /// Gets an item by identifier.
    /// </summary>
    public Task<ActionItem> GetItemAsync(string itemId, CancellationToken cancellationToken = default)
    {
        string normalizedId = NormalizeId(itemId);
        if (normalizedId == null)
            return Task.FromResult<ActionItem>(null);

        return _mongoOperations.GetItemAsync(normalizedId, cancellationToken);
    }

    /// <summary>
    /// Queries items.
    /// </summary>
    public Task<List<ActionItem>> QueryItemsAsync(ActionItemQuery query, CancellationToken cancellationToken = default)
    {
        return _mongoOperations.QueryItemsAsync(query, cancellationToken);
    }

    /// <summary>
    /// Creates or updates an item.
    /// </summary>
    /// <exception cref="ArgumentException">The item is invalid.</exception>
    public async Task<ActionItem> UpsertItemAsync(ActionItem item, CancellationToken cancellationToken = default)
    {
        List<string> errors = Validate(item);
        if (errors.Count > 0)
            throw new ArgumentException(string.Join(" ", errors), nameof(item));

        ActionItem existing = await GetItemAsync(item.Id, cancellationToken);
        PrepareForSave(item, DateTimeOffset.UtcNow, existing);
        await _mongoOperations.SaveItemAsync(item, cancellationToken);
        Publish(item, existing == null ? ActionItemChangeKind.Created : ActionItemChangeKind.Updated);
        return await GetItemAsync(item.Id, cancellationToken);
    }

    /// <summary>
    /// Marks an item done or reopens it.
    /// </summary>
    public async Task<ActionItem> SetDoneAsync(string itemId, bool done, CancellationToken cancellationToken = default)
    {
        ActionItem item = await GetItemAsync(itemId, cancellationToken);
        if (item == null)
            return null;

        SetDone(item, done);
        return await UpsertItemAsync(item, cancellationToken);
    }

    /// <summary>
    /// Deletes an item.
    /// </summary>
    public async Task<bool> DeleteItemAsync(string itemId, CancellationToken cancellationToken = default)
    {
        ActionItem item = await GetItemAsync(itemId, cancellationToken);
        if (item == null)
            return false;

        DeleteResult result = await _mongoOperations.DeleteItemAsync(item.Id, cancellationToken);
        if (result.DeletedCount != 1)
            return false;

        Publish(item, ActionItemChangeKind.Deleted);
        return true;
    }

    /// <summary>
    /// Gets a list by identifier.
    /// </summary>
    public Task<ActionList> GetListAsync(string listId, CancellationToken cancellationToken = default)
    {
        string normalizedId = NormalizeId(listId);
        if (normalizedId == null)
            return Task.FromResult<ActionList>(null);

        return _mongoOperations.GetListAsync(normalizedId, cancellationToken);
    }

    /// <summary>
    /// Gets the lists that are not deleted, optionally for one owner.
    /// </summary>
    public Task<List<ActionList>> GetListsAsync(string ownerUserId = null, CancellationToken cancellationToken = default)
    {
        return _mongoOperations.GetListsAsync(ownerUserId, false, cancellationToken);
    }

    /// <summary>
    /// Creates or updates a list. The system flag of an existing list is preserved.
    /// </summary>
    /// <exception cref="ArgumentException">The list is invalid.</exception>
    public async Task<ActionList> UpsertListAsync(ActionList list, CancellationToken cancellationToken = default)
    {
        List<string> errors = ValidateList(list);
        if (errors.Count > 0)
            throw new ArgumentException(string.Join(" ", errors), nameof(list));

        PrepareListForSave(list);
        ActionList existing = await _mongoOperations.GetListAsync(list.Id, cancellationToken);
        if (existing != null)
            list.IsSystem = existing.IsSystem;

        await _mongoOperations.SaveListAsync(list, cancellationToken);
        return await GetListAsync(list.Id, cancellationToken);
    }

    /// <summary>
    /// Deletes a list and its items. Returns false when the list does not exist or is a system list.
    /// </summary>
    public async Task<bool> DeleteListAsync(string listId, CancellationToken cancellationToken = default)
    {
        ActionList list = await GetListAsync(listId, cancellationToken);
        if (!CanDeleteList(list))
            return false;

        await _mongoOperations.DeleteItemsOfListAsync(list.Id, cancellationToken);
        list.IsDeleted = true;
        await _mongoOperations.SaveListAsync(list, cancellationToken);
        return true;
    }

    /// <summary>
    /// Creates the household system list when it does not exist yet.
    /// </summary>
    public async Task EnsureSystemListsAsync(CancellationToken cancellationToken = default)
    {
        ActionList existing = await _mongoOperations.GetListAsync(HouseholdListId, cancellationToken);
        if (existing != null)
            return;

        await _mongoOperations.SaveListAsync(new ActionList()
        {
            Id = HouseholdListId,
            Label = "Household",
            ListType = "household",
            IsSystem = true,
            PrivacyLevel = ActionPrivacyLevel.SharedWithUsers
        }, cancellationToken);
    }
}

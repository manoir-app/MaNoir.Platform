using MaNoir.Core.Contracts.Models.ActionItems;
using MaNoir.Core.DataAccess;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace MaNoir.Core.ActionItems;

/// <summary>
/// Provides MongoDB-backed operations for action items and action lists.
/// </summary>
public sealed class ActionItemMongoOperations
{
    private readonly IMongoCollection<ActionItem> _items;
    private readonly IMongoCollection<ActionList> _lists;

    /// <summary>
    /// Initializes a new instance of the <see cref="ActionItemMongoOperations"/> class.
    /// </summary>
    public ActionItemMongoOperations()
    {
        MongoDbHelper mongo = new MongoDbHelper();
        _items = mongo.GetCollection<ActionItem>();
        _lists = mongo.GetCollection<ActionList>();
    }

    /// <summary>
    /// Gets an item by identifier.
    /// </summary>
    public Task<ActionItem> GetItemAsync(string itemId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(itemId))
            throw new ArgumentException("The item identifier cannot be empty.", nameof(itemId));

        return _items.Find(item => item.Id == itemId).FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>
    /// Queries items.
    /// </summary>
    public Task<List<ActionItem>> QueryItemsAsync(ActionItemQuery query, CancellationToken cancellationToken = default)
    {
        FilterDefinitionBuilder<ActionItem> builder = Builders<ActionItem>.Filter;
        List<FilterDefinition<ActionItem>> filters = [];

        if (query != null)
        {
            if (!string.IsNullOrWhiteSpace(query.ListId))
                filters.Add(builder.Eq(item => item.ListId, query.ListId));
            if (!string.IsNullOrWhiteSpace(query.OwnerUserId))
                filters.Add(builder.Eq(item => item.OwnerUserId, query.OwnerUserId));
            if (!string.IsNullOrWhiteSpace(query.ParentId))
                filters.Add(builder.Eq(item => item.ParentId, query.ParentId));
            if (query.Type.HasValue)
                filters.Add(builder.Eq(item => item.Type, query.Type.Value));
            if (query.Status.HasValue)
                filters.Add(builder.Eq(item => item.Status, query.Status.Value));
            if (query.DueFrom.HasValue)
                filters.Add(builder.Gte(item => item.DueDate, query.DueFrom.Value));
            if (query.DueTo.HasValue)
                filters.Add(builder.Lte(item => item.DueDate, query.DueTo.Value));
            if (!string.IsNullOrWhiteSpace(query.ExternalServiceId))
            {
                filters.Add(builder.ElemMatch(
                    item => item.ExternalRefs,
                    Builders<ActionExternalRef>.Filter.And(
                        Builders<ActionExternalRef>.Filter.Eq(externalRef => externalRef.ServiceId, query.ExternalServiceId),
                        string.IsNullOrWhiteSpace(query.ExternalItemId)
                            ? Builders<ActionExternalRef>.Filter.Empty
                            : Builders<ActionExternalRef>.Filter.Eq(externalRef => externalRef.ItemId, query.ExternalItemId))));
            }
        }

        FilterDefinition<ActionItem> filter = filters.Count == 0 ? builder.Empty : builder.And(filters);
        return _items.Find(filter).SortBy(item => item.DueDate).ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Inserts or replaces an item.
    /// </summary>
    public Task SaveItemAsync(ActionItem item, CancellationToken cancellationToken = default)
    {
        if (item == null)
            throw new ArgumentNullException(nameof(item));
        if (string.IsNullOrWhiteSpace(item.Id))
            throw new ArgumentException("The item identifier cannot be empty.", nameof(item));

        return _items.ReplaceOneAsync(
            existing => existing.Id == item.Id,
            item,
            new ReplaceOptions() { IsUpsert = true },
            cancellationToken);
    }

    /// <summary>
    /// Deletes an item by identifier.
    /// </summary>
    public Task<DeleteResult> DeleteItemAsync(string itemId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(itemId))
            throw new ArgumentException("The item identifier cannot be empty.", nameof(itemId));

        return _items.DeleteOneAsync(item => item.Id == itemId, cancellationToken);
    }

    /// <summary>
    /// Deletes all the items of a list.
    /// </summary>
    public Task<DeleteResult> DeleteItemsOfListAsync(string listId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(listId))
            throw new ArgumentException("The list identifier cannot be empty.", nameof(listId));

        return _items.DeleteManyAsync(item => item.ListId == listId, cancellationToken);
    }

    /// <summary>
    /// Gets a list by identifier.
    /// </summary>
    public Task<ActionList> GetListAsync(string listId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(listId))
            throw new ArgumentException("The list identifier cannot be empty.", nameof(listId));

        return _lists.Find(list => list.Id == listId).FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>
    /// Gets the lists, optionally filtered by owner, excluding deleted lists unless requested.
    /// </summary>
    public Task<List<ActionList>> GetListsAsync(string ownerUserId, bool includeDeleted, CancellationToken cancellationToken = default)
    {
        FilterDefinitionBuilder<ActionList> builder = Builders<ActionList>.Filter;
        List<FilterDefinition<ActionList>> filters = [];

        if (!string.IsNullOrWhiteSpace(ownerUserId))
            filters.Add(builder.Eq(list => list.OwnerUserId, ownerUserId));
        if (!includeDeleted)
            filters.Add(builder.Eq(list => list.IsDeleted, false));

        FilterDefinition<ActionList> filter = filters.Count == 0 ? builder.Empty : builder.And(filters);
        return _lists.Find(filter).ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Inserts or replaces a list.
    /// </summary>
    public Task SaveListAsync(ActionList list, CancellationToken cancellationToken = default)
    {
        if (list == null)
            throw new ArgumentNullException(nameof(list));
        if (string.IsNullOrWhiteSpace(list.Id))
            throw new ArgumentException("The list identifier cannot be empty.", nameof(list));

        return _lists.ReplaceOneAsync(
            existing => existing.Id == list.Id,
            list,
            new ReplaceOptions() { IsUpsert = true },
            cancellationToken);
    }
}

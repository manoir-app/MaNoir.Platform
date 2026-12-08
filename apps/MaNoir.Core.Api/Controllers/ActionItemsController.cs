using MaNoir.Core.ActionItems;
using MaNoir.Core.Contracts.Models.ActionItems;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace MaNoir.Core.Api.Controllers;

/// <summary>
/// Exposes todos and calendar events (action items) and their lists.
/// </summary>
[ApiController]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
[Route("api/core/system/actions")]
public sealed class ActionItemsController : ControllerBase
{
    private static ActionItemLogic CreateLogic()
    {
        return new ActionItemLogic(ActionItemLogic.PublishToNats);
    }

    [HttpGet("items")]
    public async Task<ActionResult<List<ActionItem>>> QueryItems(
        [FromQuery] string listId,
        [FromQuery] string ownerUserId,
        [FromQuery] string parentId,
        [FromQuery] ActionItemType? type,
        [FromQuery] ActionItemStatus? status,
        [FromQuery] DateTimeOffset? dueFrom,
        [FromQuery] DateTimeOffset? dueTo,
        [FromQuery] string externalServiceId,
        [FromQuery] string externalItemId)
    {
        string userId = CoreApiUserContext.GetUserId(this);
        List<ActionItem> items = await CreateLogic().QueryItemsAsync(new ActionItemQuery()
        {
            ListId = ActionItemLogic.NormalizeId(listId),
            OwnerUserId = ownerUserId,
            ParentId = ActionItemLogic.NormalizeId(parentId),
            Type = type,
            Status = status,
            DueFrom = dueFrom,
            DueTo = dueTo,
            ExternalServiceId = externalServiceId,
            ExternalItemId = externalItemId
        }, HttpContext.RequestAborted);

        return Ok(items.Where(item => ActionItemLogic.IsVisibleTo(item.OwnerUserId, item.PrivacyLevel, userId)).ToList());
    }

    [HttpGet("items/{itemId}")]
    public async Task<ActionResult<ActionItem>> GetItem(string itemId)
    {
        ActionItem item = await CreateLogic().GetItemAsync(itemId, HttpContext.RequestAborted);
        if (item == null || !ActionItemLogic.IsVisibleTo(item.OwnerUserId, item.PrivacyLevel, CoreApiUserContext.GetUserId(this)))
            return NotFound();

        return Ok(item);
    }

    [HttpPost("items")]
    public async Task<ActionResult<ActionItem>> CreateItem([FromBody] ActionItem item)
    {
        if (item == null)
            return CreateValidationError("body", "The item payload is required.");

        item.Id = null;
        if (string.IsNullOrWhiteSpace(item.OwnerUserId) && item.PrivacyLevel == ActionPrivacyLevel.Private)
            item.OwnerUserId = CoreApiUserContext.GetUserId(this);

        return await SaveItem(item);
    }

    [HttpPut("items/{itemId}")]
    public async Task<ActionResult<ActionItem>> PutItem(string itemId, [FromBody] ActionItem item)
    {
        string normalizedId = ActionItemLogic.NormalizeId(itemId);
        if (normalizedId == null)
            return CreateValidationError("itemId", "The item identifier is required.");

        if (item == null)
            return CreateValidationError("body", "The item payload is required.");

        string payloadId = ActionItemLogic.NormalizeId(item.Id);
        if (payloadId != null && payloadId != normalizedId)
            return CreateValidationError("id", "The payload identifier must match the route identifier.");

        ActionItem existing = await CreateLogic().GetItemAsync(normalizedId, HttpContext.RequestAborted);
        if (existing != null && !ActionItemLogic.IsVisibleTo(existing.OwnerUserId, existing.PrivacyLevel, CoreApiUserContext.GetUserId(this)))
            return NotFound();

        item.Id = normalizedId;
        return await SaveItem(item);
    }

    [HttpPost("items/{itemId}/done")]
    public async Task<ActionResult<ActionItem>> SetDone(string itemId, [FromQuery] bool done = true)
    {
        ActionItemLogic logic = CreateLogic();
        ActionItem existing = await logic.GetItemAsync(itemId, HttpContext.RequestAborted);
        if (existing == null || !ActionItemLogic.IsVisibleTo(existing.OwnerUserId, existing.PrivacyLevel, CoreApiUserContext.GetUserId(this)))
            return NotFound();

        return Ok(await logic.SetDoneAsync(existing.Id, done, HttpContext.RequestAborted));
    }

    [HttpDelete("items/{itemId}")]
    public async Task<IActionResult> DeleteItem(string itemId)
    {
        ActionItemLogic logic = CreateLogic();
        ActionItem existing = await logic.GetItemAsync(itemId, HttpContext.RequestAborted);
        if (existing == null || !ActionItemLogic.IsVisibleTo(existing.OwnerUserId, existing.PrivacyLevel, CoreApiUserContext.GetUserId(this)))
            return NotFound();

        await logic.DeleteItemAsync(existing.Id, HttpContext.RequestAborted);
        return NoContent();
    }

    [HttpGet("lists")]
    public async Task<ActionResult<List<ActionList>>> GetLists([FromQuery] string ownerUserId)
    {
        string userId = CoreApiUserContext.GetUserId(this);
        ActionItemLogic logic = CreateLogic();
        await logic.EnsureSystemListsAsync(HttpContext.RequestAborted);
        List<ActionList> lists = await logic.GetListsAsync(ownerUserId, HttpContext.RequestAborted);
        return Ok(lists.Where(list => ActionItemLogic.IsVisibleTo(list.OwnerUserId, list.PrivacyLevel, userId)).ToList());
    }

    [HttpGet("lists/{listId}")]
    public async Task<ActionResult<ActionList>> GetList(string listId)
    {
        ActionList list = await CreateLogic().GetListAsync(listId, HttpContext.RequestAborted);
        if (list == null || list.IsDeleted || !ActionItemLogic.IsVisibleTo(list.OwnerUserId, list.PrivacyLevel, CoreApiUserContext.GetUserId(this)))
            return NotFound();

        return Ok(list);
    }

    [HttpPost("lists")]
    public async Task<ActionResult<ActionList>> CreateList([FromBody] ActionList list)
    {
        if (list == null)
            return CreateValidationError("body", "The list payload is required.");

        list.Id = null;
        list.IsSystem = false;
        list.IsDeleted = false;
        return await SaveList(list);
    }

    [HttpPut("lists/{listId}")]
    public async Task<ActionResult<ActionList>> PutList(string listId, [FromBody] ActionList list)
    {
        string normalizedId = ActionItemLogic.NormalizeId(listId);
        if (normalizedId == null)
            return CreateValidationError("listId", "The list identifier is required.");

        if (list == null)
            return CreateValidationError("body", "The list payload is required.");

        string payloadId = ActionItemLogic.NormalizeId(list.Id);
        if (payloadId != null && payloadId != normalizedId)
            return CreateValidationError("id", "The payload identifier must match the route identifier.");

        ActionList existing = await CreateLogic().GetListAsync(normalizedId, HttpContext.RequestAborted);
        if (existing != null && !ActionItemLogic.IsVisibleTo(existing.OwnerUserId, existing.PrivacyLevel, CoreApiUserContext.GetUserId(this)))
            return NotFound();

        list.Id = normalizedId;
        list.IsDeleted = false;
        return await SaveList(list);
    }

    [HttpDelete("lists/{listId}")]
    public async Task<IActionResult> DeleteList(string listId)
    {
        ActionItemLogic logic = CreateLogic();
        ActionList existing = await logic.GetListAsync(listId, HttpContext.RequestAborted);
        if (existing == null || existing.IsDeleted || !ActionItemLogic.IsVisibleTo(existing.OwnerUserId, existing.PrivacyLevel, CoreApiUserContext.GetUserId(this)))
            return NotFound();

        if (!ActionItemLogic.CanDeleteList(existing))
            return CreateValidationError("listId", "A system list cannot be deleted.");

        await logic.DeleteListAsync(existing.Id, HttpContext.RequestAborted);
        return NoContent();
    }

    private async Task<ActionResult<ActionItem>> SaveItem(ActionItem item)
    {
        try
        {
            return Ok(await CreateLogic().UpsertItemAsync(item, HttpContext.RequestAborted));
        }
        catch (ArgumentException ex)
        {
            return CreateValidationError("item", ex.Message);
        }
    }

    private async Task<ActionResult<ActionList>> SaveList(ActionList list)
    {
        try
        {
            return Ok(await CreateLogic().UpsertListAsync(list, HttpContext.RequestAborted));
        }
        catch (ArgumentException ex)
        {
            return CreateValidationError("list", ex.Message);
        }
    }

    private BadRequestObjectResult CreateValidationError(string fieldName, string message)
    {
        return BadRequest(new ValidationProblemDetails(new Dictionary<string, string[]>()
        {
            [fieldName] = [message]
        }));
    }
}

using EDU.Extensions;
using EDU.Models;
using EDU.Models.Dtos;
using EDU.Models.Enums;
using EDU.Services;
using EDU.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EDU.Controllers;

[ApiController]
[Authorize]
[Route("api/bugs/{bugId:guid}/attachments")]
public class BugAttachmentsController(IBugAttachments attachments) : ControllerBase
{
    [HttpPost]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(AttachmentResponse), StatusCodes.Status201Created)]
    public async Task<IActionResult> Add(Guid bugId, IFormFile? file)
    {
        if (file == null || file.Length == 0)
            return Error(AttachmentOperationStatus.InvalidFile);

        if (file.Length > BugAttachment.MaxSizeBytes)
            return Error(AttachmentOperationStatus.TooLarge);

        using var stream = new MemoryStream();
        await file.CopyToAsync(stream);

        var (status, attachment) = await attachments.AddAsync(
            bugId, User.GetUserId(), file.FileName, stream.ToArray());

        return status == AttachmentOperationStatus.Success
            ? StatusCode(StatusCodes.Status201Created, attachment)
            : Error(status);
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<AttachmentResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetList(Guid bugId)
    {
        var (status, items) = await attachments.GetListAsync(bugId, User.GetUserId());
        return status == AttachmentOperationStatus.Success ? Ok(items) : Error(status);
    }

    [HttpGet("{attachmentId:guid}")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetFile(Guid bugId, Guid attachmentId)
    {
        var (status, file) = await attachments.GetFileAsync(bugId, attachmentId, User.GetUserId());
        return status == AttachmentOperationStatus.Success
            ? File(file!.Content, file.ContentType)
            : Error(status);
    }

    [HttpDelete("{attachmentId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid bugId, Guid attachmentId)
    {
        var status = await attachments.DeleteAsync(bugId, attachmentId, User.GetUserId());
        return status == AttachmentOperationStatus.Success ? NoContent() : Error(status);
    }

    private IActionResult Error(AttachmentOperationStatus status) => status switch
    {
        AttachmentOperationStatus.NotFound =>
            NotFound(new { error = "Не найдено" }),
        AttachmentOperationStatus.Forbidden =>
            StatusCode(StatusCodes.Status403Forbidden,
                new { error = "Недостаточно прав для этой операции в данном ПО" }),
        AttachmentOperationStatus.ProjectArchived =>
            Conflict(new { error = "ПО находится в архиве" }),
        AttachmentOperationStatus.InvalidFile =>
            BadRequest(new { error = "Файл пустой или не является изображением (PNG, JPEG, GIF, WebP)" }),
        AttachmentOperationStatus.TooLarge =>
            StatusCode(StatusCodes.Status413PayloadTooLarge,
                new { error = "Файл превышает допустимый размер" }),
        AttachmentOperationStatus.LimitReached =>
            Conflict(new { error = "Достигнут лимит вложений для этого бага" }),
        _ => StatusCode(StatusCodes.Status500InternalServerError)
    };
}
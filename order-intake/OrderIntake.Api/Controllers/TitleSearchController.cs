using Microsoft.AspNetCore.Mvc;
using OrderIntake.Api.Requests;
using OrderIntake.Api.Services;

namespace OrderIntake.Api.Controllers;

[ApiController]
[Route("api/orders/{orderId:guid}/title-searches")]
public class TitleSearchController(ITitleSearchService titleSearchService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(Guid orderId) =>
        Ok(await titleSearchService.GetAllAsync(orderId));

    [HttpPost]
    public async Task<IActionResult> Create(Guid orderId, CreateTitleSearchRequest req) =>
        Ok(await titleSearchService.CreateAsync(orderId, req));

    [HttpPatch("{searchId:long}/status")]
    public async Task<IActionResult> UpdateStatus(Guid orderId, long searchId, UpdateTitleSearchStatusRequest req) =>
        Ok(await titleSearchService.UpdateStatusAsync(orderId, searchId, req));

    [HttpPost("{searchId:long}/documents")]
    public async Task<IActionResult> AddDocument(Guid orderId, long searchId, AddSearchDocumentRequest req) =>
        Ok(await titleSearchService.AddDocumentAsync(orderId, searchId, req));

    [HttpGet("{searchId:long}/documents")]
    public async Task<IActionResult> GetDocuments(Guid orderId, long searchId) =>
        Ok(await titleSearchService.GetDocumentsAsync(orderId, searchId));
}

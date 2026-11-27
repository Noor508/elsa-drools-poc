using OrderIntake.Api.Controllers;
using OrderIntake.Api.Middleware;
using OrderIntake.Api.Models;
using OrderIntake.Api.Repositories;

namespace OrderIntake.Api.Services;

public class DocumentExchangeService(IDocumentExchangeRepository docRepo, IOrderRepository orderRepo, ILogger<DocumentExchangeService> logger) : IDocumentExchangeService
{
    public async Task<List<DocumentPackageSummary>> GetPackagesAsync(Guid orderId)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException($"Order {orderId} not found");
        var packages = await docRepo.GetByOrderAsync(order.Id);
        return packages.Select(ToSummary).ToList();
    }

    public async Task<DocumentPackageSummary> CreatePackageAsync(Guid orderId, CreateDocumentPackageRequest req)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException($"Order {orderId} not found");

        if (order.Status < OrderStatus.UnderwritingApproved)
            throw new NcsBusinessRuleException("RULE-UW-GATE",
                "Document packages cannot be sent until underwriting is approved");

        var package = new DocumentPackage
        {
            OrderId = order.Id,
            PackageNumber = GeneratePackageNumber(),
            Status = DocumentPackageStatus.Pending,
            PackageType = req.PackageType,
            RecipientName = req.RecipientName,
            RecipientEmail = req.RecipientEmail,
            DeliveryMethod = req.DeliveryMethod,
            Notes = req.Notes
        };

        foreach (var docType in req.DocumentTypes)
        {
            package.Items.Add(new DocumentPackageItem
            {
                DocumentType = docType,
                DocumentName = GetDocumentDisplayName(docType),
                IsRequired = true,
                IsIncluded = true
            });
        }

        await docRepo.AddAsync(package);
        orderRepo.AdvanceStatus(order, OrderStatus.DocumentsExchanged);
        await docRepo.SaveAsync();

        logger.LogInformation("Document package {PackageNumber} created for order {OrderNumber} to {Recipient}",
            package.PackageNumber, order.OrderNumber, req.RecipientName);

        return ToSummary(package);
    }

    public async Task<object> SendPackageAsync(Guid orderId, long packageId)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException($"Order {orderId} not found");
        var package = await docRepo.GetByIdAsync(packageId, order.Id);
        if (package is null) throw new NcsNotFoundException($"Package {packageId} not found");

        package.Status = DocumentPackageStatus.Sent;
        package.SentAtUtc = DateTime.UtcNow;
        package.UpdatedAtUtc = DateTime.UtcNow;
        await docRepo.SaveAsync();

        return new { message = "Package marked as sent", packageNumber = package.PackageNumber };
    }

    public async Task<object> AcknowledgeAsync(Guid orderId, long packageId)
    {
        var order = await orderRepo.FindAsync(orderId);
        if (order is null) throw new NcsNotFoundException($"Order {orderId} not found");
        var package = await docRepo.GetByIdAsync(packageId, order.Id);
        if (package is null) throw new NcsNotFoundException($"Package {packageId} not found");

        package.Status = DocumentPackageStatus.Acknowledged;
        package.AcknowledgedAtUtc = DateTime.UtcNow;
        package.UpdatedAtUtc = DateTime.UtcNow;
        await docRepo.SaveAsync();

        return new { message = "Package acknowledged", acknowledgedAt = package.AcknowledgedAtUtc };
    }

    private static string GeneratePackageNumber() =>
        $"PKG-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..6].ToUpper()}";

    private static string GetDocumentDisplayName(string docType) => docType switch
    {
        "Commitment" => "Title Commitment",
        "ProForma" => "Pro Forma Policy",
        "Invoice" => "Fee Invoice",
        "UCC" => "UCC Lien Search Results",
        "SettlementStatement" => "Settlement Statement Draft",
        "CPL" => "Closing Protection Letter (CPL)",
        _ => docType
    };

    private static DocumentPackageSummary ToSummary(DocumentPackage p) =>
        new(p.Id, p.PackageNumber, p.Status.ToString(), p.PackageType.ToString(),
            p.RecipientName, p.RecipientEmail, p.DeliveryMethod.ToString(),
            p.SentAtUtc, p.AcknowledgedAtUtc,
            p.Items.Select(i => new DocumentPackageItemSummary(i.DocumentType, i.DocumentName, i.IsRequired, i.IsIncluded)).ToList(),
            p.CreatedAtUtc);
}

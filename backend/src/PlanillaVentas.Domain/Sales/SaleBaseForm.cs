using System;

namespace PlanillaVentas.Domain.Sales;

public sealed record SaleBaseForm(
    Guid ProjectId,
    string FullName,
    string DocumentId,
    string Phone,
    string? Email,
    DateOnly SaleDate,
    string? AgentNotes)
{
    public static SaleBaseForm Create(
        Guid projectId,
        string fullName,
        string documentId,
        string phone,
        string? email,
        DateOnly saleDate,
        string? agentNotes)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(projectId, Guid.Empty);

        if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(documentId) || string.IsNullOrWhiteSpace(phone))
        {
            throw new ArgumentException("Required sale fields are missing.");
        }

        return new SaleBaseForm(projectId, fullName.Trim(), documentId.Trim(), phone.Trim(), email?.Trim(), saleDate, agentNotes?.Trim());
    }
}

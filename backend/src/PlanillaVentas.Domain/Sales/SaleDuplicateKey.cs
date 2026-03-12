using System;

namespace PlanillaVentas.Domain.Sales;

public sealed record SaleDuplicateKey(string DocumentId, string Phone, string FullName)
{
    public static SaleDuplicateKey Create(string documentId, string phone, string fullName)
    {
        if (string.IsNullOrWhiteSpace(documentId))
        {
            throw new ArgumentException("DocumentId is required.", nameof(documentId));
        }

        if (string.IsNullOrWhiteSpace(phone))
        {
            throw new ArgumentException("Phone is required.", nameof(phone));
        }

        if (string.IsNullOrWhiteSpace(fullName))
        {
            throw new ArgumentException("FullName is required.", nameof(fullName));
        }

        return new SaleDuplicateKey(documentId.Trim(), phone.Trim(), fullName.Trim());
    }
}

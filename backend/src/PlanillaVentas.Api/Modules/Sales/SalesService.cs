using System;
using System.Collections.Generic;
using System.Linq;
using PlanillaVentas.Api.Shared.Contracts;
using PlanillaVentas.Domain.Common.Enums;

namespace PlanillaVentas.Api.Modules.Sales;

public interface ISalesService
{
    IReadOnlyCollection<SaleResponse> GetByProject(Guid projectId);
    SaleResponse? GetById(Guid saleId);
    (bool Success, SaleResponse? Sale, ApiError? Error) Create(CreateSaleRequest request, Guid actorUserId, DuplicateRule duplicateRule);
    (bool Success, SaleResponse? Sale, ApiError? Error) Correct(Guid saleId, CorrectSaleRequest request, DuplicateRule duplicateRule);
    (bool Success, SaleResponse? Sale, ApiError? Error) ChangeState(Guid saleId, SaleState targetState);
}

public sealed class SalesService : ISalesService
{
    private readonly List<SaleResponse> _sales = [];
    private readonly Dictionary<Guid, Dictionary<string, int>> _documentIndex = [];
    private readonly Dictionary<Guid, Dictionary<string, int>> _documentPhoneIndex = [];
    private readonly Dictionary<Guid, Dictionary<string, int>> _phoneNameIndex = [];
    private readonly object _syncLock = new();

    public IReadOnlyCollection<SaleResponse> GetByProject(Guid projectId)
    {
        lock (_syncLock)
        {
            return _sales.Where(sale => sale.ProjectId == projectId).ToArray();
        }
    }

    public SaleResponse? GetById(Guid saleId)
    {
        lock (_syncLock)
        {
            return _sales.FirstOrDefault(sale => sale.SaleId == saleId);
        }
    }

    public (bool Success, SaleResponse? Sale, ApiError? Error) Create(CreateSaleRequest request, Guid actorUserId, DuplicateRule duplicateRule)
    {
        var normalizedFullName = request.FullName.Trim();
        var normalizedDocumentId = request.DocumentId.Trim();
        var normalizedPhone = request.Phone.Trim();

        if (!HasRequiredFields(request.FullName, request.DocumentId, request.Phone))
        {
            return (false, null, new ApiError(ErrorCodes.InvalidPayload, "Missing required base sale fields."));
        }

        if (!IsSupportedDuplicateRule(duplicateRule))
        {
            return (false, null, new ApiError(ErrorCodes.InvalidPayload, "Project duplicate rule is not supported by catalog."));
        }

        lock (_syncLock)
        {
            if (HasDuplicate(request.ProjectId, normalizedFullName, normalizedDocumentId, normalizedPhone, duplicateRule))
            {
                return (false, null, new ApiError(ErrorCodes.DuplicateDetected, "Duplicate sale detected by active project rule."));
            }

            var sale = new SaleResponse(
                Guid.NewGuid(),
                request.ProjectId,
                normalizedFullName,
                normalizedDocumentId,
                normalizedPhone,
                request.Email?.Trim(),
                request.SaleDate,
                SaleState.PendingVerification,
                actorUserId,
                DateTimeOffset.UtcNow,
                DateTimeOffset.UtcNow);

            _sales.Add(sale);
            AddToIndexes(sale);

            return (true, sale, null);
        }
    }

    public (bool Success, SaleResponse? Sale, ApiError? Error) Correct(Guid saleId, CorrectSaleRequest request, DuplicateRule duplicateRule)
    {
        var normalizedFullName = request.FullName.Trim();
        var normalizedDocumentId = request.DocumentId.Trim();
        var normalizedPhone = request.Phone.Trim();

        if (!HasRequiredFields(request.FullName, request.DocumentId, request.Phone))
        {
            return (false, null, new ApiError(ErrorCodes.InvalidPayload, "Missing required base sale fields."));
        }

        if (!IsSupportedDuplicateRule(duplicateRule))
        {
            return (false, null, new ApiError(ErrorCodes.InvalidPayload, "Project duplicate rule is not supported by catalog."));
        }

        lock (_syncLock)
        {
            var index = _sales.FindIndex(sale => sale.SaleId == saleId);
            if (index < 0)
            {
                return (false, null, new ApiError(ErrorCodes.InvalidPayload, "Sale not found."));
            }

            var current = _sales[index];
            if (current.State != SaleState.Rejected)
            {
                return (false, null, new ApiError(ErrorCodes.InvalidState, $"Corrections are only allowed from {SaleState.Rejected}."));
            }

            RemoveFromIndexes(current);

            if (HasDuplicate(current.ProjectId, normalizedFullName, normalizedDocumentId, normalizedPhone, duplicateRule))
            {
                AddToIndexes(current);
                return (false, null, new ApiError(ErrorCodes.DuplicateDetected, "Duplicate sale detected by active project rule."));
            }

            var correctedAndResubmitted = current with
            {
                FullName = normalizedFullName,
                DocumentId = normalizedDocumentId,
                Phone = normalizedPhone,
                Email = request.Email?.Trim(),
                SaleDate = request.SaleDate,
                State = SaleState.PendingVerification,
                UpdatedAtUtc = DateTimeOffset.UtcNow
            };

            _sales[index] = correctedAndResubmitted;
            AddToIndexes(correctedAndResubmitted);
            return (true, correctedAndResubmitted, null);
        }
    }

    public (bool Success, SaleResponse? Sale, ApiError? Error) ChangeState(Guid saleId, SaleState targetState)
    {
        lock (_syncLock)
        {
            var index = _sales.FindIndex(sale => sale.SaleId == saleId);
            if (index < 0)
            {
                return (false, null, new ApiError(ErrorCodes.InvalidPayload, "Sale not found."));
            }

            var current = _sales[index];
            if (!IsValidTransition(current.State, targetState))
            {
                return (false, null, new ApiError(ErrorCodes.InvalidState, $"Invalid transition {current.State} -> {targetState}."));
            }

            var updated = current with
            {
                State = targetState,
                UpdatedAtUtc = DateTimeOffset.UtcNow
            };

            _sales[index] = updated;
            return (true, updated, null);
        }
    }

    private static bool IsValidTransition(SaleState from, SaleState to)
    {
        return (from, to) switch
        {
            (SaleState.PendingVerification, SaleState.Approved) => true,
            (SaleState.PendingVerification, SaleState.Rejected) => true,
            (SaleState.Rejected, SaleState.Corrected) => true,
            (SaleState.Corrected, SaleState.PendingVerification) => true,
            _ => false
        };
    }

    private bool HasDuplicate(
        Guid projectId,
        string fullName,
        string documentId,
        string phone,
        DuplicateRule duplicateRule)
    {
        var normalizedDocumentId = documentId.Trim();
        var normalizedPhone = phone.Trim();
        var normalizedFullName = fullName.Trim();

        return duplicateRule switch
        {
            DuplicateRule.Document => HasIndexedValue(_documentIndex, projectId, BuildDocumentKey(normalizedDocumentId)),
            DuplicateRule.DocumentPhone => HasIndexedValue(_documentPhoneIndex, projectId, BuildDocumentPhoneKey(normalizedDocumentId, normalizedPhone)),
            DuplicateRule.PhoneName => HasIndexedValue(_phoneNameIndex, projectId, BuildPhoneNameKey(normalizedPhone, normalizedFullName)),
            _ => false
        };
    }

    private static bool HasIndexedValue(
        Dictionary<Guid, Dictionary<string, int>> index,
        Guid projectId,
        string key)
    {
        return index.TryGetValue(projectId, out var bucket)
            && bucket.TryGetValue(key, out var count)
            && count > 0;
    }

    private void AddToIndexes(SaleResponse sale)
    {
        AddIndexValue(_documentIndex, sale.ProjectId, BuildDocumentKey(sale.DocumentId));
        AddIndexValue(_documentPhoneIndex, sale.ProjectId, BuildDocumentPhoneKey(sale.DocumentId, sale.Phone));
        AddIndexValue(_phoneNameIndex, sale.ProjectId, BuildPhoneNameKey(sale.Phone, sale.FullName));
    }

    private void RemoveFromIndexes(SaleResponse sale)
    {
        RemoveIndexValue(_documentIndex, sale.ProjectId, BuildDocumentKey(sale.DocumentId));
        RemoveIndexValue(_documentPhoneIndex, sale.ProjectId, BuildDocumentPhoneKey(sale.DocumentId, sale.Phone));
        RemoveIndexValue(_phoneNameIndex, sale.ProjectId, BuildPhoneNameKey(sale.Phone, sale.FullName));
    }

    private static void AddIndexValue(
        Dictionary<Guid, Dictionary<string, int>> index,
        Guid projectId,
        string key)
    {
        if (!index.TryGetValue(projectId, out var bucket))
        {
            bucket = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            index[projectId] = bucket;
        }

        if (!bucket.TryGetValue(key, out var count))
        {
            bucket[key] = 1;
            return;
        }

        bucket[key] = count + 1;
    }

    private static void RemoveIndexValue(
        Dictionary<Guid, Dictionary<string, int>> index,
        Guid projectId,
        string key)
    {
        if (!index.TryGetValue(projectId, out var bucket)
            || !bucket.TryGetValue(key, out var count))
        {
            return;
        }

        if (count <= 1)
        {
            bucket.Remove(key);
            if (bucket.Count == 0)
            {
                index.Remove(projectId);
            }

            return;
        }

        bucket[key] = count - 1;
    }

    private static string BuildDocumentKey(string documentId)
    {
        return documentId.Trim().ToUpperInvariant();
    }

    private static string BuildDocumentPhoneKey(string documentId, string phone)
    {
        return $"{documentId.Trim().ToUpperInvariant()}|{phone.Trim().ToUpperInvariant()}";
    }

    private static string BuildPhoneNameKey(string phone, string fullName)
    {
        return $"{phone.Trim().ToUpperInvariant()}|{fullName.Trim().ToUpperInvariant()}";
    }

    private static bool HasRequiredFields(string fullName, string documentId, string phone)
    {
        return !string.IsNullOrWhiteSpace(fullName)
            && !string.IsNullOrWhiteSpace(documentId)
            && !string.IsNullOrWhiteSpace(phone);
    }

    private static bool IsSupportedDuplicateRule(DuplicateRule duplicateRule)
    {
        return duplicateRule is DuplicateRule.Document or DuplicateRule.DocumentPhone or DuplicateRule.PhoneName;
    }
}

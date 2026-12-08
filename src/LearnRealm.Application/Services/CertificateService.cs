using LearnRealm.Application.Abstractions;
using LearnRealm.Application.Models;
using LearnRealm.Domain.Entities;
using System.Globalization;

namespace LearnRealm.Application.Services;

public sealed class CertificateService(
    ICertificateRepository repository,
    ICertificatePdfGenerator pdfGenerator,
    ICertificateEligibilityService eligibilityService,
    TimeProvider timeProvider) : ICertificateService
{
    public async Task<CertificateIssueResult> IssueAsync(
        Guid userId,
        Guid worldId,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("A valid user ID is required.", nameof(userId));
        }

        if (worldId == Guid.Empty)
        {
            throw new ArgumentException("A valid world ID is required.", nameof(worldId));
        }

        var issueData = await repository.GetIssueDataAsync(userId, worldId, cancellationToken);
        if (issueData is null)
        {
            throw new InvalidOperationException("The user or world does not exist.");
        }

        if (issueData.ExistingCertificate is not null)
        {
            return new CertificateIssueResult(
                CertificateIssueStatus.AlreadyIssued,
                issueData.ExistingCertificate);
        }

        if (!eligibilityService.IsWorldComplete(issueData.RequiredQuestIds, issueData.CompletedQuestIds))
        {
            return new CertificateIssueResult(CertificateIssueStatus.NotEligible, null);
        }

        var issuedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
        var certificate = new Certificate
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            WorldId = worldId,
            CertificateNumber = $"LR-{issuedAtUtc.ToString("yyyyMMdd", CultureInfo.InvariantCulture)}-{Guid.NewGuid():N}",
            IssuedAtUtc = issuedAtUtc,
            CreatedAtUtc = issuedAtUtc
        };
        var pdf = await pdfGenerator.GenerateAsync(certificate, issueData.User, issueData.World, cancellationToken);
        if (pdf.Length == 0)
        {
            throw new InvalidOperationException("The certificate PDF generator returned an empty document.");
        }

        var saved = await repository.SaveCertificateAndPdfAsync(certificate, pdf, cancellationToken);
        return new CertificateIssueResult(
            saved.Created ? CertificateIssueStatus.Issued : CertificateIssueStatus.AlreadyIssued,
            saved.Certificate);
    }
}

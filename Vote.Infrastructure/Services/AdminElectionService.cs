using Microsoft.EntityFrameworkCore;
using Vote.Application.Abstraction.Services;
using Vote.Application.UseCases.Elections.Common;
using Vote.Infrastructure.Persistence;

namespace Vote.Infrastructure.Services;

public sealed class AdminElectionService(ApplicationDbContext context) : IAdminElectionService
{
    public async Task<IReadOnlyCollection<AdminElectionItem>> GetAsync(
        Guid adminId,
        bool isSuperAdmin,
        CancellationToken cancellationToken)
    {
        if (isSuperAdmin)
        {
            return await context.Elections.AsNoTracking()
                .OrderBy(election => election.Title)
                .ThenBy(election => election.Id)
                .Select(election => new AdminElectionItem(
                    election.Id,
                    election.Title,
                    election.Slug,
                    election.Status,
                    election.StartAt,
                    election.EndAt,
                    null))
                .ToListAsync(cancellationToken);
        }

        return await context.ElectionAdmins.AsNoTracking()
            .Where(assignment => assignment.AdminId == adminId)
            .OrderBy(assignment => assignment.Election.Title)
            .ThenBy(assignment => assignment.ElectionId)
            .Select(assignment => new AdminElectionItem(
                assignment.ElectionId,
                assignment.Election.Title,
                assignment.Election.Slug,
                assignment.Election.Status,
                assignment.Election.StartAt,
                assignment.Election.EndAt,
                assignment.AssignedAt))
            .ToListAsync(cancellationToken);
    }
}

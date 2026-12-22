using Microsoft.EntityFrameworkCore;
using Vote.Application.Abstraction.Common.Exceptions;
using Vote.Application.Abstraction.Services;
using Vote.Infrastructure.Persistence;

namespace Vote.Infrastructure.Services;

public sealed class ElectionAccessService(ApplicationDbContext context) : IElectionAccessService
{
    public async Task EnsureCanManageAsync(
        Guid electionId,
        Guid adminId,
        bool isSuperAdmin,
        CancellationToken cancellationToken)
    {
        if (!await context.Elections.AsNoTracking().AnyAsync(election => election.Id == electionId, cancellationToken))
            throw new KeyNotFoundException("Election not found.");

        if (!isSuperAdmin && !await context.ElectionAdmins.AsNoTracking().AnyAsync(
                assignment => assignment.ElectionId == electionId && assignment.AdminId == adminId,
                cancellationToken))
        {
            throw new ForbiddenAccessException("You are not assigned to this election.");
        }
    }
}

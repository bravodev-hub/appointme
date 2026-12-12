using AppointMe.Shared.Authorization.Roles;

namespace AppointMe.Shared.Authorization.Permissions.OverrideConflicts;

public sealed class SystemRoleGrantWinsPolicy(IOverrideConflictPolicy inner) : IOverrideConflictPolicy
{
    public bool Resolve(IReadOnlyList<PermissionVote> votes) =>
        votes.Any(vote => vote is { Role: SystemRole, IsGranted: true }) || inner.Resolve(votes);
}

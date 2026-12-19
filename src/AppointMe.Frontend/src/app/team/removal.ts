import { Role, TeamMemberDto, TeamMemberType } from '@/api/client.schemas.ts';

export const removalBlockedReason = (member: TeamMemberDto, canManageOwners: boolean): string | null => {
    if (member.type === TeamMemberType.Invitation) {
        return null;
    }
    if (member.isCurrentUser) {
        return "You can't remove yourself";
    }
    if ((member.lockedRoles?.length ?? 0) > 0) {
        return "The company's primary owner can't be removed";
    }
    if (member.roles.includes(Role.Owner) && !canManageOwners) {
        return 'Only an owner can remove another owner';
    }
    return null;
};

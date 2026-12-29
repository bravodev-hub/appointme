import type { TeamMemberDto } from '@/api/client.schemas';
import { Role, TeamMemberType } from '@/api/client.schemas';
import * as z from 'zod';

export const EMPLOYEE_ROLES = [
    { value: Role.Owner, description: 'Full access to all company settings and data' },
    { value: Role.Manager, description: 'Can manage team members, schedules, and appointments' },
    { value: Role.Staff, description: 'Can view schedules and manage own appointments' },
    { value: Role.Receptionist, description: 'Can manage bookings and customer check-ins' },
] as const;

export const roleSchema = z.enum(Object.values(Role) as [Role, ...Role[]]);

export const rolesBlockedReason = (member: TeamMemberDto, canManageOwners: boolean): string | null => {
    if (member.type === TeamMemberType.Invitation) {
        return "You can't manage roles for invitations. Cancel this invitation and send a new one with the desired roles.";
    }
    if (member.isCurrentUser && !canManageOwners) {
        return "You can't change your own roles";
    }
    return null;
};

import { removalBlockedReason, removalPermission } from './removal';
import { rolesBlockedReason } from './roles';
import { UpdateEmployeeRolesDialog } from './update-employee-roles';
import { useCancelInvitation, useDeleteEmployee, useResendInvitation } from '@/api/client';
import type { TeamMemberDto } from '@/api/client.schemas';
import { TeamMemberType } from '@/api/client.schemas';
import { Can, usePermission } from '@/components/auth';
import { ConfirmDialog, useModalDialog } from '@/components/modal-dialog';
import { Button } from '@/components/ui/button';
import {
    DropdownMenu,
    DropdownMenuContent,
    DropdownMenuItem,
    DropdownMenuSeparator,
    DropdownMenuTrigger,
} from '@/components/ui/dropdown-menu';
import { toast } from '@/components/ui/toast';
import { Tooltip, TooltipContent, TooltipTrigger } from '@/components/ui/tooltip';
import { EllipsisVerticalIcon } from 'lucide-react';

export const ActionsCell = ({ row }: { row: { original: TeamMemberDto } }) => {
    const modalDialog = useModalDialog();

    const canUpdateRoles = usePermission('employees:update_roles');
    const canResend = usePermission('invitations:resend');
    const canRemove = usePermission(removalPermission(row.original));
    const canManageOwners = usePermission('employees:manage_owners');

    const { mutate: cancelInvitation } = useCancelInvitation({
        mutation: {
            onSuccess: () =>
                toast.add({ type: 'success', title: `Invitation for ${row.original.email} has been cancelled.` }),
        },
    });
    const { mutate: resendInvitation } = useResendInvitation({
        mutation: { onSuccess: () => toast.add({ type: 'success', title: 'Invitation renewed for 7 days.' }) },
    });
    const { mutate: deleteEmployee } = useDeleteEmployee({
        mutation: {
            onSuccess: () =>
                toast.add({
                    type: 'success',
                    title: `${row.original.fullName ?? row.original.email} has been removed.`,
                }),
        },
    });

    const isInvitation = row.original.type === TeamMemberType.Invitation;
    const hasAnyAction = canUpdateRoles || (isInvitation && canResend) || canRemove;
    const rolesBlocked = rolesBlockedReason(row.original, canManageOwners);
    const removalBlocked = removalBlockedReason(row.original, canManageOwners);

    if (!hasAnyAction) {
        return null;
    }

    const handleManageRoles = async () => {
        await modalDialog.open(props => <UpdateEmployeeRolesDialog {...props} employee={row.original} />);
    };

    const handleResendInvitation = () => {
        resendInvitation({ id: row.original.id });
    };

    const handleCancelInvitation = async () => {
        const confirmed = await modalDialog.open<boolean>(props => (
            <ConfirmDialog
                {...props}
                title='Cancel invitation'
                description='The recipient will no longer be able to use this invitation to join your company.'
                confirmLabel='Cancel invitation'
                cancelLabel='Keep'
            />
        ));
        if (confirmed) {
            cancelInvitation({ id: row.original.id });
        }
    };

    const handleRemoveEmployee = async () => {
        const confirmed = await modalDialog.open<boolean>(props => (
            <ConfirmDialog
                {...props}
                title='Remove team member'
                description={`${row.original.fullName ?? row.original.email} will no longer be able to access this company.`}
                confirmLabel='Remove'
            />
        ));
        if (confirmed) {
            deleteEmployee({ id: row.original.id });
        }
    };

    const showTopSection = canUpdateRoles || (isInvitation && canResend);
    const showSeparator = showTopSection && canRemove;

    return (
        <DropdownMenu>
            <DropdownMenuTrigger
                render={
                    <Button
                        variant='ghost'
                        className='data-popup-open:bg-muted text-muted-foreground flex size-8 cursor-pointer'
                        size='icon'
                    />
                }
            >
                <EllipsisVerticalIcon />
                <span className='sr-only'>Open menu</span>
            </DropdownMenuTrigger>
            <DropdownMenuContent align='end' className='w-56'>
                <Can permission='employees:update_roles'>
                    <Tooltip>
                        <TooltipTrigger render={<span className='inline-block w-full' />}>
                            <DropdownMenuItem disabled={rolesBlocked !== null} onClick={handleManageRoles}>
                                Manage roles
                            </DropdownMenuItem>
                        </TooltipTrigger>
                        {rolesBlocked && (
                            <TooltipContent side='left' className='max-w-56'>
                                {rolesBlocked}
                            </TooltipContent>
                        )}
                    </Tooltip>
                </Can>

                {isInvitation && (
                    <Can permission='invitations:resend'>
                        <DropdownMenuItem onClick={handleResendInvitation}>Resend invitation</DropdownMenuItem>
                    </Can>
                )}

                {showSeparator && <DropdownMenuSeparator />}

                {canRemove && (
                    <Tooltip>
                        <TooltipTrigger render={<span className='inline-block w-full' />}>
                            <DropdownMenuItem
                                variant='destructive'
                                disabled={removalBlocked !== null}
                                onClick={isInvitation ? handleCancelInvitation : handleRemoveEmployee}
                            >
                                {isInvitation ? 'Cancel invitation' : 'Remove'}
                            </DropdownMenuItem>
                        </TooltipTrigger>
                        {removalBlocked && <TooltipContent>{removalBlocked}</TooltipContent>}
                    </Tooltip>
                )}
            </DropdownMenuContent>
        </DropdownMenu>
    );
};

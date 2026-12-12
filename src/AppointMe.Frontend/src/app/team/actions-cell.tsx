import { EditEmployeeRolesDialog } from './edit-employee-roles-dialog';
import { TeamMemberDto, TeamMemberType } from '@/api/client.schemas.ts';
import { getGetTeamQueryKey, useCancelInvitation, useDeleteEmployee, useResendInvitation } from '@/api/client.ts';
import { usePermission } from '@/components/auth';
import { Can } from '@/components/auth/can';
import { ConfirmDialog, useModalDialog } from '@/components/modal-dialog';
import {
    Button,
    DropdownMenu,
    DropdownMenuContent,
    DropdownMenuItem,
    DropdownMenuSeparator,
    DropdownMenuTrigger,
    Tooltip,
    TooltipContent,
    TooltipTrigger,
} from '@/components/ui';
import { toast } from '@/components/ui/toast';
import { useQueryClient } from '@tanstack/react-query';
import { EllipsisVerticalIcon } from 'lucide-react';

export const ActionsCell = ({ row }: { row: { original: TeamMemberDto } }) => {
    const modalDialog = useModalDialog();
    const queryClient = useQueryClient();

    const canUpdateRoles = usePermission('employees:update_roles');
    const canResend = usePermission('invitations:resend');
    const canRemoveEmployee = usePermission('employees:remove');
    const canCancelInvitation = usePermission('invitations:cancel');

    const { mutateAsync: cancelInvitation } = useCancelInvitation({
        mutation: { onSuccess: () => queryClient.invalidateQueries({ queryKey: getGetTeamQueryKey() }) },
    });
    const { mutateAsync: resendInvitation } = useResendInvitation({
        mutation: { onSuccess: () => queryClient.invalidateQueries({ queryKey: getGetTeamQueryKey() }) },
    });
    const { mutateAsync: deleteEmployee } = useDeleteEmployee({
        mutation: { onSuccess: () => queryClient.invalidateQueries({ queryKey: getGetTeamQueryKey() }) },
    });

    const isInvitation = row.original.type === TeamMemberType.Invitation;
    const canRemove = isInvitation ? canCancelInvitation : canRemoveEmployee;
    const hasAnyAction = canUpdateRoles || (isInvitation && canResend) || canRemove;

    if (!hasAnyAction) return null;

    const handleResendInvitation = async () => {
        await resendInvitation({ id: row.original.id });
        toast.add({ type: 'success', title: `Invitation resent to ${row.original.email}.` });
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
            await cancelInvitation({ id: row.original.id });
            toast.add({ type: 'success', title: `Invitation for ${row.original.email} has been canceled.` });
        }
    };

    const handleRemoveEmployee = async () => {
        const confirmed = await modalDialog.open<boolean>(props => (
            <ConfirmDialog
                {...props}
                title='Remove employee'
                description={`${row.original.fullName ?? row.original.email} will no longer be able to access this company.`}
                confirmLabel='Remove'
            />
        ));
        if (confirmed) {
            await deleteEmployee({ id: row.original.id });
            toast.add({ type: 'success', title: `${row.original.fullName ?? row.original.email} has been removed.` });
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
                            <DropdownMenuItem
                                disabled={isInvitation}
                                onClick={async () => {
                                    await modalDialog.open(props => (
                                        <EditEmployeeRolesDialog {...props} employee={row.original} />
                                    ));
                                }}
                            >
                                Manage roles
                            </DropdownMenuItem>
                        </TooltipTrigger>
                        {isInvitation && (
                            <TooltipContent side='left' className='max-w-56'>
                                You can't manage roles for invitations. Cancel this invitation and send a new one with
                                the desired roles.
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
                                disabled={row.original.isCurrentUser}
                                onClick={async () => {
                                    await (isInvitation ? handleCancelInvitation() : handleRemoveEmployee());
                                }}
                            >
                                {isInvitation ? 'Cancel invitation' : 'Remove'}
                            </DropdownMenuItem>
                        </TooltipTrigger>
                        {row.original.isCurrentUser && <TooltipContent>You can't remove yourself</TooltipContent>}
                    </Tooltip>
                )}
            </DropdownMenuContent>
        </DropdownMenu>
    );
};

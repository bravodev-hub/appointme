import { EditEmployeeRolesDialog } from './edit-employee-roles-dialog';
import { removalBlockedReason } from './removal';
import { rolesBlockedReason } from './roles';
import { TeamMemberDto, TeamMemberType } from '@/api/client.schemas.ts';
import { useCancelInvitation, useDeleteEmployee, useResendInvitation } from '@/api/client.ts';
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
import { apiErrorMessage } from '@/lib/api-error';
import { isAxiosError } from 'axios';
import { EllipsisVerticalIcon } from 'lucide-react';

export const ActionsCell = ({ row }: { row: { original: TeamMemberDto } }) => {
    const modalDialog = useModalDialog();

    const canUpdateRoles = usePermission('employees:update_roles');
    const canResend = usePermission('invitations:resend');
    const canRemoveEmployee = usePermission('employees:remove');
    const canCancelInvitation = usePermission('invitations:cancel');
    const canManageOwners = usePermission('employees:manage_owners');

    const { mutateAsync: cancelInvitation } = useCancelInvitation();
    const { mutateAsync: resendInvitation } = useResendInvitation();
    const { mutateAsync: deleteEmployee } = useDeleteEmployee();

    const isInvitation = row.original.type === TeamMemberType.Invitation;
    const canRemove = isInvitation ? canCancelInvitation : canRemoveEmployee;
    const hasAnyAction = canUpdateRoles || (isInvitation && canResend) || canRemove;
    const rolesBlocked = rolesBlockedReason(row.original, canManageOwners);
    const removalBlocked = removalBlockedReason(row.original, canManageOwners);

    if (!hasAnyAction) return null;

    const handleResendInvitation = async () => {
        try {
            await resendInvitation({ id: row.original.id });
            toast.add({ type: 'success', title: `Invitation resent to ${row.original.email}.` });
        } catch (error) {
            // Server errors are toasted globally (lib/query-client.ts). A refusal, such as an expired invitation, one
            // sent less than a minute ago or a rate limit, is toasted here with the API's message.
            if (isAxiosError(error) && error.response && error.response.status < 500) {
                toast.add({ type: 'error', title: apiErrorMessage(error) ?? 'The invitation could not be resent.' });
            }
        }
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
                                disabled={rolesBlocked !== null}
                                onClick={async () => {
                                    await modalDialog.open(props => (
                                        <EditEmployeeRolesDialog {...props} employee={row.original} />
                                    ));
                                }}
                            >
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
                                onClick={async () => {
                                    await (isInvitation ? handleCancelInvitation() : handleRemoveEmployee());
                                }}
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

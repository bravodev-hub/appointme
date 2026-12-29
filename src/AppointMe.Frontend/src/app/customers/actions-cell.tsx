import { UpdateCustomerDialog } from './update-customer';
import { useDeleteCustomer } from '@/api/client';
import type { CustomerDto } from '@/api/client.schemas';
import { Can } from '@/components/auth';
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
import { EllipsisVerticalIcon } from 'lucide-react';

export const ActionsCell = ({ row }: { row: { original: CustomerDto } }) => {
    const modalDialog = useModalDialog();

    const { mutate: deleteCustomer } = useDeleteCustomer({
        mutation: {
            onSuccess: () => toast.add({ type: 'success', title: `${row.original.fullName} has been deleted.` }),
        },
    });

    const handleEdit = async () => {
        await modalDialog.open(props => <UpdateCustomerDialog {...props} customerId={row.original.id} />);
    };

    const handleDelete = async () => {
        const confirmed = await modalDialog.open<boolean>(props => (
            <ConfirmDialog
                {...props}
                title='Delete customer'
                description={`${row.original.fullName} will be permanently deleted and cannot be recovered.`}
                confirmLabel='Delete'
            />
        ));
        if (confirmed) {
            deleteCustomer({ id: row.original.id });
        }
    };

    return (
        <DropdownMenu>
            <DropdownMenuTrigger
                render={
                    <Button
                        variant='ghost'
                        className='data-popup-open:bg-muted text-muted-foreground flex size-8 cursor-pointer'
                        size='icon'
                        // A click on the row opens the profile; a click on the menu must not.
                        onClick={event => event.stopPropagation()}
                    />
                }
            >
                <EllipsisVerticalIcon />
                <span className='sr-only'>Open menu</span>
            </DropdownMenuTrigger>
            <DropdownMenuContent align='end' className='w-32' onClick={event => event.stopPropagation()}>
                <Can permission='customers:update'>
                    <DropdownMenuItem onClick={handleEdit}>Edit</DropdownMenuItem>
                </Can>
                <Can permission='customers:delete'>
                    <DropdownMenuSeparator />
                    <DropdownMenuItem variant='destructive' onClick={handleDelete}>
                        Delete
                    </DropdownMenuItem>
                </Can>
            </DropdownMenuContent>
        </DropdownMenu>
    );
};

import { Columns } from './columns';
import { InviteEmployeeDialog } from './invite-employee-dialog';
import { removalBlockedReason, removalPermission } from './removal';
import { useCancelInvitation, useDeleteEmployee, useGetTeam } from '@/api/client';
import { TeamMemberType } from '@/api/client.schemas';
import { Can, hasPermission, usePermission, useUserAccess } from '@/components/auth';
import { ErrorWidget } from '@/components/error';
import { ConfirmDialog, useModalDialog } from '@/components/modal-dialog';
import { Button } from '@/components/ui/button';
import { DataTable } from '@/components/ui/data-table';
import { dataTableFeatures } from '@/components/ui/data-table-features';
import { DataTablePagination } from '@/components/ui/data-table-pagination';
import { InputGroup, InputGroupAddon, InputGroupInput } from '@/components/ui/input-group';
import { Separator } from '@/components/ui/separator';
import { usePaginationQueryState } from '@/hooks/use-pagination-query-state';
import { runForEach } from '@/lib/run-for-each';
import { useDebouncedValue } from '@tanstack/react-pacer/debouncer';
import { keepPreviousData } from '@tanstack/react-query';
import type { RowSelectionState } from '@tanstack/react-table';
import { useTable } from '@tanstack/react-table';
import { PlusIcon, SearchIcon, Trash2Icon } from 'lucide-react';
import { parseAsString, useQueryState } from 'nuqs';
import { Fragment, useState } from 'react';

export const Team = () => {
    const modalDialog = useModalDialog();
    const { mutateAsync: cancelInvitation } = useCancelInvitation({ mutation: { meta: { showsOwnError: true } } });
    const { mutateAsync: deleteEmployee } = useDeleteEmployee({ mutation: { meta: { showsOwnError: true } } });
    const { permissions } = useUserAccess();
    const canManageOwners = usePermission('employees:manage_owners');
    const [rowSelection, setRowSelection] = useState<RowSelectionState>({});
    const [pagination, setPagination] = usePaginationQueryState();
    const [search, setSearch] = useQueryState('search', parseAsString.withDefault(''));
    const [debouncedSearch] = useDebouncedValue(search, {
        wait: 400,
        onExecute: () => setRowSelection({}),
    });

    const {
        data: team,
        isLoading,
        isFetching,
        isError,
        refetch,
    } = useGetTeam(
        {
            page: pagination.pageIndex + 1,
            limit: pagination.pageSize,
            search: debouncedSearch,
        },
        {
            query: { placeholderData: keepPreviousData },
        },
    );

    const table = useTable({
        features: dataTableFeatures,
        data: team?.members.items ?? [],
        columns: Columns,
        state: {
            rowSelection,
            pagination,
        },
        getRowId: row => row.id,
        enableRowSelection: row =>
            hasPermission(permissions, removalPermission(row.original)) &&
            removalBlockedReason(row.original, canManageOwners) === null,
        onRowSelectionChange: setRowSelection,
        onPaginationChange: setPagination,
        manualPagination: true,
        rowCount: team?.members.totalCount,
    });

    const handleBulkRemove = async () => {
        const selectedRows = table.getSelectedRowModel().rows;
        const confirmed = await modalDialog.open<boolean>(props => (
            <ConfirmDialog
                {...props}
                title='Remove member(s) from company'
                description='The following member(s) will no longer be able to access this company.'
                confirmLabel='Remove'
            >
                <ul className='flex flex-col gap-2 text-sm'>
                    {selectedRows.map((row, index) => (
                        <Fragment key={row.id}>
                            <li>{row.original.fullName ?? row.original.email}</li>
                            {index < selectedRows.length - 1 && <Separator />}
                        </Fragment>
                    ))}
                </ul>
            </ConfirmDialog>
        ));

        if (!confirmed) {
            return;
        }

        const selection = `${selectedRows.length} ${selectedRows.length === 1 ? 'member' : 'members'}`;
        const failedRows = await runForEach(
            selectedRows,
            row =>
                row.original.type === TeamMemberType.Invitation
                    ? cancelInvitation({ id: row.original.id })
                    : deleteEmployee({ id: row.original.id }),
            {
                nameOf: row => row.original.fullName ?? row.original.email,
                success: `${selection} removed successfully.`,
                failure: failedCount => `Failed to remove ${failedCount} of ${selection}`,
            },
        );
        setRowSelection(Object.fromEntries(failedRows.map(row => [row.id, true])));
    };

    return (
        <div className='flex w-full flex-col gap-4'>
            <div className='flex items-center gap-3'>
                <InputGroup className='max-w-sm'>
                    <InputGroupAddon>
                        <SearchIcon />
                    </InputGroupAddon>
                    <InputGroupInput
                        id='team-search'
                        name='team-search'
                        type='search'
                        aria-label='Search team members'
                        placeholder='Search by name, email...'
                        value={search}
                        onChange={event => {
                            void setSearch(event.target.value);
                            void setPagination({ pageIndex: 0 });
                        }}
                    />
                </InputGroup>
                <div className='ml-auto'>
                    {table.getSelectedRowModel().rows.length > 0 ? (
                        <Button variant='destructive' size='sm' onClick={handleBulkRemove} aria-label='Remove'>
                            <Trash2Icon />
                            <span className='hidden sm:inline'>Remove</span>
                        </Button>
                    ) : (
                        <Can permission='employees:invite'>
                            <Button
                                size='sm'
                                onClick={() => modalDialog.open(InviteEmployeeDialog)}
                                aria-label='Add employee'
                            >
                                <PlusIcon />
                                <span className='hidden sm:inline'>Add employee</span>
                            </Button>
                        </Can>
                    )}
                </div>
            </div>
            {isError && !isFetching ? (
                <ErrorWidget title='Failed to load the team' onRetry={() => refetch()} />
            ) : (
                <>
                    <DataTable table={table} isLoading={isLoading} isFetching={isFetching} />
                    <DataTablePagination table={table} />
                </>
            )}
        </div>
    );
};

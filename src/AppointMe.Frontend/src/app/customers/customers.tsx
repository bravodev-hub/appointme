import { Columns } from './columns';
import { useDeleteCustomer, useGetCustomers } from '@/api/client';
import { Can } from '@/components/auth';
import { ErrorWidget } from '@/components/error';
import { ConfirmDialog, useModalDialog } from '@/components/modal-dialog';
import { Button } from '@/components/ui/button';
import { DataTable } from '@/components/ui/data-table';
import { dataTableFeatures } from '@/components/ui/data-table-features';
import { DataTablePagination } from '@/components/ui/data-table-pagination';
import { DataTableViewOptions } from '@/components/ui/data-table-view-options';
import { InputGroup, InputGroupAddon, InputGroupInput } from '@/components/ui/input-group';
import { usePaginationQueryState } from '@/hooks/use-pagination-query-state';
import { runForEach } from '@/lib/run-for-each';
import { useDebouncedValue } from '@tanstack/react-pacer/debouncer';
import { keepPreviousData } from '@tanstack/react-query';
import type { ColumnVisibilityState, RowSelectionState } from '@tanstack/react-table';
import { useTable } from '@tanstack/react-table';
import { PlusIcon, SearchIcon, Trash2Icon } from 'lucide-react';
import { parseAsString, useQueryState } from 'nuqs';
import { useState } from 'react';
import { Link, useNavigate } from 'react-router';

export const Customers = () => {
    const navigate = useNavigate();
    const modalDialog = useModalDialog();
    const [rowSelection, setRowSelection] = useState<RowSelectionState>({});
    const [columnVisibility, setColumnVisibility] = useState<ColumnVisibilityState>({});
    const [pagination, setPagination] = usePaginationQueryState();

    const { mutateAsync: deleteCustomer } = useDeleteCustomer({ mutation: { meta: { showsOwnError: true } } });

    const handleBulkDelete = async () => {
        const selectedRows = table.getSelectedRowModel().rows;
        const selection = `${selectedRows.length} ${selectedRows.length === 1 ? 'customer' : 'customers'}`;
        const confirmed = await modalDialog.open<boolean>(props => (
            <ConfirmDialog
                {...props}
                title='Delete customers'
                description={`${selection} will be permanently deleted and cannot be recovered.`}
                confirmLabel='Delete'
            />
        ));
        if (!confirmed) {
            return;
        }

        const failedRows = await runForEach(selectedRows, row => deleteCustomer({ id: row.original.id }), {
            nameOf: row => row.original.fullName,
            success: `${selection} deleted.`,
            failure: failedCount => `Failed to delete ${failedCount} of ${selection}`,
        });
        setRowSelection(Object.fromEntries(failedRows.map(row => [row.id, true])));
    };
    const [search, setSearch] = useQueryState('search', parseAsString.withDefault(''));
    const [debouncedSearch] = useDebouncedValue(search, {
        wait: 400,
        onExecute: () => setRowSelection({}),
    });

    const {
        data: response,
        isLoading,
        isFetching,
        isError,
        refetch,
    } = useGetCustomers(
        {
            search: debouncedSearch,
            page: pagination.pageIndex + 1,
            limit: pagination.pageSize,
        },
        { query: { placeholderData: keepPreviousData } },
    );

    const table = useTable({
        features: dataTableFeatures,
        data: response?.customers.items ?? [],
        columns: Columns,
        state: {
            columnVisibility,
            rowSelection,
            pagination,
        },
        getRowId: row => row.id,
        enableRowSelection: true,
        onRowSelectionChange: setRowSelection,
        onColumnVisibilityChange: setColumnVisibility,
        onPaginationChange: setPagination,
        manualPagination: true,
        rowCount: response?.customers.totalCount,
    });

    return (
        <div className='flex w-full flex-col gap-4'>
            <div className='flex items-center gap-2'>
                <InputGroup className='max-w-sm'>
                    <InputGroupAddon>
                        <SearchIcon />
                    </InputGroupAddon>
                    <InputGroupInput
                        id='customer-search'
                        name='customer-search'
                        type='search'
                        aria-label='Search customers'
                        placeholder='Search by name, email...'
                        value={search}
                        onChange={event => {
                            void setSearch(event.target.value);
                            void setPagination({ pageIndex: 0 });
                        }}
                    />
                </InputGroup>
                <div className='ms-auto flex items-center gap-2'>
                    <DataTableViewOptions table={table} />
                    {table.getSelectedRowModel().rows.length > 0 ? (
                        <Can permission='customers:delete'>
                            <Button variant='destructive' size='sm' onClick={handleBulkDelete} aria-label='Delete'>
                                <Trash2Icon />
                                <span className='hidden sm:inline'>Delete</span>
                            </Button>
                        </Can>
                    ) : (
                        <Can permission='customers:create'>
                            <Button
                                size='sm'
                                render={<Link to='/customers/new' aria-label='Add customer' />}
                                nativeButton={false}
                            >
                                <PlusIcon />
                                <span className='hidden sm:inline'>Add customer</span>
                            </Button>
                        </Can>
                    )}
                </div>
            </div>
            {isError && !isFetching ? (
                <ErrorWidget title='Failed to load customers' onRetry={() => refetch()} />
            ) : (
                <>
                    <DataTable
                        table={table}
                        isLoading={isLoading}
                        isFetching={isFetching}
                        onRowClick={row => navigate(`/customers/${row.original.id}`)}
                    />
                    <DataTablePagination table={table} />
                </>
            )}
        </div>
    );
};

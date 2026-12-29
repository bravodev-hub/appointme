import type { DataTableFeatures } from './data-table-features';
import { Skeleton } from '@/components/ui/skeleton';
import { TableCell, TableRow } from '@/components/ui/table';
import type { Column, RowData } from '@tanstack/react-table';

interface DataTableLoadingProps<TData extends RowData> {
    columns: Column<DataTableFeatures, TData, unknown>[];
    rows?: number;
}

export const DataTableLoading = <TData extends RowData>({ columns, rows = 5 }: DataTableLoadingProps<TData>) => {
    return (
        <>
            {Array.from({ length: rows }).map((_, index) => (
                <TableRow key={`skeleton-${index}`}>
                    {columns.map(column => (
                        <TableCell key={column.id}>
                            <Skeleton className='h-4 w-3/4' />
                        </TableCell>
                    ))}
                </TableRow>
            ))}
        </>
    );
};

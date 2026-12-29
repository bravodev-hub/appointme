import { Button } from '@/components/ui/button';
import type { DataTableFeatures } from '@/components/ui/data-table-features';
import {
    DropdownMenu,
    DropdownMenuCheckboxItem,
    DropdownMenuContent,
    DropdownMenuGroup,
    DropdownMenuLabel,
    DropdownMenuSeparator,
    DropdownMenuTrigger,
} from '@/components/ui/dropdown-menu';
import type { RowData, Table } from '@tanstack/react-table';
import { Settings2 } from 'lucide-react';

export function DataTableViewOptions<TData extends RowData>({ table }: { table: Table<DataTableFeatures, TData> }) {
    return (
        <DropdownMenu>
            <DropdownMenuTrigger render={<Button variant='outline' size='sm' className='ml-auto hidden h-8 lg:flex' />}>
                <Settings2 />
                View
            </DropdownMenuTrigger>
            <DropdownMenuContent align='end' className='w-[150px]'>
                <DropdownMenuGroup>
                    <DropdownMenuLabel>Toggle columns</DropdownMenuLabel>
                    <DropdownMenuSeparator />
                    {table
                        .getAllColumns()
                        .filter(column => typeof column.accessorFn !== 'undefined' && column.getCanHide())
                        .map(column => (
                            <DropdownMenuCheckboxItem
                                key={column.id}
                                className='capitalize'
                                checked={column.getIsVisible()}
                                onCheckedChange={value => column.toggleVisibility(value)}
                            >
                                {column.id}
                            </DropdownMenuCheckboxItem>
                        ))}
                </DropdownMenuGroup>
            </DropdownMenuContent>
        </DropdownMenu>
    );
}

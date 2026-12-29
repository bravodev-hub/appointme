import { ActionsCell } from './actions-cell';
import type { CustomerDto } from '@/api/client.schemas';
import { FormattedDate } from '@/components/format';
import { Avatar, AvatarFallback } from '@/components/ui/avatar';
import { Checkbox } from '@/components/ui/checkbox';
import type { DataTableFeatures } from '@/components/ui/data-table-features';
import type { ColumnDef } from '@tanstack/react-table';

export const Columns: ColumnDef<DataTableFeatures, CustomerDto>[] = [
    {
        id: 'select',
        header: ({ table }) => (
            <Checkbox
                checked={table.getIsAllPageRowsSelected()}
                indeterminate={!table.getIsAllPageRowsSelected() && table.getIsSomePageRowsSelected()}
                onCheckedChange={value => table.toggleAllPageRowsSelected(!!value)}
                aria-label='Select all'
            />
        ),
        cell: ({ row }) => (
            <Checkbox
                checked={row.getIsSelected()}
                disabled={!row.getCanSelect()}
                onCheckedChange={value => row.toggleSelected(!!value)}
                aria-label='Select row'
                onClick={e => e.stopPropagation()}
            />
        ),
        enableHiding: false,
        meta: {
            className: 'w-0',
        },
    },
    {
        accessorKey: 'fullName',
        header: 'Name',
        cell: ({ row }) => (
            <div className='flex items-center gap-2'>
                <Avatar>
                    <AvatarFallback>{row.original.initials}</AvatarFallback>
                </Avatar>
                <div className='flex flex-col'>
                    <span>{row.getValue('fullName')}</span>
                    {row.original.email && (
                        <span className='text-muted-foreground text-xs break-all lowercase md:hidden'>
                            {row.original.email}
                        </span>
                    )}
                </div>
            </div>
        ),
        enableHiding: false,
        meta: {
            className: 'whitespace-normal md:whitespace-nowrap',
        },
    },
    {
        accessorKey: 'dateOfBirth',
        header: 'Date of Birth',
        cell: ({ row }) =>
            row.original.dateOfBirth ? (
                <FormattedDate date={row.getValue('dateOfBirth')} format='dayMonthShortYear' />
            ) : null,
        meta: {
            className: 'hidden lg:table-cell',
        },
    },
    {
        accessorKey: 'email',
        header: 'Email',
        cell: ({ row }) => <div className='lowercase'>{row.getValue('email')}</div>,
        meta: {
            className: 'hidden md:table-cell',
        },
    },
    {
        id: 'actions',
        enableHiding: false,
        meta: {
            className: 'w-0',
        },
        cell: ({ row }) => <ActionsCell row={row} />,
    },
];

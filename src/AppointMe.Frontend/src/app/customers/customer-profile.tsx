import { UpdateCustomerDialog } from './update-customer';
import { useGetCustomerById } from '@/api/client';
import { Can } from '@/components/auth';
import { FormattedDate } from '@/components/format';
import { useModalDialog } from '@/components/modal-dialog';
import { Avatar, AvatarFallback } from '@/components/ui/avatar';
import { Button } from '@/components/ui/button';
import { Skeleton } from '@/components/ui/skeleton';
import type { ReactNode } from 'react';
import { useParams } from 'react-router';

const Field = ({ label, value }: { label: string; value: ReactNode }) => (
    <div>
        <dt className='text-muted-foreground text-sm'>{label}</dt>
        <dd className='mt-0.5 text-sm'>{value ?? <span className='text-muted-foreground'>—</span>}</dd>
    </div>
);

export const CustomerProfile = () => {
    const { id } = useParams<{ id: string }>();
    const modalDialog = useModalDialog();
    const { data: customer } = useGetCustomerById(id!, {
        query: {
            enabled: !!id,
            throwOnError: true,
        },
    });

    if (!customer) {
        return (
            <div className='mx-auto flex w-full max-w-2xl flex-col gap-6'>
                <div className='flex items-center gap-4'>
                    <Skeleton className='size-16 rounded-full' />
                    <Skeleton className='h-7 w-48' />
                </div>
                <div className='grid grid-cols-2 gap-6'>
                    {Array.from({ length: 4 }).map((_, index) => (
                        <div key={index} className='flex flex-col gap-1'>
                            <Skeleton className='h-4 w-20' />
                            <Skeleton className='h-4 w-32' />
                        </div>
                    ))}
                </div>
            </div>
        );
    }

    return (
        <div className='mx-auto flex w-full max-w-2xl flex-col gap-6'>
            <div className='flex items-center gap-4'>
                <Avatar className='size-16 text-lg'>
                    <AvatarFallback>{customer.initials}</AvatarFallback>
                </Avatar>
                <h1 className='text-2xl font-semibold tracking-tight'>{customer.fullName}</h1>
                <Can permission='customers:update'>
                    <Button
                        variant='outline'
                        size='sm'
                        onClick={() =>
                            modalDialog.open(props => <UpdateCustomerDialog {...props} customerId={customer.id} />)
                        }
                    >
                        Edit
                    </Button>
                </Can>
            </div>

            <dl className='grid grid-cols-2 gap-6'>
                <Field label='Email' value={customer.email} />
                <Field
                    label='Date of birth'
                    value={
                        customer.dateOfBirth ? (
                            <FormattedDate date={customer.dateOfBirth} format='dayMonthShortYear' />
                        ) : null
                    }
                />
                <Field label='Gender' value={customer.gender} />
                <Field
                    label='Customer since'
                    value={<FormattedDate date={customer.registrationDate} format='dayMonthShortYear' />}
                />
            </dl>
        </div>
    );
};

import { useGetCustomers, useGetServiceProviders, useScheduleAppointment } from '@/api/client';
import type { CustomerDto } from '@/api/client.schemas';
import { FieldLoadError } from '@/components/error';
import { RequiredMark, SubmitButton } from '@/components/form';
import { parseInputDateTime, toDateInputValue, toTimeInputValue, useTimeZone } from '@/components/format';
import type { ModalProps } from '@/components/modal-dialog';
import { Avatar, AvatarFallback } from '@/components/ui/avatar';
import { Button } from '@/components/ui/button';
import {
    Combobox,
    ComboboxContent,
    ComboboxEmpty,
    ComboboxInput,
    ComboboxItem,
    ComboboxList,
} from '@/components/ui/combobox';
import {
    Dialog,
    DialogContent,
    DialogDescription,
    DialogFooter,
    DialogHeader,
    DialogTitle,
} from '@/components/ui/dialog';
import { Field, FieldError, FieldGroup, FieldLabel } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Textarea } from '@/components/ui/textarea';
import { toast } from '@/components/ui/toast';
import { showFormError } from '@/lib/form-error';
import { zodResolver } from '@hookform/resolvers/zod';
import { useDebouncedValue } from '@tanstack/react-pacer/debouncer';
import { useState } from 'react';
import { Controller, useForm } from 'react-hook-form';
import * as z from 'zod';

const NOTES_MAX_LENGTH = 4000;

const formSchema = z.object({
    attendeeId: z.string().min(1, 'Customer is required'),
    date: z.string().min(1, 'Date is required'),
    startTime: z.string().min(1, 'Start time is required'),
    endTime: z.string().min(1, 'End time is required'),
    providerId: z.string().min(1, 'Staff member is required'),
    notes: z
        .string()
        .max(NOTES_MAX_LENGTH, `Notes must be ${NOTES_MAX_LENGTH} characters at max.`)
        .optional()
        .nullable(),
});

type FormValues = z.infer<typeof formSchema>;

interface ScheduleAppointmentDialogProps extends ModalProps<boolean> {
    initialSlot?: { start: Date; end: Date };
}

export const ScheduleAppointmentDialog = ({ resolve, visible, initialSlot }: ScheduleAppointmentDialogProps) => {
    const timeZone = useTimeZone();
    const [customerSearch, setCustomerSearch] = useState('');
    const [debouncedSearch] = useDebouncedValue(customerSearch, { wait: 300 });
    const [selectedCustomer, setSelectedCustomer] = useState<CustomerDto | null>(null);

    const {
        data: providersResponse,
        isLoadingError: providersFailed,
        refetch: refetchProviders,
    } = useGetServiceProviders();
    const providers = providersResponse?.serviceProviders ?? [];
    const {
        data: customersResponse,
        isLoadingError: customersFailed,
        refetch: refetchCustomers,
    } = useGetCustomers({
        search: debouncedSearch || undefined,
        page: 1,
        limit: 20,
    });
    const customers = customersResponse?.customers.items ?? [];

    const { control, formState, handleSubmit, setError } = useForm<FormValues>({
        resolver: zodResolver(formSchema),
        defaultValues: {
            providerId: '',
            attendeeId: '',
            date: toDateInputValue(initialSlot?.start, timeZone),
            startTime: toTimeInputValue(initialSlot?.start, timeZone),
            endTime: toTimeInputValue(initialSlot?.end, timeZone),
            notes: '',
        },
    });

    const { mutate: scheduleAppointment, isPending } = useScheduleAppointment({
        mutation: {
            meta: { showsOwnError: true },
            onSuccess: () => toast.add({ type: 'success', title: 'Appointment scheduled.' }),
            onError: error => showFormError(error, setError),
        },
    });

    const onSubmit = (data: FormValues) => {
        const start = parseInputDateTime(data.date, data.startTime, timeZone);
        const end = parseInputDateTime(data.date, data.endTime, timeZone);

        scheduleAppointment(
            {
                data: {
                    providerId: data.providerId,
                    attendeeId: data.attendeeId,
                    start,
                    end,
                    notes: data.notes || null,
                },
            },
            { onSuccess: () => resolve(true) },
        );
    };

    return (
        <Dialog open={visible} onOpenChange={open => !open && resolve(false)}>
            <DialogContent>
                <DialogHeader>
                    <DialogTitle>Schedule appointment</DialogTitle>
                    <DialogDescription>Pick a customer, staff member, and time slot.</DialogDescription>
                </DialogHeader>
                <form id='schedule-appointment-form' onSubmit={handleSubmit(onSubmit)}>
                    <FieldGroup>
                        <Controller
                            name='attendeeId'
                            control={control}
                            render={({ field, fieldState }) => (
                                <Field data-invalid={fieldState.invalid}>
                                    <FieldLabel htmlFor='attendeeId'>
                                        Customer <RequiredMark />
                                    </FieldLabel>
                                    <Combobox
                                        items={customers}
                                        // The API does the searching; the list shows what it returns.
                                        filter={null}
                                        value={selectedCustomer}
                                        onValueChange={(customer: CustomerDto | null) => {
                                            setSelectedCustomer(customer);
                                            field.onChange(customer?.id ?? '');
                                        }}
                                        onInputValueChange={setCustomerSearch}
                                        itemToStringLabel={(customer: CustomerDto) => customer.fullName ?? ''}
                                        isItemEqualToValue={(customer: CustomerDto, selected: CustomerDto) =>
                                            customer.id === selected.id
                                        }
                                    >
                                        <ComboboxInput
                                            id='attendeeId'
                                            placeholder='Search by name or email…'
                                            aria-invalid={fieldState.invalid}
                                            className='w-full'
                                        />
                                        <ComboboxContent>
                                            <ComboboxEmpty>
                                                {customersFailed ? 'Failed to load customers.' : 'No customers found.'}
                                            </ComboboxEmpty>
                                            <ComboboxList>
                                                {(customer: CustomerDto) => (
                                                    <ComboboxItem key={customer.id} value={customer}>
                                                        <Avatar className='size-7'>
                                                            <AvatarFallback className='text-xs'>
                                                                {customer.initials}
                                                            </AvatarFallback>
                                                        </Avatar>
                                                        <div className='flex flex-col'>
                                                            <span>{customer.fullName}</span>
                                                            {customer.email && (
                                                                <span className='text-muted-foreground text-xs'>
                                                                    {customer.email}
                                                                </span>
                                                            )}
                                                        </div>
                                                    </ComboboxItem>
                                                )}
                                            </ComboboxList>
                                        </ComboboxContent>
                                    </Combobox>
                                    {customersFailed && (
                                        <FieldLoadError
                                            message='Failed to load customers.'
                                            onRetry={() => refetchCustomers()}
                                        />
                                    )}
                                    {fieldState.invalid && <FieldError errors={[fieldState.error]} />}
                                </Field>
                            )}
                        />

                        <Controller
                            name='date'
                            control={control}
                            render={({ field, fieldState }) => (
                                <Field data-invalid={fieldState.invalid}>
                                    <FieldLabel htmlFor='date'>
                                        Date <RequiredMark />
                                    </FieldLabel>
                                    <Input
                                        id='date'
                                        aria-label='Date'
                                        {...field}
                                        type='date'
                                        aria-invalid={fieldState.invalid}
                                    />
                                    {fieldState.invalid && <FieldError errors={[fieldState.error]} />}
                                </Field>
                            )}
                        />

                        <div className='grid grid-cols-2 gap-4'>
                            <Controller
                                name='startTime'
                                control={control}
                                render={({ field, fieldState }) => (
                                    <Field data-invalid={fieldState.invalid}>
                                        <FieldLabel htmlFor='startTime'>
                                            Start <RequiredMark />
                                        </FieldLabel>
                                        <Input
                                            id='startTime'
                                            aria-label='Start time'
                                            {...field}
                                            type='time'
                                            aria-invalid={fieldState.invalid}
                                        />
                                        {fieldState.invalid && <FieldError errors={[fieldState.error]} />}
                                    </Field>
                                )}
                            />
                            <Controller
                                name='endTime'
                                control={control}
                                render={({ field, fieldState }) => (
                                    <Field data-invalid={fieldState.invalid}>
                                        <FieldLabel htmlFor='endTime'>
                                            End <RequiredMark />
                                        </FieldLabel>
                                        <Input
                                            id='endTime'
                                            aria-label='End time'
                                            {...field}
                                            type='time'
                                            aria-invalid={fieldState.invalid}
                                        />
                                        {fieldState.invalid && <FieldError errors={[fieldState.error]} />}
                                    </Field>
                                )}
                            />
                        </div>

                        <Controller
                            name='providerId'
                            control={control}
                            render={({ field, fieldState }) => (
                                <Field data-invalid={fieldState.invalid}>
                                    <FieldLabel htmlFor='providerId'>
                                        Staff member <RequiredMark />
                                    </FieldLabel>
                                    <Select
                                        name='providerId'
                                        items={providers.map(provider => ({
                                            value: provider.id,
                                            label: provider.fullName,
                                        }))}
                                        value={field.value}
                                        onValueChange={field.onChange}
                                    >
                                        <SelectTrigger
                                            id='providerId'
                                            aria-label='Staff member'
                                            className='w-full'
                                            aria-invalid={fieldState.invalid}
                                        >
                                            <SelectValue placeholder='Select a staff member' />
                                        </SelectTrigger>
                                        <SelectContent alignItemWithTrigger={false}>
                                            {providers.map(provider => (
                                                <SelectItem key={provider.id} value={provider.id}>
                                                    {provider.fullName}
                                                </SelectItem>
                                            ))}
                                        </SelectContent>
                                    </Select>
                                    {providersFailed && (
                                        <FieldLoadError
                                            message='Failed to load staff members.'
                                            onRetry={() => refetchProviders()}
                                        />
                                    )}
                                    {fieldState.invalid && <FieldError errors={[fieldState.error]} />}
                                </Field>
                            )}
                        />

                        <Controller
                            name='notes'
                            control={control}
                            render={({ field, fieldState }) => (
                                <Field data-invalid={fieldState.invalid}>
                                    <FieldLabel htmlFor='notes'>Notes</FieldLabel>
                                    <Textarea
                                        id='notes'
                                        aria-label='Notes'
                                        {...field}
                                        value={field.value ?? ''}
                                        maxLength={NOTES_MAX_LENGTH}
                                        placeholder='Optional notes…'
                                        aria-invalid={fieldState.invalid}
                                    />
                                    {fieldState.invalid && <FieldError errors={[fieldState.error]} />}
                                </Field>
                            )}
                        />
                        {formState.errors.root && <FieldError errors={[formState.errors.root]} />}
                    </FieldGroup>
                </form>
                <DialogFooter>
                    <Button type='button' variant='outline' onClick={() => resolve(false)}>
                        Cancel
                    </Button>
                    <SubmitButton
                        form='schedule-appointment-form'
                        isSubmitting={isPending}
                        submittingLabel='Scheduling…'
                    >
                        Schedule
                    </SubmitButton>
                </DialogFooter>
            </DialogContent>
        </Dialog>
    );
};

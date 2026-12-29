import { useGetServiceProviders, useRescheduleAppointment } from '@/api/client';
import type { AppointmentDto } from '@/api/client.schemas';
import { FieldLoadError } from '@/components/error';
import { RequiredMark, SubmitButton } from '@/components/form';
import { parseInputDateTime, toDateInputValue, toTimeInputValue, useTimeZone } from '@/components/format';
import type { ModalProps } from '@/components/modal-dialog';
import { Button } from '@/components/ui/button';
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
import { toast } from '@/components/ui/toast';
import { showFormError } from '@/lib/form-error';
import { zodResolver } from '@hookform/resolvers/zod';
import { Controller, useForm } from 'react-hook-form';
import * as z from 'zod';

const formSchema = z.object({
    providerId: z.string().min(1, 'Staff member is required'),
    date: z.string().min(1, 'Date is required'),
    startTime: z.string().min(1, 'Start time is required'),
    endTime: z.string().min(1, 'End time is required'),
});

type FormValues = z.infer<typeof formSchema>;

interface RescheduleAppointmentDialogProps extends ModalProps<boolean> {
    appointment: AppointmentDto;
}

export const RescheduleAppointmentDialog = ({ resolve, visible, appointment }: RescheduleAppointmentDialogProps) => {
    const timeZone = useTimeZone();
    const { data: providersResponse, isLoadingError, refetch } = useGetServiceProviders();
    const providers = providersResponse?.serviceProviders ?? [];

    const { control, formState, handleSubmit, setError } = useForm<FormValues>({
        resolver: zodResolver(formSchema),
        defaultValues: {
            providerId: appointment.providerId,
            date: toDateInputValue(appointment.start, timeZone),
            startTime: toTimeInputValue(appointment.start, timeZone),
            endTime: toTimeInputValue(appointment.end, timeZone),
        },
    });

    const { mutate: rescheduleAppointment, isPending } = useRescheduleAppointment({
        mutation: {
            meta: { showsOwnError: true },
            onSuccess: () => toast.add({ type: 'success', title: 'Appointment rescheduled.' }),
            onError: error => showFormError(error, setError),
        },
    });

    const onSubmit = (data: FormValues) => {
        const start = parseInputDateTime(data.date, data.startTime, timeZone);
        const end = parseInputDateTime(data.date, data.endTime, timeZone);

        rescheduleAppointment(
            {
                id: appointment.id,
                data: { providerId: data.providerId, start, end },
            },
            { onSuccess: () => resolve(true) },
        );
    };

    return (
        <Dialog open={visible} onOpenChange={open => !open && resolve(false)}>
            <DialogContent>
                <DialogHeader>
                    <DialogTitle>Reschedule appointment</DialogTitle>
                    <DialogDescription>Reschedule appointment for {appointment.attendeeName}.</DialogDescription>
                </DialogHeader>
                <form id='reschedule-appointment-form' onSubmit={handleSubmit(onSubmit)}>
                    <FieldGroup>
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
                                    {isLoadingError && (
                                        <FieldLoadError
                                            message='Failed to load staff members.'
                                            onRetry={() => refetch()}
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
                        {formState.errors.root && <FieldError errors={[formState.errors.root]} />}
                    </FieldGroup>
                </form>
                <DialogFooter>
                    <Button type='button' variant='outline' onClick={() => resolve(false)}>
                        Cancel
                    </Button>
                    <SubmitButton
                        form='reschedule-appointment-form'
                        isSubmitting={isPending}
                        submittingLabel='Rescheduling…'
                    >
                        Reschedule
                    </SubmitButton>
                </DialogFooter>
            </DialogContent>
        </Dialog>
    );
};

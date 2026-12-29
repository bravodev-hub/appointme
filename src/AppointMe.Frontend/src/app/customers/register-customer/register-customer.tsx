import { useRegisterCustomer } from '@/api/client';
import { Gender } from '@/api/client.schemas';
import { EmailInput, RequiredMark, SubmitButton } from '@/components/form';
import { Button } from '@/components/ui/button';
import { Field, FieldError, FieldGroup, FieldLabel } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { toast } from '@/components/ui/toast';
import { showFormError } from '@/lib/form-error';
import { zodResolver } from '@hookform/resolvers/zod';
import { Controller, useForm } from 'react-hook-form';
import { Link, useNavigate } from 'react-router';
import * as z from 'zod';

const formSchema = z.object({
    firstName: z.string().min(1, 'First name is required').max(100, 'First name has to be 100 characters at max'),
    lastName: z.string().max(100, 'Last name has to be 100 characters at max').optional(),
    email: z.email('Invalid email address').max(200, 'Email has to be 200 characters at max').or(z.literal('')),
    dateOfBirth: z.string().optional(),
    gender: z.enum([Gender.Male, Gender.Female, Gender.Other]).optional(),
});

type FormValues = z.infer<typeof formSchema>;

export const RegisterCustomer = () => {
    const navigate = useNavigate();
    const { control, formState, handleSubmit, setError } = useForm<FormValues>({
        resolver: zodResolver(formSchema),
        defaultValues: {
            firstName: '',
            lastName: '',
            email: '',
            dateOfBirth: '',
            gender: undefined,
        },
    });

    const { mutate: registerCustomer, isPending } = useRegisterCustomer({
        mutation: {
            meta: { showsOwnError: true },
            onSuccess: () => toast.add({ type: 'success', title: 'Customer created.' }),
            onError: error => showFormError(error, setError),
        },
    });

    const onSubmit = (data: FormValues) => {
        registerCustomer(
            {
                data: {
                    firstName: data.firstName,
                    lastName: data.lastName || null,
                    email: data.email || null,
                    dateOfBirth: data.dateOfBirth || null,
                    gender: data.gender ?? null,
                },
            },
            { onSuccess: () => navigate('/customers') },
        );
    };

    return (
        <div className='mx-auto w-full max-w-lg'>
            <div className='mb-6'>
                <h1 className='text-2xl font-semibold tracking-tight'>New customer</h1>
                <p className='text-muted-foreground mt-1 text-sm'>Add a new customer to your records.</p>
            </div>

            <form onSubmit={handleSubmit(onSubmit)}>
                <FieldGroup>
                    <div className='grid grid-cols-2 gap-4'>
                        <Controller
                            name='firstName'
                            control={control}
                            render={({ field, fieldState }) => (
                                <Field data-invalid={fieldState.invalid}>
                                    <FieldLabel htmlFor='firstName'>
                                        First name <RequiredMark />
                                    </FieldLabel>
                                    <Input
                                        {...field}
                                        id='firstName'
                                        placeholder='Jane'
                                        autoComplete='given-name'
                                        aria-invalid={fieldState.invalid}
                                    />
                                    {fieldState.invalid && <FieldError errors={[fieldState.error]} />}
                                </Field>
                            )}
                        />
                        <Controller
                            name='lastName'
                            control={control}
                            render={({ field, fieldState }) => (
                                <Field data-invalid={fieldState.invalid}>
                                    <FieldLabel htmlFor='lastName'>Last name</FieldLabel>
                                    <Input
                                        {...field}
                                        id='lastName'
                                        placeholder='Doe'
                                        autoComplete='family-name'
                                        aria-invalid={fieldState.invalid}
                                    />
                                    {fieldState.invalid && <FieldError errors={[fieldState.error]} />}
                                </Field>
                            )}
                        />
                    </div>

                    <Controller
                        name='email'
                        control={control}
                        render={({ field, fieldState }) => (
                            <Field data-invalid={fieldState.invalid}>
                                <FieldLabel htmlFor='email'>Email</FieldLabel>
                                <EmailInput
                                    {...field}
                                    id='email'
                                    placeholder='jane@example.com'
                                    aria-invalid={fieldState.invalid}
                                />
                                {fieldState.invalid && <FieldError errors={[fieldState.error]} />}
                            </Field>
                        )}
                    />

                    <div className='grid grid-cols-2 gap-4'>
                        <Controller
                            name='dateOfBirth'
                            control={control}
                            render={({ field, fieldState }) => (
                                <Field data-invalid={fieldState.invalid}>
                                    <FieldLabel htmlFor='dateOfBirth'>Date of birth</FieldLabel>
                                    <Input {...field} id='dateOfBirth' type='date' aria-invalid={fieldState.invalid} />
                                    {fieldState.invalid && <FieldError errors={[fieldState.error]} />}
                                </Field>
                            )}
                        />

                        <Controller
                            name='gender'
                            control={control}
                            render={({ field, fieldState }) => (
                                <Field data-invalid={fieldState.invalid}>
                                    <FieldLabel htmlFor='gender'>Gender</FieldLabel>
                                    <Select name='gender' value={field.value ?? null} onValueChange={field.onChange}>
                                        <SelectTrigger id='gender' className='w-full' aria-invalid={fieldState.invalid}>
                                            <SelectValue placeholder='Select gender' />
                                        </SelectTrigger>
                                        <SelectContent alignItemWithTrigger={false}>
                                            <SelectItem value='Male'>Male</SelectItem>
                                            <SelectItem value='Female'>Female</SelectItem>
                                            <SelectItem value='Other'>Other</SelectItem>
                                        </SelectContent>
                                    </Select>
                                    {fieldState.invalid && <FieldError errors={[fieldState.error]} />}
                                </Field>
                            )}
                        />
                    </div>

                    {formState.errors.root && <FieldError errors={[formState.errors.root]} />}
                    <div className='flex justify-end gap-3 pt-2'>
                        <Button
                            type='button'
                            size='sm'
                            variant='outline'
                            render={<Link to='/customers' />}
                            nativeButton={false}
                        >
                            Cancel
                        </Button>
                        <SubmitButton size='sm' isSubmitting={isPending} submittingLabel='Creating…'>
                            Create customer
                        </SubmitButton>
                    </div>
                </FieldGroup>
            </form>
        </div>
    );
};

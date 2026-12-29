import { RoleCheckboxGroup } from '../role-checkbox-group';
import { roleSchema } from '../roles';
import { useInviteEmployee } from '@/api/client';
import { Role } from '@/api/client.schemas';
import { usePermission } from '@/components/auth';
import { EmailInput, RequiredMark, SubmitButton } from '@/components/form';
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
import { Field, FieldError, FieldGroup, FieldLabel, FieldLegend, FieldSet } from '@/components/ui/field';
import { toast } from '@/components/ui/toast';
import { showFormError } from '@/lib/form-error';
import { zodResolver } from '@hookform/resolvers/zod';
import { Controller, useForm } from 'react-hook-form';
import * as z from 'zod';

const formSchema = z.object({
    email: z.email('Invalid email address').max(200, {
        error: check => `Email has to be ${check.maximum} characters at max`,
    }),
    roles: z.array(roleSchema).nonempty('At least one role is required'),
});

type FormValues = z.infer<typeof formSchema>;

export const InviteEmployeeDialog = ({ resolve, visible }: ModalProps<void>) => {
    const canManageOwners = usePermission('employees:manage_owners');
    const { mutateAsync: inviteEmployee } = useInviteEmployee({ mutation: { meta: { showsOwnError: true } } });
    const { control, formState, handleSubmit, setError, reset } = useForm<FormValues>({
        resolver: zodResolver(formSchema),
        defaultValues: {
            email: '',
            roles: [],
        },
    });

    const onSubmit = async (data: FormValues) => {
        try {
            await inviteEmployee({ data: { email: data.email, roles: data.roles } });
            toast.add({ type: 'success', title: 'Invitation sent successfully' });
            reset();
            resolve();
        } catch (error) {
            showFormError(error, setError, {
                employee_already_exists: {
                    field: 'email',
                    message: 'An employee with this email already exists',
                },
                invitation_already_exists: {
                    field: 'email',
                    message: 'A pending invitation already exists for this email',
                },
            });
        }
    };

    return (
        <Dialog open={visible} onOpenChange={open => !open && resolve()}>
            <DialogContent>
                <DialogHeader>
                    <DialogTitle>Invite employee</DialogTitle>
                    <DialogDescription>
                        Send an invitation to join your company. They will receive an email to set up their account.
                    </DialogDescription>
                </DialogHeader>
                <form id='invite-employee-form' onSubmit={handleSubmit(onSubmit)}>
                    <FieldGroup>
                        <Controller
                            name='email'
                            control={control}
                            render={({ field, fieldState }) => (
                                <Field data-invalid={fieldState.invalid}>
                                    <FieldLabel htmlFor='invite-email'>
                                        Email <RequiredMark />
                                    </FieldLabel>
                                    <EmailInput
                                        {...field}
                                        id='invite-email'
                                        placeholder='employee@example.com'
                                        aria-invalid={fieldState.invalid}
                                    />
                                    {fieldState.invalid && <FieldError errors={[fieldState.error]} />}
                                </Field>
                            )}
                        />
                        <Controller
                            name='roles'
                            control={control}
                            render={({ field, fieldState }) => (
                                <FieldSet data-invalid={fieldState.invalid}>
                                    <FieldLegend variant='label'>
                                        Roles <RequiredMark />
                                    </FieldLegend>
                                    <RoleCheckboxGroup
                                        value={field.value}
                                        onChange={field.onChange}
                                        isRoleDisabled={role => role === Role.Owner && !canManageOwners}
                                        aria-invalid={fieldState.invalid}
                                    />
                                    {fieldState.invalid && <FieldError errors={[fieldState.error]} />}
                                </FieldSet>
                            )}
                        />
                        {formState.errors.root && <FieldError errors={[formState.errors.root]} />}
                    </FieldGroup>
                </form>
                <DialogFooter>
                    <Button type='button' variant='outline' onClick={() => resolve()}>
                        Cancel
                    </Button>
                    <SubmitButton
                        form='invite-employee-form'
                        isSubmitting={formState.isSubmitting}
                        submittingLabel='Sending…'
                    >
                        Send invitation
                    </SubmitButton>
                </DialogFooter>
            </DialogContent>
        </Dialog>
    );
};

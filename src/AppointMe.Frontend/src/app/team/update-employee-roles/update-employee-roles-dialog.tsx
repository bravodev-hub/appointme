import { RoleCheckboxGroup } from '../role-checkbox-group';
import { roleSchema } from '../roles';
import { useUpdateEmployeeRoles } from '@/api/client';
import type { TeamMemberDto } from '@/api/client.schemas';
import { Role } from '@/api/client.schemas';
import { usePermission } from '@/components/auth';
import { RequiredMark, SubmitButton } from '@/components/form';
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
import { FieldError, FieldGroup, FieldLegend, FieldSet } from '@/components/ui/field';
import { toast } from '@/components/ui/toast';
import { showFormError } from '@/lib/form-error';
import { zodResolver } from '@hookform/resolvers/zod';
import { Controller, useForm } from 'react-hook-form';
import * as z from 'zod';

const formSchema = z.object({
    roles: z.array(roleSchema).nonempty('At least one role is required'),
});

type FormValues = z.infer<typeof formSchema>;

interface UpdateEmployeeRolesDialogProps extends ModalProps<void> {
    employee: TeamMemberDto;
}

export const UpdateEmployeeRolesDialog = ({ resolve, visible, employee }: UpdateEmployeeRolesDialogProps) => {
    const canManageOwners = usePermission('employees:manage_owners');

    const { control, formState, handleSubmit, setError } = useForm<FormValues>({
        resolver: zodResolver(formSchema),
        defaultValues: {
            roles: employee.roles as Role[],
        },
    });

    const { mutate: updateEmployeeRoles, isPending } = useUpdateEmployeeRoles({
        mutation: {
            meta: { showsOwnError: true },
            onSuccess: () =>
                toast.add({ type: 'success', title: `Roles updated for ${employee.fullName ?? employee.email}.` }),
            onError: error => showFormError(error, setError),
        },
    });

    const onSubmit = (data: FormValues) => {
        updateEmployeeRoles({ id: employee.id, data: { roles: data.roles } }, { onSuccess: () => resolve() });
    };

    return (
        <Dialog open={visible} onOpenChange={open => !open && resolve()}>
            <DialogContent>
                <DialogHeader>
                    <DialogTitle>Edit roles</DialogTitle>
                    <DialogDescription>
                        Update roles for <span className='font-medium'>{employee.fullName ?? employee.email}</span>.
                    </DialogDescription>
                </DialogHeader>
                <form id='edit-roles-form' onSubmit={handleSubmit(onSubmit)}>
                    <FieldGroup>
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
                                        isRoleDisabled={role =>
                                            (employee.lockedRoles ?? []).includes(role) ||
                                            (role === Role.Owner && !canManageOwners)
                                        }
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
                    <SubmitButton form='edit-roles-form' isSubmitting={isPending} submittingLabel='Saving…'>
                        Save roles
                    </SubmitButton>
                </DialogFooter>
            </DialogContent>
        </Dialog>
    );
};

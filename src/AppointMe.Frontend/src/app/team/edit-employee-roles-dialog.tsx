import { RoleCheckboxGroup } from './role-checkbox-group';
import { roleSchema } from './roles';
import { useUpdateEmployeeRoles } from '@/api/client';
import type { TeamMemberDto } from '@/api/client.schemas';
import { Role } from '@/api/client.schemas';
import { usePermission } from '@/components/auth';
import { SubmitButton } from '@/components/form';
import type { IModalProps } from '@/components/modal-dialog';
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
import { zodResolver } from '@hookform/resolvers/zod';
import { Controller, useForm } from 'react-hook-form';
import * as z from 'zod';

const formSchema = z.object({
    roles: z.array(roleSchema).nonempty('At least one role is required'),
});

type EditRolesFormValues = z.infer<typeof formSchema>;

interface EditEmployeeRolesDialogProps extends IModalProps<void> {
    employee: TeamMemberDto;
}

export const EditEmployeeRolesDialog = ({ resolve, visible, employee }: EditEmployeeRolesDialogProps) => {
    const canManageOwners = usePermission('employees:manage_owners');
    const { mutateAsync: updateEmployeeRoles } = useUpdateEmployeeRoles();

    const { control, formState, handleSubmit } = useForm<EditRolesFormValues>({
        resolver: zodResolver(formSchema),
        defaultValues: {
            roles: employee.roles as Role[],
        },
    });

    const onSubmit = async (data: EditRolesFormValues) => {
        await updateEmployeeRoles({ id: employee.id, data: { roles: data.roles } });
        toast.add({ type: 'success', title: `Roles updated for ${employee.fullName ?? employee.email}.` });
        resolve();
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
                                    <FieldLegend variant='label'>Roles</FieldLegend>
                                    <RoleCheckboxGroup
                                        value={field.value}
                                        onChange={field.onChange}
                                        isRoleDisabled={role =>
                                            (employee.lockedRoles ?? []).includes(role) ||
                                            (role === Role.Owner && !canManageOwners)
                                        }
                                    />
                                    {fieldState.error && <FieldError errors={[fieldState.error]} />}
                                </FieldSet>
                            )}
                        />
                    </FieldGroup>
                </form>
                <DialogFooter>
                    <Button type='button' variant='outline' onClick={() => resolve()}>
                        Cancel
                    </Button>
                    <SubmitButton
                        form='edit-roles-form'
                        isSubmitting={formState.isSubmitting}
                        submittingLabel='Saving…'
                    >
                        Save roles
                    </SubmitButton>
                </DialogFooter>
            </DialogContent>
        </Dialog>
    );
};

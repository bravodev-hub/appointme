import { PermissionEditorProvider } from './permission-editor-provider';
import { labelForPermission } from './permission-labels';
import { PermissionMatrix } from './permission-matrix';
import { usePermissionEditor } from './use-permission-editor';
import { useGetPermissions, useResetPermissions, useUpdatePermissions } from '@/api/client';
import { Can, usePermission } from '@/components/auth';
import { ErrorWidget } from '@/components/error';
import { ConfirmDialog, useModalDialog } from '@/components/modal-dialog';
import { Button } from '@/components/ui/button';
import { InputGroup, InputGroupAddon, InputGroupInput } from '@/components/ui/input-group';
import { toast } from '@/components/ui/toast';
import { useNavigationGuard } from '@/hooks/use-navigation-guard';
import { SearchIcon } from 'lucide-react';
import { parseAsString, useQueryState } from 'nuqs';
import { useMemo } from 'react';

export const Permissions = () => {
    const { data: permissionsResponse, isLoading, isFetching, isError, refetch } = useGetPermissions();
    const { mutate: updatePermissions, isPending: isSaving } = useUpdatePermissions({
        mutation: { onSuccess: () => toast.add({ type: 'success', title: 'Permissions saved.' }) },
    });
    const { mutate: resetPermissions, isPending: isResetting } = useResetPermissions({
        mutation: { onSuccess: () => toast.add({ type: 'success', title: 'Permissions reset to defaults.' }) },
    });
    const canManage = usePermission('permissions:manage');
    const editor = usePermissionEditor(permissionsResponse, canManage);
    const modalDialog = useModalDialog();

    const [search, setSearch] = useQueryState('search', parseAsString.withDefault(''));

    useNavigationGuard({
        when: editor.isDirty && !isSaving,
        title: 'Discard unsaved changes?',
        description: 'You have permission changes that have not been saved. Leaving this page will discard them.',
    });

    const filteredGroups = useMemo(() => {
        if (!permissionsResponse) {
            return [];
        }

        const needle = search.trim().toLowerCase();
        if (!needle) {
            return permissionsResponse.groups;
        }

        const matchesNeedle = (key: string) =>
            key.toLowerCase().includes(needle) || labelForPermission(key).toLowerCase().includes(needle);

        return permissionsResponse.groups
            .map(group => ({
                ...group,
                permissions: group.permissions.filter(permission => matchesNeedle(permission.key)),
            }))
            .filter(group => group.permissions.length > 0);
    }, [permissionsResponse, search]);

    const handleSave = () => {
        updatePermissions({ data: { grants: editor.buildGrants() } }, { onSuccess: () => editor.reset() });
    };

    const handleReset = async () => {
        const confirmed = await modalDialog.open<boolean>(props => (
            <ConfirmDialog
                {...props}
                title='Reset all permission overrides?'
                description='This removes every override for your company and restores roles to their default permissions. This cannot be undone.'
                confirmLabel='Reset'
            />
        ));
        if (confirmed) {
            resetPermissions(undefined, { onSuccess: () => editor.reset() });
        }
    };

    return (
        <div className='flex flex-col gap-6'>
            <div className='flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between'>
                <div>
                    <h1 className='text-2xl font-semibold tracking-tight'>Role permissions</h1>
                    <p className='text-muted-foreground mt-1 text-sm'>What each role can do within your company.</p>
                </div>
                <Can permission='permissions:manage'>
                    <div className='flex items-center justify-end gap-2'>
                        <Button
                            variant='outline'
                            size='sm'
                            disabled={!permissionsResponse || isSaving || isResetting}
                            onClick={handleReset}
                        >
                            Reset to defaults
                        </Button>
                        <Button size='sm' disabled={!editor.isDirty || isSaving || isResetting} onClick={handleSave}>
                            Save changes
                        </Button>
                    </div>
                </Can>
            </div>

            {isError && !isFetching ? (
                <ErrorWidget title='Failed to load permissions' onRetry={() => refetch()} />
            ) : (
                <>
                    <InputGroup className='max-w-sm'>
                        <InputGroupAddon>
                            <SearchIcon />
                        </InputGroupAddon>
                        <InputGroupInput
                            id='permission-search'
                            name='permission-search'
                            type='search'
                            aria-label='Search permissions'
                            placeholder='Search permissions'
                            value={search}
                            onChange={({ target: { value } }) => setSearch(value)}
                        />
                    </InputGroup>

                    <PermissionEditorProvider value={editor}>
                        <PermissionMatrix
                            roles={permissionsResponse?.roles ?? []}
                            groups={filteredGroups}
                            isLoading={isLoading}
                        />
                    </PermissionEditorProvider>
                </>
            )}
        </div>
    );
};

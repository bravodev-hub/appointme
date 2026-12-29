import type { PermissionEditor } from './use-permission-editor-context';
import { PermissionEditorContext } from './use-permission-editor-context';
import type { ReactNode } from 'react';

interface PermissionEditorProviderProps {
    value: PermissionEditor;
    children: ReactNode;
}

export const PermissionEditorProvider = ({ value, children }: Readonly<PermissionEditorProviderProps>) => (
    <PermissionEditorContext.Provider value={value}>{children}</PermissionEditorContext.Provider>
);

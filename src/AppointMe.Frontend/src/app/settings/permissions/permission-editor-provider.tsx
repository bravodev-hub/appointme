import type { PermissionEditor } from './use-permission-editor-context';
import { PermissionEditorContext } from './use-permission-editor-context';
import type { ReactNode } from 'react';

interface PermissionEditorProviderProps {
    value: PermissionEditor;
    children: ReactNode;
}

export const PermissionEditorProvider = ({ value, children }: PermissionEditorProviderProps) => (
    <PermissionEditorContext value={value}>{children}</PermissionEditorContext>
);

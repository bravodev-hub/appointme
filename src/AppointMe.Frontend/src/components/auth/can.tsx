import { usePermission } from './use-permission';
import type { Permission } from '@/api/client.schemas';
import type { ReactNode } from 'react';

interface CanProps {
    permission: Permission | Permission[];
    children: ReactNode;
    fallback?: ReactNode;
}

export const Can = ({ permission, children, fallback = null }: CanProps) => {
    const allowed = usePermission(permission);
    return allowed ? children : fallback;
};

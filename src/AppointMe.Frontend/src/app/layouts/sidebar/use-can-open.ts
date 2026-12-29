import type { NavItem } from './nav-data';
import { hasPermission, useCurrentUser, useUserAccess } from '@/components/auth';

/** Whether the user may open the page of a menu entry. */
export const useCanOpen = () => {
    const { permissions } = useUserAccess();
    const { isSuperAdmin } = useCurrentUser();

    return (item: NavItem) =>
        (!item.permission || hasPermission(permissions, item.permission)) && (!item.superAdminOnly || isSuperAdmin);
};

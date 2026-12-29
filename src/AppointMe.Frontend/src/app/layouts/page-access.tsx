import { navData, useActiveNavIds, useCanOpen } from './sidebar';
import { NoAccess } from '@/app/no-access';
import { Outlet } from 'react-router';

/** The page, or "no access" if its menu entry is hidden from the user. */
export const PageAccess = () => {
    const activeNavIds = useActiveNavIds();
    const canOpen = useCanOpen();
    const activeItems = Object.values(navData)
        .flat()
        .filter(item => activeNavIds.has(item.navId));

    return activeItems.every(canOpen) ? <Outlet /> : <NoAccess />;
};

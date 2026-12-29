import { UserAccessContext } from './use-user-access';
import { useGetCurrentUserAccessSuspense } from '@/api/client';
import type { ReactNode } from 'react';

export const UserAccessProvider = ({ children }: { children: ReactNode }) => {
    const { data: userAccess } = useGetCurrentUserAccessSuspense();
    return <UserAccessContext value={userAccess}>{children}</UserAccessContext>;
};

import { AccountRefused } from './account-refused';
import { CurrentUserContext } from './use-current-user';
import { useGetCurrentUser } from '@/api/client';
import { apiErrorMessage, isForbidden } from '@/lib/api-error';
import type { ReactNode } from 'react';

interface CurrentUserProviderProps {
    children: ReactNode;
    loading: ReactNode;
}

export const CurrentUserProvider = ({ children, loading }: CurrentUserProviderProps) => {
    const { data: currentUser, error } = useGetCurrentUser({
        query: { throwOnError: (error, query) => !query.state.data && !isForbidden(error) },
    });

    if (isForbidden(error)) {
        return <AccountRefused reason={apiErrorMessage(error)} />;
    }

    if (!currentUser) {
        return loading;
    }

    return <CurrentUserContext value={currentUser}>{children}</CurrentUserContext>;
};

import { currentCompanyStore } from './current-company-store';
import { getGetCurrentUserQueryKey } from '@/api/client';
import { useQueryClient } from '@tanstack/react-query';
import { useCallback } from 'react';

export const useSwitchCompany = () => {
    const queryClient = useQueryClient();

    return useCallback(
        (companyId: string) => {
            if (currentCompanyStore.get() === companyId) {
                return;
            }

            currentCompanyStore.set(companyId);
            // Only the signed-in user stays cached: every other answer belongs to the previous company.
            const [currentUserKey] = getGetCurrentUserQueryKey();
            queryClient.removeQueries({ predicate: query => query.queryKey[0] !== currentUserKey });
        },
        [queryClient],
    );
};

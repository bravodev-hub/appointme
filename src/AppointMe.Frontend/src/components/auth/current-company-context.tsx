import { CurrentCompanyContext } from './use-current-company';
import { useCurrentUser } from './use-current-user';
import { getGetCurrentUserQueryKey } from '@/api/client';
import { currentCompanyStore, useCurrentCompanyId } from '@/components/auth';
import { useQueryClient } from '@tanstack/react-query';
import { type ReactNode, useCallback, useEffect, useMemo } from 'react';

export const CurrentCompanyProvider = ({ children }: { children: ReactNode }) => {
    const queryClient = useQueryClient();
    const { companies } = useCurrentUser();
    const currentCompanyId = useCurrentCompanyId();

    const currentCompany = useMemo(() => {
        return companies?.find(company => company.companyId === currentCompanyId);
    }, [companies, currentCompanyId]);

    const setCurrentCompany = useCallback(
        (companyId: string) => {
            if (currentCompanyId === companyId) {
                return;
            }

            currentCompanyStore.set(companyId);
            // Only the signed-in user stays cached: every other answer belongs to the previous company.
            const [currentUserKey] = getGetCurrentUserQueryKey();
            queryClient.removeQueries({ predicate: query => query.queryKey[0] !== currentUserKey });
        },
        [currentCompanyId, queryClient],
    );

    useEffect(() => {
        if (companies?.length && !currentCompany) {
            setCurrentCompany(companies[0].companyId);
        }
    }, [companies, currentCompany, setCurrentCompany]);

    if (!currentCompany) {
        return null;
    }

    return (
        // The key starts every page afresh for the new company.
        <CurrentCompanyContext.Provider key={currentCompany.companyId} value={{ currentCompany, setCurrentCompany }}>
            {children}
        </CurrentCompanyContext.Provider>
    );
};

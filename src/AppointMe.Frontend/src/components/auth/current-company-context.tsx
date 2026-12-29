import { CurrentCompanyContext } from './use-current-company';
import { useCurrentUser } from './use-current-user';
import { useSwitchCompany } from './use-switch-company';
import { useCurrentCompanyId } from '@/lib/current-company-store';
import type { ReactNode } from 'react';
import { useEffect, useMemo } from 'react';

export const CurrentCompanyProvider = ({ children }: { children: ReactNode }) => {
    const { companies } = useCurrentUser();
    const currentCompanyId = useCurrentCompanyId();
    const setCurrentCompany = useSwitchCompany();

    const currentCompany = useMemo(() => {
        return companies?.find(company => company.companyId === currentCompanyId);
    }, [companies, currentCompanyId]);

    useEffect(() => {
        const firstCompany = companies?.[0];

        if (firstCompany && !currentCompany) {
            setCurrentCompany(firstCompany.companyId);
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

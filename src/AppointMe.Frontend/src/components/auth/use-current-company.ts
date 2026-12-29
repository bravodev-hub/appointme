import type { CompanyMembershipDto } from '@/api/client.schemas';
import { createContext, use } from 'react';

export interface CurrentCompanyContextValue {
    currentCompany: CompanyMembershipDto;
    setCurrentCompany: (companyId: string) => void;
}

export const CurrentCompanyContext = createContext<CurrentCompanyContextValue | null>(null);

export const useCurrentCompany = () => {
    const context = use(CurrentCompanyContext);
    if (context === null) {
        throw new Error('useCurrentCompany must be used within a CurrentCompanyProvider');
    }
    return context;
};

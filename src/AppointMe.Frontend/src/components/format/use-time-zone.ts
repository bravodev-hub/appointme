import { useCurrentCompany } from '@/components/auth';

export const useTimeZone = (): string => {
    const { currentCompany } = useCurrentCompany();
    return currentCompany.timeZone;
};

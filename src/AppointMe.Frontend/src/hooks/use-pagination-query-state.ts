import { currentCompanyStore } from '@/components/auth/current-company-store';
import { parseAsIndex, parseAsInteger, useQueryStates } from 'nuqs';
import { useEffect } from 'react';

const paginationParsers = {
    pageIndex: parseAsIndex.withDefault(0),
    pageSize: parseAsInteger.withDefault(10),
};

/** The page of a table, kept in the address, so that a reload or a shared link shows the same rows. */
export const usePaginationQueryState = () => {
    const [pagination, setPagination] = useQueryStates(paginationParsers, { urlKeys: { pageIndex: 'page' } });

    // Another company starts at the first page. An effect on the company's id would also run on a reload.
    useEffect(() => currentCompanyStore.subscribe(() => void setPagination({ pageIndex: 0 })), [setPagination]);

    return [pagination, setPagination] as const;
};

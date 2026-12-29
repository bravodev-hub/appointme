import type { UIMatch } from 'react-router';
import { useMatches } from 'react-router';

export interface BreadcrumbItem {
    title: string;
    url?: string;
}

interface BreadcrumbHandle {
    breadcrumb: string | ((match: UIMatch) => string);
    group?: boolean;
}

interface BreadcrumbMatch extends UIMatch {
    handle: BreadcrumbHandle;
}

const isBreadcrumbMatch = (match: UIMatch): match is BreadcrumbMatch =>
    typeof match.handle === 'object' && match.handle !== null && 'breadcrumb' in match.handle;

export const useBreadcrumbs = (): BreadcrumbItem[] => {
    const matches = useMatches();

    return matches.filter(isBreadcrumbMatch).map(match => {
        const title =
            typeof match.handle.breadcrumb === 'function' ? match.handle.breadcrumb(match) : match.handle.breadcrumb;

        return {
            title,
            url: match.handle.group ? undefined : match.pathname,
        };
    });
};

import { Empty, EmptyHeader, EmptyMedia, EmptyTitle } from '@/components/ui/empty';
import { LogInIcon } from 'lucide-react';
import { useEffect } from 'react';
import type { Location } from 'react-router';
import { useLocation, useSearchParams } from 'react-router';

export const Login = () => {
    const [params] = useSearchParams();
    const state = useLocation().state as { from?: Location } | null;
    const from = state?.from && state.from.pathname + state.from.search;

    useEffect(() => {
        const returnUrl = params.get('returnUrl') ?? from ?? '/';
        const provider = params.get('provider');

        const query = new URLSearchParams();
        query.set('returnUrl', returnUrl);
        if (provider) {
            query.set('provider', provider);
        }

        globalThis.location.href = `/api/v1/login?${query.toString()}`;
    }, [params, from]);

    return (
        <Empty>
            <EmptyHeader>
                <EmptyMedia variant='icon'>
                    <LogInIcon />
                </EmptyMedia>
                <EmptyTitle>Redirecting to login page...</EmptyTitle>
            </EmptyHeader>
        </Empty>
    );
};

import { NotFound } from '@/app/not-found';
import { ErrorWidget } from '@/components/error';
import { isNotFound } from '@/lib/api-error';
import { useRouteError } from 'react-router';

export const PageError = () => {
    const error = useRouteError();

    if (isNotFound(error)) {
        return <NotFound />;
    }

    return (
        <ErrorWidget
            title='Something went wrong'
            description="This page can't be shown. Try again, or open another page from the menu."
            onRetry={() => globalThis.location.reload()}
        />
    );
};

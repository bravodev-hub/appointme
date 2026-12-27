import { apiErrorMessage, isUnauthorized } from './api-error';
import { toast } from '@/components/ui/toast';
import { MutationCache, QueryCache, QueryClient } from '@tanstack/react-query';
import { isAxiosError } from 'axios';

declare module '@tanstack/react-query' {
    interface Register {
        mutationMeta: {
            /** The call site shows the error itself, for example next to a form field, so it gets no toast. */
            showsOwnError?: boolean;
        };
    }
}

const isServerError = (error: unknown): boolean => {
    if (!isAxiosError(error)) {
        return true;
    }
    const status = error.response?.status;
    return status === undefined || status >= 500;
};

const extractErrorMessage = (error: unknown): string =>
    apiErrorMessage(error) ?? (error instanceof Error ? error.message : 'Something went wrong');

const showErrorToast = (error: unknown) => {
    const message = extractErrorMessage(error);
    // With the message as the id, several failures with the same message share one toast.
    toast.add({ id: message, type: 'error', title: message });
};

export const queryClient = new QueryClient({
    defaultOptions: {
        queries: {
            refetchOnWindowFocus: false,
            refetchOnReconnect: false,
            // A 4xx is an answer, and asking again gives the same one.
            retry: (failureCount, error) => failureCount < 3 && isServerError(error),
        },
    },
    // A page decides what a refused query (4xx) means for it, such as "not found".
    queryCache: new QueryCache({
        onError: error => {
            if (isServerError(error)) {
                showErrorToast(error);
            }
        },
    }),
    // Every failed action gets a toast, unless the call site shows the error itself. A 401 leads to the sign-in page.
    mutationCache: new MutationCache({
        onError: (error, _variables, _onMutateResult, mutation) => {
            if (!mutation.meta?.showsOwnError && !isUnauthorized(error)) {
                showErrorToast(error);
            }
        },
    }),
});

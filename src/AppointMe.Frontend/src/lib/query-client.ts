import { apiErrorMessage } from './api-error';
import { toast } from '@/components/ui/toast';
import { MutationCache, QueryCache, QueryClient } from '@tanstack/react-query';
import { isAxiosError } from 'axios';

// Network errors and 5xx responses get the global toast — they're systemic and
// the message is always "something on our side broke". 4xx responses are
// contextual (validation, not-found, conflict, …) and stay the call site's job.
const isServerError = (error: unknown): boolean => {
    if (!isAxiosError(error)) {
        return true;
    }
    const status = error.response?.status;
    return status === undefined || status >= 500;
};

const extractErrorMessage = (error: unknown): string =>
    apiErrorMessage(error) ?? (error instanceof Error ? error.message : 'Something went wrong');

export const queryClient = new QueryClient({
    defaultOptions: {
        queries: {
            refetchOnWindowFocus: false,
            refetchOnReconnect: false,
            // A 4xx is an answer, and asking again gives the same one.
            retry: (failureCount, error) => failureCount < 3 && isServerError(error),
        },
    },
    queryCache: new QueryCache({
        onError: error => {
            if (isServerError(error)) {
                toast.add({ type: 'error', title: extractErrorMessage(error) });
            }
        },
    }),
    mutationCache: new MutationCache({
        onError: error => {
            if (isServerError(error)) {
                toast.add({ type: 'error', title: extractErrorMessage(error) });
            }
        },
    }),
});

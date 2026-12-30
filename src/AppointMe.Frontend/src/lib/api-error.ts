import type { ApiProblem } from '@/api/client.schemas';
import { isAxiosError } from 'axios';

export const apiErrorMessage = (error: unknown): string | undefined => {
    if (!isAxiosError<ApiProblem>(error)) {
        return undefined;
    }
    const problem = error.response?.data;
    return problem?.detail ?? problem?.title ?? undefined;
};

/** The API's message if there is one, otherwise the error's own. */
export const errorMessage = (error: unknown): string =>
    apiErrorMessage(error) ?? (error instanceof Error ? error.message : 'Something went wrong');

export const isUnauthorized = (error: unknown): boolean => isAxiosError(error) && error.response?.status === 401;

export const isForbidden = (error: unknown): boolean => isAxiosError(error) && error.response?.status === 403;

export const isNotFound = (error: unknown): boolean => isAxiosError(error) && error.response?.status === 404;

/** Something is broken, as opposed to a request that the API refused. */
export const isServerError = (error: unknown): boolean => {
    if (!isAxiosError(error)) {
        return true;
    }
    const status = error.response?.status;
    return status === undefined || status >= 500;
};

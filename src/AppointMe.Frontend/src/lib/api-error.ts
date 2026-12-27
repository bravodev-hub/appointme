import { ApiProblem } from '@/api/client.schemas';
import { isAxiosError } from 'axios';

const GENERIC_MESSAGE = 'Something went wrong. Please try again.';

export const apiErrorMessage = (error: unknown): string | undefined => {
    if (!isAxiosError<ApiProblem>(error)) {
        return undefined;
    }
    const problem = error.response?.data;
    return problem?.detail ?? problem?.title ?? undefined;
};

export const isUnauthorized = (error: unknown): boolean => isAxiosError(error) && error.response?.status === 401;

export const isForbidden = (error: unknown): boolean => isAxiosError(error) && error.response?.status === 403;

// The message a form shows for a failure it has no field for. A rate-limited request (429) gets the API's own message,
// which says when to try again; anything else gets a generic one.
export const formErrorMessage = (error: unknown): string =>
    isAxiosError(error) && error.response?.status === 429
        ? (apiErrorMessage(error) ?? GENERIC_MESSAGE)
        : GENERIC_MESSAGE;

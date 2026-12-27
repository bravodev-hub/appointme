import { ApiProblem } from '@/api/client.schemas';
import { isAxiosError } from 'axios';

export const apiErrorMessage = (error: unknown): string | undefined => {
    if (!isAxiosError<ApiProblem>(error)) {
        return undefined;
    }
    const problem = error.response?.data;
    return problem?.detail ?? problem?.title ?? undefined;
};

export const isUnauthorized = (error: unknown): boolean => isAxiosError(error) && error.response?.status === 401;

export const isForbidden = (error: unknown): boolean => isAxiosError(error) && error.response?.status === 403;

import { apiErrorMessage } from './api-error';
import { ApiProblem, ErrorCode } from '@/api/client.schemas';
import { isAxiosError } from 'axios';
import { FieldPath, FieldValues, UseFormSetError } from 'react-hook-form';

const GENERIC_MESSAGE = 'Something went wrong. Please try again.';

type FieldErrors<TFieldValues extends FieldValues> = Partial<
    Record<ErrorCode, { field: FieldPath<TFieldValues>; message: string }>
>;

/** Shows a failed submit in the form: next to a field if `fieldErrors` has one for the error's code, otherwise below the fields. */
export const showFormError = <TFieldValues extends FieldValues>(
    error: unknown,
    setError: UseFormSetError<TFieldValues>,
    fieldErrors: FieldErrors<TFieldValues> = {},
) => {
    const response = isAxiosError<ApiProblem>(error) ? error.response : undefined;
    const code = response?.data?.code;
    const fieldError = code && fieldErrors[code];

    if (fieldError) {
        setError(fieldError.field, { type: 'server', message: fieldError.message }, { shouldFocus: true });
        return;
    }

    // A rate-limited request (429) gets the API's own message, which says when to try again.
    const message = response?.status === 429 ? apiErrorMessage(error) : undefined;
    setError('root', { type: 'server', message: message ?? GENERIC_MESSAGE });
};

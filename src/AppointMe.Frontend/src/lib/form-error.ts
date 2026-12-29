import type { ApiProblem, ErrorCode } from '@/api/client.schemas';
import { isAxiosError } from 'axios';
import type { FieldPath, FieldValues, UseFormSetError } from 'react-hook-form';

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

    // Only a refused request (4xx) has a message that is meant for the user.
    const message = response && response.status < 500 ? response.data?.detail : undefined;
    setError('root', { type: 'server', message: message ?? GENERIC_MESSAGE });
};

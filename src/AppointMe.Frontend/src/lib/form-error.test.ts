import { showFormError } from './form-error';
import { AxiosError, AxiosHeaders } from 'axios';
import { expect, test } from 'vite-plus/test';

const GENERIC_MESSAGE = 'Something went wrong. Please try again.';

const answer = (status: number, data: unknown) =>
    new AxiosError('Request failed', undefined, undefined, undefined, {
        status,
        data,
        statusText: '',
        headers: {},
        config: { headers: new AxiosHeaders() },
    });

/** What a form with an email field shows, by the place where it shows it. */
const shownFor = (error: unknown) => {
    const shown: Record<string, string | undefined> = {};
    showFormError<{ email: string }>(error, (place, { message }) => (shown[place] = message), {
        email_already_exists: { field: 'email', message: 'This email is already registered' },
    });
    return shown;
};

test.each([400, 403, 404, 409, 429])(
    'should show the message of the API when it refuses the request with a %i',
    status => {
        expect(shownFor(answer(status, { detail: 'Company name is required' }))).toEqual({
            root: 'Company name is required',
        });
    },
);

test('should show an error that belongs to a field next to it', () => {
    expect(shownFor(answer(409, { code: 'email_already_exists', detail: 'Already registered.' }))).toEqual({
        email: 'This email is already registered',
    });
});

test('should show the message of the API for an error code that belongs to no field', () => {
    expect(shownFor(answer(409, { code: 'concurrency_conflict', detail: 'Reload and try again.' }))).toEqual({
        root: 'Reload and try again.',
    });
});

test('should not show what a server error says', () => {
    expect(shownFor(answer(500, { detail: 'Unexpected error occurred.' }))).toEqual({ root: GENERIC_MESSAGE });
});

test.each([
    ['only a title', answer(404, { title: 'Not Found' })],
    ['no body', answer(400, '')],
    ['a page of a proxy', answer(403, '<html></html>')],
    ['no answer at all', new AxiosError('Network Error')],
    ['an error in our own code', new TypeError('x is undefined')],
])('should show a general message for %s', (_, error) => {
    expect(shownFor(error)).toEqual({ root: GENERIC_MESSAGE });
});

import type { ErrorDescription } from './describe-error';
import { describeError } from './describe-error';
import { useSyncExternalStore } from 'react';

type Listener = () => void;

export interface LoggedError extends ErrorDescription {
    key: string;
}

const MAX_ERRORS = 20;

/** The latest unexpected errors, for the error dock. It is only filled in development. */
const createErrorLog = () => {
    let errors: LoggedError[] = [];

    const listeners = new Set<Listener>();

    const set = (next: LoggedError[]) => {
        errors = next;
        listeners.forEach(listener => listener());
    };

    const add = (error: unknown) => {
        const description = describeError(error);
        // A failed request is repeated, and then the page can fail with it too: that is still one error.
        const key = [description.request?.address, description.request?.status, description.message].join(' ');
        set([{ ...description, key }, ...errors.filter(other => other.key !== key)].slice(0, MAX_ERRORS));
    };

    const subscribe = (listener: Listener) => {
        listeners.add(listener);
        return () => void listeners.delete(listener);
    };

    return { get: () => errors, add, clear: () => set([]), subscribe };
};

export const errorLog = createErrorLog();

export const useErrorLog = () => useSyncExternalStore(errorLog.subscribe, errorLog.get);

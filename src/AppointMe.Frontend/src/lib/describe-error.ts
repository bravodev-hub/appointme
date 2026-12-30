import type { ApiProblem } from '@/api/client.schemas';
import { isAxiosError } from 'axios';

/** A place in the code of this repository. */
export interface OwnFrame {
    method: string;
    file: string;
    /** Not known for the frontend: a browser counts the lines of what Vite serves, not those of the file. */
    line?: string;
}

/** A line of a stack trace, with its frame if it is in our own code. */
export interface TraceLine {
    text: string;
    frame?: OwnFrame;
}

export interface ErrorDescription {
    /** The request that the API answered with the error. */
    request?: { address: string; status: number };
    message: string;
    trace: TraceLine[];
    /** Everything there is to know, as text to copy. */
    full: string;
}

// at AppointMe.Crm.Customers.Database.CustomersRepository.GetById(CustomerId customerId) in /…/CustomersRepository.cs:line 40
const API_FRAME = /^ *at (?<method>[^(]+)\(.*\) in (?<file>.+):line (?<line>\d+)/;

// Chrome: at Team (https://localhost:5173/src/app/team/team.tsx?t=1:44:41)
// Firefox and Safari: Team@https://localhost:5173/src/app/team/team.tsx?t=1:44:41
const FRONTEND_FRAME = /^ *(?:at )?(?<method>.*?)[ (@]*https?:\/\/[^/]+\/(?<file>src\/[^?:]+)/;

// Some libraries name their files too.
const OWN_NAMESPACE = 'AppointMe.';

const apiFrame = (text: string): OwnFrame | undefined => {
    const { method = '', file = '', line } = API_FRAME.exec(text)?.groups ?? {};
    return method.startsWith(OWN_NAMESPACE) ? { method: method.split('.').slice(-2).join('.'), file, line } : undefined;
};

const frontendFrame = (text: string): OwnFrame | undefined => {
    const { method = '', file } = FRONTEND_FRAME.exec(text)?.groups ?? {};
    return file ? { method, file } : undefined;
};

const describeApiError = (address: string, status: number, problem: ApiProblem | ''): ErrorDescription => {
    const request = { address, status };

    // Vite's proxy answers like this when it can't reach the API.
    if (!problem) {
        const message = 'The API gave no answer. Is it running?';
        return { request, message, trace: [], full: `${address} ${status}\n\n${message}` };
    }

    if (!problem.exception) {
        const text = JSON.stringify(problem, null, 2);
        return {
            request,
            message: [problem.title, problem.detail].filter(Boolean).join(': '),
            trace: text.split('\n').map(line => ({ text: line })),
            full: `${address} ${status}\n\n${text}`,
        };
    }

    const [message = '', ...frames] = problem.exception.split(/\r?\n(?= *at )/);
    return {
        request,
        message,
        trace: frames.flatMap(frame => frame.split(/\r?\n/)).map(text => ({ text, frame: apiFrame(text) })),
        full: `${address} ${status}\nTrace: ${problem.traceId}\n\n${problem.exception}`,
    };
};

export const describeError = (error: unknown): ErrorDescription => {
    if (isAxiosError<ApiProblem | ''>(error) && error.response) {
        const address = `${error.config?.method?.toUpperCase()} ${error.config?.url}`;
        return describeApiError(address, error.response.status, error.response.data);
    }

    const message = String(error);
    // Only Chrome starts the stack with the message.
    const stack = error instanceof Error ? (error.stack ?? '').replace(message, '') : JSON.stringify(error, null, 2);
    const trace = stack.split('\n').filter(Boolean);

    return {
        message,
        trace: trace.map(text => ({ text, frame: frontendFrame(text) })),
        full: [message, ...trace].join('\n'),
    };
};

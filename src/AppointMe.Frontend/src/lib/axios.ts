import { isServerError } from './api-error';
import { currentCompanyStore } from './current-company-store';
import { errorLog } from './error-log';
import type { AxiosError, AxiosRequestConfig, AxiosResponse } from 'axios';
import axios, { isCancel } from 'axios';

/** The error type of the generated hooks: orval looks for this name. */
export type ErrorType<TProblem> = AxiosError<TProblem>;

export const axiosInstance = axios.create({
    baseURL: '/',
    withCredentials: true,
    xsrfCookieName: 'XSRF-TOKEN',
    xsrfHeaderName: 'X-XSRF-TOKEN',
});

axiosInstance.interceptors.response.use(
    response => response,
    error => {
        if (import.meta.env.DEV && isServerError(error) && !isCancel(error)) {
            errorLog.add(error);
        }
        if (error?.response?.status === 401) {
            const { pathname, search } = globalThis.location;
            if (!pathname.startsWith('/auth/login')) {
                globalThis.location.href = `/auth/login?returnUrl=${encodeURIComponent(pathname + search)}`;
            }
        }
        return Promise.reject(error);
    },
);

export const apiClient = async <T = unknown>(config: AxiosRequestConfig): Promise<T> => {
    const companyId = currentCompanyStore.get();
    const headers = {
        // oxlint-disable-next-line typescript/no-misused-spread -- orval passes plain-object headers; an AxiosHeaders instance also keeps its values as own enumerable props
        ...config.headers,
        ...(companyId ? { 'X-Company-Id': companyId } : {}),
    };

    const response: AxiosResponse<T> = await axiosInstance.request<T>({ ...config, headers });
    return response.data;
};

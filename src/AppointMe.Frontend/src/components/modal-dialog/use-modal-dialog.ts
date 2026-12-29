import type { ReactElement } from 'react';
import { createContext, use } from 'react';

export interface ModalProps<TResult> {
    resolve: (value: TResult | PromiseLike<TResult>) => void;
    visible: boolean;
}

export type ModalFactory<T> = (props: ModalProps<T>) => ReactElement;

export interface ModalDialogContextValue {
    open: <TResult = void>(modalFactory: ModalFactory<TResult>) => Promise<TResult>;
}

export const ModalDialogContext = createContext<ModalDialogContextValue | null>(null);

export const useModalDialog = () => {
    const context = use(ModalDialogContext);
    if (context === null) {
        throw new Error('useModalDialog must be used within a ModalDialogProvider');
    }

    return context;
};

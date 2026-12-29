import { ErrorScreen } from './error-screen';
import type { ReactNode } from 'react';
import { Component } from 'react';

interface ErrorBoundaryProps {
    children: ReactNode;
}

interface ErrorBoundaryState {
    hasError: boolean;
}

// Logging happens centrally in `createRoot`'s `onCaughtError` callback (React 19+),
// so this boundary only needs to derive fallback state and render the screen.
export class ErrorBoundary extends Component<ErrorBoundaryProps, ErrorBoundaryState> {
    override state: ErrorBoundaryState = { hasError: false };

    static getDerivedStateFromError(): ErrorBoundaryState {
        return { hasError: true };
    }

    override render() {
        if (this.state.hasError) {
            return <ErrorScreen />;
        }

        return this.props.children;
    }
}

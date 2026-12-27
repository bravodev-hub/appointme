import { ThemeProvider } from '@/components/theme';
import { Toaster, TooltipProvider } from '@/components/ui';
import { NuqsAdapter } from 'nuqs/adapters/react-router/v8';
import { ReactNode } from 'react';

export const AppProviders = ({ children }: { children: ReactNode }) => {
    return (
        <NuqsAdapter>
            <ThemeProvider>
                <TooltipProvider>{children}</TooltipProvider>
                <Toaster />
            </ThemeProvider>
        </NuqsAdapter>
    );
};

import { ThemeProvider } from '@/components/theme';
import { Toaster } from '@/components/ui/toast';
import { TooltipProvider } from '@/components/ui/tooltip';
import { NuqsAdapter } from 'nuqs/adapters/react-router/v8';
import type { ReactNode } from 'react';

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

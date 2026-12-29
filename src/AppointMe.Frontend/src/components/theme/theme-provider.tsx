import type { Theme } from './use-theme';
import { ThemeContext } from './use-theme';
import { STORAGE_KEYS } from '@/lib/storage-keys';
import type { ReactNode } from 'react';
import { useCallback, useEffect, useMemo, useState } from 'react';

const isTheme = (value: unknown): value is Theme => value === 'light' || value === 'dark';

interface ThemeProviderProps {
    children: ReactNode;
    defaultTheme?: Theme;
}

export const ThemeProvider = ({ children, defaultTheme = 'light' }: ThemeProviderProps) => {
    const [theme, setTheme] = useState<Theme>(() => {
        const stored = globalThis.localStorage.getItem(STORAGE_KEYS.theme);
        return isTheme(stored) ? stored : defaultTheme;
    });

    useEffect(() => {
        const root = globalThis.document.documentElement;

        root.classList.remove('light', 'dark');
        root.classList.add(theme);
    }, [theme]);

    const setThemePersisted = useCallback((theme: Theme) => {
        localStorage.setItem(STORAGE_KEYS.theme, theme);
        setTheme(theme);
    }, []);

    const value = useMemo(
        () => ({
            theme,
            setTheme: setThemePersisted,
        }),
        [theme, setThemePersisted],
    );

    return <ThemeContext value={value}>{children}</ThemeContext>;
};

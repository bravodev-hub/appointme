import tailwindcss from '@tailwindcss/vite';
import react from '@vitejs/plugin-react';
import { statSync } from 'fs';
import path from 'path';
import svgr from 'vite-plugin-svgr';
import { defineConfig, loadEnv, lazyPlugins } from 'vite-plus';

const throughIndex = {
    group: ['@/components/*/*', '!@/components/ui/*', '@/app/*/*', '!@/app/auth/*', '!@/app/settings/*'],
    message: "Import from the folder's index.ts, or add it there.",
};
const notFromApp = { group: ['@/app/**'], message: 'Pages use components, hooks and lib, not the other way round.' };
const notFromComponents = {
    group: ['@/components/**', '!@/components/ui/**', '@/hooks/**'],
    message: 'Components and hooks use lib, not the other way round.',
};

// Written by others: shadcn's components and what they bring along, and orval's client. They keep their own style.
const fromShadcn = ['src/components/ui/**', 'src/hooks/use-highlighted-code.ts', 'src/lib/highlighter.tsx'];
const ownStyle = {
    'typescript/consistent-type-imports': 'off',
    'import/consistent-type-specifier-style': 'off',
    'typescript/consistent-type-definitions': 'off',
    'func-style': 'off',
    curly: 'off',
    'unicorn/prefer-global-this': 'off',
    'id-length': 'off',
    'conventions/class-names': 'off',
    'conventions/wording': 'off',
} as const;

// https://vite.dev/config/
export default defineConfig(({ command, mode }) => {
    const env = loadEnv(mode, process.cwd(), '');
    // One lookup per line: the template rename changes the length of these names, and a
    // combined expression would wrap or unwrap under Oxfmt depending on the project name.
    const aspireApiHttps = env['services__appointme-api__https__0'];
    const aspireApiHttp = env['services__appointme-api__http__0'];
    const proxyTarget = aspireApiHttps || aspireApiHttp || env.VITE_API_PROXY_TARGET;

    const certificate = env.HTTPS_CERTIFICATE;
    if (command === 'serve' && certificate && !statSync(certificate, { throwIfNoEntry: false })?.isFile()) {
        throw new Error(`There is no HTTPS certificate at ${certificate}. Run docker/export-dev-cert.sh to create it.`);
    }

    return {
        define: {
            // Shown in the footer and in the page's <meta name="version">. The Dockerfile sets the real one.
            'import.meta.env.VITE_APP_VERSION': JSON.stringify(env.VITE_APP_VERSION ?? 'dev'),
        },
        lint: {
            // Oxlint's defaults (oxc, typescript, unicorn) plus React and imports, with every correctness rule failing CI.
            plugins: ['oxc', 'typescript', 'unicorn', 'react', 'import'],
            categories: { correctness: 'error' },
            // .agents and .claude hold vendored agent skills, some with example .tsx files; they are not app code.
            ignorePatterns: ['dist', '.agents', '.claude'],
            rules: {
                'react/rules-of-hooks': 'error',
                'react/only-export-components': ['error', { allowConstantExport: true }],
                // Kept from the ESLint / typescript-eslint recommended sets this config replaced.
                'typescript/no-explicit-any': 'error',
                'typescript/ban-ts-comment': 'error',
                'prefer-const': 'error',
                'no-var': 'error',
                'no-empty': 'error',
                'vite-plus/prefer-vite-plus-imports': 'error',
                'import/extensions': ['error', { ts: 'never', tsx: 'never' }],
                'import/no-cycle': 'error',
                'import/no-duplicates': 'error',
                'no-restricted-imports': ['error', { patterns: [throughIndex] }],
                // Together: a type is always imported with `import type { … }`, on a line of its own.
                'typescript/consistent-type-imports': 'error',
                'import/consistent-type-specifier-style': ['error', 'prefer-top-level'],
                'typescript/consistent-type-definitions': ['error', 'interface'],
                'func-style': ['error', 'expression'],
                curly: 'error',
                'unicorn/prefer-global-this': 'error',
                'id-length': ['error', { min: 3, exceptions: ['id', 'to', 'z', '_', 'T'], properties: 'never' }],
                'unicorn/filename-case': ['error', { case: 'kebabCase' }],
                'conventions/named-barrels': 'error',
                'conventions/interface-name': 'error',
                'conventions/react-context': 'error',
                'conventions/context-files': 'error',
                'conventions/action-folders': 'error',
                'conventions/query-name': 'error',
                'conventions/mutation-name': 'error',
                'conventions/mutate-only': 'error',
                'conventions/hooks-first': 'error',
                'conventions/named-handlers': 'error',
                'conventions/company-time-zone': 'error',
                'conventions/app-locale': 'error',
                'conventions/limit-with-message': 'error',
                'conventions/form-setup': 'error',
                'conventions/form-errors': 'error',
                'conventions/form-fields': 'error',
                'conventions/submit-button': 'error',
                'conventions/class-names': 'error',
                'conventions/wording': 'error',
                'conventions/success-message': 'error',
            },
            overrides: [
                {
                    files: ['src/components/**', 'src/hooks/**'],
                    rules: { 'no-restricted-imports': ['error', { patterns: [throughIndex, notFromApp] }] },
                },
                {
                    files: ['src/lib/**'],
                    rules: { 'no-restricted-imports': ['error', { patterns: [notFromApp, notFromComponents] }] },
                },
                {
                    // Vendored shadcn/ui components ship cva variants and hooks alongside their components by
                    // upstream design. Keeping them unsplit makes future shadcn updates diff cleanly; the
                    // trade-off is full-reload HMR when editing these files.
                    files: fromShadcn,
                    rules: {
                        ...ownStyle,
                        'react/only-export-components': 'off',
                        'conventions/app-locale': 'off',
                        'conventions/react-context': 'off',
                        'conventions/context-files': 'off',
                    },
                },
                {
                    // orval's generated client: every id is a string there, so a union of two ids looks like a duplicate.
                    files: ['src/api/**'],
                    rules: {
                        ...ownStyle,
                        'typescript/no-duplicate-type-constituents': 'off',
                    },
                },
                {
                    // Its messages name the words to avoid.
                    files: ['lint/**'],
                    rules: { 'conventions/wording': 'off' },
                },
                {
                    // A table's columns contain JSX, but aren't a component.
                    files: ['src/**/columns.tsx'],
                    rules: { 'react/only-export-components': 'off' },
                },
            ],
            jsPlugins: [{ name: 'vite-plus', specifier: 'vite-plus/oxlint-plugin' }, './lint/conventions.ts'],
            options: {
                typeAware: true,
                typeCheck: true,
            },
        },
        fmt: {
            printWidth: 120,
            tabWidth: 4,
            semi: true,
            singleQuote: true,
            jsxSingleQuote: true,
            arrowParens: 'avoid',
            useTabs: false,
            trailingComma: 'all',
            sortPackageJson: false,
            sortTailwindcss: {},
            sortImports: {
                // One merged group = plain alphabetical order by source, which is what
                // @trivago/prettier-plugin-sort-imports produced with no importOrder set.
                groups: [
                    [
                        'type-import',
                        'value-builtin',
                        'value-external',
                        'type-internal',
                        'value-internal',
                        'type-parent',
                        'type-sibling',
                        'type-index',
                        'value-parent',
                        'value-sibling',
                        'value-index',
                        'unknown',
                    ],
                ],
            },
            // Markdown (docs, vendored agent skills) and tool-written JSON stay unformatted.
            ignorePatterns: ['dist', '.agents/**', '.claude/**', '**/*.md', 'components.json', 'skills-lock.json'],
            overrides: [
                {
                    // orval's generated client: sorting would move its file-header comment (attached to the
                    // first import orval emits) down into the middle of the imports.
                    files: ['src/api/**'],
                    options: { sortImports: false },
                },
            ],
        },
        plugins: lazyPlugins(() => [svgr(), react(), tailwindcss()]),
        resolve: {
            alias: {
                '@': path.resolve(import.meta.dirname, './src'),
            },
        },
        server: {
            host: 'localhost',
            https: { cert: certificate, key: env.HTTPS_CERTIFICATE_KEY },
            proxy: {
                '^/api': {
                    target: proxyTarget,
                    secure: false,
                    changeOrigin: true,
                },
                '^/signin-oidc': {
                    target: proxyTarget,
                    secure: false,
                    changeOrigin: true,
                },
                '^/admin': {
                    target: proxyTarget,
                    secure: false,
                    changeOrigin: true,
                },
            },
        },
    };
});

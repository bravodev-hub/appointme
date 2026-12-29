import { definePlugin, defineRule } from 'vite-plus/lint/plugins';

/** The conventions of this project that Oxlint has no rule for. vite.config.ts turns them on. */
export default definePlugin({
    meta: { name: 'conventions' },
    rules: {
        'named-barrels': defineRule({
            create: context => ({
                ExportAllDeclaration: node => {
                    context.report({
                        node,
                        message: 'Name what the folder exports: `export { Can } from …`, not `export *`.',
                    });
                },
            }),
        }),
        'company-time-zone': defineRule({
            create: context => ({
                'MemberExpression[property.name=/^[gs]et(Date|Day|Month|FullYear|Hours|Minutes)$/]': node => {
                    context.report({
                        node,
                        message:
                            "This is in the browser's time zone. Show a date with <FormattedDate>, and calculate with Temporal in the company's time zone.",
                    });
                },
            }),
        }),
        'app-locale': defineRule({
            create: context => ({
                'CallExpression[callee.property.name=/^toLocale(Date|Time)?String$/]:matches([arguments.length=0], [arguments.0.type="Identifier"][arguments.0.name="undefined"])':
                    node => {
                        context.report({
                            node,
                            message: "This is in the browser's language. Pass LOCALE from '@/components/format'.",
                        });
                    },
            }),
        }),
        'limit-with-message': defineRule({
            create: context => ({
                'CallExpression[callee.property.name=/^(min|max)$/][callee.object.type="CallExpression"][arguments.length=1]':
                    node => {
                        context.report({
                            node,
                            message: "Say what is wrong in the second argument: Zod's own text is not for users.",
                        });
                    },
            }),
        }),
    },
});

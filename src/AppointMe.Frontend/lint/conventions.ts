import type { ESTree } from 'vite-plus/lint/plugins';
import { definePlugin, defineRule } from 'vite-plus/lint/plugins';

const SCHEMA_FIELD = 'VariableDeclarator[id.name="formSchema"] > CallExpression > ObjectExpression > Property';

const propertyName = (node: ESTree.Node) =>
    node.type === 'Property' && node.key.type === 'Identifier' ? node.key.name : '';

const controllerName = (node: ESTree.Node) => {
    const attributes = node.type === 'JSXElement' ? node.openingElement.attributes : [];
    for (const attribute of attributes) {
        if (attribute.type === 'JSXAttribute' && attribute.name.name === 'name') {
            return attribute.value?.type === 'Literal' ? String(attribute.value.value) : '';
        }
    }
    return '';
};

const CLASS_NAMES: [RegExp, string][] = [
    [
        /(^|[\s:])(bg|text|border|ring|outline|divide|fill|stroke|from|via|to|shadow)-(slate|gray|zinc|neutral|stone|red|orange|amber|yellow|lime|green|emerald|teal|cyan|sky|blue|indigo|violet|purple|fuchsia|pink|rose)-\d/,
        'Use a colour of the theme: `text-muted-foreground`, `text-success`, `bg-destructive/10`.',
    ],
    [/(^|[\s:])h-(\S+) w-\2(?!\S)/, 'Width and height are the same: `size-8`.'],
    [/(^|[\s:])space-[xy]-/, 'Put the distance on the parent: `flex flex-col gap-4`.'],
    [/(^|[\s:])(min-)?h-(screen|dvh|lvh|\[\d+[dls]?vh\])/, 'A page that fills the screen is `min-h-svh`.'],
];

const WORDS: [RegExp, string][] = [
    [/\.\.\./, 'Write `…`, one character.'],
    [/\bcanceled\b/i, 'Write "cancelled".'],
    [/\btimezones?\b/i, 'Write "time zone".'],
    [/\bclients?\b/i, 'Say "customer".'],
    [/\bproviders?\b/i, 'Say "staff member".'],
    [/\bemployees?\b/i, 'Say "team member".'],
];

const textOf = (node: ESTree.Node) => {
    if (node.type === 'TemplateElement') {
        return node.value.raw;
    }
    return (node.type === 'Literal' || node.type === 'JSXText') && typeof node.value === 'string' ? node.value : '';
};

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
        'interface-name': defineRule({
            create: context => ({
                'TSInterfaceDeclaration[id.name=/^I[A-Z][a-z]/]': node => {
                    context.report({ node, message: 'No I in front of the name: `ModalProps`, not `IModalProps`.' });
                },
            }),
        }),
        'react-context': defineRule({
            create: context => ({
                'CallExpression[callee.name="useContext"]': node => {
                    context.report({ node, message: 'Read a context with `use(…)`.' });
                },
                'JSXOpeningElement > JSXMemberExpression[property.name="Provider"]': node => {
                    context.report({ node, message: 'Render the context itself: `<ThemeContext value={…}>`.' });
                },
                'CallExpression[callee.name="createContext"]:not([arguments.0.raw="null"])': node => {
                    context.report({
                        node,
                        message:
                            'Start with `createContext<… | null>(null)`, and let the hook say which provider is missing.',
                    });
                },
            }),
        }),
        'context-files': defineRule({
            create: context => ({
                'CallExpression[callee.name="createContext"]': node => {
                    if (!/[\\/]use-[\w-]+\.ts$/.test(context.filename)) {
                        context.report({ node, message: 'A context is in the file of its hook: `use-theme.ts`.' });
                    }
                },
                'ExportNamedDeclaration > VariableDeclaration > VariableDeclarator[id.name=/^[A-Z]\\w*Provider$/]':
                    node => {
                        if (!context.filename.endsWith('-provider.tsx')) {
                            context.report({
                                node,
                                message: 'A provider has a file of its own: `theme-provider.tsx`.',
                            });
                        }
                    },
            }),
        }),
        'action-folders': defineRule({
            create: context => {
                const [, folder, action] =
                    /[\\/]app[\\/].*?([\w-]+)[\\/]([\w-]+)-dialog\.tsx$/.exec(context.filename) ?? [];
                if (!action) {
                    return {};
                }

                return {
                    Program: node => {
                        if (folder !== action) {
                            context.report({ node, message: `The folder of this action is \`${action}/\`.` });
                        }
                    },
                    'Property[key.name=/^mutate(Async)?$/] > Identifier.value': node => {
                        if (node.type !== 'Identifier') {
                            return;
                        }
                        const operation = node.name.replace(/[A-Z]/g, letter => `-${letter.toLowerCase()}`);
                        if (operation !== action) {
                            context.report({
                                node,
                                message: `Name the action after its operation: \`${operation}/${operation}-dialog.tsx\`.`,
                            });
                        }
                    },
                };
            },
        }),
        'query-name': defineRule({
            create: context => ({
                'VariableDeclarator[init.callee.name=/^useGet[A-Z]/] > ObjectPattern > Property[key.name="data"][value.name=/^(data|response|result)$/]':
                    node => {
                        context.report({
                            node,
                            message: 'Say what the data is: `data: customer`, or `data: customersResponse`.',
                        });
                    },
            }),
        }),
        'mutation-name': defineRule({
            create: context => ({
                VariableDeclarator: node => {
                    if (node.id.type !== 'ObjectPattern' || node.init?.type !== 'CallExpression') {
                        return;
                    }
                    const hook = node.init.callee.type === 'Identifier' ? node.init.callee.name : '';
                    const operation = hook.charAt(3).toLowerCase() + hook.slice(4);
                    for (const property of node.id.properties) {
                        if (
                            property.type === 'Property' &&
                            property.key.type === 'Identifier' &&
                            /^mutate(Async)?$/.test(property.key.name) &&
                            property.value.type === 'Identifier' &&
                            property.value.name !== operation
                        ) {
                            context.report({
                                node: property,
                                message: `Call it like the operation: \`${property.key.name}: ${operation}\`.`,
                            });
                        }
                    }
                },
            }),
        }),
        'mutate-only': defineRule({
            create: context => {
                const throwing = new Set<string>();
                const message =
                    'Use `mutate`: `mutateAsync` throws, and only `runForEach` catches that. A toast goes into `onSuccess` of the hook, what the page does next into `onSuccess` of the call.';

                return {
                    'Property[key.name="mutateAsync"] > Identifier.value': node => {
                        if (node.type === 'Identifier') {
                            throwing.add(node.name);
                        }
                    },
                    ':not(Property) > Identifier:not(CallExpression[callee.name="runForEach"] Identifier)': node => {
                        if (node.type === 'Identifier' && (throwing.has(node.name) || node.name === 'mutateAsync')) {
                            context.report({ node, message });
                        }
                    },
                };
            },
        }),
        'hooks-first': defineRule({
            create: context => ({
                'VariableDeclaration:has(> VariableDeclarator[id.name=/^handle[A-Z]/][init.type="ArrowFunctionExpression"]) ~ VariableDeclaration:has(> VariableDeclarator[init.callee.name=/^use[A-Z]/])':
                    node => {
                        context.report({ node, message: 'Hooks come first, then the handlers.' });
                    },
            }),
        }),
        'named-handlers': defineRule({
            create: context => ({
                'JSXAttribute[name.name=/^on[A-Z]/] > JSXExpressionContainer > ArrowFunctionExpression[async=true][body.type="BlockStatement"]':
                    node => {
                        context.report({ node, message: 'Give the action a name above the JSX: `handleDelete`.' });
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
        'form-errors': defineRule({
            create: context => {
                let form: ESTree.Node | null = null;
                let catchesError = false;
                let showsError = false;

                return {
                    'CallExpression[callee.name="useForm"]': node => {
                        form = node;
                    },
                    'CallExpression[callee.name="showFormError"]': () => {
                        catchesError = true;
                    },
                    'JSXOpeningElement[name.name="FieldError"] MemberExpression[object.property.name="errors"][property.name="root"]':
                        () => {
                            showsError = true;
                        },
                    'Program:exit': () => {
                        if (form && !(catchesError && showsError)) {
                            context.report({
                                node: form,
                                message:
                                    'A form shows why it was refused: `onError: error => showFormError(error, setError)`, and `formState.errors.root` in a <FieldError> below the fields.',
                            });
                        }
                    },
                };
            },
        }),
        'form-setup': defineRule({
            create: context => {
                const fields = new Set<string>();

                return {
                    [SCHEMA_FIELD]: node => {
                        fields.add(propertyName(node));
                    },
                    'CallExpression[callee.name="zodResolver"]:not([arguments.0.name="formSchema"])': node => {
                        context.report({ node, message: 'The schema of a form is `formSchema`.' });
                    },
                    'CallExpression[callee.name="useForm"]:not([typeArguments.params.0.typeName.name="FormValues"])':
                        node => {
                            context.report({
                                node,
                                message:
                                    'Name the values of the form: `type FormValues = z.infer<typeof formSchema>`, `useForm<FormValues>`.',
                            });
                        },
                    'CallExpression[callee.name="useForm"] > ObjectExpression > Property[key.name="mode"]': node => {
                        context.report({ node, message: 'Every form checks its fields on submit: leave out `mode`.' });
                    },
                    'CallExpression[callee.name="useForm"] > ObjectExpression > Property[key.name="defaultValues"] > ObjectExpression':
                        node => {
                            if (node.type !== 'ObjectExpression') {
                                return;
                            }
                            const listed = new Set(node.properties.map(propertyName));
                            const missing = [...fields].filter(field => !listed.has(field));
                            if (missing.length > 0) {
                                context.report({ node, message: `Give every field a value: ${missing.join(', ')}.` });
                            }
                        },
                };
            },
        }),
        'form-fields': defineRule({
            create: context => {
                const isRequired = new Map<string, boolean>();
                let hasMark = false;
                const invalidAttributes = new Set<string>();

                return {
                    [SCHEMA_FIELD]: node => {
                        isRequired.set(propertyName(node), true);
                    },
                    [`${SCHEMA_FIELD}[value.callee.property.name=/^(optional|nullable|nullish|or)$/]`]: node => {
                        isRequired.set(propertyName(node), false);
                    },
                    'JSXElement[openingElement.name.name="Controller"]': () => {
                        hasMark = false;
                        invalidAttributes.clear();
                    },
                    'JSXOpeningElement[name.name="RequiredMark"]': () => {
                        hasMark = true;
                    },
                    'JSXAttribute[name.name="data-invalid"]': () => {
                        invalidAttributes.add('data-invalid');
                    },
                    'JSXAttribute[name.name="aria-invalid"]': () => {
                        invalidAttributes.add('aria-invalid');
                    },
                    'JSXElement[openingElement.name.name="Controller"]:exit': node => {
                        const name = controllerName(node);
                        if (invalidAttributes.size < 2) {
                            context.report({
                                node,
                                message:
                                    'An invalid field is red: `data-invalid={fieldState.invalid}` on the <Field>, `aria-invalid={fieldState.invalid}` on the control.',
                            });
                        }
                        if (isRequired.has(name) && isRequired.get(name) !== hasMark) {
                            context.report({
                                node,
                                message: hasMark
                                    ? `\`${name}\` can be left empty: no <RequiredMark /> on its label.`
                                    : `\`${name}\` is required: put a <RequiredMark /> on its label.`,
                            });
                        }
                    },
                    'JSXAttribute[name.name="type"][value.value="email"]': node => {
                        context.report({
                            node,
                            message:
                                'Use <EmailInput>: the browser stops the submit before the form can say what is wrong.',
                        });
                    },
                    'JSXOpeningElement[name.name="form"] > JSXAttribute[name.name="noValidate"]': node => {
                        context.report({
                            node,
                            message: 'Leave out `noValidate`: a half-typed date would be sent as an empty one.',
                        });
                    },
                    'LogicalExpression[left.object.name="fieldState"][left.property.name="error"]': node => {
                        context.report({ node, message: 'Write `fieldState.invalid && <FieldError … />`.' });
                    },
                };
            },
        }),
        'submit-button': defineRule({
            create: context => ({
                'JSXAttribute[name.name="type"][value.value="submit"]': node => {
                    if (!/[\\/]submit-button\.tsx$/.test(context.filename)) {
                        context.report({ node, message: 'Submit a form with <SubmitButton>.' });
                    }
                },
                'MemberExpression[object.name="formState"][property.name="isSubmitting"]': node => {
                    context.report({
                        node,
                        message:
                            'Use `isPending` of the mutation: `mutate` returns at once, so the form is done too early.',
                    });
                },
            }),
        }),
        'class-names': defineRule({
            create: context => ({
                ':matches(Literal, TemplateElement)': node => {
                    for (const [pattern, message] of CLASS_NAMES) {
                        if (pattern.test(textOf(node))) {
                            context.report({ node, message });
                        }
                    }
                },
                'JSXAttribute[name.name="className"] > JSXExpressionContainer > TemplateLiteral': node => {
                    context.report({ node, message: "Join class names with `cn('…', isActive && '…')`." });
                },
                'JSXOpeningElement[name.name="h1"]:not(:has(Literal[value=/text-2xl font-semibold tracking-tight/]))':
                    node => {
                        context.report({
                            node,
                            message: 'The heading of a page is `text-2xl font-semibold tracking-tight`.',
                        });
                    },
            }),
        }),
        wording: defineRule({
            create: context => ({
                ':matches(Literal, TemplateElement, JSXText)': node => {
                    const text = textOf(node);
                    // Anything else is a key, an address or a name in the code.
                    const isForUsers = node.type === 'JSXText' || /^[A-Z]|\S \S/.test(text);
                    for (const [pattern, message] of WORDS) {
                        if (isForUsers && pattern.test(text)) {
                            context.report({ node, message });
                        }
                    }
                },
            }),
        }),
        'success-message': defineRule({
            create: context => {
                const check = (node: ESTree.Node) => {
                    const value = node.type === 'Property' ? node.value : node;
                    const last = value.type === 'TemplateLiteral' ? value.quasis.at(-1) : value;
                    if (!last || (last.type !== 'Literal' && last.type !== 'TemplateElement')) {
                        return;
                    }
                    if (!textOf(last).endsWith('.') || textOf(last).includes('successfully')) {
                        context.report({
                            node,
                            message: 'Say what happened in a sentence, without "successfully": `Customer created.`',
                        });
                    }
                };

                return {
                    'CallExpression[callee.object.name="toast"] > ObjectExpression:has(> Property[value.value="success"]) > Property[key.name="title"]':
                        check,
                    'CallExpression[callee.name="runForEach"] > ObjectExpression > Property[key.name="success"]': check,
                };
            },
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

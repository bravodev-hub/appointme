import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import {
    CodeBlock,
    CodeBlockActions,
    CodeBlockContent,
    CodeBlockCopyButton,
    CodeBlockLine,
} from '@/components/ui/code-block';
import { Collapsible, CollapsibleContent, CollapsibleTrigger } from '@/components/ui/collapsible';
import type { OwnFrame } from '@/lib/describe-error';
import type { LoggedError } from '@/lib/error-log';
import { errorLog, useErrorLog } from '@/lib/error-log';
import { STORAGE_KEYS } from '@/lib/storage-keys';
import { cn } from 'cn';
import { ChevronUpIcon, ListXIcon, MinusIcon, SquareTerminalIcon } from 'lucide-react';
import { useState } from 'react';

// Vite's development server opens the file in the editor that is running. If there are several, set LAUNCH_EDITOR.
const openInEditor = ({ file, line }: OwnFrame) =>
    fetch(`/__open-in-editor?file=${encodeURIComponent(line ? `${file}:${line}` : file)}`);

const FrameLine = ({ frame }: { frame: OwnFrame }) => (
    <CodeBlockLine className='text-muted-foreground'>
        {` ❯ ${frame.method} `}
        <Button
            variant='link'
            title={`Open ${frame.file} in the editor`}
            className='text-foreground h-auto p-0 text-xs font-normal'
            onClick={() => openInEditor(frame)}
        >
            {frame.file.split(/[\\/]/).at(-1)}
            {frame.line && `:${frame.line}`}
        </Button>
    </CodeBlockLine>
);

const ErrorEntry = ({ error: { request, message, trace, full } }: { error: LoggedError }) => {
    const [isFull, setIsFull] = useState(false);
    const hiddenLines = trace.filter(line => !line.frame).length;

    return (
        // The space below the last error keeps its copy button clear of the React Query Devtools button.
        <CodeBlock size='sm' className='rounded-none border-0 border-b last:border-b-0 last:pb-8'>
            <CodeBlockActions>
                <CodeBlockCopyButton value={full} />
            </CodeBlockActions>
            <CodeBlockContent wrap={!isFull} className='data-wrap:wrap-anywhere'>
                {request && (
                    <CodeBlockLine className='text-muted-foreground'>
                        $ {request.address} {request.status}
                    </CodeBlockLine>
                )}
                <CodeBlockLine>
                    <span className='text-destructive'>ERROR </span>
                    {message}
                </CodeBlockLine>
                {trace.map(({ text, frame }, index) =>
                    frame ? (
                        <FrameLine key={index} frame={frame} />
                    ) : (
                        isFull && (
                            <CodeBlockLine key={index} className='text-muted-foreground'>
                                {text}
                            </CodeBlockLine>
                        )
                    ),
                )}
                {hiddenLines > 0 && (
                    <CodeBlockLine>
                        <Button
                            variant='link'
                            className='text-muted-foreground h-auto p-0 text-xs font-normal'
                            onClick={() => setIsFull(!isFull)}
                        >
                            {isFull ? '- show less' : `+ ${hiddenLines} more lines`}
                        </Button>
                    </CodeBlockLine>
                )}
            </CodeBlockContent>
        </CodeBlock>
    );
};

/** Shows unexpected errors at the bottom of every page, for developers. */
export const ErrorDock = () => {
    const errors = useErrorLog();
    const [isOpen, setIsOpen] = useState(() => localStorage.getItem(STORAGE_KEYS.errorDock) === 'open');

    const changeOpen = (open: boolean) => {
        setIsOpen(open);
        localStorage.setItem(STORAGE_KEYS.errorDock, open ? 'open' : 'closed');
    };

    const height = isOpen ? '18rem' : '2.0625rem';

    return (
        <Collapsible
            open={isOpen}
            onOpenChange={changeOpen}
            style={{ height }}
            className='bg-background sticky bottom-0 z-20 flex flex-col border-t font-mono text-xs md:in-[:has([data-slot=sidebar][data-state=collapsed])]:ml-12 md:in-[:has([data-slot=sidebar][data-state=expanded])]:ml-64'
        >
            {/* Pages that fill the screen leave room for the dock, so that it doesn't make them scroll. */}
            <style>{`.min-h-svh { min-height: calc(100svh - ${height}); }`}</style>
            {/* The whole bar opens and closes the dock. The button of the React Query Devtools floats over its right end. */}
            <div className='text-muted-foreground relative'>
                <CollapsibleTrigger
                    render={
                        <Button
                            variant='ghost'
                            size='sm'
                            className={cn(
                                'w-full justify-start rounded-none text-xs font-normal hover:bg-transparent has-data-[icon=inline-start]:pl-3 active:not-aria-[haspopup]:translate-y-0 aria-expanded:bg-transparent dark:hover:bg-transparent',
                                isOpen ? 'has-data-[icon=inline-end]:pr-3' : 'has-data-[icon=inline-end]:pr-17',
                            )}
                        />
                    }
                >
                    <SquareTerminalIcon data-icon='inline-start' />
                    Errors
                    <Badge variant='secondary'>{errors.length}</Badge>
                    {isOpen ? (
                        <MinusIcon data-icon='inline-end' className='ml-auto' />
                    ) : (
                        <ChevronUpIcon data-icon='inline-end' className='ml-auto' />
                    )}
                </CollapsibleTrigger>
                <Button
                    variant='ghost'
                    size='icon-sm'
                    title='Clear errors'
                    className={cn('absolute top-0', isOpen ? 'right-9' : 'right-23')}
                    disabled={errors.length === 0}
                    onClick={errorLog.clear}
                >
                    <ListXIcon />
                </Button>
            </div>
            <CollapsibleContent className='min-h-0 flex-1 overflow-auto border-t'>
                {errors.length === 0 && <p className='text-muted-foreground px-3 pt-3 pb-8'>No errors.</p>}
                {errors.map(error => (
                    <ErrorEntry key={error.key} error={error} />
                ))}
            </CollapsibleContent>
        </Collapsible>
    );
};

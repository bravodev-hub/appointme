import { Input } from '@/components/ui/input';
import type { ComponentProps } from 'react';

/** Behaves like `type='email'`, except that the form checks the address: the browser would stop the submit with a message of its own. */
export const EmailInput = (props: ComponentProps<typeof Input>) => (
    <Input
        inputMode='email'
        autoComplete='email'
        autoCapitalize='none'
        autoCorrect='off'
        spellCheck={false}
        {...props}
    />
);

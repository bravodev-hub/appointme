import { Button } from '@/components/ui/button';
import { Spinner } from '@/components/ui/spinner';
import type { ComponentProps } from 'react';

interface SubmitButtonProps extends ComponentProps<typeof Button> {
    isSubmitting: boolean;
    submittingLabel: string;
}

export const SubmitButton = ({ isSubmitting, submittingLabel, disabled, children, ...props }: SubmitButtonProps) => (
    <Button type='submit' disabled={disabled || isSubmitting} {...props}>
        {isSubmitting ? (
            <>
                <Spinner />
                {submittingLabel}
            </>
        ) : (
            children
        )}
    </Button>
);

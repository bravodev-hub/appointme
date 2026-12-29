import { Button } from '@/components/ui/button';
import { FieldError } from '@/components/ui/field';

interface FieldLoadErrorProps {
    message: string;
    onRetry: () => void;
}

/** For a field whose options could not be loaded. */
export const FieldLoadError = ({ message, onRetry }: FieldLoadErrorProps) => (
    <FieldError className='flex items-center gap-2'>
        {message}
        <Button type='button' variant='outline' size='xs' onClick={onRetry}>
            Retry
        </Button>
    </FieldError>
);

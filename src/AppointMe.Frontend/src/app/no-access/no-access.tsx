import { Empty, EmptyDescription, EmptyHeader, EmptyMedia, EmptyTitle } from '@/components/ui/empty';
import { LockIcon } from 'lucide-react';

export const NoAccess = () => (
    <Empty>
        <EmptyHeader>
            <EmptyMedia variant='icon'>
                <LockIcon />
            </EmptyMedia>
            <EmptyTitle>You don&apos;t have access to this page</EmptyTitle>
            <EmptyDescription>
                Your role doesn&apos;t include it. An owner of the company can change that.
            </EmptyDescription>
        </EmptyHeader>
    </Empty>
);

import { Empty, EmptyContent, EmptyDescription, EmptyHeader, EmptyTitle } from '@/components/ui/empty';
import { Link } from 'react-router';

export const NotFound = () => {
    return (
        <Empty>
            <EmptyHeader>
                <EmptyTitle>404 - Not Found</EmptyTitle>
                <EmptyDescription>The page you&apos;re looking for doesn&apos;t exist.</EmptyDescription>
            </EmptyHeader>
            <EmptyContent>
                <EmptyDescription>
                    <Link to='/'>Go to the start page</Link>
                </EmptyDescription>
            </EmptyContent>
        </Empty>
    );
};

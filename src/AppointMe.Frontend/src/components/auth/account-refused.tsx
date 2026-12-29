import { useLogOut } from './use-log-out';
import { Button } from '@/components/ui/button';
import { Empty, EmptyContent, EmptyDescription, EmptyHeader, EmptyMedia, EmptyTitle } from '@/components/ui/empty';
import { UserXIcon } from 'lucide-react';

export const AccountRefused = ({ reason }: { reason?: string }) => {
    const { logOut, isPending } = useLogOut();

    return (
        <div className='flex min-h-screen items-center justify-center p-6'>
            <Empty className='max-w-md'>
                <EmptyHeader>
                    <EmptyMedia variant='icon'>
                        <UserXIcon />
                    </EmptyMedia>
                    <EmptyTitle>You can&apos;t use this account</EmptyTitle>
                    <EmptyDescription>
                        {reason && `${reason}. `}
                        Ask your administrator to fix it, or log out and sign in with another account.
                    </EmptyDescription>
                </EmptyHeader>
                <EmptyContent>
                    <Button onClick={logOut} disabled={isPending}>
                        Log out
                    </Button>
                </EmptyContent>
            </Empty>
        </div>
    );
};

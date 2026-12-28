import { useAcceptInvitation, useGetPendingInvitations } from '@/api/client';
import { type PendingInvitationDto } from '@/api/client.schemas';
import { useCurrentUser, useSwitchCompany } from '@/components/auth';
import { ErrorWidget } from '@/components/error/error-widget';
import { Badge, Button, Spinner } from '@/components/ui';
import { Card, CardDescription, CardFooter, CardHeader, CardTitle } from '@/components/ui/card';
import { toast } from '@/components/ui/toast';
import { GalleryVerticalEnd } from 'lucide-react';
import { useState } from 'react';
import { Link, useNavigate } from 'react-router';

export const Invitations = () => {
    const navigate = useNavigate();
    const { hasMembership } = useCurrentUser();
    const switchCompany = useSwitchCompany();

    const { data, isLoading, isError, refetch } = useGetPendingInvitations();
    const { mutateAsync: acceptInvitation } = useAcceptInvitation();
    const [acceptingId, setAcceptingId] = useState<string | null>(null);

    if (isLoading) {
        return (
            <div className='flex min-h-svh items-center justify-center'>
                <Spinner className='size-8' />
            </div>
        );
    }

    if (isError) {
        return (
            <div className='flex min-h-svh items-center justify-center p-6'>
                <ErrorWidget title='Failed to load invitations' onRetry={() => refetch()} />
            </div>
        );
    }

    const invitations = data?.invitations ?? [];

    const handleAccept = async (invitation: PendingInvitationDto) => {
        setAcceptingId(invitation.id);
        try {
            await acceptInvitation({ id: invitation.id });
            toast.add({ type: 'success', title: 'Invitation accepted' });
            switchCompany(invitation.companyId);
            void navigate('/', { replace: true });
        } finally {
            setAcceptingId(null);
        }
    };

    return (
        <div className='bg-muted flex min-h-svh flex-col items-center justify-center gap-6 p-6 md:p-10'>
            <div className='flex w-full max-w-md flex-col gap-6'>
                <a href='#' className='flex items-center gap-2 self-center font-medium'>
                    <div className='bg-primary text-primary-foreground flex size-6 items-center justify-center rounded-md'>
                        <GalleryVerticalEnd className='size-4' />
                    </div>
                    <span className='font-extralight'>
                        Appoint<span className='font-semibold'>Me</span>
                    </span>
                </a>
                <h1 className='text-center text-2xl font-bold'>Pending Invitations</h1>
                <p className='text-muted-foreground text-center text-sm'>
                    You have been invited to join the following companies.
                </p>
                <div className='flex flex-col gap-4'>
                    {invitations.map(invitation => (
                        <Card key={invitation.id}>
                            <CardHeader>
                                <CardTitle>{invitation.companyName}</CardTitle>
                                <CardDescription>
                                    <div className='flex gap-1'>
                                        {invitation.roles.map(role => (
                                            <Badge key={role} variant='secondary'>
                                                {role}
                                            </Badge>
                                        ))}
                                    </div>
                                </CardDescription>
                            </CardHeader>
                            <CardFooter>
                                <Button
                                    className='w-full'
                                    onClick={() => handleAccept(invitation)}
                                    disabled={acceptingId !== null}
                                >
                                    {acceptingId === invitation.id ? (
                                        <>
                                            <Spinner />
                                            Accepting…
                                        </>
                                    ) : (
                                        'Accept invitation'
                                    )}
                                </Button>
                            </CardFooter>
                        </Card>
                    ))}
                </div>
                {hasMembership && (
                    <Button variant='ghost' render={<Link to='/appointments' />} nativeButton={false}>
                        Not now
                    </Button>
                )}
            </div>
        </div>
    );
};

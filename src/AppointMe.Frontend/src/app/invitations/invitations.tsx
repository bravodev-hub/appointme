import { useAcceptInvitation, useGetPendingInvitations } from '@/api/client';
import type { PendingInvitationDto } from '@/api/client.schemas';
import { useCurrentUser, useSwitchCompany } from '@/components/auth';
import { Brand } from '@/components/brand';
import { FullScreenSpinner } from '@/components/loading';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Card, CardDescription, CardFooter, CardHeader, CardTitle } from '@/components/ui/card';
import { Spinner } from '@/components/ui/spinner';
import { toast } from '@/components/ui/toast';
import { useState } from 'react';
import { Link, useNavigate } from 'react-router';

export const Invitations = () => {
    const navigate = useNavigate();
    const { hasMembership } = useCurrentUser();
    const switchCompany = useSwitchCompany();

    const { data: invitationsResponse } = useGetPendingInvitations({ query: { throwOnError: true } });
    const { mutateAsync: acceptInvitation } = useAcceptInvitation();
    const [acceptingId, setAcceptingId] = useState<string | null>(null);

    if (!invitationsResponse) {
        return <FullScreenSpinner />;
    }

    const handleAccept = async (invitation: PendingInvitationDto) => {
        setAcceptingId(invitation.id);
        try {
            await acceptInvitation({ id: invitation.id });
            toast.add({ type: 'success', title: 'Invitation accepted.' });
            switchCompany(invitation.companyId);
            void navigate('/', { replace: true });
        } finally {
            setAcceptingId(null);
        }
    };

    return (
        <div className='bg-muted flex min-h-svh flex-col items-center justify-center gap-6 p-6 md:p-10'>
            <div className='flex w-full max-w-md flex-col gap-6'>
                <div className='flex items-center gap-2 self-center'>
                    <Brand />
                </div>
                <h1 className='text-center text-2xl font-semibold tracking-tight'>Pending invitations</h1>
                <p className='text-muted-foreground text-center text-sm'>
                    You have been invited to join the following companies.
                </p>
                <div className='flex flex-col gap-4'>
                    {invitationsResponse.invitations.map(invitation => (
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

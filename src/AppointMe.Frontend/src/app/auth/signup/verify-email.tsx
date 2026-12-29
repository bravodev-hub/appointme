import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { FieldDescription } from '@/components/ui/field';
import { MailCheck } from 'lucide-react';
import { useLocation } from 'react-router';

export const VerifyEmail = () => {
    const state = useLocation().state as { email?: string } | null;
    const email = state?.email;

    return (
        <div className='flex min-h-svh items-center justify-center p-6'>
            <Card className='w-full max-w-md'>
                <CardHeader className='gap-3 text-center'>
                    <div className='bg-primary/10 mx-auto flex size-12 items-center justify-center rounded-full'>
                        <MailCheck className='text-primary size-6' />
                    </div>
                    <CardTitle className='text-2xl'>Check your email</CardTitle>
                    <CardDescription className='text-muted-foreground text-sm'>
                        We’ve started creating your account
                    </CardDescription>
                </CardHeader>
                <CardContent className='gap-6'>
                    <div className='flex flex-col gap-3 text-sm'>
                        <p>
                            We’ve sent an email
                            {email && (
                                <>
                                    {' '}
                                    to <span className='text-foreground font-medium'>{email}</span>
                                </>
                            )}
                            .
                        </p>
                        <p>Open the email and click the link to finish setting up your account and sign in.</p>
                    </div>

                    <FieldDescription className='px-6 text-center'>
                        Already have an account? <a href='/auth/login'>Sign in</a>
                    </FieldDescription>
                </CardContent>
            </Card>
        </div>
    );
};

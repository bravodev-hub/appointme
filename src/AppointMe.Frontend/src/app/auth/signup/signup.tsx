import { SignupForm } from './signup-form';
import Placeholder from '@/assets/placeholder.svg?react';
import { Brand } from '@/components/brand';

export const Signup = () => {
    return (
        <div className='grid min-h-svh lg:grid-cols-2'>
            <div className='flex flex-col gap-4 p-6 md:p-10'>
                <div className='flex justify-center gap-2 md:justify-start'>
                    <a href='/' className='flex items-center gap-2'>
                        <Brand />
                    </a>
                </div>
                <div className='flex flex-1 items-center justify-center'>
                    <div className='w-full max-w-xs'>
                        <SignupForm />
                    </div>
                </div>
            </div>
            <div className='bg-muted relative hidden lg:block'>
                <Placeholder className='absolute inset-0 size-full object-cover dark:brightness-[0.2] dark:grayscale' />
            </div>
        </div>
    );
};

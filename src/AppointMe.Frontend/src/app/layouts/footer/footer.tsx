import { APP_VERSION } from './version';
import { BrandName } from '@/components/brand';
import { FormattedDate } from '@/components/format';
import { useState } from 'react';

export const Footer = () => {
    const [now] = useState(() => new Date());

    return (
        <footer className='text-muted-foreground p-4 text-center text-xs'>
            © <FormattedDate date={now} format='year' /> <BrandName /> · {APP_VERSION}
        </footer>
    );
};

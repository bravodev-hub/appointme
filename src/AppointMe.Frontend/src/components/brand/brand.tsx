import { AppLogo } from './app-logo';

export const BrandName = () => (
    <span>
        Appoint<span className='font-semibold'>Me</span>
    </span>
);

/** The logo and the name. Its parent places them next to each other. */
export const Brand = () => (
    <>
        <AppLogo className='size-5.5! shrink-0' />
        <BrandName />
    </>
);

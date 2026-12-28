import { useIsFetching } from '@tanstack/react-query';

/** Shows on every page that data is being loaded, also when the page still shows the old data. */
export const LoadingBar = () => {
    const isFetching = useIsFetching() > 0;

    return (
        isFetching && (
            <div role='progressbar' aria-label='Loading' className='fixed inset-x-0 top-0 z-50 h-0.5 overflow-hidden'>
                <div className='animate-loading-bar bg-primary h-full w-1/3' />
            </div>
        )
    );
};

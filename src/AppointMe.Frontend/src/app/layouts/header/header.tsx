import { CompanySelector } from './company-selector';
import { useBreadcrumbs } from './use-breadcrumbs';
import { ModeToggle } from '@/components/theme';
import {
    Breadcrumb,
    BreadcrumbItem,
    BreadcrumbLink,
    BreadcrumbList,
    BreadcrumbPage,
    BreadcrumbSeparator,
} from '@/components/ui/breadcrumb';
import { Separator } from '@/components/ui/separator';
import { SidebarTrigger } from '@/components/ui/sidebar';
import { Fragment } from 'react';
import { Link } from 'react-router';

export const Header = () => {
    const breadcrumbs = useBreadcrumbs();

    return (
        <header className='flex h-16 shrink-0 items-center gap-2 border-b px-4'>
            <SidebarTrigger className='-ml-1' />
            <Separator orientation='vertical' className='mr-2 data-vertical:h-4 data-vertical:self-auto' />
            <Breadcrumb>
                <BreadcrumbList>
                    {breadcrumbs.map((crumb, index) => (
                        <Fragment key={crumb.title}>
                            {index > 0 && <BreadcrumbSeparator />}
                            <BreadcrumbItem>
                                {index < breadcrumbs.length - 1 ? (
                                    <BreadcrumbLink render={crumb.url ? <Link to={crumb.url} /> : <span />}>
                                        {crumb.title}
                                    </BreadcrumbLink>
                                ) : (
                                    <BreadcrumbPage>{crumb.title}</BreadcrumbPage>
                                )}
                            </BreadcrumbItem>
                        </Fragment>
                    ))}
                </BreadcrumbList>
            </Breadcrumb>
            <div className='ml-auto flex h-5 items-center gap-4 text-sm'>
                <CompanySelector />
                <Separator orientation='vertical' />
                <ModeToggle />
            </div>
        </header>
    );
};

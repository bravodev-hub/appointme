import { Footer } from './footer';
import { Header } from './header';
import { LoadingBar } from './loading-bar';
import { PageAccess } from './page-access';
import { AppSidebar } from './sidebar';
import { SidebarInset, SidebarProvider } from '@/components/ui/sidebar';

export const Layout = () => {
    return (
        <div className='bg-muted flex min-h-svh flex-col'>
            <LoadingBar />
            <main className='flex-1'>
                <SidebarProvider>
                    <AppSidebar />
                    <SidebarInset>
                        <Header />
                        <div className='flex min-h-0 flex-1 flex-col gap-4 overflow-auto p-4'>
                            <PageAccess />
                        </div>
                        <Footer />
                    </SidebarInset>
                </SidebarProvider>
            </main>
        </div>
    );
};

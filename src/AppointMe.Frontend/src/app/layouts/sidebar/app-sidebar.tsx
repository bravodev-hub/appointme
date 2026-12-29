import { navData } from './nav-data';
import { NavMain } from './nav-main';
import { NavUser } from './nav-user';
import { Brand } from '@/components/brand';
import {
    Sidebar,
    SidebarContent,
    SidebarFooter,
    SidebarHeader,
    SidebarMenu,
    SidebarMenuButton,
    SidebarMenuItem,
    useSidebar,
} from '@/components/ui/sidebar';
import type { ComponentProps } from 'react';
import { Link } from 'react-router';

export const AppSidebar = ({ ...props }: ComponentProps<typeof Sidebar>) => {
    const { isMobile, setOpenMobile } = useSidebar();

    return (
        <Sidebar collapsible='icon' {...props}>
            <SidebarHeader>
                <SidebarMenu>
                    <SidebarMenuItem>
                        <SidebarMenuButton
                            className='text-base data-[slot=sidebar-menu-button]:p-1.5!'
                            render={<Link to='/' onClick={() => isMobile && setOpenMobile(false)} />}
                        >
                            <Brand />
                        </SidebarMenuButton>
                    </SidebarMenuItem>
                </SidebarMenu>
            </SidebarHeader>
            <SidebarContent>
                <NavMain items={navData.navMain} />
                <NavMain items={navData.navSettings} label='Settings' separated />
                <NavMain items={navData.navAdmin} label='Administration' separated />
            </SidebarContent>
            <SidebarFooter>
                <NavUser />
            </SidebarFooter>
        </Sidebar>
    );
};

import type { PeriodPreset } from './use-dashboard-period';
import { PERIOD_LABELS } from './use-dashboard-period';
import type { StaffLoadDto } from '@/api/client.schemas';
import { Avatar, AvatarFallback } from '@/components/ui/avatar';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Empty, EmptyDescription, EmptyHeader, EmptyTitle } from '@/components/ui/empty';
import { Skeleton } from '@/components/ui/skeleton';
import { cn } from '@/lib/utils';

interface StaffLoadProps {
    staffLoad: StaffLoadDto[] | undefined;
    preset: PeriodPreset;
}

const initialsFor = (name: string): string =>
    name
        .split(' ')
        .filter(part => part.length > 0)
        .map(part => part[0])
        .slice(0, 2)
        .join('')
        .toUpperCase();

// Monochrome ramp for row bars — same token, stepped opacity.
const STAFF_BAR_OPACITY = [1, 0.8, 0.65, 0.5, 0.4];

const utilizationClass = (percent: number): string => {
    if (percent >= 90) {
        return 'text-destructive';
    }
    if (percent >= 75) {
        return 'text-success';
    }
    return 'text-muted-foreground';
};

export const StaffLoad = ({ staffLoad, preset }: StaffLoadProps) => {
    if (!staffLoad) {
        return <Skeleton className='h-[260px] sm:h-[300px]' />;
    }

    const max = Math.max(...staffLoad.map(staff => staff.bookings), 1);

    return (
        <Card className='min-w-0 gap-4 py-4 sm:gap-6 sm:py-6'>
            <CardHeader className='flex flex-wrap items-baseline justify-between gap-x-2 px-4 sm:px-6'>
                <CardTitle className='truncate text-sm'>Bookings by staff member</CardTitle>
                <span className='text-muted-foreground/70 shrink-0 text-xs'>{PERIOD_LABELS[preset]}</span>
            </CardHeader>
            <CardContent className='flex flex-col gap-3.5 px-4 sm:px-6'>
                {staffLoad.length === 0 && (
                    <Empty>
                        <EmptyHeader>
                            <EmptyTitle>No staff members yet</EmptyTitle>
                            <EmptyDescription>Add team members to see their booking load.</EmptyDescription>
                        </EmptyHeader>
                    </Empty>
                )}
                {staffLoad.map((staff, index) => {
                    const utilization =
                        staff.capacityMinutes > 0
                            ? Math.round((staff.bookedMinutes / staff.capacityMinutes) * 100)
                            : null;
                    return (
                        <div key={staff.providerId} className='flex items-center gap-2.5 sm:gap-3'>
                            <Avatar className='size-8 shrink-0'>
                                <AvatarFallback className='text-xs'>{initialsFor(staff.name)}</AvatarFallback>
                            </Avatar>
                            <div className='min-w-0 flex-1'>
                                <div className='mb-1 flex items-baseline justify-between gap-2'>
                                    <span className='truncate text-[13px] font-medium'>{staff.name}</span>
                                    <span className='flex shrink-0 items-baseline gap-2'>
                                        <span className='font-mono text-[13px] font-medium'>{staff.bookings}</span>
                                        {utilization != null && (
                                            <span
                                                className={cn('text-[11px] font-medium', utilizationClass(utilization))}
                                            >
                                                {utilization}% util
                                            </span>
                                        )}
                                    </span>
                                </div>
                                <div className='bg-muted h-1.5 overflow-hidden rounded-full'>
                                    <div
                                        className='bg-foreground h-full rounded-full transition-[width]'
                                        style={{
                                            width: `${(staff.bookings / max) * 100}%`,
                                            opacity: STAFF_BAR_OPACITY[index % STAFF_BAR_OPACITY.length],
                                        }}
                                    />
                                </div>
                            </div>
                        </div>
                    );
                })}
            </CardContent>
        </Card>
    );
};

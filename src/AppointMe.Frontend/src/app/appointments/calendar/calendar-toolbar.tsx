import type { ViewKey } from './calendar-config';
import { Can } from '@/components/auth';
import { FormattedDate, FormattedDateRange } from '@/components/format';
import { Button } from '@/components/ui/button';
import { Tabs, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { ChevronLeftIcon, ChevronRightIcon, PlusIcon } from 'lucide-react';

interface CalendarToolbarProps {
    initialView: ViewKey;
    range: { start: Date | string | number; end: Date | string | number } | null;
    /** Shown instead of the range where that doesn't fit. A month's range can begin in the month before. */
    month: Date | undefined;
    onToday: () => void;
    onPrev: () => void;
    onNext: () => void;
    onViewChange: (next: ViewKey) => void;
    onNew: () => void;
}

export const CalendarToolbar = ({
    initialView,
    range,
    month,
    onToday,
    onPrev,
    onNext,
    onViewChange,
    onNew,
}: CalendarToolbarProps) => (
    <div className='border-border bg-background -mx-4 -mt-4 flex min-h-13 shrink-0 flex-wrap items-center justify-between gap-x-3 gap-y-2 border-b px-5 py-1.5'>
        <div className='flex items-center gap-3'>
            <Button variant='outline' size='sm' onClick={onToday}>
                Today
            </Button>
            <div className='flex'>
                <Button variant='outline' size='sm' className='rounded-r-none' onClick={onPrev} aria-label='Previous'>
                    <ChevronLeftIcon />
                </Button>
                <Button
                    variant='outline'
                    size='sm'
                    className='-ml-px rounded-l-none'
                    onClick={onNext}
                    aria-label='Next'
                >
                    <ChevronRightIcon />
                </Button>
            </div>
            <FormattedDateRange
                from={range?.start}
                to={range?.end}
                className='ml-1 hidden text-[15px] font-medium sm:inline'
            />
            <FormattedDate date={month} format='monthShortYear' className='ml-1 text-[15px] font-medium sm:hidden' />
        </div>
        <div className='flex items-center gap-3'>
            <Tabs defaultValue={initialView}>
                <TabsList>
                    {(['day', 'week', 'month'] as const).map(view => (
                        <TabsTrigger key={view} value={view} className='capitalize' onClick={() => onViewChange(view)}>
                            {view}
                        </TabsTrigger>
                    ))}
                </TabsList>
            </Tabs>
            <Can permission='appointments:schedule'>
                <Button size='sm' onClick={onNew} aria-label='New appointment'>
                    <PlusIcon />
                    <span className='hidden sm:inline'>New appointment</span>
                </Button>
            </Can>
        </div>
    </div>
);

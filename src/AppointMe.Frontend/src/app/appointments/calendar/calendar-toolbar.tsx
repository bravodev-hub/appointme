import type { ViewKey } from './calendar-config';
import { VIEW_MAP } from './calendar-config';
import { CurrentPeriod } from './current-period';
import { Can } from '@/components/auth';
import { Button } from '@/components/ui/button';
import { Tabs, TabsList, TabsTrigger } from '@/components/ui/tabs';
import type { ViewApi } from '@fullcalendar/react';
import { ChevronLeftIcon, ChevronRightIcon, PlusIcon } from 'lucide-react';

interface CalendarToolbarProps {
    currentView: ViewApi | undefined;
    onToday: () => void;
    onPrev: () => void;
    onNext: () => void;
    onViewChange: (next: ViewKey) => void;
    onNew: () => void;
}

export const CalendarToolbar = ({
    currentView,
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
            {currentView && <CurrentPeriod view={currentView} />}
        </div>
        <div className='flex items-center gap-3'>
            <Tabs value={currentView?.type ?? null}>
                <TabsList>
                    {(['day', 'week', 'month'] as const).map(view => (
                        <TabsTrigger
                            key={view}
                            value={VIEW_MAP[view]}
                            className='capitalize'
                            onClick={() => onViewChange(view)}
                        >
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

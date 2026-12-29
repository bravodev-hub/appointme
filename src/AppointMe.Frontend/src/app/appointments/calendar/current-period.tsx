import { VIEW_MAP } from './calendar-config';
import { FormattedDate, FormattedDateRange } from '@/components/format';
import { cn } from '@/lib/utils';
import type { ViewApi } from '@fullcalendar/react';

/** The dates of the day or the week, or the month. On a phone it is always the month: the dates don't fit. */
export const CurrentPeriod = ({ view }: { view: ViewApi }) => {
    const isMonth = view.type === VIEW_MAP.month;

    return (
        <div className='ml-1 text-[15px] font-medium'>
            <FormattedDate date={view.currentStart} format='monthShortYear' className={cn(!isMonth && 'sm:hidden')} />
            {!isMonth && (
                <FormattedDateRange from={view.currentStart} to={view.currentEnd} className='hidden sm:inline' />
            )}
        </div>
    );
};

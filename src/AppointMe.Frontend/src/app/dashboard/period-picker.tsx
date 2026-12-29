import type { CompareMode, DashboardPeriod, PeriodPreset } from './use-dashboard-period';
import { PERIOD_LABELS, PERIOD_PRESETS } from './use-dashboard-period';
import { Button } from '@/components/ui/button';
import {
    DropdownMenu,
    DropdownMenuContent,
    DropdownMenuLabel,
    DropdownMenuRadioGroup,
    DropdownMenuRadioItem,
    DropdownMenuSeparator,
    DropdownMenuTrigger,
} from '@/components/ui/dropdown-menu';
import { CalendarIcon, ChevronDownIcon } from 'lucide-react';

interface PeriodPickerProps {
    period: DashboardPeriod;
}

export const PeriodPicker = ({ period }: PeriodPickerProps) => (
    <DropdownMenu>
        <DropdownMenuTrigger render={<Button variant='outline' size='sm' />}>
            <CalendarIcon />
            {PERIOD_LABELS[period.preset]}
            <span className='text-muted-foreground hidden font-mono text-xs font-normal sm:inline'>
                {period.rangeLabel}
            </span>
            <ChevronDownIcon className='text-muted-foreground' />
        </DropdownMenuTrigger>
        <DropdownMenuContent align='end' className='w-56'>
            <DropdownMenuRadioGroup
                value={period.preset}
                onValueChange={value => period.setPreset(value as PeriodPreset)}
            >
                <DropdownMenuLabel className='text-muted-foreground text-xs'>Period</DropdownMenuLabel>
                {PERIOD_PRESETS.map(preset => (
                    <DropdownMenuRadioItem key={preset} value={preset}>
                        {PERIOD_LABELS[preset]}
                    </DropdownMenuRadioItem>
                ))}
            </DropdownMenuRadioGroup>
            <DropdownMenuSeparator />
            <DropdownMenuRadioGroup
                value={period.compare}
                onValueChange={value => period.setCompare(value as CompareMode)}
            >
                <DropdownMenuLabel className='text-muted-foreground text-xs'>Compare to</DropdownMenuLabel>
                <DropdownMenuRadioItem value='previous'>Previous period</DropdownMenuRadioItem>
                <DropdownMenuRadioItem value='none'>No comparison</DropdownMenuRadioItem>
            </DropdownMenuRadioGroup>
        </DropdownMenuContent>
    </DropdownMenu>
);

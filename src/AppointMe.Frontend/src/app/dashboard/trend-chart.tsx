import { revenueForBucket } from './dummy-revenue';
import type { DashboardPeriod } from './use-dashboard-period';
import { PERIOD_LABELS } from './use-dashboard-period';
import { useGetNewCustomerStats } from '@/api/client';
import type { GetDashboardStatsResponse, TrendBucketDto } from '@/api/client.schemas';
import { useCurrentCompany, usePermission } from '@/components/auth';
import { ErrorWidget } from '@/components/error';
import { LOCALE } from '@/components/format';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { ChartContainer, ChartTooltip, ChartTooltipContent } from '@/components/ui/chart';
import { Empty, EmptyDescription, EmptyHeader, EmptyTitle } from '@/components/ui/empty';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Skeleton } from '@/components/ui/skeleton';
import { ToggleGroup, ToggleGroupItem } from '@/components/ui/toggle-group';
import { useIsMobile } from '@/hooks/use-mobile';
import { keepPreviousData } from '@tanstack/react-query';
import { useState } from 'react';
import { Bar, BarChart, CartesianGrid, XAxis, YAxis } from 'recharts';
import { Temporal } from 'temporal-polyfill';

type SeriesKey = 'appointments' | 'revenue' | 'cancellations' | 'newCustomers';

const SERIES_LABELS: Record<SeriesKey, string> = {
    appointments: 'Appointments',
    revenue: 'Revenue',
    cancellations: 'Cancellations',
    newCustomers: 'New customers',
};

interface TrendChartProps {
    stats: GetDashboardStatsResponse | undefined;
    period: DashboardPeriod;
}

// bucketStart is a plain calendar date from the backend (DateOnly, "2026-08-18").
const bucketLabel = (bucketStart: string, bucket: DashboardPeriod['bucket']): string => {
    const date = Temporal.PlainDate.from(bucketStart);
    if (bucket === 'day') {
        return `${date.toLocaleString(LOCALE, { weekday: 'short' })} ${date.day}`;
    }
    if (bucket === 'week') {
        return date.toLocaleString(LOCALE, { day: 'numeric', month: 'short' });
    }
    return date.toLocaleString(LOCALE, { month: 'short' });
};

// Narrow screens can't fit the full tick ("Mon 17"), so drop everything but the
// leading date part; month buckets are already short enough.
const shortBucketLabel = (bucketStart: string, bucket: DashboardPeriod['bucket']): string => {
    const date = Temporal.PlainDate.from(bucketStart);
    if (bucket === 'month') {
        return date.toLocaleString(LOCALE, { month: 'short' });
    }
    return date.toLocaleString(LOCALE, { day: 'numeric' });
};

const formatValue = (value: number, series: SeriesKey): string =>
    series === 'revenue' ? `£${value.toLocaleString(LOCALE)}` : value.toLocaleString(LOCALE);

export const TrendChart = ({ stats, period }: TrendChartProps) => {
    const isMobile = useIsMobile();
    const { currentCompany } = useCurrentCompany();
    const canViewAppointmentStats = usePermission('appointments.statistics:view');
    const canViewCustomerStats = usePermission('customers.statistics:view');
    const [series, setSeries] = useState<SeriesKey>(canViewAppointmentStats ? 'appointments' : 'newCustomers');

    const {
        data: newCustomers,
        isFetching,
        isError,
        refetch,
    } = useGetNewCustomerStats(
        {
            from: period.from,
            to: period.to,
            compareFrom: period.compareFrom,
            compareTo: period.compareTo,
            bucket: period.bucket,
            timeZone: period.timeZone,
        },
        { query: { enabled: canViewCustomerStats, placeholderData: keepPreviousData } },
    );

    if (canViewAppointmentStats && !stats) {
        return <Skeleton className='h-[300px] sm:h-[340px]' />;
    }

    const hasFailed = series === 'newCustomers' && isError && !isFetching;

    if (series === 'newCustomers' && canViewCustomerStats && !newCustomers && !hasFailed) {
        return <Skeleton className='h-[300px] sm:h-[340px]' />;
    }

    const valueFor = (bucket: TrendBucketDto): number | null => {
        switch (series) {
            case 'appointments':
                return bucket.appointments;
            case 'cancellations':
                return bucket.cancellations;
            case 'revenue':
                return revenueForBucket(currentCompany.companyId, bucket);
            case 'newCustomers':
                return null;
        }
    };

    // The newCustomers series charts the customer stats response on its own, so
    // it works without appointment stats (and without their permission).
    const data =
        series === 'newCustomers'
            ? (newCustomers?.buckets ?? []).map((bucket, index) => ({
                  label: bucketLabel(bucket.bucketStart, period.bucket),
                  shortLabel: shortBucketLabel(bucket.bucketStart, period.bucket),
                  current: bucket.count as number | null,
                  compare: period.compareEnabled ? (newCustomers?.compareBuckets[index]?.count ?? null) : null,
              }))
            : (stats?.trendBuckets ?? []).map((bucket, index) => {
                  const compareBucket = stats?.compareTrendBuckets[index];
                  return {
                      label: bucketLabel(bucket.bucketStart, period.bucket),
                      shortLabel: shortBucketLabel(bucket.bucketStart, period.bucket),
                      current: valueFor(bucket),
                      compare: compareBucket ? valueFor(compareBucket) : null,
                  };
              });

    const total = data.reduce((sum, entry) => sum + (entry.current ?? 0), 0);
    const compareTotal = data.reduce((sum, entry) => sum + (entry.compare ?? 0), 0);
    const deltaPercent = compareTotal > 0 ? Math.round(((total - compareTotal) / compareTotal) * 1000) / 10 : null;

    const chartConfig = {
        current: { label: PERIOD_LABELS[period.preset], color: 'var(--foreground)' },
        compare: { label: period.compareLabel.replace('vs. ', ''), color: 'var(--muted-foreground)' },
    };

    const seriesOptions: SeriesKey[] = [
        ...(canViewAppointmentStats ? (['appointments', 'revenue', 'cancellations'] as const) : []),
        ...(canViewCustomerStats ? (['newCustomers'] as const) : []),
    ];

    return (
        <Card className='min-w-0 gap-4 py-4 sm:gap-6 sm:py-6'>
            <CardHeader className='flex flex-col items-stretch gap-3 px-4 sm:px-6 md:flex-row md:flex-wrap md:items-start md:justify-between'>
                <div className='min-w-0'>
                    <CardTitle className='text-sm'>
                        {SERIES_LABELS[series]} · {PERIOD_LABELS[period.preset].toLowerCase()}
                    </CardTitle>
                    <p className='text-muted-foreground mt-1 text-xs'>
                        {!hasFailed && formatValue(total, series)}
                        {period.compareEnabled && deltaPercent != null && (
                            <>
                                {' '}
                                ({deltaPercent > 0 ? '+' : ''}
                                {deltaPercent}% {period.compareLabel})
                            </>
                        )}
                    </p>
                </div>
                {/* The full toggle row does not fit a phone, so it collapses into a select. */}
                {isMobile ? (
                    <Select
                        items={seriesOptions.map(option => ({ value: option, label: SERIES_LABELS[option] }))}
                        value={series}
                        onValueChange={value => value && setSeries(value)}
                    >
                        <SelectTrigger size='sm' className='w-full'>
                            <SelectValue />
                        </SelectTrigger>
                        <SelectContent alignItemWithTrigger={false}>
                            {seriesOptions.map(option => (
                                <SelectItem key={option} value={option}>
                                    {SERIES_LABELS[option]}
                                </SelectItem>
                            ))}
                        </SelectContent>
                    </Select>
                ) : (
                    <ToggleGroup
                        variant='outline'
                        size='sm'
                        value={[series]}
                        onValueChange={([value]) => value && setSeries(value as SeriesKey)}
                    >
                        {seriesOptions.map(option => (
                            <ToggleGroupItem key={option} value={option}>
                                {SERIES_LABELS[option]}
                            </ToggleGroupItem>
                        ))}
                    </ToggleGroup>
                )}
            </CardHeader>
            <CardContent className='px-2 sm:px-6'>
                {hasFailed ? (
                    <ErrorWidget title='Failed to load new customers' onRetry={() => refetch()} />
                ) : data.every(entry => !entry.current && !entry.compare) ? (
                    <Empty className='h-[200px] sm:h-[240px]'>
                        <EmptyHeader>
                            <EmptyTitle>Nothing to chart</EmptyTitle>
                            <EmptyDescription>
                                No {SERIES_LABELS[series].toLowerCase()} in this period.
                            </EmptyDescription>
                        </EmptyHeader>
                    </Empty>
                ) : (
                    <ChartContainer config={chartConfig} className='aspect-auto h-[200px] w-full sm:h-[240px]'>
                        <BarChart data={data} barGap={2}>
                            <CartesianGrid vertical={false} strokeDasharray='3 3' />
                            <XAxis
                                dataKey='label'
                                tickLine={false}
                                axisLine={false}
                                fontSize={isMobile ? 10 : 11}
                                interval='preserveStartEnd'
                                tickFormatter={(value: string, index: number) =>
                                    isMobile ? (data[index]?.shortLabel ?? value) : value
                                }
                            />
                            <YAxis
                                width={isMobile ? 28 : 40}
                                tickLine={false}
                                axisLine={false}
                                fontSize={isMobile ? 10 : 11}
                            />
                            <ChartTooltip content={<ChartTooltipContent />} />
                            {period.compareEnabled && (
                                <Bar
                                    dataKey='compare'
                                    fill='var(--color-compare)'
                                    fillOpacity={0.45}
                                    radius={[3, 3, 0, 0]}
                                />
                            )}
                            <Bar dataKey='current' fill='var(--color-current)' radius={[3, 3, 0, 0]} />
                        </BarChart>
                    </ChartContainer>
                )}
            </CardContent>
        </Card>
    );
};

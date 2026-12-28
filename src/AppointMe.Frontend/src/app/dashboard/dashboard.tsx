import { totalRevenue } from './dummy-revenue';
import { KpiCards } from './kpi-cards';
import { PeakHeatmap } from './peak-heatmap';
import { PeriodPicker } from './period-picker';
import { StaffLoad } from './staff-load';
import { TrendChart } from './trend-chart';
import { useDashboardPeriod } from './use-dashboard-period';
import { useGetDashboardStats } from '@/api/client';
import { Can, useCurrentCompany, usePermission } from '@/components/auth';
import { ErrorWidget } from '@/components/error/error-widget';
import { FormattedDate } from '@/components/format';
import { Empty, EmptyDescription, EmptyHeader, EmptyMedia, EmptyTitle } from '@/components/ui';
import { keepPreviousData } from '@tanstack/react-query';
import { ChartPieIcon } from 'lucide-react';
import { useState } from 'react';

export const Dashboard = () => (
    <Can permission={['appointments.statistics:view', 'customers.statistics:view']} fallback={<NoAccess />}>
        <DashboardContent />
    </Can>
);

const NoAccess = () => (
    <Empty>
        <EmptyHeader>
            <EmptyMedia variant='icon'>
                <ChartPieIcon />
            </EmptyMedia>
            <EmptyTitle>Dashboard access is limited</EmptyTitle>
            <EmptyDescription>
                Business stats are visible to company owners and teammates they've shared access with.
            </EmptyDescription>
        </EmptyHeader>
    </Empty>
);

const DashboardContent = () => {
    const period = useDashboardPeriod();
    const [today] = useState(() => new Date());
    const { currentCompany } = useCurrentCompany();
    const canViewAppointmentStats = usePermission('appointments.statistics:view');

    const {
        data: stats,
        isFetching,
        isError,
        refetch,
    } = useGetDashboardStats(
        {
            from: period.from,
            to: period.to,
            compareFrom: period.compareFrom,
            compareTo: period.compareTo,
            bucket: period.bucket,
            timeZone: period.timeZone,
        },
        { query: { enabled: canViewAppointmentStats, placeholderData: keepPreviousData } },
    );

    if (isError && !isFetching) {
        return (
            <div className='flex min-h-[50vh] items-center justify-center p-6'>
                <ErrorWidget title='Failed to load dashboard' onRetry={() => refetch()} />
            </div>
        );
    }

    const revenue = stats ? totalRevenue(currentCompany.companyId, stats.trendBuckets) : 0;
    const compareRevenue =
        stats && period.compareEnabled ? totalRevenue(currentCompany.companyId, stats.compareTrendBuckets) : undefined;

    return (
        <div className='mx-auto flex w-full max-w-7xl min-w-0 flex-col gap-3 sm:gap-4'>
            <div className='flex flex-wrap items-end justify-between gap-2 sm:gap-3'>
                <div className='min-w-0'>
                    <h1 className='text-lg font-semibold tracking-tight sm:text-xl'>Dashboard</h1>
                    <p className='text-muted-foreground text-xs sm:text-sm'>
                        <FormattedDate date={today} />
                    </p>
                </div>
                <PeriodPicker period={period} />
            </div>

            {canViewAppointmentStats && (
                <KpiCards stats={stats} revenue={revenue} compareRevenue={compareRevenue} period={period} />
            )}
            <TrendChart stats={stats} period={period} />
            {canViewAppointmentStats && (
                <div className='grid min-w-0 gap-3 sm:gap-4 xl:grid-cols-2'>
                    <StaffLoad staffLoad={stats?.staffLoad} preset={period.preset} />
                    <PeakHeatmap />
                </div>
            )}
        </div>
    );
};

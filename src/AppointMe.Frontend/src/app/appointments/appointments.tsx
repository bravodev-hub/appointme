import type { ViewKey } from './calendar';
import { AppointmentPreview, Calendar, CalendarToolbar, VIEW_MAP } from './calendar';
import { CancelAppointmentDialog } from './cancel-appointment';
import { RescheduleAppointmentDialog } from './reschedule-appointment';
import { ScheduleAppointmentDialog } from './schedule-appointment';
import { useCancelAppointment, useGetAppointments } from '@/api/client';
import type { AppointmentDto } from '@/api/client.schemas';
import { usePermission } from '@/components/auth';
import { ErrorWidget } from '@/components/error';
import { useTimeZone } from '@/components/format';
import { useModalDialog } from '@/components/modal-dialog';
import { toast } from '@/components/ui/toast';
import { useIsMobile } from '@/hooks/use-mobile';
import type {
    DateSelectInfo,
    DatesSetInfo,
    EventClickInfo,
    EventDropInfo,
    EventResizeDoneInfo,
} from '@fullcalendar/react';
import { useCalendarController } from '@fullcalendar/react';
import { keepPreviousData } from '@tanstack/react-query';
import { useCallback, useMemo, useState } from 'react';

export const Appointments = () => {
    const modalDialog = useModalDialog();
    const calendarController = useCalendarController();
    const timeZone = useTimeZone();
    const isMobile = useIsMobile();
    const canSchedule = usePermission('appointments:schedule');
    const canReschedule = usePermission('appointments:reschedule');
    const initialView: ViewKey = isMobile ? 'day' : 'week';

    const [preview, setPreview] = useState<{ appointment: AppointmentDto; x: number; y: number } | null>(null);
    const [dateRange, setDateRange] = useState<{ from: string; to: string } | null>(null);

    const { mutateAsync: cancelAppointment } = useCancelAppointment();

    const {
        data: appointmentsResponse,
        isFetching,
        isError,
        refetch,
    } = useGetAppointments(dateRange ?? { from: '', to: '' }, {
        query: { enabled: dateRange !== null, placeholderData: keepPreviousData },
    });

    const events = useMemo(
        () =>
            appointmentsResponse?.appointments.map(appointment => ({
                id: appointment.id,
                start: appointment.start,
                end: appointment.end,
                extendedProps: appointment,
            })) ?? [],
        [appointmentsResponse],
    );

    const handleDatesSet = useCallback(({ start, end }: DatesSetInfo) => {
        queueMicrotask(() => setDateRange({ from: start.toISOString(), to: end.toISOString() }));
    }, []);

    const openScheduleDialog = useCallback(
        async (initialSlot?: { start: Date; end: Date }) => {
            await modalDialog.open<boolean>(props => (
                <ScheduleAppointmentDialog {...props} initialSlot={initialSlot} />
            ));
        },
        [modalDialog],
    );

    const handleSelect = async (info: DateSelectInfo) => {
        info.view.calendar.unselect();
        await openScheduleDialog({ start: info.start, end: info.end });
    };

    const handleEventClick = (info: EventClickInfo) => {
        const appointment = info.event.extendedProps as AppointmentDto;
        setPreview({ appointment, x: info.jsEvent.clientX, y: info.jsEvent.clientY });
    };

    const handleReschedule = async (appointment: AppointmentDto) => {
        setPreview(null);
        return modalDialog.open<boolean>(props => <RescheduleAppointmentDialog {...props} appointment={appointment} />);
    };

    const handleEventChange = async (info: EventDropInfo | EventResizeDoneInfo) => {
        const appointment = info.event.extendedProps as AppointmentDto;
        if (appointment.status === 'Cancelled' || !info.event.start || !info.event.end) {
            info.revert();
            return;
        }
        const rescheduled = await handleReschedule({
            ...appointment,
            start: info.event.start.toISOString(),
            end: info.event.end.toISOString(),
        });
        if (!rescheduled) {
            info.revert();
        }
    };

    const handleCancel = async (appointment: AppointmentDto) => {
        setPreview(null);
        const confirmed = await modalDialog.open<boolean>(props => <CancelAppointmentDialog {...props} />);
        if (confirmed) {
            await cancelAppointment({ id: appointment.id });
            toast.add({ type: 'success', title: 'Appointment cancelled.' });
        }
    };

    return (
        <div className='flex min-h-0 w-full flex-1 flex-col'>
            <CalendarToolbar
                initialView={initialView}
                range={dateRange && { start: dateRange.from, end: dateRange.to }}
                month={calendarController.view?.currentStart}
                onToday={() => calendarController.today()}
                onPrev={() => calendarController.prev()}
                onNext={() => calendarController.next()}
                onViewChange={next => calendarController.changeView(VIEW_MAP[next])}
                onNew={() => openScheduleDialog()}
            />
            <div className='relative min-h-0 flex-1'>
                <Calendar
                    controller={calendarController}
                    initialView={initialView}
                    timeZone={timeZone}
                    events={events}
                    loading={isFetching}
                    canSchedule={canSchedule}
                    canReschedule={canReschedule}
                    onSelect={handleSelect}
                    onEventClick={handleEventClick}
                    onEventChange={handleEventChange}
                    onDatesSet={handleDatesSet}
                />
                {/* On top of the calendar, which has to stay mounted for the toolbar to move it. */}
                {isError && !isFetching && (
                    <div className='bg-background/90 absolute inset-0 z-20 flex'>
                        <ErrorWidget title='Failed to load appointments' onRetry={() => refetch()} />
                    </div>
                )}
            </div>
            {preview && (
                <AppointmentPreview
                    appointment={preview.appointment}
                    x={preview.x}
                    y={preview.y}
                    onClose={() => setPreview(null)}
                    onReschedule={() => handleReschedule(preview.appointment)}
                    onCancel={() => handleCancel(preview.appointment)}
                />
            )}
        </div>
    );
};

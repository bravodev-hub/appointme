import { defineConfig } from 'orval';

export default defineConfig({
    appointme: {
        input: {
            target: '../AppointMe.Api/obj/openapi.json',
        },
        output: {
            target: './src/api/client.ts',
            mode: 'split',
            httpClient: 'axios',
            client: 'react-query',
            override: {
                query: {
                    useSuspenseQuery: true,
                    mutationInvalidates: [
                        {
                            onMutations: ['registerCustomer', 'deleteCustomer'],
                            invalidates: ['getCustomers'],
                        },
                        {
                            onMutations: ['updateCustomer'],
                            invalidates: ['getCustomers', { query: 'getCustomer', params: ['id'] }],
                        },
                        {
                            onMutations: ['scheduleAppointment', 'rescheduleAppointment', 'cancelAppointment'],
                            invalidates: ['getAppointments'],
                        },
                        {
                            onMutations: [
                                'inviteEmployee',
                                'resendInvitation',
                                'cancelInvitation',
                                'updateRoles',
                                'deleteEmployee',
                            ],
                            invalidates: ['getTeam'],
                        },
                        {
                            onMutations: ['updatePermissions', 'resetPermissions'],
                            invalidates: ['getPermissions'],
                        },
                        {
                            onMutations: ['onboarding'],
                            invalidates: ['getCurrentUser'],
                        },
                    ],
                },
                mutator: {
                    path: 'src/lib/axios.ts',
                    name: 'apiClient',
                },
            },
            clean: true,
        },
        hooks: {
            afterAllFilesWrite: 'vp fmt',
        },
    },
});

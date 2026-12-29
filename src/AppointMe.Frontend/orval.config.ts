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
            // An id can come from the page's address: encoded, it can't change which endpoint is called.
            urlEncodeParameters: true,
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
                            invalidates: ['getCustomers', { query: 'getCustomerById', params: ['id'] }],
                        },
                        {
                            onMutations: ['scheduleAppointment', 'rescheduleAppointment', 'cancelAppointment'],
                            invalidates: ['getAppointments'],
                        },
                        {
                            onMutations: ['inviteEmployee', 'resendInvitation', 'cancelInvitation', 'deleteEmployee'],
                            invalidates: ['getTeam'],
                        },
                        {
                            // The roles can be the user's own.
                            onMutations: ['updateEmployeeRoles'],
                            invalidates: ['getTeam', 'getCurrentUserAccess'],
                        },
                        {
                            onMutations: ['updatePermissions', 'resetPermissions'],
                            invalidates: ['getPermissions'],
                        },
                        {
                            onMutations: ['onboarding', 'acceptInvitation'],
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

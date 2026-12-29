import { useLogout } from '@/api/client';

export const useLogOut = () => {
    const { mutate: logout, isPending } = useLogout({
        mutation: { onSuccess: ({ redirectUrl }) => globalThis.location.assign(redirectUrl) },
    });

    return { logOut: () => logout(), isPending };
};

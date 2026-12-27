import { useLogout } from '@/api/client';

export const useLogOut = () => {
    const { mutate, isPending } = useLogout({
        mutation: { onSuccess: ({ redirectUrl }) => globalThis.location.assign(redirectUrl) },
    });

    return { logOut: () => mutate(), isPending };
};

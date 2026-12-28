import { FullScreenSpinner } from './full-screen-spinner';
import { CurrentUserProvider, useCurrentUser } from '@/components/auth';
import { Suspense } from 'react';
import { Navigate, Outlet, useLocation } from 'react-router';

type UserState = 'anonymous' | 'needs-onboarding' | 'has-invitations' | 'active';

/** Everything that applies to the user. The first state decides where the user starts. */
const useUserStates = (): [UserState, ...UserState[]] => {
    const currentUser = useCurrentUser();

    if (!currentUser.isAuthenticated) {
        return ['anonymous'];
    }

    if (currentUser.hasMembership) {
        return currentUser.hasPendingInvitations ? ['has-invitations', 'active'] : ['active'];
    }

    if (currentUser.hasPendingInvitations) {
        return ['has-invitations'];
    }

    return ['needs-onboarding'];
};

const stateRoutes: Record<UserState, string> = {
    anonymous: '/auth/login',
    'needs-onboarding': '/onboarding',
    'has-invitations': '/invitations',
    active: '/appointments',
};

const StateRouter = ({ allow }: { allow: UserState[] }) => {
    const states = useUserStates();
    const location = useLocation();

    if (states.some(state => allow.includes(state))) {
        return <Outlet />;
    }

    return <Navigate to={stateRoutes[states[0]]} replace state={{ from: location }} />;
};

/** Routes only accessible to unauthenticated users. */
export const AnonymousRoutes = () => <StateRouter allow={['anonymous']} />;

/** Routes only accessible to users without a company (onboarding). */
export const OnboardingRoutes = () => <StateRouter allow={['needs-onboarding']} />;

/** Routes only accessible to users with pending invitations. */
export const InvitationRoutes = () => <StateRouter allow={['has-invitations']} />;

/** Routes only accessible to users with an active company membership. */
export const AppRoutes = () => <StateRouter allow={['active']} />;

/** The start page: leads to the page of the user's first state. */
export const StartPage = () => {
    const [state] = useUserStates();
    return <Navigate to={stateRoutes[state]} replace />;
};

/** Root shell — loads the current user, then renders the matched route. */
export const AppShell = () => {
    return (
        <Suspense fallback={<FullScreenSpinner />}>
            <CurrentUserProvider loading={<FullScreenSpinner />}>
                <Outlet />
            </CurrentUserProvider>
        </Suspense>
    );
};

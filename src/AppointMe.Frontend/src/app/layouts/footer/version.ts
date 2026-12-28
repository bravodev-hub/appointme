// Injected at image build time (Dockerfile ARG APP_VERSION → VITE_APP_VERSION).
export const APP_VERSION: string = import.meta.env.VITE_APP_VERSION;

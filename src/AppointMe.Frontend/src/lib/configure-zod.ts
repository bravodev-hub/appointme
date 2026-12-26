import * as z from 'zod';

// Zod tries eval to speed up its checks, and the content security policy forbids eval.
z.config({ jitless: true });

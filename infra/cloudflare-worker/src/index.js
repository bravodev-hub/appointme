// Host-rewrite proxy: lets the App Service run on the Free (F1) tier, which
// forbids custom hostname bindings. Cloudflare terminates TLS for
// app.appointme.dev and this Worker forwards to the azurewebsites origin,
// carrying the public hostname in X-Original-Host (mapped by the API's
// ForwardedHeadersExtensions.cs). ORIGIN_HOST is set in wrangler.jsonc.
export default {
    async fetch(request, env) {
        const url = new URL(request.url);
        const publicHost = url.hostname;
        url.hostname = env.ORIGIN_HOST;
        const upstream = new Request(url, request);
        upstream.headers.set('X-Original-Host', publicHost);

        const response = await fetch(upstream);
        const policy = response.headers.get('Content-Security-Policy');
        if (!policy) {
            return response;
        }

        const withAnalytics = new Response(response.body, response);
        withAnalytics.headers.set('Content-Security-Policy', allowWebAnalytics(policy));
        return withAnalytics;
    },
};

// Cloudflare adds its Web Analytics script to the pages, and the app's policy allows no other site.
const allowWebAnalytics = policy =>
    policy
        .replace("script-src 'self'", "script-src 'self' https://static.cloudflareinsights.com")
        .replace("connect-src 'self'", "connect-src 'self' https://cloudflareinsights.com");

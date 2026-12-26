// Host-rewrite proxy: lets the App Service run on the Free (F1) tier, which
// forbids custom hostname bindings. Cloudflare terminates TLS for
// app.appointme.dev and this Worker forwards to the azurewebsites origin,
// carrying the public hostname in X-Original-Host (mapped by
// ForwardedHeadersOptions in Program.cs). ORIGIN_HOST is set in wrangler.jsonc.
export default {
    async fetch(request, env) {
        const url = new URL(request.url);
        const publicHost = url.hostname;
        url.hostname = env.ORIGIN_HOST;
        const upstream = new Request(url, request);
        upstream.headers.set('X-Original-Host', publicHost);
        return fetch(upstream);
    },
};

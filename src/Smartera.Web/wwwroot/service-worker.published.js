// The installed app (M4): keeps the app's code, styles and texts, so it starts fast. Pictures, card files and the
// server's data always come from the network, so installing does not download the 100 MB of pictures.
// Each published build has its own cache; the old one is deleted once the new one is active.
self.importScripts('./service-worker-assets.js');
self.addEventListener('install', event => event.waitUntil(onInstall()));
self.addEventListener('activate', event => event.waitUntil(onActivate()));
self.addEventListener('fetch', event => event.respondWith(onFetch(event)));

const cacheNamePrefix = 'smartera-app-';
const cacheName = `${cacheNamePrefix}${self.assetsManifest.version}`;
const keep = [/^_framework\//, /^css\//, /^js\//, /\.css$/, /^index\.html$/, /^manifest\.webmanifest$/, /^icon-512\.png$/,
    /^translations\//, /^unity\/translations\//, /^privacy\//]; // FIX-42: the privacy notices (FIX-40/41), about 45 KB
const base = new URL('/', self.origin);
const kept = self.assetsManifest.assets.filter(asset => keep.some(pattern => pattern.test(asset.url)));
const keptUrls = new Set(kept.map(asset => new URL(asset.url, base).href));

async function onInstall() {
    const requests = kept.map(asset => new Request(asset.url, { integrity: asset.hash, cache: 'no-cache' }));
    const cache = await caches.open(cacheName);
    await cache.addAll(requests);
}

async function onActivate() {
    const keys = await caches.keys();
    await Promise.all(keys.filter(key => key.startsWith(cacheNamePrefix) && key !== cacheName).map(key => caches.delete(key)));
}

async function onFetch(event) {
    let cached = null;
    if (event.request.method === 'GET') {
        // Every page address is the app (the site sends index.html for all of them).
        const page = event.request.mode === 'navigate' && !keptUrls.has(event.request.url);
        const cache = await caches.open(cacheName);
        cached = await cache.match(page ? 'index.html' : event.request);
    }
    if (cached && cached.redirected) {
        const copy = cached.clone();
        cached = new Response(copy.body, { headers: copy.headers, status: copy.status, statusText: copy.statusText });
    }
    return cached || fetch(event.request);
}

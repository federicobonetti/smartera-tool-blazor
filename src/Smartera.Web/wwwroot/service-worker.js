// While developing: no caching, so every change shows on the next load. Published builds use
// service-worker.published.js instead (see Smartera.Web.csproj).
self.addEventListener('fetch', () => { });

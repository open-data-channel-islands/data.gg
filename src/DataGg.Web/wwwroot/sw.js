/* data.gg — service worker for the Flights and Sailings boards.
   It only handles the two board pages and the few files they need, so they open with no signal.
   Everything else on the site goes straight to the network, untouched. */

var CACHE = 'boards-v1';

var PAGES = ['/flights', '/sailings'];

var FILES = [
    '/css/bundle.css',
    '/js/board.js',
    '/images/apps/flights-192.png',
    '/images/apps/sailings-192.png'
];

self.addEventListener('install', function (event) {
    // each file on its own: one that fails to load must not stop the worker installing
    event.waitUntil(
        caches.open(CACHE).then(function (cache) {
            return Promise.all(['/Flights', '/Sailings'].concat(FILES).map(function (url) {
                return cache.add(url).catch(function () { });
            }));
        }).then(function () { return self.skipWaiting(); }));
});

self.addEventListener('activate', function (event) {
    event.waitUntil(
        caches.keys().then(function (keys) {
            return Promise.all(keys.filter(function (key) { return key !== CACHE; })
                .map(function (key) { return caches.delete(key); }));
        }).then(function () { return self.clients.claim(); }));
});

self.addEventListener('fetch', function (event) {
    var request = event.request;
    if (request.method !== 'GET') return;

    var url = new URL(request.url);
    if (url.origin !== self.location.origin) return;

    var path = url.pathname.toLowerCase().replace(/\/$/, '');
    var ours = request.mode === 'navigate' ? PAGES.indexOf(path) !== -1 : FILES.indexOf(path) !== -1;
    if (!ours) return;

    // the network first, so a new version is never held back; the saved copy when there is no signal
    event.respondWith(
        fetch(request).then(function (response) {
            if (response.ok) {
                var copy = response.clone();
                caches.open(CACHE).then(function (cache) { cache.put(url.pathname, copy); });
            }
            return response;
        }).catch(function () {
            return caches.match(url.pathname, { ignoreSearch: true }).then(function (saved) {
                return saved || Response.error();
            });
        }));
});

self.addEventListener('notificationclick', function (event) {
    var target = (event.notification.data && event.notification.data.url) || '/';
    event.notification.close();

    event.waitUntil(
        self.clients.matchAll({ type: 'window', includeUncontrolled: true }).then(function (windows) {
            for (var i = 0; i < windows.length; i++) {
                if (new URL(windows[i].url).pathname.toLowerCase() === target.toLowerCase()) {
                    return windows[i].focus();
                }
            }
            return self.clients.openWindow(target);
        }));
});

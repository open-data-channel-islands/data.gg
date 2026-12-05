/* data.gg — the live Flights and Sailings boards.
   Reads the live API every minute, lets a flight or sailing be tracked, and raises an alert when a
   tracked one lands, arrives, leaves or is cancelled. What is tracked stays on this device. */
(function () {
    'use strict';

    var root = document.querySelector('[data-board]');
    if (!root) return;

    var KIND = root.getAttribute('data-board');
    var FLIGHTS = KIND === 'flights';
    var REFRESH = 60 * 1000;
    var PAGE = FLIGHTS ? '/Flights' : '/Sailings';
    var ICON = '/images/apps/' + KIND + '-192.png';

    function find(name) { return root.querySelector('[data-board-' + name + ']'); }

    var updated = find('updated'), days = find('days'), empty = find('empty'), toast = find('toast');
    var trackedSection = find('tracked-section'), trackedList = find('tracked');
    var alerts = find('alerts'), alertsText = find('alerts-text'), alertsButton = find('alerts-button');
    var install = find('install'), installText = find('install-text');
    var installButton = find('install-button'), installDismiss = find('install-dismiss');
    var tabs = root.querySelectorAll('[data-board-tab]');

    // ---------- storage: everything is kept on the device, and the board works without it ----------

    function load(key, fallback) {
        try {
            var value = JSON.parse(localStorage.getItem('board-' + KIND + '-' + key));
            return value == null ? fallback : value;
        } catch (e) {
            return fallback;
        }
    }

    function save(key, value) {
        try { localStorage.setItem('board-' + KIND + '-' + key, JSON.stringify(value)); } catch (e) { }
    }

    var tab = load('tab', 'arrivals') === 'departures' ? 'departures' : 'arrivals';
    var tracked = load('tracked', {});
    var items = [];
    var fetchedAt = null;
    var offline = false;

    // ---------- reading the API ----------

    // The API gives Guernsey clock times, so the digits are read as they are and never shifted
    // into the phone's own time zone.
    function clock(iso) { return iso ? iso.slice(11, 16) : ''; }
    function day(iso) { return iso ? iso.slice(0, 10) : ''; }

    /** "Approx 0835" reads better as "Approx 08:35". */
    function tidyStatus(text) {
        return (text || '').replace(/\s+,/g, ',').replace(/\b([01]\d|2[0-3])([0-5]\d)\b/g, '$1:$2').trim();
    }

    /** "CHERBOURG/PORTSMOUTH" reads better as "Cherbourg / Portsmouth". */
    function tidyPlace(text) {
        return (text || '').toLowerCase().replace(/(^|[\s/\-.(])([a-z])/g, function (all, before, letter) {
            return before + letter.toUpperCase();
        }).replace(/\s*\/\s*/g, ' / ');
    }

    function flight(row, arriving) {
        var place = arriving ? row.Source : row.Dest;
        var status = tidyStatus(row.Status);
        var cancelled = /cancel/i.test(status);

        return {
            key: (arriving ? 'a' : 'd') + '|' + row.FlightNumber + '|' + day(row.Time),
            tab: arriving ? 'arrivals' : 'departures',
            day: day(row.Time),
            time: clock(row.Time),
            title: place,
            detail: row.FlightNumber,
            status: status,
            cancelled: cancelled,
            done: !cancelled && (arriving ? /land/i.test(status) : /airborne|departed|took off/i.test(status)),
            name: row.FlightNumber + (arriving ? ' from ' : ' to ') + place,
            doneWord: arriving ? 'has landed' : 'has taken off'
        };
    }

    function sailing(row) {
        var arriving = row.Type === 'Arrival';
        var place = tidyPlace(arriving ? row.Source : row.Destination);
        var actual = clock(row.Actual), expected = clock(row.Expected), time = clock(row.Time);
        var status = '';

        if (row.Cancelled) status = 'Cancelled';
        else if (actual) status = (arriving ? 'Arrived ' : 'Left ') + actual;
        else if (expected && expected !== time) status = 'Expected ' + expected;
        else if (row.Delayed) status = 'Delayed';

        return {
            key: (arriving ? 'a' : 'd') + '|' + (row.Id || row.Vessel + '|' + row.Time),
            tab: arriving ? 'arrivals' : 'departures',
            day: day(row.Time),
            time: time,
            title: row.Vessel,
            detail: (arriving ? 'From ' : 'To ') + place,
            status: status,
            cancelled: !!row.Cancelled,
            done: !row.Cancelled && !!actual,
            name: row.Vessel + (arriving ? ' from ' : ' to ') + place,
            doneWord: arriving ? 'has arrived' : 'has left'
        };
    }

    function getJson(url) {
        return fetch(url, { cache: 'no-store' }).then(function (response) {
            if (!response.ok) throw new Error(url + ' ' + response.status);
            return response.json();
        });
    }

    function read() {
        if (FLIGHTS) {
            return Promise.all([getJson('/api/flights/arrivals.json'), getJson('/api/flights/departures.json')])
                .then(function (both) {
                    return both[0].map(function (row) { return flight(row, true); })
                        .concat(both[1].map(function (row) { return flight(row, false); }));
                });
        }

        return getJson('/api/sailings/harbour.json').then(function (rows) { return rows.map(sailing); });
    }

    function refresh() {
        return read().then(function (latest) {
            items = latest.sort(function (a, b) {
                return (a.day + a.time).localeCompare(b.day + b.time);
            });
            fetchedAt = Date.now();
            offline = false;
            save('last', { at: fetchedAt, items: items });
            check();
        }, function () {
            offline = true;
        }).then(render);
    }

    // ---------- tracking and alerts ----------

    function canAlert() { return 'Notification' in window; }

    function raise(item, text) {
        toast.textContent = text;
        toast.hidden = false;
        clearTimeout(raise.timer);
        raise.timer = setTimeout(function () { toast.hidden = true; }, 12000);

        if (!canAlert() || Notification.permission !== 'granted') return;

        var options = { body: text, icon: ICON, badge: ICON, tag: KIND + '|' + item.key, data: { url: PAGE } };

        // through the service worker where there is one: it is the only way that works on Android
        if (navigator.serviceWorker && navigator.serviceWorker.controller) {
            navigator.serviceWorker.ready.then(function (registration) {
                return registration.showNotification(FLIGHTS ? 'Guernsey Flights' : 'Guernsey Sailings', options);
            }).catch(function () { });
        } else {
            try { new Notification(FLIGHTS ? 'Guernsey Flights' : 'Guernsey Sailings', options); } catch (e) { }
        }
    }

    /** Raises an alert the first time a tracked flight or sailing is seen finished or cancelled. */
    function check() {
        var changed = false;

        items.forEach(function (item) {
            var entry = tracked[item.key];
            if (!entry) return;

            if (item.done && !entry.done) {
                entry.done = true;
                changed = true;
                raise(item, item.status ? item.name + ': ' + item.status + '.' : item.name + ' ' + item.doneWord + '.');
            } else if (item.cancelled && !entry.cancelled) {
                entry.cancelled = true;
                changed = true;
                raise(item, item.name + ' has been cancelled.');
            }
        });

        // forget anything tracked that left the board more than two days ago
        var cutoff = new Date(Date.now() - 2 * 24 * 3600 * 1000).toISOString().slice(0, 10);
        Object.keys(tracked).forEach(function (key) {
            if (tracked[key].day < cutoff) {
                delete tracked[key];
                changed = true;
            }
        });

        if (changed) save('tracked', tracked);
    }

    function toggle(item) {
        if (tracked[item.key]) {
            delete tracked[item.key];
        } else {
            // one already finished is marked as told, so tracking it does not raise a late alert
            tracked[item.key] = { day: item.day, done: item.done, cancelled: item.cancelled };
        }
        save('tracked', tracked);
        render();
    }

    // ---------- drawing ----------

    function today() {
        try {
            return new Intl.DateTimeFormat('en-CA', { timeZone: 'Europe/London' }).format(new Date());
        } catch (e) {
            return new Date().toISOString().slice(0, 10);
        }
    }

    function dayName(date) {
        var now = today();
        if (date === now) return 'Today';

        var next = new Date(now + 'T12:00:00Z');
        next.setUTCDate(next.getUTCDate() + 1);
        if (date === next.toISOString().slice(0, 10)) return 'Tomorrow';

        return new Date(date + 'T12:00:00Z').toLocaleDateString('en-GB',
            { weekday: 'long', day: 'numeric', month: 'long', timeZone: 'UTC' });
    }

    function element(tag, className, text) {
        var el = document.createElement(tag);
        if (className) el.className = className;
        if (text != null) el.textContent = text;
        return el;
    }

    function row(item, withDirection) {
        var isTracked = !!tracked[item.key];
        var li = element('li', 'board-row' + (item.done ? ' is-done' : '') + (item.cancelled ? ' is-cancelled' : ''));

        li.appendChild(element('span', 'board-time', item.time));

        var main = element('span', 'board-main');
        main.appendChild(element('strong', null, item.title));
        main.appendChild(element('span', 'board-detail',
            (withDirection ? (item.tab === 'arrivals' ? 'Arrival · ' : 'Departure · ') : '') + item.detail));
        if (item.status) main.appendChild(element('span', 'board-status', item.status));
        li.appendChild(main);

        var star = element('button', 'board-star', isTracked ? '★' : '☆');
        star.type = 'button';
        star.setAttribute('aria-pressed', isTracked ? 'true' : 'false');
        star.setAttribute('aria-label', (isTracked ? 'Stop tracking ' : 'Track ') + item.name);
        star.addEventListener('click', function () { toggle(item); });
        li.appendChild(star);

        return li;
    }

    function renderAlerts() {
        if (!canAlert()) {
            alertsText.textContent = 'This browser cannot show alerts, but tracked ones stay pinned here.';
            alertsButton.hidden = true;
        } else if (Notification.permission === 'granted') {
            alertsText.textContent = 'Alerts are on while this app is open or in the background.';
            alertsButton.hidden = true;
        } else if (Notification.permission === 'denied') {
            alertsText.textContent = 'Alerts are blocked for this site in your browser settings.';
            alertsButton.hidden = true;
        } else {
            alertsText.textContent = 'Get an alert when one of these changes.';
            alertsButton.hidden = false;
        }
        alerts.hidden = false;
    }

    function render() {
        tabs.forEach(function (button) {
            button.setAttribute('aria-selected', button.getAttribute('data-board-tab') === tab ? 'true' : 'false');
        });

        if (fetchedAt) {
            var at = new Date(fetchedAt).toLocaleTimeString('en-GB', { hour: '2-digit', minute: '2-digit' });
            updated.textContent = offline ? 'No connection. Showing the times from ' + at + '.' : 'Updated ' + at;
        } else if (offline) {
            updated.textContent = 'No connection, and no saved times to show yet.';
        }
        updated.classList.toggle('is-offline', offline);

        var mine = items.filter(function (item) { return tracked[item.key]; });
        trackedList.textContent = '';
        mine.forEach(function (item) { trackedList.appendChild(row(item, true)); });
        trackedSection.hidden = mine.length === 0;
        if (mine.length > 0) renderAlerts();

        var shown = items.filter(function (item) { return item.tab === tab; });
        days.textContent = '';

        var list, current;
        shown.forEach(function (item) {
            if (item.day !== current) {
                current = item.day;
                days.appendChild(element('h2', 'board-heading', dayName(item.day)));
                list = element('ul', 'board-list');
                days.appendChild(list);
            }
            list.appendChild(row(item, false));
        });

        empty.hidden = shown.length > 0 || !fetchedAt;
    }

    // ---------- controls ----------

    tabs.forEach(function (button) {
        button.addEventListener('click', function () {
            tab = button.getAttribute('data-board-tab');
            save('tab', tab);
            render();
        });
    });

    alertsButton.addEventListener('click', function () {
        var asked = Notification.requestPermission(function () { render(); });
        if (asked && asked.then) asked.then(render, render);
    });

    // ---------- installing to the home screen ----------

    var standalone = (window.matchMedia && window.matchMedia('(display-mode: standalone)').matches)
        || navigator.standalone === true;
    var installEvent = null;

    function offerInstall(text, withButton) {
        if (standalone || load('install-hidden', false)) return;
        installText.textContent = text;
        installButton.hidden = !withButton;
        install.hidden = false;
    }

    window.addEventListener('beforeinstallprompt', function (event) {
        event.preventDefault();
        installEvent = event;
        offerInstall('Add this to your home screen to use it like an app.', true);
    });

    installButton.addEventListener('click', function () {
        if (!installEvent) return;
        installEvent.prompt();
        installEvent = null;
        install.hidden = true;
    });

    installDismiss.addEventListener('click', function () {
        save('install-hidden', true);
        install.hidden = true;
    });

    window.addEventListener('appinstalled', function () { install.hidden = true; });

    // iPhones and iPads have no install prompt: the reader has to use the Share menu
    if (/iphone|ipad|ipod/i.test(navigator.userAgent) && !standalone) {
        offerInstall('To use this like an app, tap Share, then "Add to Home Screen".', false);
    }

    if ('serviceWorker' in navigator) {
        navigator.serviceWorker.register('/sw.js').catch(function () { });
    }

    // ---------- start ----------

    var last = load('last', null);
    if (last && last.items) {
        items = last.items;
        fetchedAt = last.at;
    }

    root.hidden = false;
    render();
    refresh();

    setInterval(function () {
        if (!document.hidden || Object.keys(tracked).length > 0) refresh();
    }, REFRESH);

    document.addEventListener('visibilitychange', function () {
        if (!document.hidden) refresh();
    });

    window.addEventListener('online', refresh);
}());

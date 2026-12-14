// The Santa radar: a sleigh drawn over the night version of the 3D island (island.js).
// Where the sleigh is depends only on the clock, so everyone watching sees the same thing.
// The times and the route are made up; the parish populations are the published ones.
import * as THREE from 'three';

const holder = document.querySelector('[data-santa]');

// Stops in the order they are visited: name, the parish's key in the population figures, longitude, latitude.
// Alderney and Sark are not in the parish figures, so they are visited without a number.
const STOPS = [
    ['Alderney', null, -2.2052, 49.7144],
    ['Sark', null, -2.3596, 49.4352],
    ['Herm', 'Herm and Jethou', -2.4494, 49.4728],
    ['Vale', 'Vale', -2.5330, 49.4940],
    ['St Sampson', 'St. Sampson', -2.5180, 49.4822],
    ['St Peter Port', 'St. Peter Port', -2.5365, 49.4547],
    ['St Andrew', 'St. Andrew', -2.5760, 49.4480],
    ['St Martin', 'St. Martin', -2.5540, 49.4390],
    ['Forest', 'Forest', -2.5930, 49.4290],
    ['Torteval', 'Torteval', -2.6520, 49.4310],
    ['St Pierre du Bois', 'St. Pierre Du Bois', -2.6350, 49.4370],
    ['St Saviour', 'St. Saviour', -2.6230, 49.4530],
    ['Castel', 'Castel', -2.5880, 49.4680]
].map(function (stop) { return { name: stop[0], key: stop[1], lon: stop[2], lat: stop[3] }; });

const WAY_IN = [-2.06, 49.80], WAY_OUT = [-2.86, 49.53]; // from the north-east, away to the west
const HOUR = 3600000;
// Christmas Eve in Guernsey time, which in December is the same as UTC
// From 5pm to 9pm the sleigh goes round checking who is asleep, and it only delivers at midnight: nobody who is
// still up sees their own parish done before the presents are there.
const CHECK_HOUR = 17, CHECK_HOURS = 4, DELIVER_MINUTES = 15;
const CHECK_LAP = 10 * 60000;        // a lap of the stops takes ten minutes, then goes round again
const QUICK_RUN = 150, QUICK_REST = 15; // seconds: the whole night played quickly, and the pause before it starts again
const STOP_HEIGHT = 60, CRUISE_HEIGHT = 320, CHECK_HEIGHT = 150, FAR_HEIGHT = 1100; // metres; the checking lap flies that much higher
const UNIT = 7000;                   // metres to one scene unit, as in island.js
const GOLD = new THREE.Color('#ffc74d');

function start(island) {
    const demo = holder.dataset.santa === 'demo';
    const map = island.map;

    // /Santa/Demo plays the quick run for ever. /Santa/Demo?at=2026-12-24T22:59 behaves as /Santa would at that moment.
    const given = demo ? Date.parse(new URLSearchParams(location.search).get('at') || '') : NaN;
    const shift = isNaN(given) ? 0 : given - Date.now();
    const alwaysQuick = demo && isNaN(given);
    const opened = Date.now();
    let replayFrom = null; // when the viewer asked to watch the whole night again, while that is playing

    function clock() { return Date.now() + shift; }

    // ---------- when ----------

    /** The whole night played quickly, so many seconds in. */
    function quickAt(seconds, extra) {
        return Object.assign(seconds < QUICK_RUN ? { phase: 'deliver', share: seconds / QUICK_RUN } : { phase: 'done' }, { preview: true }, extra);
    }

    /**
     * What to show at a moment: the phase, how far through it, and when the next thing starts.
     * Until the radar picks the sleigh up on Christmas Eve that is the quick run, round and round.
     */
    function phaseAt(ms) {
        const loop = (Date.now() - opened) / 1000 % (QUICK_RUN + QUICK_REST);
        if (alwaysQuick) return quickAt(loop);
        const real = realAt(ms);
        if (replayFrom !== null) {
            const seconds = (Date.now() - replayFrom) / 1000;
            if (seconds < QUICK_RUN + 5) return quickAt(seconds, { replay: true });
            replayFrom = null;
        }
        if (real.phase === 'before') return quickAt(loop, { until: real.until });
        real.live = true;
        return real;
    }

    function realAt(ms) {
        let year = new Date(ms).getUTCFullYear();
        if (ms >= Date.UTC(year, 11, 27)) year++; // after Boxing Day it is next year's visit that is counted down to
        const check = Date.UTC(year, 11, 24, CHECK_HOUR), wait = check + CHECK_HOURS * HOUR;
        const deliver = Date.UTC(year, 11, 25), done = deliver + DELIVER_MINUTES * 60000; // midnight
        if (ms < check) return { phase: 'before', until: check };
        if (ms < wait) return { phase: 'check', share: (ms - check) % CHECK_LAP / CHECK_LAP, until: deliver };
        if (ms < deliver) return { phase: 'wait', until: deliver };
        if (ms < done) return { phase: 'deliver', share: (ms - deliver) / (done - deliver) };
        return { phase: 'done' };
    }

    // ---------- where ----------

    // the stop's own point if it is in the right parish; otherwise the middle of that parish's land
    const parishNumber = {};
    map.parishes.forEach(function (parish, i) { parishNumber[parish.key] = i + 1; });

    function parishAt(lon, lat) {
        for (let i = 0; i < island.regions.length; i++) {
            const region = island.regions[i], meta = region.meta;
            if (lon < meta.west || lon > meta.east || lat < meta.south || lat > meta.north) continue;
            const x = Math.round((lon - meta.west) / (meta.east - meta.west) * (meta.width - 1));
            const y = Math.round((meta.north - lat) / (meta.north - meta.south) * (meta.height - 1));
            return region.parish[y * meta.width + x];
        }
        return 0;
    }

    function middleOf(number) {
        let count = 0, lon = 0, lat = 0;
        island.regions.forEach(function (region) {
            const meta = region.meta;
            for (let i = 0; i < region.heights.length; i++) {
                if (region.parish[i] !== number || region.heights[i] <= 0) continue;
                count++;
                lon += meta.west + (i % meta.width) / (meta.width - 1) * (meta.east - meta.west);
                lat += meta.north - Math.floor(i / meta.width) / (meta.height - 1) * (meta.north - meta.south);
            }
        });
        return count ? [lon / count, lat / count] : null;
    }

    STOPS.forEach(function (stop) {
        stop.number = stop.key ? parishNumber[stop.key] || 0 : 0;
        if (stop.number && parishAt(stop.lon, stop.lat) !== stop.number) {
            const middle = middleOf(stop.number);
            if (middle) { stop.lon = middle[0]; stop.lat = middle[1]; }
        }
        stop.ground = island.groundAt(stop.lon, stop.lat);
    });

    /** A flight as a list of legs, each a share of the whole: fly to a stop, then loop over it. */
    function plan(from, to) {
        const over = STOPS.map(function (stop) { return { lon: stop.lon, lat: stop.lat, height: stop.ground + STOP_HEIGHT }; });
        const points = [from || over[over.length - 1]].concat(over).concat(to ? [to] : []);
        const legs = [], weights = [];
        let total = 0;
        for (let i = 1; i < points.length; i++) {
            const metres = Math.hypot((points[i].lon - points[i - 1].lon) * map.metresPerDegreeLon, (points[i].lat - points[i - 1].lat) * map.metresPerDegreeLat);
            weights.push(Math.sqrt(metres)); // a long crossing is flown faster than a hop between parishes
            total += weights[i - 1];
        }
        let at = 0;
        for (let i = 1; i < points.length; i++) {
            const flying = weights[i - 1] / total * 0.5;
            legs.push({ from: points[i - 1], to: points[i], stop: i - 1 < STOPS.length ? i - 1 : -1, start: at, end: at + flying });
            at += flying;
            if (i - 1 < STOPS.length) {
                legs.push({ over: points[i], stop: i - 1, start: at, end: at + 0.5 / STOPS.length });
                at += 0.5 / STOPS.length;
            }
        }
        legs[legs.length - 1].end = 1;
        return legs;
    }

    // the delivery run comes in from far off and leaves again; the checking lap ends where it began, so it can go round and round
    const deliveryLegs = plan({ lon: WAY_IN[0], lat: WAY_IN[1], height: FAR_HEIGHT }, { lon: WAY_OUT[0], lat: WAY_OUT[1], height: FAR_HEIGHT });
    const checkLegs = plan();

    /** Where the sleigh is at a share of the flight: longitude, latitude, height in metres, and what it is doing. */
    function poseAt(legs, share) {
        const s = Math.min(1, Math.max(0, share));
        let leg = legs[legs.length - 1], visited = 0;
        for (let i = 0; i < legs.length; i++) {
            if (s < legs[i].end) { leg = legs[i]; break; }
            if (legs[i].over) visited++;
        }
        const part = Math.min(1, Math.max(0, (s - leg.start) / (leg.end - leg.start)));
        if (leg.over) {
            // a loop out over the parish and back to where it started
            const reach = 220 * Math.sin(part * Math.PI), angle = part * Math.PI * 4;
            return {
                lon: leg.over.lon + Math.sin(angle) * reach / map.metresPerDegreeLon,
                lat: leg.over.lat + Math.cos(angle) * reach / map.metresPerDegreeLat,
                height: leg.over.height + 12 * Math.sin(part * Math.PI * 6), stop: leg.stop, delivering: true, visited: visited
            };
        }
        const eased = part * part * (3 - 2 * part);
        return {
            lon: leg.from.lon + (leg.to.lon - leg.from.lon) * eased,
            lat: leg.from.lat + (leg.to.lat - leg.from.lat) * eased,
            height: leg.from.height + (leg.to.height - leg.from.height) * eased + Math.sin(part * Math.PI) * CRUISE_HEIGHT,
            stop: leg.stop, delivering: false, visited: visited
        };
    }

    // ---------- the sleigh ----------

    const sleigh = new THREE.Group();
    sleigh.visible = false;
    island.scene.add(sleigh);

    (function build() {
        const flat = function (colour) { return new THREE.MeshBasicMaterial({ color: colour }); };
        const box = function (w, h, d, material, x, y, z) {
            const mesh = new THREE.Mesh(new THREE.BoxGeometry(w, h, d), material);
            mesh.position.set(x, y, z);
            sleigh.add(mesh);
            return mesh;
        };
        const red = flat(0xd62839), gold = flat(0xffc74d), brown = flat(0x9a6a3c);
        box(0.0075, 0.0035, 0.012, red, 0, 0.0005, -0.011);          // the body
        box(0.0075, 0.0030, 0.0025, red, 0, 0.0035, -0.016);         // its high back
        box(0.0010, 0.0008, 0.016, gold, -0.0034, -0.0020, -0.010);  // runners
        box(0.0010, 0.0008, 0.016, gold, 0.0034, -0.0020, -0.010);
        const sack = new THREE.Mesh(new THREE.SphereGeometry(0.0034, 10, 8), flat(0x2e8b57));
        sack.position.set(0, 0.0040, -0.0125);
        sleigh.add(sack);
        for (let pair = 0; pair < 4; pair++) {                        // eight reindeer, two by two
            box(0.0016, 0.0022, 0.0042, brown, -0.0020, 0, 0.001 + pair * 0.0065);
            box(0.0016, 0.0022, 0.0042, brown, 0.0020, 0, 0.001 + pair * 0.0065);
        }
        box(0.0016, 0.0022, 0.0042, brown, 0, 0, 0.0275);            // and one out in front
        const nose = new THREE.Mesh(new THREE.SphereGeometry(0.0011, 8, 6), flat(0xff2d2d));
        nose.position.set(0, 0.0004, 0.0302);
        sleigh.add(nose);
        const reins = new THREE.BufferGeometry().setFromPoints([new THREE.Vector3(0, 0.002, -0.006), new THREE.Vector3(0, 0.001, 0.0275)]);
        sleigh.add(new THREE.Line(reins, new THREE.LineBasicMaterial({ color: 0xffe7a8 })));
    })();

    function glowTexture(inner, outer) {
        const canvas = document.createElement('canvas');
        canvas.width = canvas.height = 64;
        const context = canvas.getContext('2d');
        const fade = context.createRadialGradient(32, 32, 0, 32, 32, 32);
        fade.addColorStop(0, inner);
        fade.addColorStop(1, outer);
        context.fillStyle = fade;
        context.fillRect(0, 0, 64, 64);
        return new THREE.CanvasTexture(canvas);
    }

    const glow = new THREE.Sprite(new THREE.SpriteMaterial({ map: glowTexture('rgba(255, 214, 120, 0.9)', 'rgba(255, 214, 120, 0)'), blending: THREE.AdditiveBlending, depthWrite: false }));
    glow.scale.setScalar(0.07);
    sleigh.add(glow);

    // the sparkle left behind: the last places the sleigh was, fading out
    const TRAIL = 140;
    const trailPositions = new Float32Array(TRAIL * 3), trailColours = new Float32Array(TRAIL * 3);
    const trailGeometry = new THREE.BufferGeometry();
    trailGeometry.setAttribute('position', new THREE.BufferAttribute(trailPositions, 3));
    trailGeometry.setAttribute('color', new THREE.BufferAttribute(trailColours, 3));
    const trail = new THREE.Points(trailGeometry, new THREE.PointsMaterial({
        size: 0.022, map: glowTexture('rgba(255, 255, 255, 1)', 'rgba(255, 255, 255, 0)'), vertexColors: true,
        transparent: true, blending: THREE.AdditiveBlending, depthWrite: false
    }));
    trail.frustumCulled = false;
    island.scene.add(trail);
    const trailAge = new Float32Array(TRAIL).fill(Infinity);
    const lastSpark = new THREE.Vector3(1e6, 0, 0);
    let nextSpark = 0;

    function spark(at, now) {
        if (at.distanceTo(lastSpark) < 0.006) return;
        lastSpark.copy(at);
        trailPositions[nextSpark * 3] = at.x + (Math.random() - 0.5) * 0.006;
        trailPositions[nextSpark * 3 + 1] = at.y + (Math.random() - 0.5) * 0.006;
        trailPositions[nextSpark * 3 + 2] = at.z + (Math.random() - 0.5) * 0.006;
        trailAge[nextSpark] = now;
        nextSpark = (nextSpark + 1) % TRAIL;
        trailGeometry.attributes.position.needsUpdate = true;
    }

    function fadeTrail(now) {
        for (let i = 0; i < TRAIL; i++) {
            const left = Math.max(0, 1 - (now - trailAge[i]) / 9000);
            trailColours[i * 3] = left; trailColours[i * 3 + 1] = left * 0.8; trailColours[i * 3 + 2] = left * 0.4;
        }
        trailGeometry.attributes.color.needsUpdate = true;
    }

    // the radar's ping on the ground under the sleigh, and the line down to it
    const ping = new THREE.Mesh(new THREE.RingGeometry(0.026, 0.03, 48),
        new THREE.MeshBasicMaterial({ color: 0x7dffb0, transparent: true, side: THREE.DoubleSide, depthWrite: false }));
    ping.rotation.x = -Math.PI / 2;
    ping.visible = false;
    island.scene.add(ping);
    const stemGeometry = new THREE.BufferGeometry().setFromPoints([new THREE.Vector3(), new THREE.Vector3()]);
    const stem = new THREE.Line(stemGeometry, new THREE.LineBasicMaterial({ color: 0x7dffb0, transparent: true, opacity: 0.45 }));
    stem.frustumCulled = false;
    stem.visible = false;
    island.scene.add(stem);

    // ---------- names on the map ----------

    island.removeLabels('place'); // the stops are the names here
    STOPS.forEach(function (stop) {
        stop.label = island.addLabel(stop.name, 'stop', 1, island.project(stop.lon, stop.lat, stop.ground + 40));
    });
    const santaPoint = new THREE.Vector3();
    const santaLabel = island.addLabel('🎅 Santa', 'santa', 0, santaPoint);

    // ---------- what the page says ----------

    const find = function (name) { return document.querySelector('[data-santa-' + name + ']'); };
    const pill = find('pill'), statusText = find('status'), nextText = find('next'), countdown = find('countdown');
    const countText = find('count'), countNote = find('count-note'), stopList = find('stops'), blip = find('blip');
    const followButton = find('follow'), replayButton = find('replay');
    let population = null, shownVisited = -1, shownStatus = '', follow = true;

    if (stopList) {
        STOPS.forEach(function (stop) {
            stop.item = document.createElement('li');
            stop.item.textContent = stop.name;
            stopList.appendChild(stop.item);
        });
    }

    fetch('/api/population/parish.json')
        .then(function (reply) { if (!reply.ok) throw new Error(); return reply.json(); })
        .then(function (rows) { population = rows[rows.length - 1]; shownVisited = -1; })
        .catch(function () { if (countText) countText.textContent = 'Not available'; });

    if (followButton) {
        followButton.addEventListener('click', function () {
            follow = !follow;
            followButton.setAttribute('aria-pressed', follow ? 'true' : 'false');
        });
    }

    if (replayButton) {
        replayButton.addEventListener('click', function () { replayFrom = Date.now(); });
    }

    function span(ms) {
        const seconds = Math.max(0, Math.floor(ms / 1000));
        const days = Math.floor(seconds / 86400), hours = Math.floor(seconds % 86400 / 3600), minutes = Math.floor(seconds % 3600 / 60);
        const say = function (count, word) { return count + ' ' + word + (count === 1 ? '' : 's'); };
        if (days) return say(days, 'day') + ' ' + say(hours, 'hour');
        if (hours) return say(hours, 'hour') + ' ' + say(minutes, 'minute');
        return say(minutes, 'minute') + ' ' + say(seconds % 60, 'second');
    }

    function showVisited(visited) {
        if (visited === shownVisited) return;
        shownVisited = visited;
        const lit = new Set();
        let people = 0, everyone = 0;
        STOPS.forEach(function (stop, i) {
            const done = i < visited;
            if (stop.item) stop.item.classList.toggle('is-visited', done);
            if (stop.label.element) stop.label.element.classList.toggle('is-visited', done);
            if (done && stop.number) lit.add(stop.number);
            if (population && stop.key && population[stop.key] != null) {
                everyone += population[stop.key];
                if (done) people += population[stop.key];
            }
        });
        island.tintParishes(function (number) { return lit.has(number) ? GOLD : null; });
        if (population && countText) {
            countText.textContent = people.toLocaleString('en-GB') + ' of ' + everyone.toLocaleString('en-GB');
            if (countNote) countNote.textContent = 'People living in the parishes visited so far (population by parish, ' + population.Year + '). Alderney and Sark are not in those figures.';
        }
    }

    function say(status, next, until, now) {
        if (status !== shownStatus) {
            shownStatus = status;
            if (statusText) statusText.textContent = status;
            if (pill) pill.textContent = status;
        }
        if (nextText) nextText.textContent = next;
        if (countdown) countdown.textContent = until ? span(until - now) : '';
    }

    // ---------- every frame ----------

    const at = new THREE.Vector3(), before = new THREE.Vector3(), ahead = new THREE.Vector3(), move = new THREE.Vector3();
    let lastFrame = 0, lastWords = 0, current = -1;

    island.eachFrame(function (frame) {
        const now = clock(), state = phaseAt(now);
        const flying = state.phase === 'deliver' || state.phase === 'check';
        const pose = flying ? poseAt(state.phase === 'check' ? checkLegs : deliveryLegs, state.share) : null;
        const stretch = island.land.scale.y;
        const seconds = Math.min(0.1, (frame - lastFrame) / 1000);
        lastFrame = frame;

        sleigh.visible = ping.visible = stem.visible = flying;
        if (santaLabel.element) santaLabel.element.style.visibility = flying ? '' : 'hidden';

        if (pose) {
            const metres = pose.height + (state.phase === 'check' ? CHECK_HEIGHT : 0);
            at.copy(island.project(pose.lon, pose.lat, metres));
            santaPoint.copy(at);
            santaPoint.y += 0.012;
            at.y *= stretch;

            before.copy(sleigh.position);
            sleigh.position.copy(at);
            move.copy(at).sub(before);
            if (move.lengthSq() > 1e-12 && move.lengthSq() < 1) {
                ahead.lerp(move.normalize(), 0.15).normalize();
                sleigh.lookAt(move.copy(at).add(ahead));
            }
            // far away it is drawn bigger, so it can always be found
            sleigh.scale.setScalar(THREE.MathUtils.clamp(island.camera.position.distanceTo(at) / 1.6, 0.7, 5));

            const ground = Math.max(0, island.groundAt(pose.lon, pose.lat)) / UNIT * stretch + 0.0015;
            const beat = frame / 1600 % 1;
            ping.position.set(at.x, ground, at.z);
            ping.scale.setScalar(0.6 + beat * 2.4);
            ping.material.opacity = 0.75 * (1 - beat);
            stemGeometry.attributes.position.setXYZ(0, at.x, at.y, at.z);
            stemGeometry.attributes.position.setXYZ(1, at.x, ground, at.z);
            stemGeometry.attributes.position.needsUpdate = true;

            spark(at, frame);

            if (follow) {
                // slide the camera and what it looks at along with the sleigh, keeping the angle the viewer chose
                move.set(at.x - island.controls.target.x, 0, at.z - island.controls.target.z).multiplyScalar(1 - Math.exp(-seconds * 2.5));
                island.controls.target.add(move);
                island.camera.position.add(move);
            }
        }
        fadeTrail(frame);

        if (frame - lastWords < 250) return;
        lastWords = frame;

        const visited = state.phase === 'deliver' ? pose.visited : state.phase === 'done' ? STOPS.length : 0;
        showVisited(visited);

        const nowAt = flying && pose.stop >= 0 ? pose.stop : -1;
        if (nowAt !== current) {
            STOPS.forEach(function (stop, i) { if (stop.item) stop.item.classList.toggle('is-current', i === nowAt); });
            current = nowAt;
        }

        if (blip) {
            blip.hidden = !flying;
            if (flying) {
                // the scope reaches 45 km from the middle of Guernsey
                let x = (pose.lon + 2.585) * map.metresPerDegreeLon / 45000, y = (49.458 - pose.lat) * map.metresPerDegreeLat / 45000;
                const out = Math.hypot(x, y);
                if (out > 0.95) { x *= 0.95 / out; y *= 0.95 / out; }
                blip.style.left = (50 + x * 50).toFixed(1) + '%';
                blip.style.top = (50 + y * 50).toFixed(1) + '%';
            }
        }

        // the replay is for the morning after: on the night it would show the presents arriving too soon
        if (replayButton) replayButton.hidden = !(state.live && state.phase === 'done');

        // The quick run reads just like the real one, so a parent can play it at a time that suits them.
        // Only the other tile differs: the countdown before the night, and a line about the replay after it.
        const aside = state.replay ? 'What happened in the night, played back quickly.'
            : state.preview && state.until ? 'The radar goes live at 5pm on Christmas Eve, in' : null;

        if (state.phase === 'check') {
            say((pose.delivering ? 'Checking who is asleep in ' : 'Flying to ') + STOPS[pose.stop].name,
                'Santa cannot land until everyone is in bed. Deliveries start at midnight, in', state.until, now);
        } else if (state.phase === 'wait') {
            say('Waiting above the clouds until the islands are asleep', 'Deliveries start at midnight, in', state.until, now);
        } else if (state.phase === 'done') {
            say('All delivered. Happy Christmas!', aside || (state.preview ? 'Every stop visited.' : 'Every stop visited. See you next year.'), state.until, now);
        } else if (pose.stop < 0) {
            say('All delivered, and away to the west', aside || 'Every stop visited.', state.until, now);
        } else {
            const stop = STOPS[pose.stop], after = STOPS[pose.stop + 1];
            say((pose.delivering ? 'Delivering in ' : 'Flying to ') + stop.name,
                aside || (pose.delivering ? (after ? 'Next stop: ' + after.name : 'Last stop of the night') : 'Stop ' + (pose.stop + 1) + ' of ' + STOPS.length),
                state.until, now);
        }
    });
}

if (holder) {
    if (holder.island) start(holder.island);
    else holder.addEventListener('island-ready', function () { start(holder.island); });
}

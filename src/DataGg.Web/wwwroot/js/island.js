// The 3D island on the Maps page: Guernsey, Herm, Sark and Alderney built from grids of heights, with roads,
// parishes, place names and today's flights and sailings laid over the top.
import * as THREE from 'three';
import { OrbitControls } from 'three/addons/controls/OrbitControls.js';

const holder = document.querySelector('[data-island]');
// data-island-night: a snowy island under the moon, for the Santa radar
const night = !!holder && holder.hasAttribute('data-island-night');
const status = document.querySelector('[data-island-status]');

function cssVar(name) {
    return getComputedStyle(document.documentElement).getPropertyValue(name).trim();
}

function fail(message) {
    if (status) status.textContent = message;
    holder.classList.add('is-failed');
}

function ramp(stops) {
    return function (t, target) {
        for (let i = 1; i < stops.length; i++) {
            if (t <= stops[i][0]) {
                const span = (t - stops[i - 1][0]) / (stops[i][0] - stops[i - 1][0]);
                return target.copy(stops[i - 1][1]).lerp(stops[i][1], span);
            }
        }
        return target.copy(stops[stops.length - 1][1]);
    };
}

// Height colours, low to high: beach, lowland green, upland green, high ground.
const heightColour = ramp([
    [0.00, new THREE.Color('#d9c99a')],
    [0.06, new THREE.Color('#9cbf6b')],
    [0.45, new THREE.Color('#5c9a4f')],
    [0.80, new THREE.Color('#3f7a45')],
    [1.00, new THREE.Color('#6f6a4f')]
]);

// The same heights under snow.
const snowColour = ramp([
    [0.00, new THREE.Color('#b9c4d0')],
    [0.06, new THREE.Color('#e4ebf2')],
    [0.60, new THREE.Color('#f4f7fa')],
    [1.00, new THREE.Color('#ffffff')]
]);

// Parish figures, low to high: one hue, light to dark.
const FIGURE_STOPS = ['#fde6ef', '#f5a6c6', '#e0508e', '#b3175a', '#6d0b38'];
const figureColour = ramp(FIGURE_STOPS.map(function (hex, i) { return [i / (FIGURE_STOPS.length - 1), new THREE.Color(hex)]; }));
const NO_FIGURE = new THREE.Color('#b4b8b0');

const SEA_BED = -2;      // metres: where the grid is sea, so the coast dips under the water
const UNIT = 7000;       // metres to one scene unit
const ROAD_STEP = 12;    // metres: lines are cut this short so they follow the ground
const ROAD_LIFT = 2.5;   // metres above the ground
const STRIP_LIFT = 1.5;  // metres: the runway and taxiways sit between the ground and the roads
const STRIP_WIDTH = [45, 18]; // metres: runway, taxiway
const CENTRE = [-2.585, 49.458]; // Guernsey sits at the middle of the scene

// Names shown on the map. The last number is how close you have to be: 1 always, 2 nearer, 3 nearest.
const PLACES = [
    ['St Peter Port', -2.5390, 49.4568, 1], ['Guernsey Airport', -2.6020, 49.4347, 1], ['Herm', -2.4494, 49.4728, 1],
    ['Sark', -2.3596, 49.4352, 1], ['Alderney', -2.2000, 49.7150, 1],
    ['Castle Cornet', -2.5267, 49.4531, 2], ["L'Ancresse Bay", -2.5262, 49.5059, 2], ['Cobo Bay', -2.5995, 49.4803, 2],
    ['Vazon Bay', -2.6180, 49.4705, 2], ['Rocquaine Bay', -2.6604, 49.4378, 2], ['Lihou', -2.6682, 49.4605, 2],
    ['Jethou', -2.4623, 49.4588, 2], ['Brecqhou', -2.3884, 49.4314, 2], ['Little Sark', -2.3747, 49.4139, 2],
    ['St Anne', -2.2052, 49.7144, 2], ['Braye Harbour', -2.2023, 49.7238, 2], ['Burhou', -2.2523, 49.7310, 2],
    ['Alderney Airport', -2.2147, 49.7061, 2],
    ['Fort Grey', -2.6551, 49.4393, 3], ['Little Chapel', -2.5877, 49.4426, 3], ['Saumarez Park', -2.5799, 49.4703, 3],
    ['Vale Castle', -2.5091, 49.4851, 3], ['Fermain Bay', -2.5361, 49.4354, 3], ['Hauteville House', -2.5377, 49.4513, 3],
    ['Bordeaux Harbour', -2.5065, 49.4902, 3], ['Beaucette Marina', -2.5050, 49.5032, 3], ['Grandes Rocques', -2.5880, 49.4852, 3],
    ['Port Soif', -2.5815, 49.4877, 3], ['Shell Beach', -2.4479, 49.4801, 3], ['Fort Clonque', -2.2327, 49.7136, 3]
];

// The tour: where to look, how close, and which side to look from (0 from the south, 90 from the east).
const TOUR = [
    [-2.535, 49.455, 0.34, 90], [-2.535, 49.426, 0.34, 45], [-2.575, 49.423, 0.34, 0], [-2.662, 49.432, 0.34, -60],
    [-2.660, 49.455, 0.34, -90], [-2.610, 49.475, 0.34, -115], [-2.530, 49.500, 0.34, -180], [-2.510, 49.485, 0.34, -240],
    [-2.450, 49.472, 0.26, -260], [-2.362, 49.430, 0.40, -300], [-2.585, 49.458, 1.00, -360]
];
const TOUR_SECONDS = 120;

function start() {
    let renderer;
    try {
        renderer = new THREE.WebGLRenderer({ antialias: true });
    } catch (e) {
        fail('This browser could not start WebGL, so the 3D view is unavailable.');
        return;
    }

    renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 2));
    renderer.shadowMap.enabled = true;
    renderer.shadowMap.type = THREE.PCFSoftShadowMap;
    renderer.localClippingEnabled = true;
    holder.insertBefore(renderer.domElement, holder.firstChild);
    renderer.domElement.setAttribute('aria-label', 'Interactive 3D model of Guernsey, Herm, Sark and Alderney');
    renderer.domElement.setAttribute('role', 'img');

    const scene = new THREE.Scene();
    const camera = new THREE.PerspectiveCamera(35, 16 / 9, 0.01, 100);

    const controls = new OrbitControls(camera, renderer.domElement);
    controls.enableDamping = true;
    controls.maxPolarAngle = Math.PI * 0.49; // never go under the sea
    controls.minDistance = 0.15;
    controls.maxDistance = 10;

    const reduceMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    controls.autoRotate = !reduceMotion;
    controls.autoRotateSpeed = 0.6;

    const sky = new THREE.HemisphereLight(0xffffff, 0x5b6b7a, 1.5);
    scene.add(sky);
    const sun = new THREE.DirectionalLight(0xfff2dd, 2.2);
    sun.castShadow = true;
    sun.shadow.mapSize.set(2048, 2048);
    sun.shadow.camera.left = -1.6; sun.shadow.camera.right = 1.6;
    sun.shadow.camera.top = 1.6; sun.shadow.camera.bottom = -1.6;
    sun.shadow.camera.near = 0.5; sun.shadow.camera.far = 14;
    sun.shadow.bias = -0.0004;
    sun.shadow.normalBias = 0.003;
    scene.add(sun);
    scene.add(sun.target);

    // The sea is painted first and the land is cut off at the waterline, so low ground a metre or two
    // above the sea never flickers against it.
    const sea = new THREE.Mesh(
        new THREE.CircleGeometry(16, 96),
        new THREE.MeshStandardMaterial({ color: 0x3d8fc4, roughness: 0.35, metalness: 0.1, depthWrite: false })
    );
    sea.rotation.x = -Math.PI / 2;
    sea.renderOrder = -1;
    sea.receiveShadow = true;
    scene.add(sea);
    const waterPlane = new THREE.Plane(new THREE.Vector3(0, 1, 0), 0);
    const waterline = [waterPlane];

    const land = new THREE.Group(); // scaled vertically by the height control
    scene.add(land);
    // pushed back a touch in depth so the lines always draw over the ground
    const landMaterial = new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.9, polygonOffset: true, polygonOffsetFactor: 2, polygonOffsetUnits: 2, clippingPlanes: waterline });
    const wireMaterial = new THREE.MeshBasicMaterial({ wireframe: true, transparent: true, opacity: 0.35, clippingPlanes: waterline });
    const wire = new THREE.Group();
    wire.visible = false;
    land.add(wire);

    const roads = new THREE.Group();
    land.add(roads);
    const boundaries = new THREE.Group(); // parish boundaries, shown with the parish figures
    boundaries.visible = false;
    land.add(boundaries);
    // at night the roads are the street lights
    const mainRoadMaterial = new THREE.LineBasicMaterial({ color: night ? 0xffc46b : 0xffffff, clippingPlanes: waterline });
    const minorRoadMaterial = new THREE.LineBasicMaterial({ color: night ? 0xffb14a : 0xf4ecd6, transparent: true, opacity: night ? 0.45 : 0.6, clippingPlanes: waterline });
    const boundaryMaterial = new THREE.LineBasicMaterial({ color: 0x1c2733, transparent: true, opacity: 0.75, clippingPlanes: waterline });
    const runwayMaterial = new THREE.MeshStandardMaterial({ color: 0x4a5058, roughness: 0.95, side: THREE.DoubleSide, polygonOffset: true, polygonOffsetFactor: 1, polygonOffsetUnits: 1, clippingPlanes: waterline });
    const taxiwayMaterial = new THREE.MeshStandardMaterial({ color: 0x666c74, roughness: 0.95, side: THREE.DoubleSide, polygonOffset: true, polygonOffsetFactor: 1, polygonOffsetUnits: 1, clippingPlanes: waterline });

    // moving flights and ferries
    const movers = new THREE.Group(); // inside the land, so heights stretch with it
    land.add(movers);
    const planeMaterial = new THREE.MeshBasicMaterial({ color: 0xffffff });
    const boatMaterial = new THREE.MeshBasicMaterial({ color: 0xffd166 });
    const stemMaterial = new THREE.LineBasicMaterial({ color: 0xffffff, transparent: true, opacity: 0.5 });
    const moverGeometry = new THREE.SphereGeometry(0.008, 12, 8);

    let dark = false;

    function applyTheme() {
        dark = cssVar('color-scheme') === 'dark'
            || getComputedStyle(document.documentElement).colorScheme === 'dark';
        scene.background = new THREE.Color(night ? '#071224' : cssVar('--surface') || '#ffffff');
        scene.fog = new THREE.Fog(scene.background, 8, 20);
        sea.material.color.set(night ? 0x0c2a47 : dark ? 0x1d4f73 : 0x3d8fc4);
        wireMaterial.color.set(dark ? 0xffffff : 0x10202c);
        setSun();
    }
    new MutationObserver(applyTheme).observe(document.documentElement, { attributes: true, attributeFilter: ['data-theme'] });
    window.matchMedia('(prefers-color-scheme: dark)').addEventListener('change', applyTheme);

    // ---------- the camera ----------

    // where the camera sits when looking at Guernsey, as an offset from the point it looks at
    const VIEW = new THREE.Vector3(-0.3, 1.55, 2.25);
    const UP = new THREE.Vector3(0, 1, 0);
    let flight = null; // a move between islands that is under way
    let tour = null;   // the trip round the coast, while it is running

    function resetView() {
        flight = null;
        stopTour();
        camera.position.copy(VIEW);
        controls.target.set(0, 0, 0);
        controls.update();
    }

    /** Glides the camera to look at a point, then calls back. */
    function glide(target, position, then) {
        controls.autoRotate = false;
        if (reduceMotion && !then) {
            camera.position.copy(position);
            controls.target.copy(target);
            controls.update();
            return;
        }
        flight = { fromPosition: camera.position.clone(), fromTarget: controls.target.clone(), position: position, target: target, started: performance.now(), then: then };
    }

    /** Looks at a point from the usual angle, closer in for a smaller island. */
    function flyTo(target, closeness) {
        stopTour();
        glide(target, target.clone().addScaledVector(VIEW, closeness));
    }

    controls.addEventListener('start', function () {
        controls.autoRotate = false;
        flight = null;
        stopTour();
    });

    function resize() {
        const width = holder.clientWidth, height = holder.clientHeight;
        if (!width || !height) return;
        renderer.setSize(width, height, false);
        camera.aspect = width / height;
        camera.updateProjectionMatrix();
    }
    new ResizeObserver(resize).observe(holder);
    resize();

    // ---------- sun ----------

    const sunInput = document.querySelector('[data-island-sun]');
    const sunLabel = document.querySelector('[data-island-sun-label]');
    const sunDirection = new THREE.Vector3();

    /** Puts the sun where it would be at that time on a summer's day: up in the east, round by the south, down in the west. */
    function setSun() {
        if (night) {
            // a moon high in the south-east
            sunDirection.set(0.45, 0.62, 0.64).normalize();
            sun.color.set(0xa9c2ff);
            sun.intensity = 1.5;
            sky.intensity = 0.55;
            return;
        }
        const hour = sunInput ? Number(sunInput.value) : 13;
        const day = Math.min(1, Math.max(0, (hour - 5) / 16));
        const bearing = (70 + day * 220) * Math.PI / 180;           // clockwise from north
        const height = Math.max(0.035, Math.sin(day * Math.PI)) * 62 * Math.PI / 180;
        sunDirection.set(Math.sin(bearing) * Math.cos(height), Math.sin(height), -Math.cos(bearing) * Math.cos(height));

        const strength = Math.sin(height) / Math.sin(62 * Math.PI / 180); // 0 at the horizon, 1 at midday
        sun.color.set(0xff9a55).lerp(new THREE.Color(0xfff2dd), Math.min(1, strength * 1.4));
        sun.intensity = (dark ? 1.6 : 2.2) * (0.35 + 0.65 * strength);
        sky.intensity = 0.75 + 0.75 * strength;

        if (sunLabel) {
            const minutes = Math.round(hour * 60);
            sunLabel.textContent = String(Math.floor(minutes / 60)).padStart(2, '0') + ':' + String(minutes % 60).padStart(2, '0');
        }
    }
    if (sunInput) sunInput.addEventListener('input', setSun);

    // ---------- labels ----------

    const labelLayer = holder.querySelector('[data-island-labels]');
    const labels = []; // { text, kind, rank, point, element }
    const projected = new THREE.Vector3();
    let showPlaces = true;

    function addLabel(text, kind, rank, point) {
        const label = { text: text, kind: kind, rank: rank, point: point, element: null };
        if (labelLayer) {
            label.element = document.createElement('span');
            label.element.className = 'island-label is-' + kind;
            label.element.textContent = text;
            label.element.hidden = true;
            labelLayer.appendChild(label.element);
        }
        labels.push(label);
        return label;
    }

    function removeLabels(kind) {
        for (let i = labels.length - 1; i >= 0; i--) {
            if (labels[i].kind !== kind) continue;
            if (labels[i].element) labels[i].element.remove();
            labels.splice(i, 1);
        }
    }

    /** Which labels fit in a view of that size, most important first, and where they go. */
    function layoutLabels(width, height, size) {
        const distance = camera.position.distanceTo(controls.target);
        const reach = ride ? 2 : distance < 0.9 ? 3 : distance < 2 ? 2 : 1;
        const placed = [], taken = [];

        labels.slice().sort(function (a, b) { return a.rank - b.rank; }).forEach(function (label) {
            if (label.kind === 'place' && (!showPlaces || label.rank - 10 > reach)) return;
            if (label.kind === 'parish' && !figures) return;

            projected.copy(label.point);
            projected.y *= land.scale.y;
            projected.project(camera);
            if (projected.z > 1 || Math.abs(projected.x) > 1.02 || Math.abs(projected.y) > 1.02) return;

            const x = (projected.x + 1) / 2 * width, y = (1 - projected.y) / 2 * height;
            const half = (label.text.length * 6.6 + 16) * size / 2, tall = 22 * size;
            const box = [x - half, y - tall - 6 * size, x + half, y - 4 * size];
            for (let i = 0; i < taken.length; i++) {
                if (box[0] < taken[i][2] && box[2] > taken[i][0] && box[1] < taken[i][3] && box[3] > taken[i][1]) return;
            }
            taken.push(box);
            placed.push({ label: label, x: x, y: y });
        });
        return placed;
    }

    function placeLabels() {
        if (!labelLayer) return;
        const shown = new Set();
        layoutLabels(holder.clientWidth, holder.clientHeight, 1).forEach(function (item) {
            shown.add(item.label);
            item.label.element.hidden = false;
            item.label.element.style.transform = 'translate(' + item.x.toFixed(1) + 'px,' + item.y.toFixed(1) + 'px) translate(-50%, -100%)';
        });
        labels.forEach(function (label) { if (!shown.has(label)) label.element.hidden = true; });
    }

    // ---------- terrain, roads and parishes ----------

    const base = holder.dataset.island;
    const regions = [];
    let map = null;      // what map.json says
    let figures = null;  // the parish figures being shown, or null
    let parishTint = null; // set by another script: gives a parish number a colour of its own, or nothing
    const everyFrame = []; // what other scripts want run before each frame is drawn

    /** Longitude and latitude to a point in the scene, at a height in metres. */
    function project(lon, lat, metres) {
        return new THREE.Vector3(
            (lon - CENTRE[0]) * map.metresPerDegreeLon / UNIT,
            (metres || 0) / UNIT,
            (CENTRE[1] - lat) * map.metresPerDegreeLat / UNIT);
    }

    /** The height of the ground in metres, or 0 at sea. */
    function groundAt(lon, lat) {
        for (let i = 0; i < regions.length; i++) {
            const region = regions[i], meta = region.meta;
            if (lon < meta.west || lon > meta.east || lat < meta.south || lat > meta.north) continue;
            return Math.max(0, region.ground((lon - meta.west) / (meta.east - meta.west) * (meta.width - 1), (meta.north - lat) / (meta.north - meta.south) * (meta.height - 1)));
        }
        return 0;
    }

    function loadRegion(meta) {
        const heightsLoaded = fetch(base + meta.name + '-height.png')
            .then(function (reply) { if (!reply.ok) throw new Error(); return reply.blob(); })
            .then(function (blob) { return createImageBitmap(blob, { colorSpaceConversion: 'none', premultiplyAlpha: 'none' }); })
            .then(function (image) {
                const canvas = document.createElement('canvas');
                canvas.width = meta.width; canvas.height = meta.height;
                const context = canvas.getContext('2d', { willReadFrequently: true });
                context.drawImage(image, 0, 0);
                const pixels = context.getImageData(0, 0, meta.width, meta.height).data;

                // red and green together hold the height in steps above the offset; blue is the parish
                const heights = new Float32Array(meta.width * meta.height), parish = new Uint8Array(heights.length);
                for (let i = 0; i < heights.length; i++) {
                    const metres = (pixels[i * 4] * 256 + pixels[i * 4 + 1]) * map.heightStep + map.heightOffset;
                    heights[i] = metres > 0 ? metres : SEA_BED;
                    parish[i] = pixels[i * 4 + 2];
                }
                return { heights: heights, parish: parish };
            });
        const linesLoaded = fetch(base + meta.name + '-roads.bin')
            .then(function (reply) { return reply.ok ? reply.arrayBuffer() : null; })
            .catch(function () { return null; });

        return Promise.all([heightsLoaded, linesLoaded]).then(function (loaded) {
            regions.push(buildRegion(meta, loaded[0].heights, loaded[0].parish, loaded[1]));
        });
    }

    function buildRegion(meta, heights, parish, lineData) {
        const w = meta.width, h = meta.height;
        const stepX = (meta.east - meta.west) / (w - 1) * map.metresPerDegreeLon / UNIT;
        const stepZ = (meta.north - meta.south) / (h - 1) * map.metresPerDegreeLat / UNIT;
        const originX = (meta.west - CENTRE[0]) * map.metresPerDegreeLon / UNIT;
        const originZ = (CENTRE[1] - meta.north) * map.metresPerDegreeLat / UNIT;
        const cellX = stepX * UNIT, cellZ = stepZ * UNIT; // metres to a grid square

        // only the squares that touch land are drawn
        const vertexOf = new Int32Array(w * h).fill(-1);
        const positions = [], cells = [], indices = [];

        function vertex(x, y) {
            const at = y * w + x;
            if (vertexOf[at] < 0) {
                vertexOf[at] = cells.length;
                cells.push(at);
                positions.push(originX + x * stepX, heights[at] / UNIT, originZ + y * stepZ);
            }
            return vertexOf[at];
        }

        for (let y = 0; y < h - 1; y++) {
            for (let x = 0; x < w - 1; x++) {
                const at = y * w + x;
                if (heights[at] <= 0 && heights[at + 1] <= 0 && heights[at + w] <= 0 && heights[at + w + 1] <= 0) continue;
                const a = vertex(x, y), b = vertex(x, y + 1), c = vertex(x + 1, y), d = vertex(x + 1, y + 1);
                indices.push(a, b, c, b, d, c);
            }
        }

        const geometry = new THREE.BufferGeometry();
        geometry.setAttribute('position', new THREE.Float32BufferAttribute(positions, 3));
        geometry.setAttribute('color', new THREE.BufferAttribute(new Float32Array(cells.length * 3), 3));
        geometry.setIndex(indices);
        geometry.computeVertexNormals();
        const mesh = new THREE.Mesh(geometry, landMaterial);
        mesh.castShadow = true;
        mesh.receiveShadow = true;
        land.add(mesh);
        wire.add(new THREE.Mesh(geometry, wireMaterial));

        /** The height of the drawn surface at a point on the grid, following the same triangles. */
        function ground(gx, gy) {
            const x = Math.min(w - 2, Math.max(0, Math.floor(gx))), y = Math.min(h - 2, Math.max(0, Math.floor(gy)));
            const fx = gx - x, fy = gy - y, at = y * w + x;
            const tl = heights[at], tr = heights[at + 1], bl = heights[at + w], br = heights[at + w + 1];
            return fx + fy <= 1
                ? tl + (tr - tl) * fx + (bl - tl) * fy
                : br + (bl - br) * (1 - fx) + (tr - br) * (1 - fy);
        }

        function point(target, gx, gy, lift) {
            target.push(originX + gx * stepX, (Math.max(0, ground(gx, gy)) + lift) / UNIT, originZ + gy * stepZ);
        }

        // a strip is two triangles for each short length, laid on the ground just under the roads
        function pave(target, width, x1, y1, x2, y2) {
            const dx = (x2 - x1) * cellX, dy = (y2 - y1) * cellZ, length = Math.hypot(dx, dy) || 1;
            const sideX = -dy / length * width / 2 / cellX, sideY = dx / length * width / 2 / cellZ;
            const corners = [[x1 - sideX, y1 - sideY], [x1 + sideX, y1 + sideY], [x2 - sideX, y2 - sideY], [x2 + sideX, y2 + sideY]];
            [0, 1, 2, 1, 3, 2].forEach(function (corner) { point(target, corners[corner][0], corners[corner][1], STRIP_LIFT); });
        }

        let runway = null; // the longest runway in this piece of the map

        if (lineData) {
            const data = new Uint16Array(lineData);
            const lines = [[], [], null, null, []]; // main roads, smaller roads, -, -, parish boundaries
            const strips = [[], []];                // the runway, its taxiways

            for (let i = 0; i + 1 < data.length;) {
                const kind = data[i], count = data[i + 1];
                i += 2;
                for (let p = 0; p < count - 1; p++) {
                    const x1 = data[i + p * 2] / 65535 * (w - 1), y1 = data[i + p * 2 + 1] / 65535 * (h - 1);
                    const x2 = data[i + p * 2 + 2] / 65535 * (w - 1), y2 = data[i + p * 2 + 3] / 65535 * (h - 1);
                    const parts = Math.max(1, Math.ceil(Math.hypot((x2 - x1) * cellX, (y2 - y1) * cellZ) / ROAD_STEP));
                    for (let s = 0; s < parts; s++) {
                        const ax = x1 + (x2 - x1) * s / parts, ay = y1 + (y2 - y1) * s / parts;
                        const bx = x1 + (x2 - x1) * (s + 1) / parts, by = y1 + (y2 - y1) * (s + 1) / parts;
                        if (kind === 2 || kind === 3) {
                            pave(strips[kind - 2], STRIP_WIDTH[kind - 2], ax, ay, bx, by);
                        } else if (lines[kind]) {
                            // a parish boundary is only drawn where it crosses land
                            if (kind === 4 && ground(ax, ay) <= 0 && ground(bx, by) <= 0) continue;
                            point(lines[kind], ax, ay, ROAD_LIFT);
                            point(lines[kind], bx, by, ROAD_LIFT);
                        }
                    }
                }
                if (kind === 2 && count > 1) {
                    const ends = [[data[i], data[i + 1]], [data[i + count * 2 - 2], data[i + count * 2 - 1]]].map(function (end) {
                        return [meta.west + end[0] / 65535 * (meta.east - meta.west), meta.north - end[1] / 65535 * (meta.north - meta.south)];
                    });
                    const length = Math.hypot((ends[1][0] - ends[0][0]) * map.metresPerDegreeLon, (ends[1][1] - ends[0][1]) * map.metresPerDegreeLat);
                    if (!runway || length > runway.length) runway = { length: length, ends: ends };
                }
                i += count * 2;
            }

            [[lines[0], mainRoadMaterial, roads], [lines[1], minorRoadMaterial, roads], [lines[4], boundaryMaterial, boundaries]].forEach(function (set) {
                if (!set[0].length) return;
                const lineGeometry = new THREE.BufferGeometry();
                lineGeometry.setAttribute('position', new THREE.Float32BufferAttribute(set[0], 3));
                set[2].add(new THREE.LineSegments(lineGeometry, set[1]));
            });
            strips.forEach(function (points, index) {
                if (!points.length) return;
                const stripGeometry = new THREE.BufferGeometry();
                stripGeometry.setAttribute('position', new THREE.Float32BufferAttribute(points, 3));
                stripGeometry.computeVertexNormals();
                const strip = new THREE.Mesh(stripGeometry, index === 0 ? runwayMaterial : taxiwayMaterial);
                strip.receiveShadow = true;
                roads.add(strip);
            });
        }

        return { meta: meta, heights: heights, parish: parish, cells: cells, geometry: geometry, ground: ground, runway: runway, squareKm: cellX * cellZ / 1e6 };
    }

    /** Colours the land: by height, or by the parish figures when they are showing. */
    function paint() {
        const colour = new THREE.Color();
        let top = 1;
        regions.forEach(function (region) {
            for (let i = 0; i < region.heights.length; i++) if (region.heights[i] > top) top = region.heights[i];
        });

        regions.forEach(function (region) {
            const colours = region.geometry.getAttribute('color');
            for (let i = 0; i < region.cells.length; i++) {
                const at = region.cells[i];
                if (figures) {
                    const value = figures.values[region.parish[at] - 1];
                    if (value == null) colour.copy(NO_FIGURE);
                    else figureColour((value - figures.low) / ((figures.high - figures.low) || 1), colour);
                } else {
                    (night ? snowColour : heightColour)(Math.min(1, Math.max(0, region.heights[at] / top)), colour);
                }
                const tint = parishTint && parishTint(region.parish[at]);
                if (tint) colour.lerp(tint, 0.55);
                colours.setXYZ(i, colour.r, colour.g, colour.b);
            }
            colours.needsUpdate = true;
        });
    }

    // ---------- parish figures ----------

    const figureChoice = document.querySelector('[data-island-figures]');
    const legend = holder.querySelector('[data-island-legend]');
    let population = null; // the latest row of the population by parish figures

    function number(value) {
        return Math.round(value).toLocaleString('en-GB');
    }

    function showFigures() {
        const choice = figureChoice ? figureChoice.value : '';
        removeLabels('parish');
        figures = null;

        if (choice && population) {
            // how much land each parish has, and where its middle is
            const parishes = map.parishes.map(function () { return { squares: 0, km: 0, lon: 0, lat: 0 }; });
            regions.forEach(function (region) {
                const meta = region.meta;
                for (let i = 0; i < region.heights.length; i++) {
                    const id = region.parish[i];
                    if (!id || region.heights[i] <= 0) continue;
                    const parish = parishes[id - 1];
                    parish.squares++;
                    parish.km += region.squareKm;
                    parish.lon += meta.west + (i % meta.width) / (meta.width - 1) * (meta.east - meta.west);
                    parish.lat += meta.north - Math.floor(i / meta.width) / (meta.height - 1) * (meta.north - meta.south);
                }
            });

            const values = map.parishes.map(function (parish, i) {
                const people = population[parish.key];
                if (people == null || !parishes[i].squares) return null;
                return choice === 'density' ? people / parishes[i].km : people;
            });
            const known = values.filter(function (value) { return value != null; });
            figures = {
                values: values,
                low: Math.min.apply(null, known),
                high: Math.max.apply(null, known),
                title: (choice === 'density' ? 'People per square kilometre' : 'Population') + ' by parish, ' + population.Year
            };

            map.parishes.forEach(function (parish, i) {
                if (values[i] == null) return;
                const lon = parishes[i].lon / parishes[i].squares, lat = parishes[i].lat / parishes[i].squares;
                addLabel(parish.name + ' ' + number(values[i]), 'parish', 1, project(lon, lat, groundAt(lon, lat) + 20));
            });
        }

        boundaries.visible = !!figures;
        if (legend) {
            legend.hidden = !figures;
            if (figures) {
                legend.querySelector('[data-island-legend-title]').textContent = figures.title;
                legend.querySelector('[data-island-legend-low]').textContent = number(figures.low);
                legend.querySelector('[data-island-legend-high]').textContent = number(figures.high);
                legend.querySelector('[data-island-legend-bar]').style.background = 'linear-gradient(to right, ' + FIGURE_STOPS.join(', ') + ')';
            }
        }
        paint();
    }

    if (figureChoice) {
        figureChoice.addEventListener('change', function () {
            if (population || !figureChoice.value) { showFigures(); return; }
            fetch('/api/population/parish.json')
                .then(function (reply) { if (!reply.ok) throw new Error(); return reply.json(); })
                .then(function (rows) { population = rows[rows.length - 1]; showFigures(); })
                .catch(function () { figureChoice.value = ''; setLive('The parish figures could not be loaded.'); });
        });
    }

    // ---------- load ----------

    applyTheme();
    resetView();

    fetch(base + 'map.json')
        .then(function (reply) { if (!reply.ok) throw new Error(); return reply.json(); })
        .then(function (loaded) {
            map = loaded;
            return Promise.all(map.regions.map(loadRegion));
        })
        .then(function () {
            paint();
            PLACES.forEach(function (place) {
                addLabel(place[0], 'place', 10 + place[3], project(place[1], place[2], groundAt(place[1], place[2]) + 20));
            });
            holder.classList.add('is-ready');
            if (status) status.textContent = '';

            // other scripts on the page (the Santa radar) can draw on the map once it is there
            holder.island = {
                scene: scene, camera: camera, controls: controls, land: land, map: map, regions: regions, reduceMotion: reduceMotion,
                project: project, groundAt: groundAt, addLabel: addLabel, removeLabels: removeLabels,
                tintParishes: function (tint) { parishTint = tint; paint(); },
                eachFrame: function (run) { everyFrame.push(run); }
            };
            holder.dispatchEvent(new CustomEvent('island-ready'));
        })
        .catch(function () {
            fail('The island could not be loaded.');
        });

    // ---------- today's flights and sailings ----------

    const AIRPORT = [-2.6020, 49.4347], HARBOUR = [-2.5235, 49.4560];
    const APPROACH_MINUTES = 12, CLIMB_MINUTES = 8, SAIL_MINUTES = 25;
    const liveToggle = document.querySelector('[data-island-live]');
    const liveStatus = document.querySelector('[data-island-live-status]');
    let liveTimer = null, journeys = [];

    function setLive(text) {
        if (liveStatus) liveStatus.textContent = text;
    }

    /** Roughly which way a place lies from Guernsey, as a compass bearing. */
    function bearingTo(place) {
        const name = (place || '').toLowerCase();
        if (name.indexOf('jersey') >= 0) return 140;
        if (name.indexOf('alderney') >= 0) return 35;
        if (name.indexOf('sark') >= 0 || name.indexOf('herm') >= 0) return 90;
        if (name.indexOf('cherbourg') >= 0) return 60;
        if (/malo|dinard|paris|rennes|france|dielette|diélette|carteret|granville/.test(name)) return 125;
        if (/exeter|bristol|newquay|plymouth|cardiff|dublin/.test(name)) return 340;
        return 15; // most of the rest is England, to the north
    }

    function away(from, bearing, km) {
        const angle = bearing * Math.PI / 180;
        return [from[0] + Math.sin(angle) * km * 1000 / map.metresPerDegreeLon, from[1] + Math.cos(angle) * km * 1000 / map.metresPerDegreeLat];
    }

    /** The way in to the runway from a place: a long leg, then lined up with the runway and down onto it. */
    function flightPath(place) {
        const far = away(AIRPORT, bearingTo(place), 28);
        const strip = regions.map(function (region) { return region.runway; }).filter(function (runway) {
            return runway && Math.abs(runway.ends[0][1] - AIRPORT[1]) < 0.05;
        })[0];
        if (strip) {
            // touch down on the end nearer to where the flight comes from, and roll to the other
            const east = strip.ends[0][0] > strip.ends[1][0] ? strip.ends[0] : strip.ends[1];
            const west = east === strip.ends[0] ? strip.ends[1] : strip.ends[0];
            const touch = far[0] > AIRPORT[0] ? east : west, stop = touch === east ? west : east;
            const out = 9000 / strip.length;
            const lineUp = [touch[0] + (touch[0] - stop[0]) * out, touch[1] + (touch[1] - stop[1]) * out];
            return [[far[0], far[1], 1400], [lineUp[0], lineUp[1], 600],
                [touch[0], touch[1], groundAt(touch[0], touch[1]) + 4], [stop[0], stop[1], groundAt(stop[0], stop[1]) + 4]];
        }
        const lineUp = away(AIRPORT, far[0] > AIRPORT[0] ? 90 : 270, 9);
        return [[far[0], far[1], 1800], [lineUp[0], lineUp[1], 600], [AIRPORT[0], AIRPORT[1], groundAt(AIRPORT[0], AIRPORT[1]) + 15]];
    }

    /** The way in to St Peter Port harbour: down the Little Russel from the north, or round from the south and east. */
    function sailingPath(place) {
        const bearing = bearingTo(place);
        if (bearing === 90) return [[-2.380, 49.437, 0], [-2.455, 49.452, 0], [HARBOUR[0], HARBOUR[1], 0]];
        if (bearing > 90 && bearing < 270) return [[-2.400, 49.300, 0], [-2.470, 49.405, 0], [-2.505, 49.448, 0], [HARBOUR[0], HARBOUR[1], 0]];
        return [[-2.440, 49.640, 0], [-2.478, 49.520, 0], [-2.495, 49.470, 0], [HARBOUR[0], HARBOUR[1], 0]];
    }

    function along(path, share) {
        const points = path.map(function (p) { return project(p[0], p[1], p[2]); });
        const lengths = [];
        let total = 0;
        for (let i = 1; i < points.length; i++) { lengths.push(points[i].distanceTo(points[i - 1])); total += lengths[i - 1]; }
        let left = Math.min(1, Math.max(0, share)) * total;
        for (let i = 0; i < lengths.length; i++) {
            if (left <= lengths[i] || i === lengths.length - 1) return points[i].clone().lerp(points[i + 1], lengths[i] ? Math.min(1, left / lengths[i]) : 0);
            left -= lengths[i];
        }
        return points[points.length - 1];
    }

    function clock(time) {
        return typeof time === 'string' && time.length >= 16 ? time.slice(11, 16) : '';
    }

    /** A board time such as "Approx 0935" on the same day as the timetabled time. */
    function boardTime(timetabled, text) {
        const found = /(\d{2}):?(\d{2})/.exec(text || '');
        if (!found || typeof timetabled !== 'string' || timetabled.length < 19) return timetabled;
        return timetabled.slice(0, 11) + found[1] + ':' + found[2] + ':00' + timetabled.slice(19);
    }

    function readBoards(replies) {
        const list = [];
        (replies[0] || []).forEach(function (flight) {
            const state = (flight.Status || '').toLowerCase();
            if (/cancel|landed|divert/.test(state)) return;
            const due = boardTime(flight.Time, /approx|expected|estimated/.test(state) ? flight.Status : '');
            list.push({ plane: true, arriving: true, text: flight.FlightNumber + ' from ' + flight.Source, at: Date.parse(due), time: clock(due), minutes: APPROACH_MINUTES, path: flightPath(flight.Source) });
        });
        (replies[1] || []).forEach(function (flight) {
            const state = (flight.Status || '').toLowerCase();
            if (/cancel|delay/.test(state)) return;
            list.push({ plane: true, arriving: false, text: flight.FlightNumber + ' to ' + flight.Dest, at: Date.parse(flight.Time), time: clock(flight.Time), minutes: CLIMB_MINUTES, path: flightPath(flight.Dest).reverse() });
        });
        (replies[2] || []).forEach(function (call) {
            if (call.Cancelled) return;
            const arriving = call.Type === 'Arrival';
            if (arriving && call.Actual) return; // already alongside
            const when = arriving ? (call.Expected || call.Time) : (call.Actual || call.Expected || call.Time);
            const place = arriving ? call.Source : call.Destination;
            const path = sailingPath(place);
            list.push({ plane: false, arriving: arriving, text: call.Vessel + (arriving ? ' from ' : ' to ') + place, at: Date.parse(when), time: clock(when), minutes: SAIL_MINUTES, path: arriving ? path : path.reverse() });
        });
        journeys = list.filter(function (journey) { return !isNaN(journey.at); });
    }

    function loadBoards() {
        Promise.all(['/api/flights/arrivals.json', '/api/flights/departures.json', '/api/sailings/harbour.json'].map(function (url) {
            return fetch(url).then(function (reply) { return reply.ok ? reply.json() : []; }).catch(function () { return []; });
        })).then(function (replies) {
            if (!liveTimer || !map) return;
            readBoards(replies);
            describeLive();
        });
    }

    /** Where everything that is on the move is right now. */
    function moveJourneys() {
        const now = Date.now();
        removeLabels('live');
        movers.children.forEach(function (child) { if (child.isLine) child.geometry.dispose(); });
        movers.clear();
        if (!liveTimer || !map) { moving = []; return 0; }

        let count = 0;
        const now_moving = [];
        journeys.forEach(function (journey) {
            const span = journey.minutes * 60000;
            // an arrival is on its way in for the minutes before its time; a departure is on its way out for the minutes after
            const share = journey.arriving ? 1 - (journey.at - now) / span : (now - journey.at) / span;
            if (share < 0 || share > 1) return;

            const at = along(journey.path, share);
            const dot = new THREE.Mesh(moverGeometry, journey.plane ? planeMaterial : boatMaterial);
            dot.position.copy(at);
            dot.scale.y = 1 / land.scale.y; // stays round however far the land is stretched
            movers.add(dot);
            if (journey.plane && at.y > 0.002) {
                const stem = new THREE.BufferGeometry().setFromPoints([at, new THREE.Vector3(at.x, 0, at.z)]);
                movers.add(new THREE.Line(stem, stemMaterial));
            }
            const label = addLabel((journey.plane ? '✈ ' : '⛴ ') + journey.text + ' · ' + journey.time, 'live', 0, at);
            if (label.element) {
                label.element.title = 'Ride along';
                label.element.addEventListener('pointerdown', function () { startRide(journey); });
            }
            now_moving.push(journey);
            count++;
        });
        moving = now_moving;
        return count;
    }

    function describeLive() {
        const count = moveJourneys();
        listRides();
        const now = Date.now();
        const next = journeys.filter(function (journey) { return journey.at > now; }).sort(function (a, b) { return a.at - b.at; })
            .slice(0, 2).map(function (journey) { return journey.text + ' at ' + journey.time; });
        setLive((count ? count + ' on the move now. ' : 'Nothing on the move right now. ')
            + (next.length ? 'Next: ' + next.join('; ') + '. ' : '')
            + 'Positions are an illustration along the usual routes, worked out from the board times, not tracked.');
    }

    if (liveToggle) {
        liveToggle.addEventListener('click', function () {
            if (liveTimer) {
                clearInterval(liveTimer);
                liveTimer = null;
                journeys = [];
                moveJourneys();
                listRides();
                setLive('');
            } else {
                liveTimer = setInterval(loadBoards, 60000);
                setLive('Loading today\'s flights and sailings…');
                loadBoards();
            }
            liveToggle.setAttribute('aria-pressed', liveTimer ? 'true' : 'false');
        });
    }

    // ---------- riding along ----------

    // Rides that are always there, whatever the boards say: [name, plane, arriving, place]
    const DEMO_RIDES = [
        ['Fly in from London', true, true, 'London Gatwick'],
        ['Fly in from Jersey', true, true, 'Jersey'],
        ['Take off for London', true, false, 'London Gatwick'],
        ['Sail in from England', false, true, 'Poole'],
        ['Sail in from Jersey', false, true, 'Jersey'],
        ['Sail out to Sark', false, false, 'Sark']
    ];
    const rideBar = holder.querySelector('[data-island-ride]');
    const rideText = holder.querySelector('[data-island-ride-text]');
    const rideLeave = holder.querySelector('[data-island-ride-leave]');
    const rideChoice = document.querySelector('[data-island-ride-choice]');
    const rideAt = new THREE.Vector3(), rideAhead = new THREE.Vector3(), rideLook = new THREE.Vector3();
    let ride = null;     // the journey being ridden, while one is
    let moving = [];     // the journeys on the move right now, for the ride list

    /** Sits the camera in a plane or on a boat and replays its route, quicker than life. */
    function startRide(journey) {
        if (!map) return;
        const back = ride ? ride.back : { position: camera.position.clone(), target: controls.target.clone() };
        flight = null;
        stopTour();
        controls.autoRotate = false;
        controls.enabled = false;
        // close to the ground the camera has to see things a few metres away
        camera.near = 0.0008;
        camera.far = 40;
        camera.updateProjectionMatrix();
        // from down here half the view is sky, so give it a sky and a haze to match
        scene.background = new THREE.Color(dark ? 0x10263a : 0xbfdcf1);
        scene.fog = new THREE.Fog(scene.background, 2.5, 11);

        ride = {
            journey: journey, back: back, started: performance.now(),
            seconds: journey.plane ? (journey.arriving ? 50 : 35) : 70,
            // a take-off is over once the islands are behind: after that it is only sea
            end: journey.plane && !journey.arriving ? 0.45 : 1,
            heading: new THREE.Vector3(0, 0, -1), turn: 0, tilt: 0
        };
        if (rideBar) rideBar.hidden = false;
        if (rideText) rideText.textContent = (journey.plane ? '✈ ' : '⛴ ') + journey.text + (journey.demo ? '' : ', replayed quicker than life');
    }

    function leaveRide() {
        if (!ride) return;
        const back = ride.back;
        ride = null;
        controls.enabled = true;
        camera.near = 0.01;
        camera.far = 100;
        camera.updateProjectionMatrix();
        camera.position.copy(back.position);
        controls.target.copy(back.target);
        controls.update();
        applyTheme();
        if (rideBar) rideBar.hidden = true;
    }

    function ridePoint(target, share) {
        target.copy(along(ride.journey.path, share));
        target.y *= land.scale.y;
        return target;
    }

    function moveRide(now) {
        const share = Math.min(ride.end, (now - ride.started) / 1000 / ride.seconds);
        ridePoint(rideAt, share);
        ridePoint(rideAhead, Math.min(1, share + 0.01));

        // face the way it is going; at the very end keep facing the way it was
        rideAhead.sub(rideAt);
        if (rideAhead.lengthSq() > 1e-10) ride.heading.copy(rideAhead).normalize();

        // eyes a little above the deck or the runway
        const eye = (ride.journey.plane ? 5 : 14) / UNIT * land.scale.y + (ride.journey.plane ? 0 : sea.position.y);
        camera.position.set(rideAt.x, rideAt.y + eye, rideAt.z);

        rideLook.copy(ride.heading);
        if (!ride.journey.plane) rideLook.y = 0;
        rideLook.y += ride.tilt - (ride.journey.plane ? 0.06 : 0.02);
        rideLook.applyAxisAngle(UP, ride.turn).normalize();
        controls.target.copy(camera.position).addScaledVector(rideLook, 1.2); // also where the sun's shadows are sharpest
        camera.lookAt(controls.target);

        if (share === ride.end && now - ride.started > (ride.seconds * ride.end + 2.5) * 1000) leaveRide();
    }

    // drag to look around while riding
    let looking = null;
    renderer.domElement.addEventListener('pointerdown', function (event) {
        if (!ride) return;
        looking = [event.clientX, event.clientY];
        renderer.domElement.setPointerCapture(event.pointerId);
    });
    renderer.domElement.addEventListener('pointermove', function (event) {
        if (!ride || !looking) return;
        ride.turn += (event.clientX - looking[0]) * 0.004;
        ride.tilt = Math.min(0.7, Math.max(-0.7, ride.tilt + (event.clientY - looking[1]) * 0.004));
        looking = [event.clientX, event.clientY];
    });
    ['pointerup', 'pointercancel'].forEach(function (name) {
        renderer.domElement.addEventListener(name, function () { looking = null; });
    });

    if (rideLeave) rideLeave.addEventListener('click', leaveRide);

    function listRides() {
        if (!rideChoice) return;
        while (rideChoice.options.length > 1) rideChoice.remove(1);
        moving.forEach(function (journey, i) {
            rideChoice.add(new Option('Now: ' + journey.text, 'now:' + i));
        });
        DEMO_RIDES.forEach(function (demo, i) {
            rideChoice.add(new Option(demo[0], 'demo:' + i));
        });
    }

    if (rideChoice) {
        listRides();
        rideChoice.addEventListener('change', function () {
            const picked = rideChoice.value.split(':');
            rideChoice.value = '';
            if (!map || picked.length < 2) return;
            if (picked[0] === 'now') {
                if (moving[Number(picked[1])]) startRide(moving[Number(picked[1])]);
                return;
            }
            const demo = DEMO_RIDES[Number(picked[1])];
            const path = demo[1] ? flightPath(demo[3]) : sailingPath(demo[3]);
            startRide({ demo: true, plane: demo[1], arriving: demo[2], text: demo[0], path: demo[2] ? path : path.reverse() });
        });
    }

    // ---------- controls ----------

    const height = document.querySelector('[data-island-height]');
    const heightLabel = document.querySelector('[data-island-height-label]');
    const seaInput = document.querySelector('[data-island-sea]');
    const seaLabel = document.querySelector('[data-island-sea-label]');

    /** Stretches the land, and puts the sea at its level against the stretched land. */
    function setHeight() {
        const factor = height ? Number(height.value) : 1;
        const rise = seaInput ? Number(seaInput.value) : 0;
        land.scale.y = factor;
        sea.position.y = rise / UNIT * factor;
        waterPlane.constant = -sea.position.y;
        if (heightLabel) heightLabel.textContent = factor.toFixed(1).replace('.0', '') + '×';
        if (seaLabel) seaLabel.textContent = rise ? '+' + rise + ' m' : 'today';
    }
    if (height) height.addEventListener('input', setHeight);
    if (seaInput) seaInput.addEventListener('input', setHeight);
    setHeight();

    function toggle(selector, group, after) {
        const button = document.querySelector(selector);
        if (!button) return;
        button.addEventListener('click', function () {
            const on = button.getAttribute('aria-pressed') !== 'true';
            button.setAttribute('aria-pressed', on ? 'true' : 'false');
            if (group) group.visible = on;
            if (after) after(on);
        });
    }
    toggle('[data-island-roads]', roads);
    toggle('[data-island-wire]', wire);
    toggle('[data-island-places]', null, function (on) { showPlaces = on; });

    // data-island-goto="longitude,latitude,closeness"
    document.querySelectorAll('[data-island-goto]').forEach(function (button) {
        button.addEventListener('click', function () {
            if (!map) return;
            const place = button.getAttribute('data-island-goto').split(',').map(Number);
            flyTo(project(place[0], place[1]), place[2]);
        });
    });

    const reset = document.querySelector('[data-island-reset]');
    if (reset) reset.addEventListener('click', resetView);

    // ---------- the tour ----------

    const tourToggle = document.querySelector('[data-island-tour]');

    function stopTour() {
        tour = null;
        const button = document.querySelector('[data-island-tour]');
        if (button) button.setAttribute('aria-pressed', 'false');
    }

    function startTour() {
        if (!map) return;
        const targets = [], positions = [];
        TOUR.forEach(function (stop) {
            const target = project(stop[0], stop[1]);
            targets.push(target);
            positions.push(target.clone().add(VIEW.clone().multiplyScalar(stop[2]).applyAxisAngle(UP, stop[3] * Math.PI / 180)));
        });
        const route = { targets: new THREE.CatmullRomCurve3(targets, true), positions: new THREE.CatmullRomCurve3(positions, true), started: 0 };

        tourToggle.setAttribute('aria-pressed', 'true');
        glide(targets[0], positions[0], function () {
            route.started = performance.now();
            tour = route;
        });
    }

    if (tourToggle) {
        tourToggle.addEventListener('click', function () {
            if (tourToggle.getAttribute('aria-pressed') === 'true') { flight = null; stopTour(); } else startTour();
        });
    }

    // ---------- full screen, presenting and saving a picture ----------

    const full = document.querySelector('[data-island-fullscreen]');
    const exit = holder.querySelector('[data-island-exit]');
    const present = document.querySelector('[data-island-present]');
    const save = document.querySelector('[data-island-save]');
    const titleInput = document.querySelector('[data-island-title-input]');
    const slideTitle = holder.querySelector('[data-island-slide-title]');

    function isBig() {
        return document.fullscreenElement === holder || holder.classList.contains('is-filling');
    }

    // Where the browser will not hand over the whole screen (an iPhone, an embedded view), the map
    // fills the window instead.
    function fill() {
        holder.classList.add('is-filling');
        document.documentElement.classList.add('island-open');
    }

    let wantBig = false;

    function enterBig() {
        wantBig = true;
        if (!holder.requestFullscreen) { fill(); return; }
        try {
            const asked = holder.requestFullscreen();
            if (asked && asked.catch) asked.catch(fill);
            // some embedded browsers neither grant the request nor refuse it
            setTimeout(function () { if (wantBig && document.fullscreenElement !== holder) fill(); }, 600);
        } catch (e) {
            fill();
        }
    }

    function leaveBig() {
        wantBig = false;
        if (document.fullscreenElement) document.exitFullscreen();
        holder.classList.remove('is-filling', 'is-presenting');
        document.documentElement.classList.remove('island-open');
    }

    document.addEventListener('fullscreenchange', function () {
        if (!document.fullscreenElement) wantBig = false;
        if (!isBig()) holder.classList.remove('is-presenting');
    });
    document.addEventListener('keydown', function (event) {
        if (event.key !== 'Escape') return;
        if (ride) leaveRide(); else if (holder.classList.contains('is-filling')) leaveBig();
    });

    if (full) full.addEventListener('click', function () { if (isBig()) leaveBig(); else enterBig(); });
    if (exit) exit.addEventListener('click', leaveBig);

    function title() {
        return titleInput ? titleInput.value.trim() : '';
    }

    function showTitle() {
        if (slideTitle) slideTitle.textContent = title();
    }

    if (titleInput) {
        // a link can carry the title: /Maps?title=Our+island
        const given = new URLSearchParams(location.search).get('title');
        if (given) titleInput.value = given.slice(0, 80);
        titleInput.addEventListener('input', showTitle);
        showTitle();
    }

    // Presenting: the map full screen with the title and the data.gg mark over it, turning slowly unless
    // the tour is running.
    if (present) {
        present.addEventListener('click', function () {
            showTitle();
            holder.classList.add('is-presenting');
            if (!tour && !flight) controls.autoRotate = !reduceMotion;
            if (!isBig()) enterBig();
        });
    }

    /** The current view as a 1920 by 1080 picture, with the labels, the title and the data.gg mark, for a slide. */
    function picture() {
        const width = 1920, height = 1080;

        renderer.setPixelRatio(1);
        renderer.setSize(width, height, false);
        camera.aspect = width / height;
        camera.updateProjectionMatrix();
        renderer.render(scene, camera);

        const canvas = document.createElement('canvas');
        canvas.width = width; canvas.height = height;
        const context = canvas.getContext('2d');
        context.drawImage(renderer.domElement, 0, 0, width, height);

        const font = getComputedStyle(document.body).fontFamily;
        context.textBaseline = 'alphabetic';

        // the names and figures, where they sit in this bigger view
        const size = 1.5;
        context.textAlign = 'center';
        context.lineJoin = 'round';
        layoutLabels(width, height, size).forEach(function (item) {
            const strong = item.label.kind !== 'place';
            context.font = (strong ? '700 ' : '500 ') + Math.round(14 * size) + 'px ' + font;
            context.lineWidth = 5;
            context.strokeStyle = 'rgba(8, 20, 32, 0.75)';
            context.strokeText(item.label.text, item.x, item.y - 10 * size);
            context.fillStyle = '#ffffff';
            context.fillText(item.label.text, item.x, item.y - 10 * size);
        });
        context.textAlign = 'left';

        if (figures) {
            const left = 64, top = 64, wide = 420;
            context.fillStyle = 'rgba(8, 20, 32, 0.72)';
            context.fillRect(left - 24, top - 24, wide + 48, 136);
            context.fillStyle = '#ffffff';
            context.font = '700 24px ' + font;
            context.fillText(figures.title, left, top + 10);
            const bar = context.createLinearGradient(left, 0, left + wide, 0);
            FIGURE_STOPS.forEach(function (hex, i) { bar.addColorStop(i / (FIGURE_STOPS.length - 1), hex); });
            context.fillStyle = bar;
            context.fillRect(left, top + 32, wide, 20);
            context.fillStyle = '#ffffff';
            context.font = '500 20px ' + font;
            context.fillText(number(figures.low), left, top + 84);
            context.textAlign = 'right';
            context.fillText(number(figures.high), left + wide, top + 84);
            context.textAlign = 'left';
        }

        renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 2));
        resize();

        // a shade along the bottom so the words read over land or sea
        const shade = context.createLinearGradient(0, height * 0.6, 0, height);
        shade.addColorStop(0, 'rgba(8, 20, 32, 0)');
        shade.addColorStop(1, 'rgba(8, 20, 32, 0.62)');
        context.fillStyle = shade;
        context.fillRect(0, height * 0.6, width, height * 0.4);

        // the sticker logo: black letters, white outline, soft shadow, a gold square for the full stop, tilted
        context.font = '400 60px "Bagel Fat One", ' + font;
        const dataWidth = context.measureText('data').width, ggWidth = context.measureText('gg').width;
        const pixel = 18, gap = 6, markWidth = dataWidth + ggWidth + pixel + gap * 2 + 16;
        const ggLeft = dataWidth + pixel + gap * 2;
        context.save();
        context.translate(width - 96 - markWidth + 8, height - 80);
        context.rotate(-4 * Math.PI / 180);
        context.textAlign = 'left';
        context.textBaseline = 'alphabetic';
        context.lineJoin = 'round';
        context.lineWidth = 18;
        context.strokeStyle = '#ffffff';
        context.fillStyle = '#ffffff';
        context.shadowColor = 'rgba(0, 0, 0, 0.35)';
        context.shadowBlur = 6;
        context.shadowOffsetY = 3;
        context.strokeText('data', 0, 0);
        context.strokeText('gg', ggLeft, 0);
        context.fillRect(dataWidth + gap - 6, -pixel - 6, pixel + 12, pixel + 12);
        context.shadowColor = 'transparent';
        context.fillStyle = '#111111';
        context.fillText('data', 0, 0);
        context.fillText('gg', ggLeft, 0);
        context.fillRect(dataWidth + gap, -pixel, pixel, pixel);
        context.fillStyle = '#f2c230';
        context.fillRect(dataWidth + gap + 3, -pixel + 3, pixel - 6, pixel - 6);
        context.restore();

        const words = title().split(/\s+/).filter(Boolean);
        if (words.length) {
            context.font = '700 84px ' + font;
            context.fillStyle = '#ffffff';
            const room = width - 96 * 2 - markWidth - 64, lines = [];
            let line = '';
            words.forEach(function (word) {
                const longer = line ? line + ' ' + word : word;
                if (line && context.measureText(longer).width > room) { lines.push(line); line = word; } else { line = longer; }
            });
            lines.push(line);
            lines.slice(-3).forEach(function (text, index, shown) {
                context.fillText(text, 96, height - 80 - (shown.length - 1 - index) * 96);
            });
        }

        return canvas;
    }

    if (save) {
        save.addEventListener('click', function () {
            picture().toBlob(function (blob) {
                if (!blob) return;
                const link = document.createElement('a');
                link.href = URL.createObjectURL(blob);
                link.download = 'data-gg-map.png';
                link.click();
                setTimeout(function () { URL.revokeObjectURL(link.href); }, 1000);
            }, 'image/png');
        });
    }

    // ---------- every frame ----------

    let lastMove = 0;

    renderer.setAnimationLoop(function () {
        const now = performance.now();

        if (ride) {
            moveRide(now);
        } else if (flight) {
            const t = Math.min(1, (now - flight.started) / 900);
            const eased = t < 0.5 ? 2 * t * t : 1 - Math.pow(-2 * t + 2, 2) / 2;
            camera.position.lerpVectors(flight.fromPosition, flight.position, eased);
            controls.target.lerpVectors(flight.fromTarget, flight.target, eased);
            if (t === 1) {
                const then = flight.then;
                flight = null;
                if (then) then();
            }
        } else if (tour) {
            const share = ((now - tour.started) / 1000 / TOUR_SECONDS) % 1;
            tour.positions.getPointAt(share, camera.position);
            tour.targets.getPointAt(share, controls.target);
        }
        for (let i = 0; i < everyFrame.length; i++) everyFrame[i](now);
        if (!ride) controls.update();

        // the sun follows what is being looked at, so its shadows are sharpest there
        sun.target.position.copy(controls.target);
        sun.position.copy(controls.target).addScaledVector(sunDirection, 6);

        if (liveTimer && now - lastMove > 1000) {
            lastMove = now;
            moveJourneys();
        }

        placeLabels();
        renderer.render(scene, camera);
    });
}

if (holder) start();

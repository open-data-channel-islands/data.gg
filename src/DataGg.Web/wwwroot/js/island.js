// The 3D island on the Maps page: Guernsey, Herm and Sark built from a grid of heights, with the roads laid over the top.
import * as THREE from 'three';
import { OrbitControls } from 'three/addons/controls/OrbitControls.js';

const holder = document.querySelector('[data-island]');
const status = document.querySelector('[data-island-status]');

function cssVar(name) {
    return getComputedStyle(document.documentElement).getPropertyValue(name).trim();
}

function fail(message) {
    if (status) status.textContent = message;
    holder.classList.add('is-failed');
}

// Height colours, low to high: beach, lowland green, upland green, high ground.
const RAMP = [
    [0.00, new THREE.Color('#d9c99a')],
    [0.06, new THREE.Color('#9cbf6b')],
    [0.45, new THREE.Color('#5c9a4f')],
    [0.80, new THREE.Color('#3f7a45')],
    [1.00, new THREE.Color('#6f6a4f')]
];

function rampColour(t, target) {
    for (let i = 1; i < RAMP.length; i++) {
        if (t <= RAMP[i][0]) {
            const span = (t - RAMP[i - 1][0]) / (RAMP[i][0] - RAMP[i - 1][0]);
            return target.copy(RAMP[i - 1][1]).lerp(RAMP[i][1], span);
        }
    }
    return target.copy(RAMP[RAMP.length - 1][1]);
}

function start() {
    let renderer;
    try {
        renderer = new THREE.WebGLRenderer({ antialias: true });
    } catch (e) {
        fail('This browser could not start WebGL, so the 3D view is unavailable.');
        return;
    }

    renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 2));
    holder.appendChild(renderer.domElement);
    renderer.domElement.setAttribute('aria-label', 'Interactive 3D model of Guernsey');
    renderer.domElement.setAttribute('role', 'img');

    const scene = new THREE.Scene();
    const camera = new THREE.PerspectiveCamera(35, 16 / 9, 0.01, 100);

    const controls = new OrbitControls(camera, renderer.domElement);
    controls.enableDamping = true;
    controls.maxPolarAngle = Math.PI * 0.49; // never go under the sea
    controls.minDistance = 0.15;
    controls.maxDistance = 8;

    const reduceMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    controls.autoRotate = !reduceMotion;
    controls.autoRotateSpeed = 0.6;
    controls.addEventListener('start', function () { controls.autoRotate = false; });

    scene.add(new THREE.HemisphereLight(0xffffff, 0x5b6b7a, 1.5));
    const sun = new THREE.DirectionalLight(0xfff2dd, 2.2);
    sun.position.set(-2, 3, 1.5);
    scene.add(sun);

    const sea = new THREE.Mesh(
        new THREE.CircleGeometry(9, 96),
        new THREE.MeshStandardMaterial({ color: 0x3d8fc4, roughness: 0.35, metalness: 0.1, depthWrite: false })
    );
    // The sea is painted first and the land is cut off at the waterline, so low ground a metre or two
    // above the sea never flickers against it.
    sea.renderOrder = -1;
    const waterline = [new THREE.Plane(new THREE.Vector3(0, 1, 0), 0)];
    renderer.localClippingEnabled = true;
    sea.rotation.x = -Math.PI / 2;
    scene.add(sea);

    const land = new THREE.Group(); // scaled vertically by the height control
    scene.add(land);
    // pushed back a touch in depth so the roads always draw over the ground
    const landMaterial = new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.9, polygonOffset: true, polygonOffsetFactor: 2, polygonOffsetUnits: 2, clippingPlanes: waterline });
    const wireMaterial = new THREE.MeshBasicMaterial({ wireframe: true, transparent: true, opacity: 0.35, clippingPlanes: waterline });
    const wire = new THREE.Group();
    wire.visible = false;
    land.add(wire);

    const roads = new THREE.Group();
    land.add(roads);
    const mainRoadMaterial = new THREE.LineBasicMaterial({ color: 0xffffff });
    const minorRoadMaterial = new THREE.LineBasicMaterial({ color: 0xf4ecd6, transparent: true, opacity: 0.6 });
    const runwayMaterial = new THREE.MeshStandardMaterial({ color: 0x4a5058, roughness: 0.95, side: THREE.DoubleSide, polygonOffset: true, polygonOffsetFactor: 1, polygonOffsetUnits: 1 });
    const taxiwayMaterial = new THREE.MeshStandardMaterial({ color: 0x666c74, roughness: 0.95, side: THREE.DoubleSide, polygonOffset: true, polygonOffsetFactor: 1, polygonOffsetUnits: 1 });

    function applyTheme() {
        const dark = cssVar('color-scheme') === 'dark'
            || getComputedStyle(document.documentElement).colorScheme === 'dark';
        scene.background = new THREE.Color(cssVar('--surface') || '#ffffff');
        scene.fog = new THREE.Fog(scene.background, 6, 14);
        sea.material.color.set(dark ? 0x1d4f73 : 0x3d8fc4);
        wireMaterial.color.set(dark ? 0xffffff : 0x10202c);
        sun.intensity = dark ? 1.6 : 2.2;
    }
    applyTheme();
    new MutationObserver(applyTheme).observe(document.documentElement, { attributes: true, attributeFilter: ['data-theme'] });
    window.matchMedia('(prefers-color-scheme: dark)').addEventListener('change', applyTheme);

    // where the camera sits when looking at Guernsey, as an offset from the point it looks at
    const VIEW = new THREE.Vector3(-0.3, 1.55, 2.25);
    let flight = null; // a move between islands that is under way

    function resetView() {
        flight = null;
        camera.position.copy(VIEW);
        controls.target.set(0, 0, 0);
        controls.update();
    }
    resetView();

    /** Glides the camera to look at a point from the usual angle, closer in for a smaller island. */
    function flyTo(target, closeness) {
        controls.autoRotate = false;
        const position = target.clone().addScaledVector(VIEW, closeness);
        if (reduceMotion) {
            camera.position.copy(position);
            controls.target.copy(target);
            controls.update();
            return;
        }
        flight = { fromPosition: camera.position.clone(), fromTarget: controls.target.clone(), position: position, target: target, started: performance.now() };
    }
    controls.addEventListener('start', function () { flight = null; });

    function resize() {
        const width = holder.clientWidth, height = holder.clientHeight;
        if (!width || !height) return;
        renderer.setSize(width, height, false);
        camera.aspect = width / height;
        camera.updateProjectionMatrix();
    }
    new ResizeObserver(resize).observe(holder);
    resize();

    // ---------- terrain and roads ----------

    const SEA_BED = -2;      // metres: where the grid is sea, so the coast dips under the water
    const UNIT = 7000;       // metres to one scene unit
    const ROAD_STEP = 12;    // metres: roads are cut this short so they follow the ground
    const ROAD_LIFT = 2.5;   // metres above the ground
    const STRIP_LIFT = 1.5;  // metres: the runway and taxiways sit between the ground and the roads

    const base = holder.dataset.island;
    let project = null; // longitude and latitude to a point in the scene, once the map has loaded

    function loadHeights(meta) {
        return fetch(base + 'bailiwick-height.png')
            .then(function (reply) { if (!reply.ok) throw new Error(); return reply.blob(); })
            .then(function (blob) { return createImageBitmap(blob, { colorSpaceConversion: 'none', premultiplyAlpha: 'none' }); })
            .then(function (image) {
                const canvas = document.createElement('canvas');
                canvas.width = meta.width; canvas.height = meta.height;
                const context = canvas.getContext('2d', { willReadFrequently: true });
                context.drawImage(image, 0, 0);
                const pixels = context.getImageData(0, 0, meta.width, meta.height).data;

                // red and green together hold the height in steps above the offset
                const heights = new Float32Array(meta.width * meta.height);
                for (let i = 0; i < heights.length; i++) {
                    const metres = (pixels[i * 4] * 256 + pixels[i * 4 + 1]) * meta.heightStep + meta.heightOffset;
                    heights[i] = metres > 0 ? metres : SEA_BED;
                }
                return heights;
            });
    }

    Promise.all([
        fetch(base + 'bailiwick.json').then(function (reply) { if (!reply.ok) throw new Error(); return reply.json(); }),
        fetch(base + 'bailiwick-roads.bin').then(function (reply) { return reply.ok ? reply.arrayBuffer() : null; }).catch(function () { return null; })
    ]).then(function (loaded) {
        const meta = loaded[0];
        return loadHeights(meta).then(function (heights) { build(meta, heights, loaded[1]); });
    }).catch(function () {
        fail('The island could not be loaded.');
    });

    function build(meta, heights, roadData) {
        const w = meta.width, h = meta.height;

        // Guernsey sits at the middle of the scene; Herm and Sark are off to the east
        const centreLon = -2.585, centreLat = 49.458;
        project = function (lon, lat) {
            return new THREE.Vector3((lon - centreLon) * meta.metresPerDegreeLon / UNIT, 0, (centreLat - lat) * meta.metresPerDegreeLat / UNIT);
        };
        const stepX = (meta.east - meta.west) / (w - 1) * meta.metresPerDegreeLon / UNIT;
        const stepZ = (meta.north - meta.south) / (h - 1) * meta.metresPerDegreeLat / UNIT;
        const originX = (meta.west - centreLon) * meta.metresPerDegreeLon / UNIT;
        const originZ = (centreLat - meta.north) * meta.metresPerDegreeLat / UNIT;

        // only the squares that touch land are drawn
        const vertexOf = new Int32Array(w * h).fill(-1);
        const positions = [], colours = [], indices = [];
        const colour = new THREE.Color();
        let top = 0;
        for (let i = 0; i < heights.length; i++) if (heights[i] > top) top = heights[i];

        function vertex(x, y) {
            const at = y * w + x;
            if (vertexOf[at] < 0) {
                vertexOf[at] = positions.length / 3;
                const metres = heights[at];
                positions.push(originX + x * stepX, metres / UNIT, originZ + y * stepZ);
                rampColour(Math.min(1, Math.max(0, metres / top)), colour);
                colours.push(colour.r, colour.g, colour.b);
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
        geometry.setAttribute('color', new THREE.Float32BufferAttribute(colours, 3));
        geometry.setIndex(indices);
        geometry.computeVertexNormals();
        land.add(new THREE.Mesh(geometry, landMaterial));
        wire.add(new THREE.Mesh(geometry, wireMaterial));

        if (roadData) buildRoads(meta, roadData, groundAt);

        /** The height of the drawn surface at a point on the grid, following the same triangles. */
        function groundAt(gx, gy) {
            const x = Math.min(w - 2, Math.max(0, Math.floor(gx))), y = Math.min(h - 2, Math.max(0, Math.floor(gy)));
            const fx = gx - x, fy = gy - y, at = y * w + x;
            const tl = heights[at], tr = heights[at + 1], bl = heights[at + w], br = heights[at + w + 1];
            return fx + fy <= 1
                ? tl + (tr - tl) * fx + (bl - tl) * fy
                : br + (bl - br) * (1 - fx) + (tr - br) * (1 - fy);
        }

        function buildRoads(meta, buffer, groundAt) {
            const data = new Uint16Array(buffer);
            const lines = [[], []]; // main roads, smaller roads
            const strips = [[], []]; // the airport runway, its taxiways
            const STRIP_WIDTH = [45, 18]; // metres
            const cellX = stepX * UNIT, cellZ = stepZ * UNIT; // metres to a grid square

            function push(target, gx, gy) {
                target.push(originX + gx * stepX, (Math.max(0, groundAt(gx, gy)) + ROAD_LIFT) / UNIT, originZ + gy * stepZ);
            }

            // a strip is two triangles for each short length, laid on the ground just under the roads
            function pave(target, width, x1, y1, x2, y2) {
                const dx = (x2 - x1) * cellX, dy = (y2 - y1) * cellZ, length = Math.hypot(dx, dy) || 1;
                const sideX = -dy / length * width / 2 / cellX, sideY = dx / length * width / 2 / cellZ;
                const corners = [[x1 - sideX, y1 - sideY], [x1 + sideX, y1 + sideY], [x2 - sideX, y2 - sideY], [x2 + sideX, y2 + sideY]];
                [0, 1, 2, 1, 3, 2].forEach(function (corner) {
                    const gx = corners[corner][0], gy = corners[corner][1];
                    target.push(originX + gx * stepX, (Math.max(0, groundAt(gx, gy)) + STRIP_LIFT) / UNIT, originZ + gy * stepZ);
                });
            }

            for (let i = 0; i + 1 < data.length;) {
                const kind = data[i], count = data[i + 1];
                const target = kind >= 2 ? strips[kind === 2 ? 0 : 1] : lines[kind];
                i += 2;
                for (let p = 0; p < count - 1; p++) {
                    const x1 = data[i + p * 2] / 65535 * (w - 1), y1 = data[i + p * 2 + 1] / 65535 * (h - 1);
                    const x2 = data[i + p * 2 + 2] / 65535 * (w - 1), y2 = data[i + p * 2 + 3] / 65535 * (h - 1);
                    const metres = Math.hypot((x2 - x1) * cellX, (y2 - y1) * cellZ);
                    const parts = Math.max(1, Math.ceil(metres / ROAD_STEP));
                    for (let s = 0; s < parts; s++) {
                        const ax = x1 + (x2 - x1) * s / parts, ay = y1 + (y2 - y1) * s / parts;
                        const bx = x1 + (x2 - x1) * (s + 1) / parts, by = y1 + (y2 - y1) * (s + 1) / parts;
                        if (kind >= 2) {
                            pave(target, STRIP_WIDTH[kind === 2 ? 0 : 1], ax, ay, bx, by);
                        } else {
                            push(target, ax, ay);
                            push(target, bx, by);
                        }
                    }
                }
                i += count * 2;
            }

            lines.forEach(function (points, index) {
                const roadGeometry = new THREE.BufferGeometry();
                roadGeometry.setAttribute('position', new THREE.Float32BufferAttribute(points, 3));
                roads.add(new THREE.LineSegments(roadGeometry, index === 0 ? mainRoadMaterial : minorRoadMaterial));
            });

            strips.forEach(function (points, index) {
                if (!points.length) return;
                const stripGeometry = new THREE.BufferGeometry();
                stripGeometry.setAttribute('position', new THREE.Float32BufferAttribute(points, 3));
                stripGeometry.computeVertexNormals();
                roads.add(new THREE.Mesh(stripGeometry, index === 0 ? runwayMaterial : taxiwayMaterial));
            });
        }

        holder.classList.add('is-ready');
        if (status) status.textContent = '';
    }

    // ---------- controls ----------

    const height = document.querySelector('[data-island-height]');
    const heightLabel = document.querySelector('[data-island-height-label]');
    function setHeight() {
        const factor = height ? Number(height.value) : 1;
        land.scale.y = factor;
        if (heightLabel) heightLabel.textContent = factor.toFixed(1).replace('.0', '') + '×';
    }
    if (height) height.addEventListener('input', setHeight);
    setHeight();

    const wireToggle = document.querySelector('[data-island-wire]');
    if (wireToggle) {
        wireToggle.addEventListener('click', function () {
            wire.visible = !wire.visible;
            wireToggle.setAttribute('aria-pressed', wire.visible ? 'true' : 'false');
        });
    }

    const roadToggle = document.querySelector('[data-island-roads]');
    if (roadToggle) {
        roadToggle.addEventListener('click', function () {
            roads.visible = !roads.visible;
            roadToggle.setAttribute('aria-pressed', roads.visible ? 'true' : 'false');
        });
    }

    // data-island-goto="longitude,latitude,closeness"
    document.querySelectorAll('[data-island-goto]').forEach(function (button) {
        button.addEventListener('click', function () {
            if (!project) return;
            const place = button.getAttribute('data-island-goto').split(',').map(Number);
            flyTo(project(place[0], place[1]), place[2]);
        });
    });

    const reset = document.querySelector('[data-island-reset]');
    if (reset) reset.addEventListener('click', resetView);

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
        if (event.key === 'Escape' && holder.classList.contains('is-filling')) leaveBig();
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

    // Presenting: the map full screen, turning slowly, with the title and the data.gg mark over it.
    if (present) {
        present.addEventListener('click', function () {
            showTitle();
            holder.classList.add('is-presenting');
            flight = null;
            controls.autoRotate = !reduceMotion;
            if (!isBig()) enterBig();
        });
    }

    /** The current view as a 1920 by 1080 picture, with the title and the data.gg mark, for a slide. */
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

        renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 2));
        resize();

        // a shade along the bottom so the words read over land or sea
        const shade = context.createLinearGradient(0, height * 0.6, 0, height);
        shade.addColorStop(0, 'rgba(8, 20, 32, 0)');
        shade.addColorStop(1, 'rgba(8, 20, 32, 0.62)');
        context.fillStyle = shade;
        context.fillRect(0, height * 0.6, width, height * 0.4);

        const font = getComputedStyle(document.body).fontFamily;
        context.textBaseline = 'alphabetic';

        context.font = '700 44px ' + font;
        const dataWidth = context.measureText('data').width, markWidth = dataWidth + context.measureText('.gg').width;
        context.fillStyle = '#ffffff';
        context.fillText('data', width - 96 - markWidth, height - 80);
        context.fillStyle = cssVar('--pink-bright') || '#ff5c9d';
        context.fillText('.gg', width - 96 - markWidth + dataWidth, height - 80);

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

    renderer.setAnimationLoop(function () {
        if (flight) {
            const t = Math.min(1, (performance.now() - flight.started) / 900);
            const eased = t < 0.5 ? 2 * t * t : 1 - Math.pow(-2 * t + 2, 2) / 2;
            camera.position.lerpVectors(flight.fromPosition, flight.position, eased);
            controls.target.lerpVectors(flight.fromTarget, flight.target, eased);
            if (t === 1) flight = null;
        }
        controls.update();
        renderer.render(scene, camera);
    });
}

if (holder) start();

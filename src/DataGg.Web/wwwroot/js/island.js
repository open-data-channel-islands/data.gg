// The 3D island on the Maps page: the Guernsey terrain mesh drawn with three.js.
import * as THREE from 'three';
import { OrbitControls } from 'three/addons/controls/OrbitControls.js';
import { FBXLoader } from 'three/addons/loaders/FBXLoader.js';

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
    controls.minDistance = 0.35;
    controls.maxDistance = 6;

    const reduceMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    controls.autoRotate = !reduceMotion;
    controls.autoRotateSpeed = 0.6;
    controls.addEventListener('start', function () { controls.autoRotate = false; });

    scene.add(new THREE.HemisphereLight(0xffffff, 0x5b6b7a, 1.5));
    const sun = new THREE.DirectionalLight(0xfff2dd, 2.2);
    sun.position.set(-2, 3, 1.5);
    scene.add(sun);

    const sea = new THREE.Mesh(
        new THREE.CircleGeometry(4, 96),
        new THREE.MeshStandardMaterial({ color: 0x3d8fc4, roughness: 0.35, metalness: 0.1, transparent: true, opacity: 0.92 })
    );
    sea.rotation.x = -Math.PI / 2;
    scene.add(sea);

    const land = new THREE.Group(); // scaled vertically by the height control
    scene.add(land);
    const landMaterial = new THREE.MeshStandardMaterial({ vertexColors: true, flatShading: true, roughness: 0.9, side: THREE.DoubleSide });
    const wireMaterial = new THREE.MeshBasicMaterial({ wireframe: true, transparent: true, opacity: 0.35 });
    const wire = new THREE.Group();
    wire.visible = false;
    land.add(wire);

    function applyTheme() {
        const dark = cssVar('color-scheme') === 'dark'
            || getComputedStyle(document.documentElement).colorScheme === 'dark';
        scene.background = new THREE.Color(cssVar('--surface') || '#ffffff');
        scene.fog = new THREE.Fog(scene.background, 4, 9);
        sea.material.color.set(dark ? 0x1d4f73 : 0x3d8fc4);
        wireMaterial.color.set(dark ? 0xffffff : 0x10202c);
        sun.intensity = dark ? 1.6 : 2.2;
    }
    applyTheme();
    new MutationObserver(applyTheme).observe(document.documentElement, { attributes: true, attributeFilter: ['data-theme'] });
    window.matchMedia('(prefers-color-scheme: dark)').addEventListener('change', applyTheme);

    function resetView() {
        camera.position.set(-0.3, 1.55, 2.25);
        controls.target.set(0, 0, 0);
        controls.update();
    }
    resetView();

    function resize() {
        const width = holder.clientWidth, height = holder.clientHeight;
        if (!width || !height) return;
        renderer.setSize(width, height, false);
        camera.aspect = width / height;
        camera.updateProjectionMatrix();
    }
    new ResizeObserver(resize).observe(holder);
    resize();

    new FBXLoader().load(holder.dataset.island, function (model) {
        // Bake the model's own transforms into its geometry, then fit it to a 2-unit-wide footprint
        // centred on the origin.
        model.updateMatrixWorld(true);
        const pieces = [];
        model.traverse(function (node) {
            if (!node.isMesh) return;
            const geometry = node.geometry.clone().applyMatrix4(node.matrixWorld);
            pieces.push(geometry);
        });
        if (!pieces.length) { fail('The island mesh could not be read.'); return; }

        const box = new THREE.Box3();
        pieces.forEach(function (geometry) { geometry.computeBoundingBox(); box.union(geometry.boundingBox); });
        const size = box.getSize(new THREE.Vector3());
        const centre = box.getCenter(new THREE.Vector3());
        const scale = 2 / Math.max(size.x, size.z);

        // The model's own zero is not the shoreline: most of the low-lying north sits just below it,
        // and only the cliff edges run deeper. Put the sea just under the land by taking the height
        // that 5% of the vertices fall below.
        const heights = [];
        pieces.forEach(function (geometry) {
            const position = geometry.getAttribute('position');
            for (let i = 0; i < position.count; i++) heights.push(position.getY(i));
        });
        heights.sort(function (a, b) { return a - b; });
        const seaLevel = heights[Math.floor(heights.length * 0.05)];
        const colour = new THREE.Color();
        let triangles = 0, vertices = 0;

        pieces.forEach(function (geometry) {
            geometry.translate(-centre.x, -seaLevel, -centre.z).scale(scale, scale, scale);
            const position = geometry.getAttribute('position');
            const colours = new Float32Array(position.count * 3);
            const top = (box.max.y - seaLevel) * scale || 1;
            for (let i = 0; i < position.count; i++) {
                rampColour(Math.min(1, Math.max(0, position.getY(i) / top)), colour);
                colours[i * 3] = colour.r; colours[i * 3 + 1] = colour.g; colours[i * 3 + 2] = colour.b;
            }
            geometry.setAttribute('color', new THREE.BufferAttribute(colours, 3));
            geometry.deleteAttribute('normal'); // flat shading works the faces out itself
            land.add(new THREE.Mesh(geometry, landMaterial));
            wire.add(new THREE.Mesh(geometry, wireMaterial));
            vertices += position.count;
            triangles += (geometry.index ? geometry.index.count : position.count) / 3;
        });

        holder.classList.add('is-ready');
        if (status) status.textContent = '';
        holder.dispatchEvent(new CustomEvent('island-ready', { detail: { size: size, triangles: triangles, vertices: vertices } }));
    }, undefined, function () {
        fail('The island mesh could not be loaded.');
    });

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

    const reset = document.querySelector('[data-island-reset]');
    if (reset) reset.addEventListener('click', resetView);

    const full = document.querySelector('[data-island-fullscreen]');
    if (full) {
        if (!holder.requestFullscreen) full.hidden = true;
        full.addEventListener('click', function () {
            if (document.fullscreenElement) document.exitFullscreen(); else holder.requestFullscreen();
        });
    }

    renderer.setAnimationLoop(function () {
        controls.update();
        renderer.render(scene, camera);
    });
}

if (holder) start();

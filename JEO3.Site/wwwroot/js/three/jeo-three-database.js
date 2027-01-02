import * as THREE from 'three';
import SpriteText from 'three-spritetext';
import { RoundedBoxGeometry } from 'three/addons/geometries/RoundedBoxGeometry.js';
import { FlakesTexture } from 'three/addons/textures/FlakesTexture.js';

const graphs = new Map();

const isUp = d => /^(up|parent)/i.test(String(d));

const pairOf = (a, b) => a < b ? `${a}|${b}` : `${b}|${a}`;
const sharedColor = '#ff2bb5', bOnlyColor = '#ffb020', dimColor = '#2c5566';

// const sizeOf = n => n.isRoot ? 16 : n.outside ? 7 : Math.max(5, 10 - n.depth * 0.5);
const sizeOf = n => n.isRoot ? 11 : Math.max(3.5, 7 - n.depth * 0.35);

const validModes = ['schema', 'depth', 'direction'];

/* Faces only get built for cubes closer to the camera than this. */
const FACE_DISTANCE = 300;
/* Max face sets built per update so zooming in never hitches. */
const FACE_BUILDS_PER_UPDATE = 6;


const depthColors = [
    // Pass 1: Red -> Cobalt -> Purple -> Blue -> Green -> Gold -> Orange
    '#ff2b32', // Depth 0: Deep Red
    '#5f00b8', // Depth 1: Deep Cornflower
    '#c94008', // Depth 2: Deep Purple
    '#008207', // Depth 11: Rust Orange
    '#1456a6', // Depth 6: Deep Amber

    // Pass 2: Violet -> Indigo -> Emerald -> Chartreuse -> Rust -> Crimson -> Slate
    '#7c00a8', // Depth 2: Deep Violet
    '#004bc2', // Depth 3: Royal Blue
    '#8ba300', // Depth 10: Dark Chartreuse
    '#9ba009', // Depth 5: Olive Gold
    '#660000', // Depth 12: Dark Crimson
    '#4d4d4d', // Depth 13: Charcoal Gray
    '#8c969e', // Depth 14: Cool Slate (darkened Silver)
    // Pass 3: Muted Jewel & Earth Tones
    '#4c3c99', // Deep Slate Violet (replaces Orchid Pink)
    '#1e7fbf', // Ocean Blue
    '#238881', // Deep Teal
    '#3a9d39', // Leaf Green
    '#7a9830', // Moss Green
    '#b7501d', // Burnt Sienna
    '#3947a5', // Indigo
    '#2e6b87', // Deep Cerulean
    '#679234', // Olive Green
    '#733235', // Deep Maroon
];

/* Darker, saturated tones with pinks removed for strong contrast on dark backgrounds. */
const schemaColors = [
    '#1556a6', // Blue
    '#0d7846', // Emerald
    '#6c2e9b', // Purple
    '#a0600a', // Amber
    '#a1292f', // Red
    '#09726e', // Teal
    '#2b3cb5', // Indigo
    '#80690a', // Ochre
    '#236561', // Sage Teal
    '#51349c', // Deep Plum (replaces Magenta)
    '#4a7b16', // Olive Lime
    '#a54514', // Tangerine
    '#14699f', // Sky
    '#167f57', // Mint
    '#4d24b8', // Violet
    '#a08208', // Marigold
    '#9e3424', // Rust Crimson (replaces Rose)
    '#0f798a', // Cyan
    '#2346b6', // Cornflower
    '#6e760c', // Moss
    '#1f7a39', // Green
    '#61297a', // Aubergine (replaces Berry)
    '#607b16', // Pistachio
    '#9c361e'  // Terracotta
];

const directionUpColor = '#1e5fd0';
const directionDownColor = '#0b9a63';

/* ---------- Face detail helpers ---------- */

const typeBadge = t => {
    const s = String(t || '');
    if (/guid|uniqueidentifier/i.test(s)) return 'ID';
    if (/char|text|string|xml|json/i.test(s)) return 'Aa';
    if (/int|dec|num|float|real|money|double/i.test(s)) return '123';
    if (/date|time/i.test(s)) return 'DT';
    if (/bit|bool/i.test(s)) return '0/1';
    return '{}';
};

/* [kind, direction on the cube, rotation about Y]. A plane faces +Z by default. */
const FACE_DEFS = [
    ['name', [0, 0, 1], 0],
    ['cols', [1, 0, 0], Math.PI / 2],
    ['keys', [0, 0, -1], Math.PI],
    ['stats', [-1, 0, 0], -Math.PI / 2]
];

function drawFace(n, kind, accent) {
    const c = document.createElement('canvas');
    c.width = c.height = 256;

    const g = c.getContext('2d');
    const mono = '"Consolas", "Courier New", monospace';

    g.fillStyle = 'rgba(8,14,22,0.88)';
    g.fillRect(0, 0, 256, 256);
    g.strokeStyle = accent;
    g.lineWidth = 6;
    g.strokeRect(8, 8, 240, 240);
    g.textBaseline = 'middle';

    const text = (t, x, y, color, font = `22px ${mono}`, max = 20) => {
        const s = String(t ?? '');
        g.font = font;
        g.fillStyle = color;
        g.fillText(s.length > max ? s.slice(0, max - 1) + '…' : s, x, y);
    };

    const cols = n.columns || [];

    if (kind === 'name') {
        text(n.schemaName, 18, 45, '#7dd3fc');
        text(n.tableName, 18, 85, '#d7ffe9', `bold 20px ${mono}`, 20);
        text(`Alias: ${n.alias}`, 18, 125, '#d7ffe9', `bold 22px ${mono}`, 20);
        text(`${cols.length} columns`, 18, 165, '#aab8c5');
    }
    else if (kind === 'cols') {
        cols.slice(0, 7).forEach((col, i) => {
            const y = 36 + i * 31;
            text(typeBadge(col.t), 18, y, accent, `bold 20px ${mono}`, 4);
            text(col.n, 60, y, '#d7ffe9', `18px ${mono}`, 19);
        });
    }
    else if (kind === 'keys') {
        const keys = cols.filter(col => col.pk || col.fk).slice(0, 7);

        if (!keys.length) text('no keys', 24, 128, '#aab8c5');

        keys.forEach((col, i) => {
            const y = 36 + i * 31;
            text(col.pk ? 'PK' : 'FK', 18, y, col.pk ? '#ffd54a' : '#7dd3fc', `bold 18px ${mono}`, 3);
            text(col.n, 55, y, '#d7ffe9', `18px ${mono}`, 19);
        });
    }
    else {

        text(`Depth       ${n.depth}`, 18, 33, '#d7ffe9');
        text(`Max Depth   ${n.maxDepth}`, 18, 66, '#d7ffe9');
        text(`Avg Depth   ${n.avgDepth}`, 18, 99, '#d7ffe9');
        text(`Joins       ${n.joinCount}`, 18, 132, '#d7ffe9');
        text(`Popularity  ${n.popularity}`, 18, 165, '#d7ffe9');
        text(`Schema %    ${n.schemaCoverage}%`, 18, 198, '#d7ffe9');
    }

    const tex = new THREE.CanvasTexture(c);
    tex.colorSpace = THREE.SRGBColorSpace;
    tex.anisotropy = 4;

    return tex;
}

/* ---------- Main render ---------- */

export function renderQueryCubeTree(containerId, payload, dotNetRef, initialColorMode = 'schema', options = {}) {
    const el = document.getElementById(containerId);

    if (!el) {
        console.warn(`JEO3 cube tree container '${containerId}' was not found.`);
        return;
    }

    if (typeof ForceGraph3D === 'undefined') {
        console.error('JEO3 cube tree: 3d-force-graph is not loaded.');
        return;
    }

    disposeQueryCubeTree(containerId);

    let colorMode = validModes.includes(initialColorMode) ? initialColorMode : 'schema';

    /* Options live in one shared object so a rebuild never loses UI state. */
    const opts = {
        spline: false,
        rounded: true,
        roundness: 0.35,
        lighting: 'studio',
        repulsion: 1,
        faces: false,
        ...(options || {})
    };

    /* One cube per unique table. Duplicates only come from legacy generators:
       the shallowest wins and its children are re-pointed. */
    const keyOf = n => `${n.schemaName}.${n.tableName}`.toLowerCase();
    const kept = new Map();
    const remap = new Map();

    for (const n of [...(payload || [])]
        .filter(n => n && n.id)
        .sort((a, b) => a.depth - b.depth)) {

        const key = keyOf(n);

        if (kept.has(key)) {
            remap.set(n.id, kept.get(key).id);
        } else {
            kept.set(key, n);
        }
    }

    const nodes = [...kept.values()].map(n => ({
        ...n,
        label: n.tableName,
        up: isUp(n.direction)
    }));

    const ids = new Set(nodes.map(n => n.id));

    const links = nodes
        .filter(n => n.parentId)
        .map(n => ({
            source: remap.get(n.parentId) ?? n.parentId,
            target: n.id,
            up: n.up
        }))
        .filter(l => ids.has(l.source));

    const byId = new Map(nodes.map(n => [n.id, n]));
    const byKey = new Map(nodes.map(n => [keyOf(n), n]));

    for (const l of links) l.pair = pairOf(keyOf(byId.get(l.source)), keyOf(byId.get(l.target)));

    const aPairs = new Set(links.map(l => l.pair));
    const outer = nodes.filter(n => n.outside);
    const inner = nodes.filter(n => !n.outside);
    let compare = null;
    const linkColor = l => compare ? (compare.pairs.has(l.pair) ? sharedColor : dimColor) : l.up ? '#38bdf8' : '#00ff9c';
    const particleColor = l => compare ? (compare.pairs.has(l.pair) ? '#ffc2ea' : dimColor) : l.up ? '#66ceff' : '#33ffae';

    /* A parentId that matches no node leaves that cube floating with no link. Make it loud. */
    const dangling = nodes.filter(n => n.parentId && !ids.has(remap.get(n.parentId) ?? n.parentId));

    if (dangling.length) {
        console.warn(`JEO3 cube tree: ${dangling.length} node(s) reference a parentId that is not in the payload and will be unlinked.`, dangling.map(n => `${n.schemaName}.${n.tableName} -> ${n.parentId}`));
    }

    /* Root sits dead center. */
    const root = nodes.find(n => n.isRoot);

    if (root) {
        root.fx = 0;
        root.fy = 0;
        root.fz = 0;
    }

    /* Radial DAG rings are a fixed distance apart, so repulsion can only spread
       nodes around a ring. Size the ring from the busiest level so hubs get room. */
    const dagActive = remap.size === 0;
    const levelCounts = new Map();

    for (const n of inner) levelCounts.set(n.depth, (levelCounts.get(n.depth) || 0) + 1);

    const busiest = Math.max(1, ...levelCounts.values());
    const ringBase = Math.max(45, Math.sqrt(busiest) * 11);

    const nodeMaterials = new Map();
    const nodeMeshes = new Map();
    const faceGroups = new Map();
    const geoCache = new Map();
    const facePlane = new THREE.PlaneGeometry(1, 1);

    /* Geometry is shared per size, so N cubes cost ~10 geometries instead of N. */
    const getGeometry = size => {
        const key = `${size}|${opts.rounded}|${opts.roundness}`;
        let g = geoCache.get(key);

        if (!g) {
            g = opts.rounded
                ? new RoundedBoxGeometry(size, size, size, 4, (size / 2) * opts.roundness)
                : new THREE.BoxGeometry(size, size, size);
            geoCache.set(key, g);
        }

        return g;
    };


    const textureLoader = new THREE.TextureLoader();

    const normalMap = textureLoader.load('../../img/textures/Carbon_Normal.png');
    normalMap.wrapS = THREE.RepeatWrapping;
    normalMap.wrapT = THREE.RepeatWrapping;
    normalMap.repeat.x = 20;
    normalMap.repeat.y = 20;

    const makeMaterial = color => opts.lighting === 'studio'
        ? new THREE.MeshPhysicalMaterial({
            color,
            metalness: 0,
            roughness: 0.3,
            clearcoat: 1.0,
            clearcoatRoughness: 0.1,
            envMapIntensity: 1.2,
            reflectivity: 1.0,
            normalMap: normalMap
        })
        : new THREE.MeshStandardMaterial({
            color,
            metalness: 0.1,
            roughness: 0.45,
            normalMap: normalMap
        });

    const makeNode = n => {
        const size = sizeOf(n);
        const group = new THREE.Group();
        const material = makeMaterial(nodeColor(n, colorMode));

        nodeMaterials.set(n.id, material);

        const mesh = new THREE.Mesh(getGeometry(size), material);

        nodeMeshes.set(n.id, { mesh, size });
        group.add(mesh);


        const selfFks = n.selfFks ?? [];

        selfFks.forEach((fk, i) => {
            const color = n.up ? '#38bdf8' : '#00ff9c';
            const radius = Math.max(0.25, size * 0.025);
            const arrowLength = size * 0.18;
            const z = (i - (selfFks.length - 1) / 2) * radius * 4;

            const curve = new THREE.CatmullRomCurve3([
                new THREE.Vector3(-size * 0.22, size * 0.5 + radius, z),
                new THREE.Vector3(-size * 0.32, size * 0.65, z),
                new THREE.Vector3(-size * 0.28, size * 0.78, z),
                new THREE.Vector3(0, size * 0.82, z),
                new THREE.Vector3(size * 0.28, size * 0.78, z),
                new THREE.Vector3(size * 0.32, size * 0.65, z),
                new THREE.Vector3(size * 0.22, size * 0.5 + radius, z)
            ]);

            const line = new THREE.Mesh(
                new THREE.TubeGeometry(curve, 32, radius, 6, false),
                new THREE.MeshBasicMaterial({ color })
            );

            group.add(line);

            const tangent = curve.getTangentAt(1).normalize();

            const arrow = new THREE.Mesh(
                new THREE.ConeGeometry(radius * 2.2, arrowLength, 8),
                new THREE.MeshBasicMaterial({ color })
            );

            arrow.position.copy(curve.getPointAt(1))
                .addScaledVector(tangent, -arrowLength / 2);

            arrow.quaternion.setFromUnitVectors(
                new THREE.Vector3(0, 1, 0),
                tangent
            );

            group.add(arrow);
        });

        const label = new SpriteText(n.label, n.isRoot ? 3 : 2, '#d7ffe9');

        label.fontFace = 'Calibri, Consolas, "Courier New", monospace';
        // label.fontWeight = 'bold'; // or '700'
        // label.fontSize = 120;
        // label.padding = 1;
        label.material.depthWrite = false;
        label.position.y = n.isRoot ? size / 2.5 + 3 : size / 4.5 + 3;
        group.add(label);

        faceGroups.set(n.id, { n, group, size, faces: null });

        return group;
    };

    /* Face scale must stay inside the flat part of a rounded cube. */
    const faceScale = size => size * Math.max(0.2, Math.min(0.85, 1 - opts.roundness * (opts.rounded ? 0.8 : 0)));

    const buildFaces = entry => {
        const { n, group, size } = entry;
        const accent = '#' + nodeMaterials.get(n.id).color.getHexString();
        const faces = new THREE.Group();
        const k = faceScale(size);

        for (const [kind, dir, ry] of FACE_DEFS) {
            const mesh = new THREE.Mesh(
                facePlane,
                new THREE.MeshBasicMaterial({
                    map: drawFace(n, kind, accent),
                    transparent: true,
                    depthWrite: false,
                    toneMapped: false
                })
            );

            mesh.position.set(dir[0], dir[1], dir[2]).multiplyScalar(size / 2 + 0.05);
            mesh.rotation.y = ry;
            mesh.scale.set(k, k, 1);
            faces.add(mesh);
        }

        group.add(faces);
        entry.faces = faces;
    };

    const cameraPos = new THREE.Vector3();
    const nodePos = new THREE.Vector3();

    function updateFaces() {
        let builds = 0;

        if (!opts.faces) {
            for (const entry of faceGroups.values()) if (entry.faces) entry.faces.visible = false;
            return;
        }

        graph.camera().getWorldPosition(cameraPos);

        for (const entry of faceGroups.values()) {
            entry.group.getWorldPosition(nodePos);

            const near = nodePos.distanceTo(cameraPos) < FACE_DISTANCE;

            if (near && !entry.faces && builds < FACE_BUILDS_PER_UPDATE) {
                buildFaces(entry);
                builds++;
            }

            if (entry.faces) entry.faces.visible = near;
        }
    }

    function rescaleFaces() {
        for (const entry of faceGroups.values()) {
            if (!entry.faces) continue;

            const k = faceScale(entry.size);

            for (const m of entry.faces.children) m.scale.set(k, k, 1);
        }
    }

    function rebuildGeometry() {
        for (const g of geoCache.values()) g.dispose();
        geoCache.clear();

        for (const { mesh, size } of nodeMeshes.values()) mesh.geometry = getGeometry(size);

        rescaleFaces();
    }

    let tickCount = 0;

    const graph = ForceGraph3D({ controlType: 'orbit' })(el)
        .width(el.clientWidth)
        .height(el.clientHeight)
        .backgroundColor('#0b0f14')
        .showNavInfo(false)
        .nodeLabel(n =>
            `${n.schemaName}.${n.tableName} - depth ${n.depth} ${n.isRoot ? '(root)' : n.up ? '(up)' : '(down)'}`
        )
        .nodeThreeObject(makeNode)
        .linkColor(linkColor)
        .linkOpacity(0.4)
        .linkWidth(1)
        .linkCurvature(opts.spline ? 0.15 : 0)
        .linkDirectionalParticles(l => l.up ? 3 : 4)
        .linkDirectionalParticleSpeed(0.002)
        .linkDirectionalParticleWidth(1)
        .linkDirectionalParticleColor(particleColor)
        /* Tick-based cooldown + warmup: layout no longer depends on wall-clock time
           or requestAnimationFrame, so a page loaded in a background tab still settles. */
        .warmupTicks(150)
        .cooldownTicks(400)
        .cooldownTime(Infinity)

        .enableNodeDrag(true)
        .dagNodeFilter(n => !n._userDragged)
        .onNodeDrag(node => {
            // Optional: update detail faces while dragging close to camera
            if (opts.faces) updateFaces();
        })
        .onNodeDragEnd(node => {
            node._userDragged = true;
            node.fx = node.x;
            node.fy = node.y;
            node.fz = node.z;
        })

        .onEngineTick(() => {
            placeOuter();
            updateOverlay();
            if (opts.faces && ++tickCount % 20 === 0) updateFaces();
        })
        .onEngineStop(() => updateFaces())
        .onNodeRightClick((node, event) => {
            event.preventDefault();
            focusOnNode(containerId, node);
        })
        .onNodeClick((n, event) => {
            if (dotNetRef) {
                dotNetRef.invokeMethodAsync('CubeClicked', n.schemaName, n.tableName, !!event?.shiftKey);
            }
        });

    const scene = graph.scene();
    const renderer = graph.renderer();

    /* ---------- Outer ring and Table B overlay ---------- */

    /* Tables Table A can't reach are pinned on a ring just outside its constellation. */
    function placeOuter() {
        if (!outer.length) return;

        const reach = inner.reduce((m, n) => Math.max(m, Math.hypot(n.x || 0, n.y || 0)), 0);
        const radius = Math.max(reach + 50, outer.length * 3);

        outer.forEach((n, i) => {
            const angle = (i / outer.length) * Math.PI * 2;
            n.fx = radius * Math.cos(angle);
            n.fy = radius * Math.sin(angle);
            n.fz = 0;
        });
    }

    const overlay = new THREE.Group();
    const tubeGeometry = new THREE.CylinderGeometry(0.6, 0.6, 1, 8, 1, true);
    const tubeMaterial = new THREE.MeshBasicMaterial({ color: bOnlyColor, transparent: true, opacity: 0.85 });
    const yAxis = new THREE.Vector3(0, 1, 0);
    const from = new THREE.Vector3(), to = new THREE.Vector3();

    scene.add(overlay);

    function updateOverlay() {
        for (const tube of overlay.children) {
            const { a, b } = tube.userData;
            from.set(a.x || 0, a.y || 0, a.z || 0);
            to.set(b.x || 0, b.y || 0, b.z || 0);
            tube.position.addVectors(from, to).multiplyScalar(0.5);
            to.sub(from);
            tube.scale.set(1, to.length() || 0.001, 1);
            tube.quaternion.setFromUnitVectors(yAxis, to.normalize());
        }
    }

    function setCompare(b) {
        const pairs = new Map((b?.links || []).map(([p, c]) => [pairOf(p, c), [p, c]]));

        compare = b ? { pairs } : null;
        overlay.clear();

        for (const [pair, [p, c]] of pairs) {
            if (aPairs.has(pair) || !byKey.has(p) || !byKey.has(c)) continue;

            const tube = new THREE.Mesh(tubeGeometry, tubeMaterial);
            tube.userData = { a: byKey.get(p), b: byKey.get(c) };
            overlay.add(tube);
        }

        for (const n of nodes) n.isB = keyOf(n) === b?.root;

        updateOverlay();

        /* Fresh accessors make the graph repaint links without restarting the layout. */
        graph.linkColor(l => linkColor(l)).linkDirectionalParticleColor(l => particleColor(l));
    }

    /* ---------- Lighting ---------- */

    const ambient = new THREE.AmbientLight(0xffffff, 0.15);

    const keyLight = new THREE.DirectionalLight(0xffffff, 1.2);
    keyLight.position.set(100, 150, 100);

    const fillLight = new THREE.DirectionalLight(0x8abfff, 0.4);
    fillLight.position.set(-100, 30, -80);

    const rimLight = new THREE.DirectionalLight(0xffffff, 0.9);
    rimLight.position.set(0, -100, -100);

    scene.add(ambient, keyLight, fillLight, rimLight);

    /* Built lazily: Basic lighting never pays for the PMREM pass or clearcoat shaders. */
    let envTexture = null;

    const buildEnvironment = () => {
        const pmremGenerator = new THREE.PMREMGenerator(renderer);
        const envScene = new THREE.Scene();

        envScene.background = new THREE.Color(0x080c14);

        const addSoftbox = (x, y, z, width, height, color, intensity) => {
            const mat = new THREE.MeshBasicMaterial({
                color: new THREE.Color(color).multiplyScalar(intensity),
                side: THREE.DoubleSide,
                toneMapped: false
            });
            const light = new THREE.Mesh(new THREE.PlaneGeometry(width, height), mat);

            light.position.set(x, y, z);
            light.lookAt(0, 0, 0);
            envScene.add(light);
        };

        addSoftbox(-3, 2, 4, 2.5, 1.5, 0xffffff, 8);
        addSoftbox(3, 1, 2, 1.5, 2.5, 0xffffff, 7);
        addSoftbox(0, 4, -2, 3.5, 0.8, 0xb9eaff, 6);

        const tex = pmremGenerator.fromScene(envScene).texture;

        pmremGenerator.dispose();

        envScene.traverse(o => {
            o.geometry?.dispose();
            o.material?.dispose();
        });

        return tex;
    };

    const applyLighting = mode => {
        opts.lighting = mode === 'basic' ? 'basic' : 'studio';

        const studio = opts.lighting === 'studio';

        scene.environment = studio ? (envTexture ??= buildEnvironment()) : null;
        renderer.toneMapping = studio ? THREE.ACESFilmicToneMapping : THREE.NoToneMapping;
        renderer.toneMappingExposure = 1.0;

        ambient.intensity = studio ? 0.15 : 0.7;
        keyLight.intensity = studio ? 1.2 : 0.9;
        fillLight.visible = studio;
        rimLight.visible = studio;

        for (const [id, { mesh }] of nodeMeshes) {
            const old = nodeMaterials.get(id);
            const next = makeMaterial(old.color.clone());

            mesh.material = next;
            nodeMaterials.set(id, next);
            old.dispose();
        }
    };

    applyLighting(opts.lighting);

    /* ---------- Layout forces ---------- */

    const applyRepulsion = () => {
        const r = opts.repulsion;

        graph.d3Force('charge')
            .strength(n => n.outside ? 0 : (n.isRoot ? -400 : -180) * r)
            .distanceMax(700);

        graph.d3Force('link')
            .distance(l => (l.source.isRoot ? 90 : 65) * Math.sqrt(r))
            .strength(0.4);

        if (dagActive) graph.dagLevelDistance(ringBase * Math.sqrt(r));
    };

    /* Tracker tree is a DAG, so rings radiate out from the root.
       Skip if legacy duplicates were re-pointed, since that can create a cycle. */
    if (dagActive) graph.dagMode('radialout').dagNodeFilter(n => !n.outside);

    graph.d3VelocityDecay(0.35);

    /* Forces are configured before graphData so warmup ticks use them. */
    applyRepulsion();

    graph.graphData({ nodes, links });

    graph.cameraPosition(
        { x: 0, y: 0, z: 182 },
        { x: 0, y: 0, z: 0 },
        0
    );

    const controls = graph.controls();

    controls.autoRotate = true;
    controls.autoRotateSpeed = 1.5;
    controls.addEventListener('start', () => {
        controls.autoRotate = false;
    });
    controls.addEventListener('change', () => {
        if (opts.faces) updateFaces();
    });

    /* JS-only resize, no timers or polling. */
    const observer = new ResizeObserver(() => {
        graph.width(el.clientWidth).height(el.clientHeight);
    });

    observer.observe(el);

    graphs.set(containerId, {
        graph,
        observer,
        renderer,
        opts,
        nodeMaterials,
        nodeMeshes,
        faceGroups,
        geoCache,
        facePlane,
        tubeGeometry,
        tubeMaterial,
        setCompare(b) {
            setCompare(b);
            this.setColorMode(colorMode);
        },
        applyLighting,
        applyRepulsion,
        rebuildGeometry,
        updateFaces,
        getEnvTexture: () => envTexture,
        setColorMode(mode) {
            if (!validModes.includes(mode)) return;

            colorMode = mode;

            for (const node of nodes) {
                const material = nodeMaterials.get(node.id);

                if (material) material.color.set(nodeColor(node, colorMode));
            }

            /* Face borders use the cube color, so drop built faces and let them rebuild. */
            for (const entry of faceGroups.values()) {
                if (!entry.faces) continue;

                disposeObject(entry.faces);
                entry.group.remove(entry.faces);
                entry.faces = null;
            }

            if (opts.faces) updateFaces();
        },
        resetLayout() {
            for (const node of nodes) {
                delete node._userDragged;

                if (node.isRoot) {
                    node.fx = 0;
                    node.fy = 0;
                    node.fz = 0;
                } else {
                    node.fx = undefined;
                    node.fy = undefined;
                    node.fz = undefined;
                }
            }

            graph.d3ReheatSimulation();
            graph.cameraPosition({ x: 0, y: 0, z: 350 }, { x: 0, y: 0, z: 0 }, 600);
        }
    });
}

/* ---------- Reset ---------- */
export function resetCubeGraphLayout(containerId) {
    entryOf(containerId, 'resetCubeGraphLayout')?.resetLayout();
}

/* ---------- Colors ---------- */

function schemaColor(schemaName) {
    const name = String(schemaName || 'Unknown').toLowerCase();

    let hash = 0;
    for (let i = 0; i < name.length; i++) {
        hash = ((hash << 5) - hash + name.charCodeAt(i)) | 0;
    }

    return schemaColors[(hash >>> 0) % schemaColors.length];
}

function nodeColor(n, mode) {
    if (n.isRoot) return '#c7ba00';
    if (n.isB) return '#ff8c00';
    if (n.outside && mode !== 'schema') return '#4b5563';

    switch (mode) {
        case 'schema':
            return schemaColor(n.schemaName);

        case 'depth':
            return depthColors[Math.min(
                Math.max(0, n.depth - 1),
                depthColors.length - 1
            )];

        case 'direction':
        default:
            return n.up ? directionUpColor : directionDownColor;
    }
}

/* ---------- Exported setters ---------- */

function entryOf(containerId, caller) {
    const entry = graphs.get(containerId);

    if (!entry) console.warn(`JEO3 cube tree: '${caller}' ignored, '${containerId}' is not registered.`);

    return entry;
}

export function setQueryCubeTreeColorMode(containerId, mode) {
    entryOf(containerId, 'setQueryCubeTreeColorMode')?.setColorMode(mode);
}

export function setCubeGraphCompare(containerId, compare) {
    entryOf(containerId, 'setCubeGraphCompare')?.setCompare(compare);
}

export function setCubeGraphSpline(containerId, enabled) {
    const entry = entryOf(containerId, 'setCubeGraphSpline');

    if (!entry) return;

    entry.opts.spline = !!enabled;
    entry.graph.linkCurvature(enabled ? 0.15 : 0);

    /* Link geometry is only recomputed on layout ticks, and the engine has usually
       stopped by now, so wake it. (refresh() would rebuild every node object.) */
    entry.graph.d3ReheatSimulation();
}

export function setCubeGraphRounded(containerId, enabled) {
    const entry = entryOf(containerId, 'setCubeGraphRounded');

    if (!entry) return;

    entry.opts.rounded = !!enabled;
    entry.rebuildGeometry();
}

export function setCubeGraphRoundness(containerId, value) {
    const entry = entryOf(containerId, 'setCubeGraphRoundness');

    if (!entry) return;

    entry.opts.roundness = Math.max(0, Math.min(1, value));
    entry.rebuildGeometry();
}

export function setCubeGraphLighting(containerId, mode) {
    entryOf(containerId, 'setCubeGraphLighting')?.applyLighting(mode);
}

export function setCubeGraphRepulsion(containerId, value) {
    const entry = entryOf(containerId, 'setCubeGraphRepulsion');

    if (!entry) return;

    entry.opts.repulsion = Math.max(0.05, Number(value) || 1);
    entry.applyRepulsion();
    entry.graph.d3ReheatSimulation();
}

export function setCubeGraphFaces(containerId, enabled) {
    const entry = entryOf(containerId, 'setCubeGraphFaces');

    if (!entry) return;

    entry.opts.faces = !!enabled;
    entry.updateFaces();
}

function focusOnNode(containerId, node, distance = 150) {
    const entry = graphs.get(containerId);
    const graph = entry?.graph;
    if (!graph) return;
    // Keep the current camera-to-node viewing angle, just move closer
    const dx = graph.camera().position.x - node.x;
    const dy = graph.camera().position.y - node.y;
    const dz = graph.camera().position.z - node.z;
    const currentDist = Math.hypot(dx, dy, dz) || 1;
    const ratio = distance / currentDist;

    const newPos = {
        x: node.x + dx * ratio,
        y: node.y + dy * ratio,
        z: node.z + dz * ratio
    };

    // Moves camera to newPos AND sets controls.target to { x: node.x, y: node.y, z: node.z }
    graph.cameraPosition(newPos, node, 470);
}
/* ---------- Dispose ---------- */

function disposeObject(root) {
    root.traverse(o => {
        const mats = Array.isArray(o.material) ? o.material : o.material ? [o.material] : [];

        for (const m of mats) {
            m.map?.dispose();
            m.dispose();
        }
    });
}

export function disposeQueryCubeTree(containerId) {
    const entry = graphs.get(containerId);

    if (!entry) return;

    try { entry.graph.controls()?.dispose?.(); } catch { /* controls already gone */ }

    for (const g of entry.geoCache.values()) g.dispose();
    entry.facePlane.dispose();
    entry.tubeGeometry.dispose();
    entry.tubeMaterial.dispose();

    disposeObject(entry.graph.scene());

    entry.getEnvTexture()?.dispose();

    entry.geoCache.clear();
    entry.nodeMeshes.clear();
    entry.nodeMaterials.clear();
    entry.faceGroups.clear();

    entry.observer.disconnect();
    entry.graph._destructor();

    /* Release the WebGL context now; browsers cap live contexts and we rebuild often. */
    try {
        entry.renderer.dispose();
        entry.renderer.forceContextLoss?.();
    } catch { /* renderer already disposed */ }

    graphs.delete(containerId);

    document.getElementById(containerId)?.replaceChildren();
}
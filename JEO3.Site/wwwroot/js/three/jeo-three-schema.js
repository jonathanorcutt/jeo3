import { RoundedBoxGeometry } from 'three/addons/geometries/RoundedBoxGeometry.js';
import * as THREE from 'three';
import SpriteText from 'three-spritetext';

const graphs = new Map();

const validModes = ['schema', 'depth', 'connectivity', 'direction'];

const schemaColor = s =>
    `hsl(${[...s].reduce((h, c) => (h * 31 + c.charCodeAt(0)) % 360, 0)}, 70%, 55%)`;

const depthColors = [
    '#38bdf8',
    '#34d399',
    '#a3e635',
    '#facc15',
    '#fb923c',
    '#f87171',
    '#e879f9',
    '#a78bfa',
    '#818cf8',
    '#22d3ee',
    '#4ade80',
    '#f472b6',
    '#c084fc',
    '#fbbf24',
    '#2dd4bf',
    '#60a5fa',
    '#bef264',
    '#fb7185',
    '#d8b4fe',
    '#67e8f9',
    '#86efac',
    '#fdba74',
    '#c4b5fd',
    '#fda4af'
];

const schemaPalette = [
    '#38bdf8', '#34d399', '#facc15', '#fb923c',
    '#f87171', '#e879f9', '#a78bfa', '#22d3ee',
    '#4ade80', '#f472b6', '#c084fc', '#fbbf24',
    '#2dd4bf', '#60a5fa', '#bef264', '#fb7185',
    '#d8b4fe', '#67e8f9', '#86efac', '#fdba74',
    '#c4b5fd', '#fda4af', '#a3e635', '#818cf8'
];

export function renderCubeGraph(
    containerId,
    tables,
    relations,
    rootId = null,
    initialColorMode = 'schema'
) {
    const el = document.getElementById(containerId);

    if (!el) {
        console.warn(`JEO3 cube graph container '${containerId}' was not found.`);
        return;
    }

    if (typeof ForceGraph3D === 'undefined') {
        console.error('JEO3 cube graph: 3d-force-graph is not loaded.');
        return;
    }

    disposeCubeGraph(containerId);

    const nodes = (tables || [])
        .filter(t => t && t.id)
        .map(t => ({
            id: t.id,
            schema: t.id.split('.')[0],
            label: (t.name || t.id).split('.').pop(),
            isRoot: t.id === rootId,
            degree: 0
        }));

    const ids = new Set(nodes.map(n => n.id));
    const degree = new Map();
    const pairCount = new Map();

    const links = (relations || [])
        .filter(l => l && ids.has(l.source) && ids.has(l.target))
        .map(l => {
            degree.set(l.source, (degree.get(l.source) || 0) + 1);
            degree.set(l.target, (degree.get(l.target) || 0) + 1);

            const key = [l.source, l.target].sort().join('|');
            const n = pairCount.get(key) || 0;
            pairCount.set(key, n + 1);

            return {
                source: l.source,
                target: l.target,
                hot: !!l.isHighTraffic,
                curve: l.source === l.target ? 0.6 : n * 0.3
            };
        });

    for (const node of nodes) {
        node.degree = degree.get(node.id) || 0;
    }

    const depths = getDepths(nodes, links, rootId);
    const directions = getDirections(nodes, links, rootId);

    for (const node of nodes) {
        node.depth = depths.has(node.id) ? depths.get(node.id) : null;
        node.direction = directions.get(node.id) || null;
    }

    let colorMode = validModes.includes(initialColorMode)
        ? initialColorMode
        : 'schema';

    const sizeOf = n => 5 + Math.sqrt(n.degree) * 3;
    const nodeMaterials = new Map();
    const nodeMeshes = new Map();

    let roundedEnabled = true;
    let roundness = 0.875;

    const createNodeGeometry = size => {
        if (!roundedEnabled)
            return new THREE.BoxGeometry(size, size, size);

        return new RoundedBoxGeometry(
            size, size, size,
            10,
            (size / 2) * roundness
        );
    };

    const makeNode = n => {
        const size = sizeOf(n);
        const group = new THREE.Group();
        const material = new THREE.MeshLambertMaterial({
            color: nodeColor(n, colorMode),
            transparent: true,
            opacity: 1
        });

        nodeMaterials.set(n.id, material);

        const mesh = new THREE.Mesh(createNodeGeometry(size), material);

        nodeMeshes.set(n.id, { mesh, size });

        group.add(mesh);

        // Renders Box Lines
        // group.add(new THREE.LineSegments(
        //     new THREE.EdgesGeometry(box),
        //     new THREE.LineBasicMaterial({
        //         color: 0xffffff,
        //         transparent: true,
        //         opacity: 0.35
        //     })
        // ));

        const label = new SpriteText(n.label, 3.5, '#d7ffe9');
        label.fontFace = 'Consolas, "Courier New", monospace';
        label.position.y = size / 2 + 4;
        group.add(label);

        return group;
    };

    let fitted = false;

    //const graph = ForceGraph3D()(el)
    const graph = ForceGraph3D({ controlType: 'orbit' })(el)
        .width(el.clientWidth)
        .height(el.clientHeight)
        .backgroundColor('#0b0f14')
        .showNavInfo(false)
        .graphData({ nodes, links })
        .nodeLabel(n => {
            const depth = n.depth == null ? 'Unreachable' : n.depth;
            const direction = n.direction || 'Unreachable';

            return `${n.id}\nRelationships: ${n.degree}\nDepth: ${depth}\nDirection: ${direction}`;
        })
        .nodeThreeObject(makeNode)
        .linkColor(l => l.hot ? '#00ff9c' : '#2f6f9f')
        .linkOpacity(0.45)
        .linkWidth(l => l.hot ? 1 : 0.4)
        // .linkCurvature('curve')
        // .linkCurvature(0.15)
        .onEngineStop(() => {
            if (!fitted) {
                // fitted = true;
                // // graph.zoomToFit(600, 40);
                // graph.zoomToFit(0, 0); // Snap to standard fit first

                // const cam = graph.camera();
                // const controls = graph.controls();
                // const center = controls.target.clone();
                // const zoomedPos = center.clone().lerp(cam.position, 0.55); // 0.55 = 45% closer
                // //graph.cameraPosition({ x: 0, y: 0, z: 250 }, { x: 0, y: 0, z: 0 }, 350);

                // graph.cameraPosition(
                //     { x: zoomedPos.x, y: zoomedPos.y, z: zoomedPos.z },
                //     { x: center.x, y: center.y, z: center.z },
                //     600
                // );
            }
        });
    const scene = graph.scene();

    const light1 = new THREE.DirectionalLight(0xffffff, 2.5);
    light1.position.set(1, 1, 1);
    scene.add(light1);

    const light2 = new THREE.DirectionalLight(0xffffff, 1.5);
    light2.position.set(- 1, - 1, 1);
    scene.add(light2);


    // radius = distance (zoom)
    // phi (beta) = polar angle from top Y-axis (0 = top-down, Math.PI / 2 = flat horizon)
    // theta (alpha) = azimuthal angle around Y-axis (horizontal rotation)
    // const spherical = new THREE.Spherical(
    //     400,                // radius (zoom distance)
    //     Math.PI / 2,      // beta (tilted slightly from above)
    //     Math.PI / 8         // alpha (45-degree horizontal angle)
    // );

    // const startPos = new THREE.Vector3().setFromSpherical(spherical);

    graph.cameraPosition(
        { x: 0, y: 0, z: 570 },
        { x: 0, y: 0, z: 0 }, // Look at pinned root
        0                     // 0ms = instant on load
    );

    // Enable auto-rotate on OrbitControls
    const controls = graph.controls();
    controls.autoRotate = true;
    controls.autoRotateSpeed = 1.2;
    controls.addEventListener('start', () => {
        controls.autoRotate = false;
    });

    const observer = new ResizeObserver(() =>
        graph.width(el.clientWidth).height(el.clientHeight)
    );

    observer.observe(el);

    graphs.set(containerId, {
        graph,
        observer,
        nodeMaterials,
        nodeMeshes,
        roundedEnabled,
        roundness,
        setColorMode(mode) {
            if (!validModes.includes(mode)) {
                console.warn(`Unknown cube graph color mode: '${mode}'.`);
                return;
            }

            colorMode = mode;

            for (const node of nodes) {
                const material = nodeMaterials.get(node.id);
                if (material) {
                    material.color.set(nodeColor(node, colorMode));
                }
            }
        }
    });
}

function paletteColor(value, palette) {
    const key = String(value ?? '').toLowerCase();

    const hash = [...key].reduce(
        (h, c) => (h * 31 + c.charCodeAt(0)) >>> 0,
        0
    );

    return palette[hash % palette.length];
}

function getDepths(nodes, links, rootId) {
    const depths = new Map();

    if (!rootId || !nodes.some(n => n.id === rootId)) {
        return depths;
    }

    const adjacency = new Map(nodes.map(n => [n.id, new Set()]));

    for (const link of links) {
        adjacency.get(link.source)?.add(link.target);
        adjacency.get(link.target)?.add(link.source);
    }

    const queue = [rootId];
    depths.set(rootId, 0);

    for (let i = 0; i < queue.length; i++) {
        const current = queue[i];
        const nextDepth = depths.get(current) + 1;

        for (const neighbor of adjacency.get(current) || []) {
            if (depths.has(neighbor)) continue;

            depths.set(neighbor, nextDepth);
            queue.push(neighbor);
        }
    }

    return depths;
}

function getDirections(nodes, links, rootId) {
    const directions = new Map();

    if (!rootId || !nodes.some(n => n.id === rootId)) {
        return directions;
    }

    // FK source references FK target:
    // source = child, target = parent.
    const parents = new Map(nodes.map(n => [n.id, new Set()]));
    const children = new Map(nodes.map(n => [n.id, new Set()]));

    for (const link of links) {
        parents.get(link.source)?.add(link.target);
        children.get(link.target)?.add(link.source);
    }

    const queue = [{ id: rootId, direction: 'root' }];
    directions.set(rootId, 'root');

    for (let i = 0; i < queue.length; i++) {
        const current = queue[i];

        // Walk toward referenced parent tables.
        for (const parent of parents.get(current.id) || []) {
            if (directions.has(parent)) continue;

            directions.set(parent, 'up');
            queue.push({ id: parent, direction: 'up' });
        }

        // Walk toward referencing child tables.
        for (const child of children.get(current.id) || []) {
            if (directions.has(child)) continue;

            directions.set(child, 'down');
            queue.push({ id: child, direction: 'down' });
        }
    }

    return directions;
}

function nodeColor(node, mode) {
    if (node.isRoot) return '#ffd700';

    switch (mode) {
        case 'depth':
            return node.depth == null
                ? '#59616d'
                : depthColors[(node.depth - 1) % depthColors.length];

        case 'connectivity':
            return paletteColor(
                Math.min(node.degree, 23),
                schemaPalette
            );

        case 'direction':
            if (node.direction === 'up') return '#38bdf8';
            if (node.direction === 'down') return '#34d399';
            return '#59616d';

        case 'schema':
        default:
            return schemaColor(node.schema);
    }
}

export function setCubeGraphColorMode(containerId, mode) {
    const entry = graphs.get(containerId);

    if (!entry) {
        console.warn(`JEO3 cube graph '${containerId}' is not initialized.`);
        return;
    }

    entry.setColorMode(mode);
}

export function setCubeGraphSpline(containerId, enabled) {
    const entry = graphs.get(containerId);
    if (!entry) return;

    entry.graph.linkCurvature(enabled ? 0.15 : 0);
}

export function setCubeGraphRounded(containerId, enabled) {
    const entry = graphs.get(containerId);
    if (!entry) return;

    entry.roundedEnabled = enabled;
    updateNodeGeometry(entry);
}

export function setCubeGraphRoundness(containerId, value) {
    const entry = graphs.get(containerId);
    if (!entry) return;

    entry.roundness = Math.max(0, Math.min(1, value));
    updateNodeGeometry(entry);
}

function updateNodeGeometry(entry) {
    for (const { mesh, size } of entry.nodeMeshes.values()) {
        mesh.geometry.dispose();

        mesh.geometry = entry.roundedEnabled
            ? new RoundedBoxGeometry(
                size, size, size,
                10,
                (size / 2) * entry.roundness
            )
            : new THREE.BoxGeometry(size, size, size);
    }
}

export function disposeCubeGraph(containerId) {
    const entry = graphs.get(containerId);

    if (!entry) return;
    for (const { mesh } of entry.nodeMeshes.values()) {
        mesh.geometry.dispose();
    }

    for (const material of entry.nodeMaterials.values()) {
        material.dispose();
    }

    entry.nodeMeshes.clear();
    entry.nodeMaterials.clear();

    if (entry.controls) {
        entry.controls.dispose();
        entry.controls = null;
    }

    entry.observer.disconnect();
    entry.graph._destructor();
    entry.nodeMaterials.clear();

    graphs.delete(containerId);
    document.getElementById(containerId)?.replaceChildren();
}
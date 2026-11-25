import { RoundedBoxGeometry } from 'three/addons/geometries/RoundedBoxGeometry.js';
import * as THREE from 'three';
import SpriteText from 'three-spritetext';

const graphs = new Map();

const isUp = d => /^(up|parent)/i.test(String(d));

const sizeOf = n => n.isRoot ? 16 : Math.max(5, 10 - n.depth * 0.5);

const validModes = ['schema', 'depth', 'direction'];

const depthColors = [
    // Pass 1: Red -> Pink -> Blue -> Teal -> Green -> Yellow -> Orange
    '#ff2b32', // Depth 0: Red
    '#ff1ca0', // Depth 1: Warm Pink
    '#8400ff', // Depth 2: Purple
    '#0f6bff', // Depth 3: Blue
    '#02b30b', // Depth 4: Green
    '#d2d911', // Depth 5: Yellow
    '#ffa01c', // Depth 6: Orange

    // Pass 2: Violet -> Teal -> Lime -> Orange -> Red -> Dark Gray
    '#c917ff', // Depth 7: Violet
    '#457dff', // Depth 8: Cornflower
    '#00ff66', // Depth 9: Lime
    '#d9ff00', // Depth 10: Electric Yellow
    '#ff7033', // Depth 11: Red Orange
    '#850000', // Depth 12: Crimson Red
    '#6b6b6b', // Depth 13: Muted Plum-Gray
    '#ebebeb',  // Depth 14: Silver

    '#c779c4', // Depth : Orchid Pink
    '#52a8e0', // Depth : Sky Blue
    '#34b9b0', // Depth : Bright Teal
    '#67c466', // Depth : Leaf Green
    '#a3c452', // Depth : Yellow-Green
    '#de7a48', // Depth : Burnt Orange
    '#6c78c9', // Depth : Indigo Violet
    '#4394b8', // Depth : Deep Cerulean
    '#8ebf54', // Depth : Lime Green
    '#9e474b', // Depth : Deep Maroon
];

const schemaColors = [
    // Original 12
    '#3498db', // Blue
    '#2ecc71', // Emerald
    '#bd79dc', // Lavender Purple
    '#e5a33c', // Amber
    '#e56b6f', // Coral Red
    '#32b9b0', // Teal
    '#8b9ee8', // Periwinkle
    '#c4a34b', // Ochre Gold
    '#56a6a0', // Sage Teal
    '#d17bb1', // Pink Magenta
    '#8cbf55', // Lime Olive
    '#de8952', // Tangerine
    '#54b4eb', // Sky Blue
    '#45c490', // Mint Green
    '#9b7fe6', // Soft Violet
    '#e0bd48', // Marigold
    '#e37893', // Rose Pink
    '#43b5c4', // Cyan Turquoise
    '#748be0', // Cornflower
    '#b0b349', // Chartreuse Moss
    '#5cb874', // Meadow Green
    '#c96b8e', // Berry
    '#a3b856', // Pistachio
    '#db7a58'  // Terracotta
];

export function renderQueryCubeTree(containerId, payload, dotNetRef, initialColorMode = 'schema') {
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

    let colorMode = validModes.includes(initialColorMode)
        ? initialColorMode
        : 'schema';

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
        .filter(l => ids.has(l.source) && l.source !== l.target);

    /* Root sits dead center. */
    const root = nodes.find(n => n.isRoot);

    if (root) {
        root.fx = 0;
        root.fy = 0;
        root.fz = 0;
    }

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
            opacity: 0.9
        });

        nodeMaterials.set(n.id, material);

        const mesh = new THREE.Mesh(createNodeGeometry(size), material);

        nodeMeshes.set(n.id, { mesh, size });

        group.add(mesh);

        // const edgeMaterial = new THREE.LineBasicMaterial({
        //     color: 0xffffff,
        //     transparent: true,
        //     opacity: 0.35
        // });

        // Renders Box Lines
        // group.add(new THREE.LineSegments(
        //     new THREE.EdgesGeometry(box),
        //     edgeMaterial
        // ));

        const label = new SpriteText(
            n.label,
            n.isRoot ? 5 : 3.5,
            '#d7ffe9'
        );

        label.fontFace = 'Consolas, "Courier New", monospace';
        label.position.y = size / 2 + 4;

        group.add(label);

        // nodeMaterials.set(n.id, material);

        return group;
    };

    let fitted = false;

    //const graph = ForceGraph3D()(el)
    const graph = ForceGraph3D({ controlType: 'orbit' })(el)
        .width(el.clientWidth)
        .height(el.clientHeight)
        .backgroundColor('#0b0f14')
        .showNavInfo(false)
        .nodeLabel(n =>
            `${n.schemaName}.${n.tableName} - depth ${n.depth} ${n.isRoot ? '(root)' : n.up ? '(up)' : '(down)'}`
        )
        .nodeThreeObject(makeNode)
        .linkColor(l => l.up ? '#2f9fd6' : '#00ff9c')
        .linkOpacity(0.5)
        .linkWidth(0.6)
        // .linkCurvature(0.15)
        .onNodeClick(n => {
            if (!n.isRoot && dotNetRef) {
                dotNetRef.invokeMethodAsync(
                    'CubeClicked',
                    n.schemaName,
                    n.tableName
                );
            }
        })
        .onEngineStop(() => {
            if (!fitted) {
                fitted = true;
                // graph.zoomToFit(600, 40);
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

    // const scene = graph.scene();
    // const loader = new THREE.TextureLoader();
    // loader.load('./img/branding/stars.webp', (texture) => {
    //     texture.mapping = THREE.EquirectangularReflectionMapping;
    //     texture.colorSpace = THREE.SRGBColorSpace;

    //     scene.background = texture;
    //     // Optional: Also use it for realistic lighting reflections on metallic/glossy materials
    //     scene.environment = texture;
    // });

    /* Tracker tree is a DAG, so rings radiate out from the root.
       Skip if legacy duplicates were re-pointed, since that can create a cycle. */

    if (remap.size === 0) {
        graph.dagMode('radialout').dagLevelDistance(45);
    }

    graph.graphData({ nodes, links });

    // radius = distance (zoom)
    // phi (beta) = polar angle from top Y-axis (0 = top-down, Math.PI / 2 = flat horizon)
    // theta (alpha) = azimuthal angle around Y-axis (horizontal rotation)
    const spherical = new THREE.Spherical(
        400,                // radius (zoom distance)
        Math.PI / 2,      // beta (tilted slightly from above)
        Math.PI / 8         // alpha (45-degree horizontal angle)
    );

    const startPos = new THREE.Vector3().setFromSpherical(spherical);

    graph.cameraPosition(
        { x: startPos.x, y: startPos.y, z: startPos.z },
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

    /* JS-only resize, no timers or polling. */
    const observer = new ResizeObserver(() => {
        graph.width(el.clientWidth).height(el.clientHeight);
    });

    observer.observe(el);

    graphs.set(containerId, {
        graph,
        observer,
        nodeMaterials,
        nodeMeshes,
        roundedEnabled,
        roundness,
        setColorMode(mode) {
            if (!validModes.includes(mode)) return;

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

function schemaColor(schemaName) {
    const name = String(schemaName || 'Unknown').toLowerCase();

    let hash = 0;
    for (let i = 0; i < name.length; i++) {
        hash = ((hash << 5) - hash + name.charCodeAt(i)) | 0;
    }

    return schemaColors[(hash >>> 0) % schemaColors.length];
}

function nodeColor(n, mode) {
    if (n.isRoot) return '#ffd54a';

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
            return n.up ? '#2f9fd6' : '#00c985';
    }
}

export function setQueryCubeTreeColorMode(containerId, mode) {
    const entry = graphs.get(containerId);

    console.log('Cube tree color update:', {
        containerId,
        mode,
        graphFound: !!entry,
        materialCount: entry?.nodeMaterials.size
    });

    if (!entry) {
        console.error('Cube tree not registered:', containerId);
        return;
    }

    entry.setColorMode(mode);

    console.log('Cube tree color update completed:', mode);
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

export function disposeQueryCubeTree(containerId) {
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

    graphs.delete(containerId);

    document.getElementById(containerId)?.replaceChildren();
}

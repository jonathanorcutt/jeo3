

// ---------------------------------------------------------------------------------
// Sankey
const queryDepthSankeyCharts = new Map();

function queryDepthColor(depth) {
    // Deterministic palette: the same depth always gets the same color.
    const hue = (depth * 137.508 + 48) % 360;
    return `hsl(${hue}, 78%, 58%)`;
}

function queryIsUpstream(direction) {
    // Adjust this matcher to the actual TraversalDirection enum names.
    return /up|parent|ancestor/i.test(direction ?? "");
}

export function renderQueryDepthSankey(containerId, title, payload) {
    const element = document.getElementById(containerId);

    if (!element || !Array.isArray(payload) || payload.length === 0)
        return;

    // Reuse the existing instance when this component renders again.
    let chart = queryDepthSankeyCharts.get(containerId);

    if (!chart) {
        chart = echarts.init(element);
        queryDepthSankeyCharts.set(containerId, chart);
    }

    const root = payload.find(n => n.isRoot);

    if (!root)
        throw new Error("Query depth Sankey requires a root node.");

    const byId = new Map(payload.map(n => [n.id, n]));

    const upstream = payload.filter(
        n => !n.isRoot && queryIsUpstream(n.direction)
    );

    const downstream = payload.filter(
        n => !n.isRoot && !queryIsUpstream(n.direction)
    );

    const maxUp = Math.max(
        0, ...upstream.map(n => Math.max(0, n.depth))
    );

    const maxDown = Math.max(
        0, ...downstream.map(n => Math.max(0, n.depth))
    );

    // Absolute Sankey columns:
    // upstream -> root -> downstream.
    // Root is placed at the maximum upstream depth.
    const nodes = payload.map(n => {
        const isUp = !n.isRoot && queryIsUpstream(n.direction);
        const column = n.isRoot
            ? maxUp
            : isUp
                ? maxUp - n.depth
                : maxUp + n.depth;

        const fullName = [
            n.databaseName,
            n.schemaName,
            n.tableName
        ].filter(Boolean).join(".");

        return {
            name: n.id,
            depth: Math.max(0, column),
            displayName: fullName || n.id,
            traversalDepth: n.depth,
            direction: n.direction,
            isRoot: n.isRoot,
            itemStyle: {
                color: n.isRoot
                    ? "#ffffff"
                    : queryDepthColor(n.depth),
                borderColor: n.isRoot
                    ? "#facc15"
                    : "rgba(255,255,255,0.35)",
                borderWidth: n.isRoot ? 3 : 1
            },
            label: {
                color: "#f1f5f9"
            }
        };
    });

    const links = [];

    for (const n of payload) {
        if (n.isRoot || !n.parentId)
            continue;

        const parent = byId.get(n.parentId);

        if (!parent)
            continue;

        const isUp = queryIsUpstream(n.direction);

        links.push({
            source: isUp ? n.id : parent.id,
            target: isUp ? parent.id : n.id,
            value: 1,
            lineStyle: {
                color: queryDepthColor(n.depth),
                opacity: 0.55,
                curveness: 0.5
            }
        });
    }

    const maxColumn = maxUp + maxDown;

    chart.setOption({
        backgroundColor: "#080c12",
        title: {
            text: title || "JEO3 Defined",
            subtext:
                `${payload.length} traversal nodes · ` +
                `${links.length} relationships · ` +
                `up ${maxUp} / down ${maxDown}`,
            left: "center",
            top: 12,
            textStyle: { color: "#f8fafc", fontSize: 24 },
            subtextStyle: { color: "#94a3b8" }
        },
        tooltip: {
            trigger: "item",
            backgroundColor: "rgba(10, 12, 16, 0.92)",
            borderColor: "#00ff41",
            borderWidth: 1,
            textStyle: { color: "#ffffff", fontFamily: "Consolas, monospace", fontSize: 11 },
            formatter: p => {
                const d = p.data || {};

                if (p.dataType === "edge") {
                    return `${p.data.source} → ${p.data.target}`;
                }

                return [
                    `<b>${d.displayName || d.name}</b>`,
                    `Depth: ${d.traversalDepth ?? 0}`,
                    `Direction: ${d.direction || "Root"}`,
                    d.isRoot ? "<b>ROOT</b>" : ""
                ].filter(Boolean).join("<br>");
            }
        },
        series: [{
            type: "sankey",
            orient: "horizontal",
            nodeAlign: "left",
            left: 70,
            right: 100,
            top: 82,
            bottom: 0,
            nodeWidth: 16,
            nodeGap: 12,
            layoutIterations: 32,
            draggable: true,
            emphasis: {
                focus: "adjacency"
            },
            data: nodes,
            links,
            label: {
                show: true,
                position: "inside",
                fontSize: 10,
                overflow: "truncate",
                formatter: p => p.data?.isRoot
                    ? `ROOT · ${p.data.displayName}`
                    : p.data?.displayName || p.name
            },
            lineStyle: {
                opacity: 0.55,
                curveness: 0.5
            }
        }]
    }, true);

    chart.resize();
}

export function disposeQueryDepthSankey(containerId) {
    const chart = queryDepthSankeyCharts.get(containerId);

    if (chart) {
        chart.dispose();
        queryDepthSankeyCharts.delete(containerId);
    }
}


// ---------------------------------------------------------------------------------
// Ancestry Tree
const queryDepthTreeCharts = new Map();

function queryBuildDepthTree(payload) {
    const root = payload.find(n => n.isRoot);

    if (!root)
        throw new Error("Query depth tree requires a root node.");

    const treeNodes = new Map();

    for (const n of payload) {
        const fullName = [n.schemaName, n.tableName].filter(Boolean).join(".") || n.id;

        treeNodes.set(n.id, {
            name: fullName,
            depth: n.depth,
            direction: n.isRoot ? "Root" : n.direction,
            isRoot: n.isRoot,
            itemStyle: {
                color: n.isRoot ? "#ffffff" : queryDepthColor(n.depth),
                borderColor: n.isRoot ? "#facc15" : "rgba(255,255,255,0.35)",
                borderWidth: n.isRoot ? 3 : 1
            },
            children: []
        });
    }

    const rootNode = treeNodes.get(root.id);

    // Direction is ignored for structure: every node hangs off its Parent, so up and down nodes are all just descendants of the root.
    for (const n of payload) {
        if (n.isRoot)
            continue;

        const parent = (n.parentId && treeNodes.get(n.parentId)) || rootNode;
        parent.children.push(treeNodes.get(n.id));
    }

    return rootNode;
}

export function renderQueryDepthTree(containerId, title, payload) {
    const element = document.getElementById(containerId);

    if (!element || !Array.isArray(payload) || payload.length === 0)
        return;

    let chart = queryDepthTreeCharts.get(containerId);

    if (!chart || chart.isDisposed()) {
        chart = echarts.init(element);
        queryDepthTreeCharts.set(containerId, chart);
    }

    const tree = queryBuildDepthTree(payload);

    const maxUp = Math.max(0, ...payload.filter(n => !n.isRoot && queryIsUpstream(n.direction)).map(n => Math.max(0, n.depth)));
    const maxDown = Math.max(0, ...payload.filter(n => !n.isRoot && !queryIsUpstream(n.direction)).map(n => Math.max(0, n.depth)));

    chart.setOption({
        backgroundColor: "#080c12",
        title: {
            text: title || "JEO3 Metric",
            subtext: `${payload.length} traversal nodes · ${payload.length - 1} relationships · up ${maxUp} / down ${maxDown}`,
            left: "center",
            top: 12,
            textStyle: { color: "#f8fafc", fontSize: 24 },
            subtextStyle: { color: "#94a3b8" }
        },
        tooltip: {
            trigger: "item",
            triggerOn: "mousemove",
            formatter: p => {
                const d = p.data || {};
                return [`<b>${d.name}</b>`, `Depth: ${d.depth ?? 0}`, `Direction: ${d.direction || "Root"}`].join("<br>");
            }
        },
        series: [{
            type: "tree",
            data: [tree],
            layout: "orthogonal",
            orient: "LR",
            top: 82,
            bottom: 24,
            left: 170,
            right: 290,
            symbol: "circle",
            symbolSize: 9,
            edgeShape: "curve",
            edgeForkPosition: "50%",
            initialTreeDepth: -1,
            expandAndCollapse: true,
            roam: true,
            animationDurationUpdate: 300,
            lineStyle: { color: "rgba(148,163,184,0.45)", width: 1.5, curveness: 0.5 },
            label: { position: "left", verticalAlign: "middle", align: "right", color: "#f1f5f9", fontSize: 10 },
            leaves: { label: { position: "right", verticalAlign: "middle", align: "left" } },
            emphasis: { focus: "descendant" }
        }]
    }, true);

    chart.resize();
}

export function disposeQueryDepthTree(containerId) {
    const chart = queryDepthTreeCharts.get(containerId);

    if (chart) {
        if (!chart.isDisposed()) chart.dispose();
        queryDepthTreeCharts.delete(containerId);
    }
}


// ---------------------------------------------------------------------------------
//Dataset-Link
export function renderQuerySchemaDepth(containerId, title, rows) {
    const el = document.getElementById(containerId);
    if (!el || !window.echarts || !rows || !rows.length) return;
    const old = echarts.getInstanceByDom(el);
    if (old) old.dispose();
    const chart = echarts.init(el);

    const maxDepth = Math.max(...rows.map(r => r.depth));
    const bySchema = new Map();
    rows.forEach(r => {
        const k = r.schemaName || '(none)';
        if (!bySchema.has(k)) bySchema.set(k, new Array(maxDepth + 1).fill(0));
        bySchema.get(k)[r.depth]++;
    });
    const schemas = [...bySchema.entries()].sort((a, b) => b[1].reduce((x, y) => x + y, 0) - a[1].reduce((x, y) => x + y, 0));
    const header = ['schema', ...Array.from({ length: maxDepth + 1 }, (_, i) => String(i))];
    const source = [header, ...schemas.map(([name, counts]) => [name, ...counts])];

    const pieLabel = dim => ({ formatter: '{b}: {@[' + dim + ']} ({d}%)' });
    chart.setOption({
        title: {
            //text: "JEO3 Metric",
            //subtext: title,
            left: "center",
            top: 12,
            textStyle: { color: "#f8fafc", fontSize: 24 },
            subtextStyle: { color: "#94a3b8" }
        },
        backgroundColor: '#000',
        textStyle: { color: '#ccc' },
        legend: { type: 'scroll', bottom: 10, textStyle: { color: '#ccc' } },
        tooltip: { trigger: 'axis', showContent: false },
        dataset: { source },
        xAxis: { type: 'category', name: 'Depth', nameLocation: 'middle', nameGap: 28 },
        yAxis: { gridIndex: 0, name: 'Tables', minInterval: 1 },
        grid: {
            top: '55%', bottom: 100,
            left: 50,           // Reduce left margin
            containLabel: true  // Measure the text labels so they never overflow the canvas
        },
        series: [
            ...schemas.map(() => ({ type: 'line', smooth: true, seriesLayoutBy: 'row', emphasis: { focus: 'series' } })),
            { type: 'pie', id: 'pie', radius: '30%', top: 30, center: ['50%', '25%'], label: pieLabel(1), encode: { itemName: 'schema', value: 1, tooltip: 1 } }
        ]
    });

    chart.on('updateAxisPointer', e => {
        const info = e.axesInfo && e.axesInfo[0];
        if (!info) return;
        const dim = info.value + 1;
        chart.setOption({ series: { id: 'pie', label: pieLabel(dim), encode: { value: dim, tooltip: dim } } });
    });

}

export function disposeQuerySchemaDepth(containerId) {
    const el = document.getElementById(containerId);
    const c = el && window.echarts ? echarts.getInstanceByDom(el) : null;
    if (c) c.dispose();
}


// ---------------------------------------------------------------------------------
// Circular
export function renderQueryCircular(containerId, title, nodes) {
    const el = document.getElementById(containerId);
    if (!el || !window.echarts || !nodes || !nodes.length) return;
    const old = echarts.getInstanceByDom(el);
    if (old) old.dispose();
    const chart = echarts.init(el);

    const schemas = [...new Set(nodes.map(n => n.schemaName || '(none)'))].sort();
    const degree = new Map(nodes.map(n => [n.id, 0]));
    const links = [];
    nodes.forEach(n => {
        if (n.parentId && degree.has(n.parentId)) {
            links.push({ source: n.parentId, target: n.id });
            degree.set(n.id, degree.get(n.id) + 1);
            degree.set(n.parentId, degree.get(n.parentId) + 1);
        }
    });
    const data = nodes.map(n => ({
        id: n.id,
        name: (n.schemaName ? n.schemaName + '.' : '') + n.tableName,
        category: schemas.indexOf(n.schemaName || '(none)'),
        symbolSize: n.isRoot ? 40 : Math.min(8 + degree.get(n.id) * 4, 32),
        value: n.depth,
        label: { show: true }
    }));

    chart.setOption({
        backgroundColor: '#000',
        title: {
            text: "JEO3 Metric",
            subtext: title,
            left: "center",
            top: 12,
            textStyle: { color: "#f8fafc", fontSize: 24 },
            subtextStyle: { color: "#94a3b8" }
        },
        tooltip: { formatter: p => p.dataType === 'node' ? p.name + '<br/>Depth: ' + p.value : '' },
        legend: [{ data: schemas, bottom: 8, textStyle: { color: '#ccc' } }],
        animationDuration: 1500,
        animationEasingUpdate: 'quinticInOut',
        series: [{
            top:64,
            type: 'graph', layout: 'circular', circular: { rotateLabel: true },
            zoom: 0.56, 
            data, links, categories: schemas.map(name => ({ name })),
            roam: true, label: { position: 'right', formatter: '{b}', color: '#ccc' },
            lineStyle: { color: 'source', curveness: 0.3, opacity: 0.7 },
            emphasis: { focus: 'adjacency', lineStyle: { width: 6 } }
        }]
    });
}

export function disposeQueryCircular(containerId) {
    const el = document.getElementById(containerId);
    const c = el && window.echarts ? echarts.getInstanceByDom(el) : null;
    if (c) c.dispose();
}


// ---------------------------------------------------------------------------------
// Treemap
const groupedTreemaps = new Map();

const DEFAULT_TREEMAP_PALETTE = ["#39ff14", "#00d9ff", "#ff3b6b", "#b388ff", "#ffd54f", "#ff8a3d", "#4dffdf", "#7c8cff"];

export function renderGroupedTreemap(containerId, title, items, palette, dotNetRef) {
    const container = document.getElementById(containerId);
    if (!container || typeof echarts === "undefined") return;

    let chart = echarts.getInstanceByDom(container);
    if (!chart) chart = echarts.init(container);

    const colors = palette && palette.length ? palette : DEFAULT_TREEMAP_PALETTE;
    const colorOf = new Map();
    const colorFor = key => {
        if (!colorOf.has(key)) colorOf.set(key, colors[colorOf.size % colors.length]);
        return colorOf.get(key);
    };

    // Items with a groupKey nest under a group node; items without one stand alone, each with its own color.
    const groups = new Map();
    const loose = [];
    let total = 0;

    for (const it of items || []) {
        if (!it || !it.name) continue;
        total += it.value;
        const color = colorFor(it.groupKey || it.name);
        const leaf = { name: it.name, value: it.value, subLabel: it.subLabel, index: it.index, itemStyle: { color } };

        if (!it.groupKey) { loose.push(leaf); continue; }
        if (!groups.has(it.groupKey)) groups.set(it.groupKey, { name: it.groupKey, itemStyle: { color }, children: [] });
        groups.get(it.groupKey).children.push(leaf);
    }

    const fmt = v => Number(v || 0).toLocaleString("en-US", { maximumFractionDigits: 2 });
    const mono = "Consolas, monospace";

    chart.setOption({
        backgroundColor: "#101318",
        animationDurationUpdate: 450,
        title: {
            //text: title || "Treemap",
            left: "center",
            top: 8,
            textStyle: {
                color: "#e5eaf2", fontSize: 17, fontWeight: 500, fontFamily: mono
            }
        },
        tooltip: {
            confine: true,
            backgroundColor: "rgba(15, 19, 28, 0.96)",
            borderColor: "#56677f",
            textStyle: { color: "#edf3ff", fontFamily: mono },
            formatter: p => {
                const d = p.data || {};
                const pct = total > 0 ? (Number(p.value) / total * 100).toFixed(1) : "0.0";
                return [`<strong>${escapeHtml(d.name || "")}</strong>`, d.subLabel ? escapeHtml(d.subLabel) : fmt(p.value), `${pct}% of total`].join("<br/>");
            }
        },
        series: [{
            type: "treemap",
            left: 8, right: 8, top: 46, bottom: 26,
            data: [...groups.values(), ...loose],
            roam: false,
            nodeClick: "zoomToNode",
            breadcrumb: { show: true, height: 20, bottom: 2, itemStyle: { color: "#252c38", borderColor: "#101318", borderWidth: 1 }, textStyle: { color: "#cbd5e1", fontSize: 10 } },
            squareRatio: 1.35,
            label: { show: true, color: "#f5f7fb", fontFamily: mono, fontSize: 11, overflow: "truncate", formatter: p => p.data && p.data.subLabel ? `${p.name}\n${p.data.subLabel}` : p.name },
            upperLabel: { show: true, height: 18, color: "#f5f7fb", fontSize: 11, fontFamily: mono },
            itemStyle: { borderColor: "#101318", borderWidth: 2, gapWidth: 2 },
            emphasis: { itemStyle: { borderColor: "#ffffff", borderWidth: 2 } },
            levels: [{ itemStyle: { borderWidth: 0, gapWidth: 4 } }, { itemStyle: { borderWidth: 2, gapWidth: 2 } }]
        }]
    }, true);

    // Leaves carry the index of the original item; group nodes don't, so only cell clicks call back.
    chart.off("click");
    chart.on("click", p => {
        if (dotNetRef && p.data && p.data.index !== undefined)
            dotNetRef.invokeMethodAsync("HandleCellClick", p.data.index);
    });

    const resizeObserver = new ResizeObserver(() => { if (!chart.isDisposed()) chart.resize(); });
    resizeObserver.observe(container);

    const previous = groupedTreemaps.get(containerId);
    if (previous) previous.resizeObserver.disconnect();
    groupedTreemaps.set(containerId, { chart, resizeObserver });
}

export function disposeGroupedTreemap(containerId) {
    const state = groupedTreemaps.get(containerId);

    if (state) {
        state.resizeObserver.disconnect();
        if (!state.chart.isDisposed()) state.chart.dispose();
        groupedTreemaps.delete(containerId);
    }
}

// ---------------------------------------------------------------------------------
// Deadlock Graph
const queryDeadlockCharts = new Map();

function queryDeadlockEscape(text) {
    return String(text ?? "").replace(/[&<>"]/g, c => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", "\"": "&quot;" }[c]));
}

function queryDeadlockShortName(name) {
    // AdventureWorks.Sales.Store -> Sales.Store
    return (name || "").split(".").slice(-2).join(".");
}

function queryParseDeadlock(xml) {
    const attr = (e, a) => e.getAttribute(a);
    const doc = new DOMParser().parseFromString(xml, "application/xml");

    if (doc.getElementsByTagName("parsererror").length)
        throw new Error("Deadlock XML could not be parsed.");

    const victims = new Set([...doc.querySelectorAll("victim-list > victimProcess")].map(v => attr(v, "id")));

    const processes = [...doc.querySelectorAll("process-list > process")].map(p => ({
        id: attr(p, "id"),
        spid: attr(p, "spid"),
        login: attr(p, "loginname"),
        db: attr(p, "currentdbname"),
        waitMs: attr(p, "waittime"),
        victim: victims.has(attr(p, "id")),
        sql: (p.querySelector("inputbuf")?.textContent || "").replace(/\s+/g, " ").trim()
    }));

    const resources = [...doc.querySelectorAll("resource-list > *")].map(r => {
        // xactlock wraps the real key/object in UnderlyingResource.
        const u = r.querySelector("UnderlyingResource > *") || r;
        const list = (parent, child) => [...r.querySelectorAll(`${parent} > ${child}`)].map(x => ({ id: attr(x, "id"), mode: attr(x, "mode") }));

        return {
            id: attr(r, "id"),
            kind: r.localName,
            mode: attr(r, "mode"),
            obj: attr(u, "objectname"),
            index: attr(u, "indexname"),
            owners: list("owner-list", "owner"),
            waiters: list("waiter-list", "waiter")
        };
    });

    return { processes, resources };
}

function queryDeadlockCycleOrder(graph) {
    // Walk victim -> resource it waits on -> that resource's owner -> ... so nodes sit around the ring in cycle order.
    const resById = new Map(graph.resources.map(r => [r.id, r]));
    const waitsFor = new Map();

    for (const r of graph.resources)
        for (const w of r.waiters)
            if (!waitsFor.has(w.id))
                waitsFor.set(w.id, r.id);

    const sequence = [];
    const seen = new Set();
    let current = (graph.processes.find(p => p.victim) || graph.processes[0])?.id;

    while (current && !seen.has(current) && waitsFor.has(current)) {
        seen.add(current);
        sequence.push(current, waitsFor.get(current));
        current = resById.get(waitsFor.get(current)).owners.map(o => o.id).find(id => !seen.has(id)) ?? null;
    }

    // Anything outside the cycle goes last.
    for (const id of [...graph.processes.map(p => p.id), ...graph.resources.map(r => r.id)])
        sequence.push(id);

    return [...new Set(sequence)];
}

function queryBuildDeadlockOption(graph, title) {
    const order = queryDeadlockCycleOrder(graph);
    const count = order.length;
    const radiusX = 300;
    const radiusY = 130;

    const position = new Map(order.map((id, i) => {
        const angle = -Math.PI / 2 + 2 * Math.PI * i / count;
        return [id, [radiusX * Math.cos(angle), radiusY * Math.sin(angle)]];
    }));

    const processNodes = graph.processes.map(p => ({
        id: p.id,
        name: `SPID ${p.spid}${p.victim ? "\nVICTIM" : ""}`,
        category: p.victim ? 1 : 0,
        symbol: "circle",
        symbolSize: 84,
        x: position.get(p.id)[0],
        y: position.get(p.id)[1],
        tip: `<b>SPID ${queryDeadlockEscape(p.spid)}</b>${p.victim ? " (victim)" : ""}<br>${queryDeadlockEscape(p.login)} · ${queryDeadlockEscape(p.db)} · waited ${queryDeadlockEscape(p.waitMs)} ms<br>${queryDeadlockEscape(p.sql.slice(0, 500))}`
    }));

    const resourceNodes = graph.resources.map(r => ({
        id: r.id,
        name: `${queryDeadlockShortName(r.obj)}\n${r.index || ""}\n${r.kind} · ${r.mode}`,
        category: 2,
        symbol: "roundRect",
        symbolSize: [250, 66],
        x: position.get(r.id)[0],
        y: position.get(r.id)[1],
        tip: `<b>${queryDeadlockEscape(r.kind)}</b> ${queryDeadlockEscape(r.obj)}<br>${queryDeadlockEscape(r.index)}`
    }));

    const links = graph.resources.flatMap(r => [
        ...r.owners.map(o => ({ source: r.id, target: o.id, label: `owns · ${o.mode}`, lineStyle: { color: "#00e676" } })),
        ...r.waiters.map(w => ({ source: w.id, target: r.id, label: `waits · ${w.mode}`, lineStyle: { color: "#ff5252" } }))
    ]);

    const victim = graph.processes.find(p => p.victim);

    return {
        backgroundColor: "#080c12",
        title: buildJeoTitle(
            title || "Deadlock Graph",
            `${graph.processes.length} sessions · ${graph.resources.length} resources${victim ? ` · victim SPID ${victim.spid}` : ""}`
        ),
        // title: {
        //     text: title || "Deadlock Graph",
        //     subtext: `${graph.processes.length} sessions · ${graph.resources.length} resources${victim ? ` · victim SPID ${victim.spid}` : ""}`,
        //     left: "center",
        //     top: 12,
        //     textStyle: { color: "#f8fafc", fontSize: 24 },
        //     subtextStyle: { color: "#94a3b8" }
        // },
        tooltip: {
            confine: true,
            extraCssText: "max-width:520px;white-space:normal;",
            formatter: p => p.data.tip || ""
        },
        legend: { bottom: 10, textStyle: { color: "#ccc" } },
        series: [{
            type: "graph",
            layout: "none",
            roam: true,
            draggable: true,
            top: 82,
            bottom: 40,
            categories: [
                { name: "Process", itemStyle: { color: "#42a5f5" } },
                { name: "Victim", itemStyle: { color: "#ff1744" } },
                { name: "Resource", itemStyle: { color: "#7e57c2" } }
            ],
            data: [...processNodes, ...resourceNodes],
            links,
            edgeSymbol: ["none", "arrow"],
            edgeSymbolSize: [0, 16],
            lineStyle: { width: 3, curveness: 0.2 },
            label: { show: true, position: "inside", color: "#fff", fontWeight: "bold", fontSize: 11 },
            edgeLabel: { show: true, color: "#fff", fontSize: 12, formatter: p => p.data.label },
            emphasis: { focus: "adjacency" }
        }]
    };
}

export function renderQueryDeadlock(containerId, title, xml) {
    const element = document.getElementById(containerId);

    if (!element || !xml)
        return;

    let chart = queryDeadlockCharts.get(containerId);

    if (!chart || chart.isDisposed()) {
        chart = echarts.init(element);
        queryDeadlockCharts.set(containerId, chart);
    }

    chart.setOption(queryBuildDeadlockOption(queryParseDeadlock(xml), title), true);
    chart.resize();
}

export function disposeQueryDeadlock(containerId) {
    const chart = queryDeadlockCharts.get(containerId);

    if (chart) {
        if (!chart.isDisposed()) chart.dispose();
        queryDeadlockCharts.delete(containerId);
    }
}

// --------------------------------------------------------------------------------

// Large Internet
export function renderSchemaInternetGraph(containerId, title, nodes, links) {
    const dom = document.getElementById(containerId);
    if (!dom || !nodes?.length) return;

    let chart = echarts.getInstanceByDom(dom);
    if (!chart) chart = echarts.init(dom, 'dark');

    // Generate a stable, distinct color for every table.
    const sortedNodes = [...nodes].sort((a, b) =>
        a.id.localeCompare(b.id, undefined, { numeric: true })
    );

    const nodeColors = new Map();

    sortedNodes.forEach((node, index) => {
        const hue = (index * 137.508) % 360;
        nodeColors.set(node.id, `hsl(${hue}, 80%, 62%)`);
    });

    const data = nodes.map(node => ({
        id: node.id,
        name: node.name,
        value: node.rows,
        symbolSize: Math.max(
            8,
            Math.min(25, 8 + Math.log10(Math.max(1, node.rows)) * 3)
        ),
        labelStyle: { show: true },
        itemStyle: {
            color: nodeColors.get(node.id),
            borderColor: nodeColors.get(node.id),
            borderWidth: 1
        }
    }));
    const graphLinks = links.map(l => ({
        source: String(l.source),
        target: String(l.target),
        name: l.name,
        isDisabled: l.isDisabled,
        isComposite: l.isComposite,
        lineStyle: {
            color: l.isDisabled ? '#e05a5a' : '#647d9b',
            opacity: 0.55,
            width: l.isComposite ? 2 : 1
        }
    }));

    chart.setOption({
        backgroundColor: '#000',
        color: [
            'rgb(203,239,15)',
            'rgb(73,15,239)',
            'rgb(239,231,15)',
            'rgb(15,217,239)',
            'rgb(30,15,239)',
            'rgb(15,174,239)',
            'rgb(116,239,15)',
            'rgb(239,15,58)',
            'rgb(15,239,174)',
            'rgb(239,102,15)',
            'rgb(239,15,15)',
            'rgb(15,44,239)',
            'rgb(239,145,15)',
            'rgb(30,239,15)',
            'rgb(239,188,15)',
            'rgb(159,239,15)',
            'rgb(159,15,239)',
            'rgb(15,239,44)',
            'rgb(15,239,87)',
            'rgb(15,239,217)',
            'rgb(203,15,239)',
            'rgb(239,15,188)',
            'rgb(239,15,102)',
            'rgb(239,58,15)',
            'rgb(239,15,145)',
            'rgb(116,15,239)',
            'rgb(15,131,239)',
            'rgb(73,239,15)',
            'rgb(15,239,131)',
            'rgb(15,87,239)',
            'rgb(239,15,231)',
            'rgb(203,239,15)',
            'rgb(73,15,239)',
            'rgb(239,231,15)',
            'rgb(15,217,239)',
            'rgb(30,15,239)',
            'rgb(15,174,239)',
            'rgb(116,239,15)',
            'rgb(239,15,58)',
            'rgb(15,239,174)',
            'rgb(239,102,15)',
            'rgb(239,15,15)',
            'rgb(15,44,239)',
            'rgb(239,145,15)',
            'rgb(30,239,15)',
            'rgb(239,188,15)',
            'rgb(159,239,15)',
            'rgb(159,15,239)',
            'rgb(15,239,44)',
            'rgb(15,239,87)',
            'rgb(15,239,217)',
            'rgb(203,15,239)',
            'rgb(239,15,188)',
            'rgb(239,15,102)',
            'rgb(239,58,15)',
            'rgb(239,15,145)',
            'rgb(116,15,239)',
            'rgb(15,131,239)',
            'rgb(73,239,15)',
            'rgb(15,239,131)',
            'rgb(15,87,239)',
            'rgb(239,15,231)'
        ],
        title: {
            text: title || 'Database Schema',
            left: 'center',
            top: 12,
            textStyle: {
                color: '#e6b94a',
                fontSize: 16
            }
        },

        tooltip: {
            formatter: params => {
                const d = params.data;

                if (params.dataType === 'edge') {
                    return `<b>${d.name || 'Foreign Key'}</b><br/>
                        ${d.source} → ${d.target}<br/>
                        Composite: ${d.isComposite ? 'Yes' : 'No'}<br/>
                        Disabled: ${d.isDisabled ? 'Yes' : 'No'}`;
                }

                return `<b>${d.name}</b><br/>
                    Rows: ${(d.rows ?? 0).toLocaleString()}<br/>
                    Size: ${(d.totalSpaceKB ?? 0).toLocaleString()} KB<br/>
                    Foreign Keys: ${d.foreignKeyCount}`;
            }
        },
        animationDuration: 1200,
        animationEasingUpdate: 'quinticInOut',

        series: [{
            type: 'graph',
            layout: 'force',

            data: data,
            links: graphLinks,

            roam: true,
            draggable: true,
            focusNodeAdjacency: true,

            label: {
                textStyle: {
                    color: "#fff", fontFamily: "Calibri, monospace", fontSize: 13
                },
                formatter: function (params) {
                    return params.name.split('.')[1] || params.name;
                },
                show: true
            },

            force: {
                repulsion: 300,
                gravity: 0.08,
                edgeLength: 90,
                layoutAnimation: true
            },

            lineStyle: {
                // color: 'source',
                color: 'rgba(255,255,255,1)',
                opacity: 0.5,
                curveness: 0.05
            },

            emphasis: {
                focus: 'adjacency',
                lineStyle: {
                    width: 3,
                    opacity: 1
                },
                label: {
                    show: true,
                    position: 'right',
                    color: '#ffffff'
                }
            }
        }]
    }, true);

    chart.resize();
}

export function disposeSchemaInternetGraph(containerId) {
    const dom = document.getElementById(containerId);
    if (!dom) return;

    const chart = echarts.getInstanceByDom(dom);
    if (chart) chart.dispose();
}

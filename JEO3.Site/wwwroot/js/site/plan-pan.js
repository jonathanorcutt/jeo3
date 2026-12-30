// Drag to pan and wheel-to-scroll-sideways for the execution plan canvas (the element around .plan-tree).
export function attach(tree) {
    const canvas = tree?.parentElement;
    if (!canvas || canvas.dataset.pan) return;
    canvas.dataset.pan = "on";
    let start = null;

    canvas.addEventListener("pointerdown", e => {
        // Leave touch, the zoom buttons and the scrollbars to the browser.
        const box = canvas.getBoundingClientRect();
        if (e.pointerType !== "mouse" || e.button !== 0 || e.target.closest("button")) return;
        if (e.clientX - box.left > canvas.clientWidth || e.clientY - box.top > canvas.clientHeight) return;
        start = { x: e.clientX, y: e.clientY, left: canvas.scrollLeft, top: canvas.scrollTop };
        canvas.setPointerCapture(e.pointerId);
        canvas.classList.add("panning");
        e.preventDefault();
    });

    canvas.addEventListener("pointermove", e => {
        if (!start) return;
        canvas.scrollLeft = start.left - (e.clientX - start.x);
        canvas.scrollTop = start.top - (e.clientY - start.y);
    });

    const stop = () => { start = null; canvas.classList.remove("panning"); };
    canvas.addEventListener("pointerup", stop);
    canvas.addEventListener("pointercancel", stop);

    canvas.addEventListener("wheel", e => {
        if (e.ctrlKey || e.shiftKey || canvas.scrollHeight > canvas.clientHeight) return;
        const before = canvas.scrollLeft;
        canvas.scrollLeft += e.deltaY;
        if (canvas.scrollLeft !== before) e.preventDefault();
    }, { passive: false });
}

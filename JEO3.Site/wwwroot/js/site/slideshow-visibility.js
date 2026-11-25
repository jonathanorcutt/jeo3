// Tells a Slideshow component when it scrolls on/off screen so its timer only runs while visible.
const observers = new WeakMap();

export function observe(element, dotNetRef) {
    if (!element || observers.has(element)) return;

    const observer = new IntersectionObserver(entries => {
        for (const entry of entries) {
            dotNetRef.invokeMethodAsync('SetVisible', entry.isIntersecting);
        }
    }, { threshold: 0.1 });

    observer.observe(element);
    observers.set(element, observer);
}

export function unobserve(element) {
    const observer = observers.get(element);
    if (!observer) return;
    observer.disconnect();
    observers.delete(element);
}

let scrollContainer = null;
let navLinks = [];
let sections = [];

export function initialize() {
    dispose();

    scrollContainer = document.querySelector('.monitor-doc-content');

    if (!scrollContainer) return;

    navLinks = [...document.querySelectorAll('.monitor-doc-nav-item')];

    sections = navLinks
        .map(link => {
            const id = link.getAttribute('href')?.slice(1);
            return id ? document.getElementById(id) : null;
        })
        .filter(Boolean);

    navLinks.forEach(link => link.addEventListener('click', onNavClick));

    scrollContainer.addEventListener('scroll', updateActiveSection, {
        passive: true
    });

    updateActiveSection();
}

function updateActiveSection() {
    if (!scrollContainer || !sections.length) return;

    const activationLine =
        scrollContainer.getBoundingClientRect().top + 40;

    let current = sections[0];

    for (const section of sections) {
        if (section.getBoundingClientRect().top <= activationLine) {
            current = section;
        } else {
            break;
        }
    }

    if (
        scrollContainer.scrollTop + scrollContainer.clientHeight >=
        scrollContainer.scrollHeight - 2
    ) {
        current = sections[sections.length - 1];
    }

    navLinks.forEach(link => {
        link.classList.toggle(
            'active',
            link.getAttribute('href') === `#${current.id}`
        );
    });
}

function onNavClick(event) {
    event.preventDefault();

    const id = event.currentTarget.getAttribute('href')?.slice(1);
    const target = document.getElementById(id);

    if (!target || !scrollContainer) return;

    const containerRect = scrollContainer.getBoundingClientRect();
    const targetRect = target.getBoundingClientRect();

    scrollContainer.scrollTo({
        top: scrollContainer.scrollTop +
            targetRect.top - containerRect.top - 18,
        behavior: 'smooth'
    });
}

export function dispose() {
    scrollContainer?.removeEventListener('scroll', updateActiveSection);

    navLinks.forEach(link =>
        link.removeEventListener('click', onNavClick)
    );

    scrollContainer = null;
    navLinks = [];
    sections = [];
}
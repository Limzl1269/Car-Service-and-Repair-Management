// Shared behaviour for every page.
const reducedMotion = matchMedia('(prefers-reduced-motion: reduce)').matches;

// ---- Theme: flips light and dark, remembered for the next visit (the <head> script applies it before paint) ----
document.getElementById('theme-toggle').addEventListener('click', () => {
    const next = document.documentElement.dataset.bsTheme === 'dark' ? 'light' : 'dark';
    document.documentElement.dataset.bsTheme = next;
    localStorage.setItem('theme', next);
});

// ---- Pop-up notice. kind: info | success | warning | danger. Text goes in with textContent, never as HTML. ----
function showToast(title, message, kind = 'info', url = null) {
    const toast = document.createElement('div');
    toast.className = `toast toast-${kind}`;
    toast.setAttribute('role', kind === 'warning' || kind === 'danger' ? 'alert' : 'status');
    toast.innerHTML = '<div class="toast-header"><strong class="me-auto"></strong><button type="button" class="btn-close" data-bs-dismiss="toast" aria-label="Close"></button></div><div class="toast-body"><p class="mb-0"></p></div>';
    toast.querySelector('strong').textContent = title;
    toast.querySelector('p').textContent = message;
    if (url) {
        const link = Object.assign(document.createElement('a'), { href: url, textContent: 'Open', className: 'd-inline-block mt-2' });
        toast.querySelector('.toast-body').append(link);
    }
    toast.addEventListener('hidden.bs.toast', () => toast.remove());
    document.getElementById('toasts').append(toast);
    new bootstrap.Toast(toast, { delay: 9000 }).show();
}

// ---- Forms marked data-confirm="question" ask first in the shared dialog, then submit ----
let confirmedForm = null;
document.addEventListener('submit', event => {
    const form = event.target;
    if (!form.dataset.confirm) return;
    if (form === confirmedForm) { confirmedForm = null; return; }
    event.preventDefault();
    const dialog = bootstrap.Modal.getOrCreateInstance(document.getElementById('confirm-modal'));
    document.getElementById('confirm-message').textContent = form.dataset.confirm;
    document.getElementById('confirm-yes').onclick = () => {
        dialog.hide();
        confirmedForm = form;
        form.requestSubmit();
    };
    dialog.show();
}, true);

// ---- Redrawn Arrow (Effect Atlas): replay the arrow when its button is hovered or focused ----
for (const arrow of document.querySelectorAll('.cta-arrow')) {
    const host = arrow.closest('a, button');
    const on = () => {
        arrow.classList.remove('is-on');
        void arrow.offsetWidth; // restart the CSS animation on every hover
        arrow.classList.add('is-on');
    };
    const off = () => arrow.classList.remove('is-on');
    host?.addEventListener('pointerenter', on);
    host?.addEventListener('focus', on);
    host?.addEventListener('pointerleave', off);
    host?.addEventListener('blur', off);
}

// ---- Sections fade up once as they scroll into view ----
const reveal = new IntersectionObserver(entries => {
    for (const entry of entries) {
        if (!entry.isIntersecting) continue;
        entry.target.classList.add('is-visible');
        reveal.unobserve(entry.target);
    }
}, { rootMargin: '0px 0px -8% 0px' });
document.querySelectorAll('.reveal').forEach(el => reducedMotion ? el.classList.add('is-visible') : reveal.observe(el));

// ---- Ambient mist: each soft blob drifts to a random spot, then picks another, forever ----
if (!reducedMotion) {
    const between = (min, max) => min + Math.random() * (max - min);
    // Centre of the blob at a random point of the window ("- 50%" is half the blob's own size).
    const spot = () => `translate(calc(${between(0, 100)}vw - 50%), calc(${between(0, 100)}vh - 50%)) scale(${between(0.8, 1.25)})`;
    for (const blob of document.querySelectorAll('.ambient span')) {
        let from = spot();
        (function drift() {
            const to = spot();
            blob.animate([{ transform: from }, { transform: to }],
                { duration: between(14000, 24000), easing: 'ease-in-out', fill: 'forwards' }).onfinish = drift;
            from = to;
        })();
    }
} else {
    document.querySelectorAll('.ambient span').forEach((blob, i) => {
        blob.style.transform = `translate(calc(${[10, 80, 30, 70][i]}vw - 50%), calc(${[10, 20, 80, 70][i]}vh - 50%))`;
    });
}

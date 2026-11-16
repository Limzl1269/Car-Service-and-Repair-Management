// Dark mode: flips Bootstrap's colour mode and remembers the choice for next time.
document.getElementById('theme-toggle').addEventListener('click', () => {
    const next = document.documentElement.dataset.bsTheme === 'dark' ? 'light' : 'dark';
    document.documentElement.dataset.bsTheme = next;
    localStorage.setItem('theme', next);
});

// Pop-up notification in the top-right corner. kind: success | warning | danger.
// Text is set with textContent, so customer-typed names can never inject HTML.
function showToast(title, message, kind) {
    const toast = document.createElement('div');
    toast.className = `toast toast-${kind}`;
    toast.setAttribute('role', 'alert');
    toast.innerHTML = `
        <div class="toast-header">
            <strong class="me-auto"></strong>
            <button type="button" class="btn-close" data-bs-dismiss="toast" aria-label="Close"></button>
        </div>
        <div class="toast-body"></div>`;
    toast.querySelector('strong').textContent = title;
    toast.querySelector('.toast-body').textContent = message;
    toast.addEventListener('hidden.bs.toast', () => toast.remove());
    document.getElementById('toasts').append(toast);
    new bootstrap.Toast(toast, { delay: 8000 }).show();
}

// Forms marked data-confirm="question" ask first in the shared dialog (see _Layout), then submit.
let confirmedForm = null;
document.addEventListener('submit', event => {
    const form = event.target;
    if (!form.dataset.confirm) return;
    if (form === confirmedForm) { confirmedForm = null; return; } // already confirmed: let it through

    // Capture phase + stopPropagation, so no other submit handler (like the dashboard's AJAX one) runs yet.
    event.preventDefault();
    event.stopPropagation();
    const dialog = bootstrap.Modal.getOrCreateInstance(document.getElementById('confirm-modal'));
    document.getElementById('confirm-message').textContent = form.dataset.confirm;
    document.getElementById('confirm-yes').onclick = () => {
        dialog.hide();
        confirmedForm = form;
        form.requestSubmit();
    };
    dialog.show();
}, true);

// Floating background: every colour blob drifts to a random spot on the screen, then picks another, forever.
// Skipped for people who turned on "reduce motion" in their system settings: the blobs then stay where the CSS puts them.
if (!matchMedia('(prefers-reduced-motion: reduce)').matches) {
    const between = (min, max) => min + Math.random() * (max - min);
    // Puts the blob's centre at a random point of the window (the "- 50%" is half the blob's own size).
    const randomSpot = () => `translate(calc(${between(0, 100)}vw - 50%), calc(${between(0, 100)}vh - 50%)) scale(${between(0.8, 1.3)})`;

    document.querySelector('.backdrop').classList.add('floating'); // CSS moves every blob's origin to the top-left corner
    for (const blob of document.querySelectorAll('.backdrop span')) {
        let from = randomSpot(); // random start too, so every page load looks different
        (function wander() {
            const to = randomSpot();
            blob.animate([{ transform: from }, { transform: to }],
                { duration: between(9000, 18000), easing: 'ease-in-out', fill: 'forwards' }).onfinish = wander;
            from = to;
        })();
    }
}

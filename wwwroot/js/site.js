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

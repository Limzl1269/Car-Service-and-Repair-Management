// Staff dashboard: SignalR pop-ups, AJAX status updates and live table refresh.
const tables = document.getElementById('tables');
const live = document.getElementById('live');

async function refresh() {
    // Skip while a staff member is typing in a row, so their note is not wiped. Saving refreshes anyway.
    if (tables.contains(document.activeElement)) return;
    const response = await fetch(tables.dataset.url);
    if (response.redirected) return location.reload(); // logged out meanwhile: let the server show the login page
    if (response.ok) tables.innerHTML = await response.text();
}

// Status forms are replaced on every refresh, so listen on the container instead of each form.
tables.addEventListener('submit', async event => {
    event.preventDefault();
    const response = await fetch(event.target.action, { method: 'POST', body: new FormData(event.target) });
    if (response.ok) {
        document.activeElement.blur();
        showToast('Saved', 'The appointment was updated and logged.', 'success');
        refresh();
    } else {
        showToast('Could not update', await response.text() || 'Please try again.', 'danger');
    }
});

const connection = new signalR.HubConnectionBuilder()
    .withUrl('/hubs/notifications')
    .withAutomaticReconnect()
    .build();

connection.on('NewAppointment', message => { showToast('New appointment', message, 'success'); refresh(); });
connection.on('StockAlert', message => { showToast('Stock alert', message, 'warning'); refresh(); });

const setLive = online => {
    live.textContent = online ? 'Live' : 'Offline';
    live.className = 'status ' + (online ? 'status-Done' : 'status-Out');
};
connection.onreconnecting(() => setLive(false));
connection.onreconnected(() => { setLive(true); refresh(); });
connection.onclose(() => setLive(false));
connection.start().then(() => setLive(true), () => setLive(false));

// SignalR client for both roles. The server decides who gets what:
// staff receive "StaffNotice" pop-ups, a customer receives "AppointmentUpdated" for their own bookings.
const connection = new signalR.HubConnectionBuilder()
    .withUrl('/hubs/workshop')
    .withAutomaticReconnect()
    .build();

connection.on('StaffNotice', notice => showToast(notice.title, notice.message, notice.kind, notice.url));

// Moves every tracker for that appointment to the new stage without reloading the page.
// A stage before the current one that the car never went through is drawn as skipped, not done (same rule as _Tracker).
connection.on('AppointmentUpdated', update => {
    for (const tracker of document.querySelectorAll(`[data-tracker="${update.id}"]`)) {
        const finished = update.stage === tracker.children.length - 1;
        [...tracker.children].forEach((step, i) => {
            const current = i === update.stage && !finished;
            const passed = i < update.stage || finished;
            step.classList.toggle('done', passed && update.reached[i]);
            step.classList.toggle('skipped', passed && !update.reached[i]);
            step.classList.toggle('current', current);
            if (current) step.setAttribute('aria-current', 'step'); else step.removeAttribute('aria-current');
        });
    }
    // Once the car is checked in, the booking can no longer be moved or cancelled online.
    if (update.stage > 0) document.querySelectorAll(`[data-change-for="${update.id}"]`).forEach(panel => panel.remove());
    document.querySelectorAll(`[data-status-for="${update.id}"]`).forEach(chip => {
        chip.textContent = update.label;
        chip.className = 'chip chip-' + update.status;
    });
    showToast('Update on your car', update.message, 'success', `/Appointments/Details/${update.id}`);
});

const live = document.querySelector('[data-live]');
const setLive = online => { if (live) { live.textContent = online ? 'Live' : 'Reconnecting'; live.classList.toggle('chip-Ok', online); } };
connection.onreconnecting(() => setLive(false));
connection.onreconnected(() => setLive(true));
connection.start().then(() => setLive(true), () => setLive(false));

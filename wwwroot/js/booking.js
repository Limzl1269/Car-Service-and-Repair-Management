// Booking forms: a dd/mm/yyyy date picker that only offers days the workshop can take,
// free slots loaded over AJAX for the chosen day, and (service form) a live price summary.
const form = document.getElementById('booking');
const dateInput = document.getElementById('Date');
const calendar = document.getElementById('calendar');
const opener = document.getElementById('open-calendar');
const slots = document.getElementById('slots');

const pad = n => String(n).padStart(2, '0');
const format = d => `${pad(d.getDate())}/${pad(d.getMonth() + 1)}/${d.getFullYear()}`;
const parse = text => {
    const m = /^(\d{2})\/(\d{2})\/(\d{4})$/.exec((text || '').trim());
    if (!m) return null;
    const d = new Date(+m[3], +m[2] - 1, +m[1]);
    return d.getDate() === +m[1] && d.getMonth() === +m[2] - 1 ? d : null; // rejects 31/02/2027
};
const minDay = parse(form.dataset.min);
const maxDay = parse(form.dataset.max);
const bookable = d => d >= minDay && d <= maxDay && d.getDay() !== 0; // Sundays closed

// ---- Calendar popover ----
let shown = new Date(minDay.getFullYear(), minDay.getMonth(), 1);

function drawCalendar() {
    const selected = parse(dateInput.value);
    const first = new Date(shown.getFullYear(), shown.getMonth(), 1);
    const offset = (first.getDay() + 6) % 7; // weeks start on Monday
    const daysInMonth = new Date(shown.getFullYear(), shown.getMonth() + 1, 0).getDate();
    const title = first.toLocaleDateString('en-GB', { month: 'long', year: 'numeric' });

    let html = `<header><button type="button" data-step="-1" aria-label="Previous month"><svg class="i"><use href="#i-left"/></svg></button>
        <span>${title}</span><button type="button" data-step="1" aria-label="Next month"><svg class="i"><use href="#i-right"/></svg></button></header>
        <div class="days">${['Mo', 'Tu', 'We', 'Th', 'Fr', 'Sa', 'Su'].map(d => `<span class="dow">${d}</span>`).join('')}`;
    html += '<span></span>'.repeat(offset);
    for (let day = 1; day <= daysInMonth; day++) {
        const d = new Date(shown.getFullYear(), shown.getMonth(), day);
        const classes = [d.getTime() === minDay.getTime() ? 'is-today' : '', selected && d.getTime() === selected.getTime() ? 'is-selected' : ''].join(' ');
        html += `<button type="button" class="day ${classes}" data-date="${format(d)}" ${bookable(d) ? '' : 'disabled'} aria-label="${d.toLocaleDateString('en-GB', { weekday: 'long', day: 'numeric', month: 'long' })}">${day}</button>`;
    }
    calendar.innerHTML = html + '</div>';
    calendar.querySelector('[data-step="-1"]').disabled = first <= new Date(minDay.getFullYear(), minDay.getMonth(), 1);
    calendar.querySelector('[data-step="1"]').disabled = new Date(shown.getFullYear(), shown.getMonth() + 1, 1) > maxDay;
}

function toggleCalendar(open) {
    calendar.hidden = !open;
    opener.setAttribute('aria-expanded', String(open));
    if (open) {
        const selected = parse(dateInput.value);
        if (selected && bookable(selected)) shown = new Date(selected.getFullYear(), selected.getMonth(), 1);
        drawCalendar();
        (calendar.querySelector('.day.is-selected') || calendar.querySelector('.day:not(:disabled)'))?.focus();
    }
}

opener.addEventListener('click', () => toggleCalendar(calendar.hidden));
calendar.addEventListener('click', event => {
    const button = event.target.closest('button');
    if (!button || button.disabled) return;
    if (button.dataset.step) {
        shown = new Date(shown.getFullYear(), shown.getMonth() + +button.dataset.step, 1);
        drawCalendar();
    } else {
        dateInput.value = button.dataset.date;
        toggleCalendar(false);
        opener.focus();
        dateInput.dispatchEvent(new Event('change', { bubbles: true })); // loads the slots and updates the summary
    }
});
document.addEventListener('keydown', event => { if (event.key === 'Escape' && !calendar.hidden) { toggleCalendar(false); opener.focus(); } });
document.addEventListener('click', event => { if (!calendar.hidden && !event.target.closest('.datepicker')) toggleCalendar(false); });

// ---- Free slots for the chosen day ----
function slotMessage(text) {
    const p = Object.assign(document.createElement('p'), { className: 'text-muted mb-0', textContent: text });
    p.style.gridColumn = '1 / -1';
    slots.replaceChildren(p);
}

async function loadSlots() {
    const day = parse(dateInput.value);
    if (!day) return slotMessage(dateInput.value ? 'Enter the date as dd/mm/yyyy.' : 'Pick a date to see the free slots.');
    if (!bookable(day)) return slotMessage(day.getDay() === 0 ? 'We are closed on Sundays. Pick another day.' : `Pick a date from ${form.dataset.min} to ${form.dataset.max}.`);

    slotMessage('Checking the bays...');
    try {
        // The job's length decides which slots end by closing time: the chosen package, the booking being moved, or a repair inspection.
        const job = form.querySelector('input[name="ServicePackageId"]:checked')?.value ?? form.dataset.package ?? '';
        const response = await fetch(`${form.dataset.slotsUrl}?date=${encodeURIComponent(dateInput.value)}&package=${encodeURIComponent(job)}`);
        if (!response.ok) return slotMessage(await response.text());
        const wanted = slots.dataset.selected;
        slots.replaceChildren(...(await response.json()).map(slot => {
            const label = document.createElement('label');
            label.className = 'choice';
            const input = Object.assign(document.createElement('input'), { type: 'radio', name: 'Slot', value: slot.value });
            input.disabled = slot.past || slot.free === 0 || !slot.fits;
            input.checked = !input.disabled && slot.value === wanted;
            let note = `${slot.free} bay${slot.free === 1 ? '' : 's'} free`;
            if (slot.past) note = 'Passed';
            else if (!slot.fits) note = 'Ends after 6 PM';
            else if (slot.free === 0) note = 'Full';
            label.append(input,
                Object.assign(document.createElement('span'), { className: 'fw-semibold', textContent: slot.label }),
                Object.assign(document.createElement('span'), { className: 'text-muted small', textContent: note }));
            return label;
        }));
        if (!slots.querySelector('input:not(:disabled)')) slotMessage('No free slot on this day fits this job. Try another date.');
        recap();
    } catch {
        slotMessage('Could not load the slots. Check your connection and pick the date again.');
    }
}

slots.addEventListener('change', event => { slots.dataset.selected = event.target.value; });

// ---- Summary recap: the chosen day and time, and a button that does not say "pay" when paying at the counter ----
function recap() {
    const when = document.getElementById('sum-when');
    const slot = slots.querySelector('input:checked');
    if (when) when.textContent = parse(dateInput.value) && slot ? `${dateInput.value}, ${slot.nextElementSibling.textContent}` : 'Pick a day and time';
    if (!form.querySelector('input[name="PaymentMethod"]')) return; // the move-booking page keeps its own button
    const label = form.querySelector('button[type="submit"]')?.firstChild;
    const counter = form.querySelector('input[name="PaymentMethod"]:checked')?.value === 'Counter';
    if (label?.nodeType === Node.TEXT_NODE) label.textContent = counter ? 'Confirm booking ' : 'Confirm and pay ';
}
form.addEventListener('change', recap);
recap();

// A different package can change which slots end by closing time.
form.addEventListener('change', event => { if (event.target.name === 'ServicePackageId' && parse(dateInput.value)) loadSlots(); });
dateInput.addEventListener('change', loadSlots);
dateInput.addEventListener('input', () => { if (parse(dateInput.value)) loadSlots(); });
if (dateInput.value) loadSlots();

// ---- Service form: price summary and which point amounts fit the chosen package ----
const summary = document.getElementById('summary');
if (summary) {
    const points = document.getElementById('PointsToRedeem');
    const money = n => 'RM ' + n.toLocaleString('en-MY', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
    const perBlock = +summary.dataset.pointsValue / +summary.dataset.pointsBlock;

    function update() {
        const chosen = form.querySelector('input[name="ServicePackageId"]:checked');
        const price = chosen ? +chosen.dataset.price : 0;
        for (const option of points.options) option.disabled = +option.value * perBlock > price && +option.value > 0;
        if (points.selectedOptions[0]?.disabled) points.value = '0';
        const discount = +points.value * perBlock;
        document.getElementById('sum-name').textContent = chosen ? chosen.dataset.name : 'No package chosen';
        document.getElementById('sum-price').textContent = money(price);
        document.getElementById('sum-discount').textContent = '-' + money(discount);
        document.getElementById('sum-total').textContent = money(price - discount);
    }
    form.addEventListener('change', update);
    update();
}

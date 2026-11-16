// Step 1 of booking: loads components over AJAX, greys out sold-out ones and keeps the summary in sync.
const device = document.getElementById('DeviceModelId');
const grid = document.getElementById('parts');
const notice = document.getElementById('diagnostic-notice');
const diagnostic = document.getElementById('service-diagnostic');
const date = document.getElementById('Date');
const hour = document.getElementById('Hour');
const preselected = new Set(JSON.parse(grid.dataset.selected)); // restores ticks after a validation error
const money = amount => 'RM ' + amount.toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 });

function message(text) {
    const p = document.createElement('p');
    p.className = 'text-body-secondary mb-0';
    p.textContent = text;
    grid.replaceChildren(p);
}

async function loadParts() {
    if (!device.value) {
        message('Select a device model to see its components.');
        return updateSummary();
    }
    try {
        const response = await fetch(`${grid.dataset.url}?deviceModelId=${device.value}`);
        if (!response.ok) throw new Error(response.status);
        const cards = (await response.json()).map(part => {
            const card = document.getElementById('part-template').content.firstElementChild.cloneNode(true);
            const box = card.querySelector('input');
            const soldOut = part.stock <= 0;
            box.value = part.id;
            box.dataset.name = part.name;
            box.dataset.price = part.price;
            box.disabled = soldOut; // out of stock: greyed out and cannot be selected
            box.checked = !soldOut && preselected.has(part.id);
            card.classList.toggle('is-out', soldOut);
            card.querySelector('.part-name').textContent = part.name;
            card.querySelector('.part-price').textContent = money(part.price);
            card.querySelector('.part-stock').textContent = soldOut ? 'Out of stock'
                : part.stock <= +grid.dataset.lowStock ? `Only ${part.stock} left` : 'In stock';
            return card;
        });
        grid.replaceChildren(...cards);
    } catch {
        message('Could not load components. Check your connection and choose the device again.');
    }
    updateSummary();
}

function updateSummary() {
    grid.hidden = diagnostic.checked;
    notice.hidden = !diagnostic.checked;

    const lines = diagnostic.checked
        ? [['In-store diagnostic', 'Charged in store']]
        : [...grid.querySelectorAll('input:checked')].map(box => [`${box.dataset.name} replacement`, money(+box.dataset.price)]);
    const total = diagnostic.checked ? 0
        : [...grid.querySelectorAll('input:checked')].reduce((sum, box) => sum + +box.dataset.price, 0);

    const items = document.getElementById('summary-items');
    items.replaceChildren(...lines.map(([label, value]) => {
        const li = document.createElement('li');
        li.append(Object.assign(document.createElement('span'), { textContent: label }),
                  Object.assign(document.createElement('span'), { textContent: value }));
        return li;
    }));
    if (!lines.length) items.append(Object.assign(document.createElement('li'), { className: 'text-body-secondary', textContent: 'No components selected yet.' }));
    document.getElementById('summary-total').textContent = money(total);
}

// Today's slots that have already started cannot be picked.
function updateHours() {
    const now = new Date();
    const today = new Date(now.getTime() - now.getTimezoneOffset() * 60000).toISOString().slice(0, 10);
    for (const option of hour.options) {
        option.disabled = date.value === today && option.value !== '' && +option.value <= now.getHours();
    }
    if (hour.selectedOptions[0]?.disabled) hour.value = '';
}

device.addEventListener('change', () => { preselected.clear(); loadParts(); });
grid.addEventListener('change', updateSummary);
document.querySelectorAll('input[name="IsDiagnosticOnly"]').forEach(radio => radio.addEventListener('change', updateSummary));
date.addEventListener('change', updateHours);

loadParts();
updateHours();

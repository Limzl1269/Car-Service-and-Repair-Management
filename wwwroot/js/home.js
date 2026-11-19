// Mounts the Effect Atlas pieces used on the public pages. Each one is skipped when its host is not on the page.

// Bouncing Text Entrance: headings marked data-story="phrase" settle in once when scrolled into view,
// and the phrase gets a hand-drawn underline. Toned down from the defaults so it reads as an entrance, not a show.
for (const heading of document.querySelectorAll('[data-story]')) {
    if (typeof mountScrollStory !== 'function') break;
    mountScrollStory(heading, {
        driver: 'enter',
        locale: 'en',
        emphasis: heading.dataset.story,
        params: { height: 0.7, rotation: 8, motion: 'auto', displacement: 120, duration: 1.2 },
    });
}

// Rotating Tab Accordion: the service package directory. Items come from the server as JSON.
const services = document.getElementById('services-host');
if (services && typeof mountRotatingTabAccordion === 'function') {
    mountRotatingTabAccordion(services, { items: JSON.parse(services.dataset.items) });
}

// Local Clock Pill: Kuala Lumpur time and whether the workshop is open (set inside effect.js).
const clock = document.getElementById('clock-host');
if (clock && typeof mountLocalClockPill === 'function') mountLocalClockPill(clock);

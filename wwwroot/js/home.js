// Public pages: the hero headline's entrance, the workshop clock, and the two scroll moments
// (the three-step chapters and the statement). Each part is skipped when its markup is not on the page.
const calm = matchMedia('(prefers-reduced-motion: reduce)').matches;

// Bouncing Text Entrance (Effect Atlas): a heading marked data-story="phrase" settles in once, and
// the phrase gets a hand-drawn underline. Toned down from the defaults so it reads as an entrance.
if (typeof mountScrollStory === 'function') {
    for (const heading of document.querySelectorAll('[data-story]')) {
        mountScrollStory(heading, {
            driver: 'enter',
            locale: 'en',
            emphasis: heading.dataset.story,
            params: { height: 0.7, rotation: 8, motion: 'auto', displacement: 120, duration: 1.2 },
        });
    }
}

// Local Clock Pill (Effect Atlas): Kota Kinabalu time and whether the workshop is open (set inside effect.js).
const clock = document.getElementById('clock-host');
if (clock && typeof mountLocalClockPill === 'function') {
    mountLocalClockPill(clock);
    // Its back face reads "Contact us", so a click goes to the visit section with the phone and email.
    // Caught on the way down so the effect does not also pin the contact face.
    clock.addEventListener('click', event => {
        if (!event.target.closest('.clock-pill')) return;
        event.stopPropagation();
        document.getElementById('visit')?.scrollIntoView({ behavior: calm ? 'auto' : 'smooth' });
    }, true);
}

// How it works: the step crossing the middle of the screen becomes active and the frame shows its picture.
const chapters = document.querySelector('[data-chapters]');
if (chapters) {
    const steps = [...chapters.querySelectorAll('.chapter-steps li')];
    const frames = [...chapters.querySelectorAll('.chapter-frame > div')];
    const show = index => {
        steps.forEach((step, i) => step.classList.toggle('is-active', i === index));
        frames.forEach((frame, i) => frame.classList.toggle('is-active', i === index));
    };
    const watcher = new IntersectionObserver(entries => entries.forEach(entry => {
        if (entry.isIntersecting) show(steps.indexOf(entry.target));
    }), { rootMargin: '-45% 0px -45% 0px' });
    steps.forEach(step => watcher.observe(step));
}

// Statement: words rest at half ink and turn to ink, in order, as the line crosses the middle of the screen.
const statement = document.querySelector('.statement[data-words]');
if (statement) {
    const words = statement.textContent.trim().split(/\s+/);
    // The key phrase's words, by position, so a stray "a" elsewhere in the line is not coloured.
    const phrase = statement.dataset.words.split(' ');
    const start = words.findIndex((_, i) => phrase.every((p, j) => words[i + j]?.replace(/[.,]/g, '') === p));
    statement.setAttribute('aria-label', statement.textContent.trim());
    statement.replaceChildren(...words.flatMap((word, i) => {
        const span = Object.assign(document.createElement('span'), { className: 'w', textContent: word });
        span.setAttribute('aria-hidden', 'true');
        if (start >= 0 && i >= start && i < start + phrase.length) span.classList.add('key');
        return i < words.length - 1 ? [span, ' '] : [span];
    }));
    const spans = [...statement.querySelectorAll('.w')];
    if (calm) spans.forEach(span => span.classList.add('lit'));
    else {
        let frame = 0;
        const paint = () => {
            frame = 0;
            const box = statement.getBoundingClientRect();
            // 0 when the statement's top reaches 80% of the screen, 1 when its bottom passes 45%.
            const progress = Math.min(1, Math.max(0, (innerHeight * 0.8 - box.top) / (box.height + innerHeight * 0.35)));
            spans.forEach((span, i) => span.classList.toggle('lit', i < Math.round(progress * spans.length)));
        };
        const onScroll = () => { if (!frame) frame = requestAnimationFrame(paint); };
        // Only listen while the statement is near the screen.
        new IntersectionObserver(([entry]) => {
            if (entry.isIntersecting) { addEventListener('scroll', onScroll, { passive: true }); paint(); }
            else removeEventListener('scroll', onScroll);
        }, { rootMargin: '20% 0px' }).observe(statement);
    }
}

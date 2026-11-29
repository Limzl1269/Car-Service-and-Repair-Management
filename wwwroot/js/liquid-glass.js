/*
 * Liquid glass helpers: edge refraction for glass marked data-lg-refract, and the navbar that turns
 * denser once the page scrolls under it. Styles are in wwwroot/css/liquid-glass.css.
 *
 * The refraction follows Glisse (https://github.com/0kzh/glisse, src/internal/refraction.ts and
 * lens.ts): glass bends what is behind it as light does through a rounded bezel, straight in from its
 * rim, most at the very edge, through a band three tenths of its shorter side wide (36px at most),
 * reaching as far in again as the band is wide. Each direction of pull is a grey map displaced in a
 * pass of its own, because Chrome converts a coloured map's colours on wide-gamut screens.
 * Only Chromium applies an SVG filter as a backdrop-filter, so other browsers keep the plain frost.
 *
 * MIT License. Copyright (c) 2026 Kelvin Zhang.
 * Permission is hereby granted, free of charge, to any person obtaining a copy of this software and
 * associated documentation files (the "Software"), to deal in the Software without restriction,
 * including without limitation the rights to use, copy, modify, merge, publish, distribute,
 * sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is
 * furnished to do so, subject to the following conditions: The above copyright notice and this
 * permission notice shall be included in all copies or substantial portions of the Software.
 * THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT
 * NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND
 * NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES
 * OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN
 * CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
 */
(() => {
    // ---- Navbar: denser glass once content scrolls under it (a 1px sentinel, no scroll handler) ----
    const nav = document.querySelector('.site-nav');
    if (nav) {
        const sentinel = Object.assign(document.createElement('div'), { ariaHidden: 'true' });
        sentinel.style.cssText = 'position:absolute;top:0;left:0;width:1px;height:8px;pointer-events:none';
        document.body.prepend(sentinel);
        new IntersectionObserver(([entry]) => nav.classList.toggle('is-scrolled', !entry.isIntersecting)).observe(sentinel);
    }

    // ---- Refraction ----
    const refracts = /Chrom(?:e|ium)\//.test(navigator.userAgent)
        && !matchMedia('(prefers-reduced-transparency: reduce)').matches;
    const targets = document.querySelectorAll('[data-lg-refract]');
    if (!refracts || !targets.length) return;

    const NS = 'http://www.w3.org/2000/svg';
    const defs = document.createElementNS(NS, 'svg');
    defs.setAttribute('aria-hidden', 'true');
    defs.style.cssText = 'position:absolute;width:0;height:0;overflow:hidden';
    document.body.append(defs);
    const filters = new Map(); // "width x height x radius" -> filter id, shared by glass of the same shape

    // How far a point at depth t (0 inner edge of the band, 1 the rim) reaches inward: a circular
    // bezel, gentle inside and steep at the rim.
    const bezel = t => 1 - Math.sqrt(1 - t * t);

    // Two grey maps, one per direction. Grey 0.5 is no pull; alpha 0.5 is "no pull" for the other axis.
    function maps(width, height, radius) {
        const band = Math.min(0.3 * Math.min(width, height), 36);
        const scale = 2 * band + 2;
        const canvas = document.createElement('canvas');
        canvas.width = width;
        canvas.height = height;
        const context = canvas.getContext('2d');
        const pullX = context.createImageData(width, height);
        const pullY = context.createImageData(width, height);
        const hw = width / 2, hh = height / 2;

        for (let y = 0; y < height; y++) {
            for (let x = 0; x < width; x++) {
                // Signed distance to the rounded rectangle and its outward normal.
                const px = x + 0.5 - hw, py = y + 0.5 - hh;
                const qx = Math.abs(px) - (hw - radius), qy = Math.abs(py) - (hh - radius);
                let nx, ny, depth;
                if (qx > 0 && qy > 0) {
                    const length = Math.hypot(qx, qy) || 1;
                    nx = Math.sign(px) * qx / length;
                    ny = Math.sign(py) * qy / length;
                    depth = radius - length;
                } else if (qx > qy) {
                    nx = Math.sign(px); ny = 0; depth = radius - qx;
                } else {
                    nx = 0; ny = Math.sign(py); depth = radius - qy;
                }
                const t = depth < band ? 1 - Math.max(depth, 0) / band : 0;
                const reach = band * bezel(t);
                const i = (y * width + x) * 4;
                // The sample point moves inward (against the outward normal) by `reach` pixels.
                const gx = Math.round(255 * (0.5 - nx * reach / scale));
                const gy = Math.round(255 * (0.5 - ny * reach / scale));
                pullX.data.set([gx, gx, gx, 128], i);
                pullY.data.set([gy, gy, gy, 128], i);
            }
        }
        const url = image => { context.putImageData(image, 0, 0); return canvas.toDataURL('image/png'); };
        return { x: url(pullX), y: url(pullY), scale };
    }

    function filterFor(width, height, radius) {
        const key = `${width}x${height}x${radius}`;
        if (filters.has(key)) return filters.get(key);

        const id = `lg-refract-${filters.size}`;
        const { x, y, scale } = maps(width, height, radius);
        const box = { x: 0, y: 0, width, height };
        const element = (name, attributes) => {
            const node = document.createElementNS(NS, name);
            for (const [k, v] of Object.entries(attributes)) node.setAttribute(k, v);
            return node;
        };
        const filter = element('filter', {
            id, ...box, filterUnits: 'userSpaceOnUse', primitiveUnits: 'userSpaceOnUse', 'color-interpolation-filters': 'sRGB',
        });
        filter.append(
            element('feImage', { href: x, ...box, preserveAspectRatio: 'none', result: 'pullX' }),
            element('feImage', { href: y, ...box, preserveAspectRatio: 'none', result: 'pullY' }),
            element('feDisplacementMap', { in: 'SourceGraphic', in2: 'pullX', scale, xChannelSelector: 'R', yChannelSelector: 'A', result: 'across' }),
            element('feDisplacementMap', { in: 'across', in2: 'pullY', scale, xChannelSelector: 'A', yChannelSelector: 'R' }));
        defs.append(filter);
        filters.set(key, id);
        return id;
    }

    function fit(glass) {
        const width = Math.round(glass.offsetWidth), height = Math.round(glass.offsetHeight);
        if (!width || !height) return;
        const radius = Math.min(parseFloat(getComputedStyle(glass).borderTopLeftRadius) || 0, width / 2, height / 2);
        glass.style.setProperty('--lg-filter', `url(#${filterFor(width, height, Math.round(radius))}) saturate(var(--lg-saturate))`);
    }

    // Refit once a size has settled, so dragging the window does not build a filter for every width.
    const timers = new WeakMap();
    const resized = new ResizeObserver(entries => entries.forEach(({ target }) => {
        clearTimeout(timers.get(target));
        timers.set(target, setTimeout(() => fit(target), timers.has(target) ? 150 : 0));
    }));
    targets.forEach(glass => resized.observe(glass));

    // Toasts and dialogs that appear later get the same treatment, and are let go when removed.
    const glassIn = (nodes, each) => nodes.forEach(node => { if (node.nodeType === 1 && node.matches('[data-lg-refract]')) each(node); });
    new MutationObserver(records => records.forEach(record => {
        glassIn(record.addedNodes, node => resized.observe(node));
        glassIn(record.removedNodes, node => resized.unobserve(node));
    })).observe(document.body, { childList: true, subtree: true });
})();

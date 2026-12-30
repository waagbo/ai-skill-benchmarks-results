// Keeps the keyboard's place while the Board is redrawn with what others changed. Moving an element on the page takes
// the focus from it. Blazor gives it back, but in a way that selects all the text of a field, so that the next key
// would replace it, and that scrolls to the element. This puts the caret and the scrolling back. An element that is
// drawn anew instead (a Card in another List, the "⋯" button of a List that has moved) is found again by its id, and
// the button inside a dropdown, whose id is new each time, by the dropdown's data-testid.
(() => {
    let kept = null;

    // "autofocus" is for the field's first appearance. Left on it, the field would take the focus again, and have all
    // its text selected, whenever it is moved while nothing has the focus: as when what did have it was moved too.
    document.addEventListener('focusin', event => event.target.removeAttribute('autofocus'), true);

    window.keptFocus = {
        remember() {
            const element = document.activeElement;
            if (element === document.body) {
                kept = null;
                return;
            }

            // A Fluent field has the input itself inside it.
            const field = element.shadowRoot?.activeElement ?? element;
            const { selectionStart: start, selectionEnd: end, selectionDirection: direction } = field;
            const scrolled = [];
            for (let node = element.parentElement; node; node = node.parentElement) {
                if (node.scrollLeft || node.scrollTop) scrolled.push([node, node.scrollLeft, node.scrollTop]);
            }

            const dropdown = element.closest('fluent-dropdown[data-testid]')?.dataset.testid;
            kept = { element, field, start, end, direction, scrolled, dropdown, refocused: false };
            const lost = kept;
            element.addEventListener('focusin', () => lost.refocused = true, { once: true });
        },
        restore() {
            const lost = kept;
            kept = null;
            if (!lost) return;

            const { element, field, start, end, direction, scrolled, dropdown } = lost;
            if (document.activeElement === document.body) {
                const found = element.isConnected ? element : element.id && document.getElementById(element.id);
                found?.focus({ preventScroll: true });
                // A new dropdown has yet to make its button.
                if (!found && dropdown) {
                    requestAnimationFrame(() => document
                        .querySelector(`fluent-dropdown[data-testid="${dropdown}"] [slot=control]`)
                        ?.focus({ preventScroll: true }));
                }
            }

            if (!lost.refocused || document.activeElement !== element) return;
            if (typeof start === 'number') field.setSelectionRange(start, end, direction);
            for (const [node, left, top] of scrolled) node.scrollTo({ left, top, behavior: 'instant' });
        },
    };
})();

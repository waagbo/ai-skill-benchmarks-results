// Keeps the keyboard's place while the Board is redrawn with what has been read. The Board page calls keep() before it
// draws, and restore() after. Blazor itself gives the focus back to an element that the drawing moves, but a field
// inside a component then has all its text selected, to be typed over; and it cannot follow what is made anew.
window.taskBoardFocus = (() => {
    let kept = null;

    // What has the keyboard, looking inside components that keep their field to themselves.
    const focused = () => {
        let element = document.activeElement;
        while (element?.shadowRoot?.activeElement) element = element.shadowRoot.activeElement;
        return element === document.body ? null : element;
    };

    // The element now standing for the same Card, or with the same id.
    const successor = element => {
        const { cardId } = element.dataset;
        if (cardId) return document.querySelector(`[data-card-id="${cardId}"]`);
        return element.id ? document.getElementById(element.id) : null;
    };

    return {
        keep() {
            // A Fluent field with autofocus takes the focus again whenever it is moved, from whatever has it by then.
            for (const field of document.querySelectorAll('.board [autofocus]')) field.removeAttribute('autofocus');
            const element = focused();
            kept = element && { element, start: element.selectionStart, end: element.selectionEnd };
        },
        restore() {
            const was = kept;
            kept = null;
            if (!was) return;

            const now = focused();
            if (now && now !== was.element) return;
            // Without scrolling to it: the page stays where the User has it.
            if (!was.element.isConnected) {
                successor(was.element)?.focus({ preventScroll: true });
                return;
            }
            was.element.focus({ preventScroll: true });
            if (typeof was.start === 'number') was.element.setSelectionRange(was.start, was.end);
        },
    };
})();

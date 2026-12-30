// The few things that need the browser's own objects. PageEvents.cs is the only caller.

export function listen(page) {
    const report = method => page.invokeMethodAsync(method).catch(() => { });
    const options = { capture: true, passive: true };
    const typed = event => { if (event.isTrusted) report('Typed'); };
    document.addEventListener('keydown', typed, options);
    document.addEventListener('input', typed, options);
    document.addEventListener('pointerdown', event => { if (event.isTrusted) report('Pressed'); }, options);
    // An update can take the dragged element off the page. Its dragend then reaches the element and nothing else.
    document.addEventListener('dragstart', event => {
        event.target.addEventListener('dragend', () => report('DragEnded'), { once: true });
    }, options);
    document.addEventListener('visibilitychange', () => { if (!document.hidden) report('ToFront'); });
}

let held = null;

// The element that really has the focus: for a Fluent field, the input inside it.
function focusedElement() {
    let element = document.activeElement;
    while (element?.shadowRoot?.activeElement) element = element.shadowRoot.activeElement;
    return element === document.body ? null : element;
}

export function hold() {
    const host = document.activeElement;
    const focused = focusedElement();
    held = {
        host: focused ? host : null,
        focused,
        // Focusing a moved field again would select all of it, and the next key would replace the text.
        caret: typeof focused?.selectionStart === 'number'
            ? [focused.selectionStart, focused.selectionEnd, focused.selectionDirection] : null,
        text: focused?.value,
        // Survives an element that is drawn anew, such as a card that someone moved to another list.
        key: host?.closest('[data-focus-key]')?.dataset.focusKey,
        open: [...document.querySelectorAll(':popover-open')],
    };
}

// An update can put another text into the focused field. Text that was all selected stays all selected, and a cursor
// at the end stays at the end: the old numbers would leave a part of the new text behind what is typed next.
function caretIn(now, before, [start, end, direction]) {
    const moved = place => place === before.length ? now.length : place;
    return now === before ? [start, end, direction] : [moved(start), moved(end), direction];
}

// Moving an element takes the focus from it and closes its menu. Blazor gives the focus back to an element that it
// moved, but that selects all the text of a field, and the next key would replace it.
export function release() {
    if (!held) return;
    const { host, focused, caret, text, key, open } = held;
    held = null;
    for (const popover of open) {
        if (popover.isConnected && !popover.matches(':popover-open')) popover.showPopover();
    }
    if (!focused) return;
    const now = focusedElement();
    if (host.isConnected) {
        if (now && now !== focused) return;
        if (!now) focused.focus({ preventScroll: true });
        if (caret) focused.setSelectionRange(...caretIn(focused.value, text, caret));
    } else if (!now && key) {
        document.querySelector(`[data-focus-key="${key}"]`)?.focus({ preventScroll: true });
    }
}

// Fluent UI's fields take a new value from their attribute only until the user has typed or clicked in them.
// The fields of what is only typed, never stored on the card, are left alone unless the selector names their form.
export function syncFields(selector) {
    const typedOnly = '.comments, .new-item, .new-label, .rename-label';
    for (const root of document.querySelectorAll(selector)) {
        for (const field of root.querySelectorAll('fluent-text-input, fluent-textarea, fluent-checkbox, fluent-dropdown')) {
            const typing = field.closest(typedOnly);
            if (typing && typing !== root) continue;
            if (field.localName === 'fluent-checkbox') {
                const checked = field.hasAttribute('checked');
                if (field.checked !== checked) field.checked = checked;
            } else if (field.localName === 'fluent-dropdown') {
                const chosen = field.querySelector('fluent-option[selected]')?.value;
                if (chosen !== undefined && field.value !== chosen) field.value = chosen;
            } else {
                const value = field.getAttribute('value') ?? '';
                if (field.value !== value) field.value = value;
            }
        }
    }
}

// A Fluent dropdown cannot take the focus itself: the control inside it does. One that was just off becomes usable
// only after Fluent UI has caught up, so this waits for that, for a few frames at most.
export function focusControl(selector, frames = 20) {
    const control = document.querySelector(selector)?.querySelector('button');
    control?.focus();
    if (control && document.activeElement !== control && frames > 0) {
        requestAnimationFrame(() => focusControl(selector, frames - 1));
    }
}

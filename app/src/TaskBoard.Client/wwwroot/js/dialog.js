export function nameDialog(element, name) {
    // The element is null if the dialog has closed in the meantime.
    element?.closest('fluent-dialog')?.setAttribute('aria-label', name);
}

// A Fluent dialog that does not close on Escape also keeps the key from everything in it. This listener runs
// before the dialog's, so that the component in the dialog can decide what Escape does.
export function handleEscape(element, component) {
    const dialog = element.closest('fluent-dialog');
    const listener = event => {
        // The focus is on the page itself when the element that had it is gone or disabled.
        if (event.key !== 'Escape' || !(event.composedPath().includes(dialog) || event.target === document.body)) {
            return;
        }

        event.preventDefault();
        event.stopImmediatePropagation();

        const openList = dialog.querySelector('fluent-listbox:popover-open');
        if (openList) {
            openList.hidePopover();
        } else {
            component.invokeMethodAsync('EscapeAsync');
        }
    };

    window.addEventListener('keydown', listener, true);
    return { dispose: () => window.removeEventListener('keydown', listener, true) };
}

// A date that is typed in part has no value yet. The Fluent input would write that empty value back, which
// erases the parts that are typed, so it does not get the events until the date is whole.
export function keepPartialDates(element) {
    const listener = event => {
        const input = event.composedPath()[0];
        if (input.type === 'date' && input.validity.badInput) {
            event.stopPropagation();
        }
    };

    element.addEventListener('input', listener, true);
    element.addEventListener('change', listener, true);
}

export function hasPartialDate(element) {
    return [...element.querySelectorAll('fluent-text-input[type=date]')]
        .some(host => host.shadowRoot?.querySelector('input')?.validity.badInput);
}

export function focusById(id) {
    document.getElementById(id)?.focus();
}

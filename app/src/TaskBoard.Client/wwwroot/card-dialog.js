// What the card dialog cannot do from .NET: decide about Escape before the browser closes the dialog, and
// put the focus on an element. index.html loads it with the app, so opening a card waits for no script.

// The control inside a Fluent input is enabled again only a frame after the input is, and takes no focus until
// then. So a focus that did not arrive is tried once more.
const focusSoon = element => {
    element?.focus();
    if (element && document.activeElement !== element) {
        requestAnimationFrame(() => element.focus());
    }
};

// A date field has no value while a part of its date is typed. The library's text input writes its value back into
// the field at every change, and so does Blazor, and Chrome takes writing "" as clearing all parts. So writing
// what the field already says does nothing to it.
const nativeValue = Object.getOwnPropertyDescriptor(HTMLInputElement.prototype, 'value');
const keepTypedParts = input => Object.defineProperty(input, 'value', {
    configurable: true,
    get() {
        return nativeValue.get.call(this);
    },
    set(value) {
        if (String(value ?? '') !== nativeValue.get.call(this)) {
            nativeValue.set.call(this, value);
        }
    },
});

// The date field that an event comes from, inside the library's text input, or null.
const dateField = event => {
    const from = event.composedPath()[0];
    return from instanceof HTMLInputElement && from.type === 'date' ? from : null;
};

window.cardDialog = {
    watch(content, dialog) {
        const host = content.closest('fluent-dialog');
        const native = host.shadowRoot.querySelector('dialog');

        const hold = event => {
            event.preventDefault();
            event.stopImmediatePropagation();
        };
        const ask = () => dialog.invokeMethodAsync('CloseRequestedAsync');
        // An Escape that closed a list of options stops here, so that no part around the list closes with it.
        const keepFromParts = event => {
            if (event.closedList) {
                event.stopPropagation();
            }
        };
        // Before anything can be typed into the date field.
        const onFocus = event => {
            const input = dateField(event);
            if (input && !Object.hasOwn(input, 'value')) {
                keepTypedParts(input);
                // No year of more than four digits: a DateOnly could not hold it.
                input.max = '9999-12-31';
            }
        };
        // The library's field tells the form whether it is complete only when its value changes, and the value
        // stays "" from the first part that goes to the last. Without this a save could be held back for a
        // field that was emptied, or not held back for one that is half typed.
        const onTyped = event => dateField(event)?.getRootNode().host.setValidity();
        const stop = () => {
            content.removeEventListener('focusin', onFocus);
            content.removeEventListener('keyup', onTyped);
            content.removeEventListener('focusout', onTyped);
            host.removeEventListener('keydown', keepFromParts);
            window.removeEventListener('keydown', onKey, true);
            native.removeEventListener('cancel', onCancel, true);
        };
        // On the window, so that Escape is caught wherever the focus is.
        const onKey = event => {
            // A dialog that was closed while it was still setting up leaves no listener behind.
            if (!content.isConnected) {
                stop();
                return;
            }

            // Text that is being composed takes Enter and Escape itself.
            if (event.isComposing) {
                return;
            }

            // Enter on a dropdown opens it, or chooses in it. The key would also click the dropdown's button,
            // which closes the list again at once. The dropdown still gets the key.
            if (event.key === 'Enter' && event.target.matches?.('fluent-dropdown > [slot="control"]')) {
                event.preventDefault();
                return;
            }

            // Enter in a field of a part presses that part's button, named in data-enter. Left alone, the
            // Fluent field would submit the dialog's form, which saves the card.
            const part = event.target.closest?.('[data-enter]');
            if (event.key === 'Enter' && part && event.composedPath()[0] instanceof HTMLInputElement) {
                hold(event);
                if (!event.repeat) {
                    document.getElementById(part.dataset.enter)?.click();
                }

                return;
            }

            if (event.key !== 'Escape') {
                return;
            }

            // An open list of options closes itself, and so does a part marked data-own-escape. Without this
            // the browser would close the dialog as well.
            event.closedList = !!host.querySelector(':popover-open');
            if (event.closedList || event.target.closest?.('[data-own-escape]')) {
                event.preventDefault();
                return;
            }

            hold(event);
            if (!event.repeat) {
                ask();
            }
        };
        // A close that comes without a key, such as the back gesture of a phone.
        const onCancel = event => {
            hold(event);
            ask();
        };

        content.addEventListener('focusin', onFocus);
        content.addEventListener('keyup', onTyped);
        content.addEventListener('focusout', onTyped);
        host.addEventListener('keydown', keepFromParts);
        window.addEventListener('keydown', onKey, true);
        native.addEventListener('cancel', onCancel, true);

        return { stop };
    },

    // Where the focus is now, to put it back there later.
    rememberFocus() {
        const focused = document.activeElement;
        return { restore: () => focusSoon(focused) };
    },

    focusFirst(...ids) {
        focusSoon(ids.map(id => document.getElementById(id)).find(element => element));
    },
};

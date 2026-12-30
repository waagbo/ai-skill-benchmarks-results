// Escape closes an open dropdown list and nothing else. Without this, the browser also
// closes the dialog around the list, and the changes made in the dialog are lost.
document.addEventListener('keydown', event => {
    if (event.key !== 'Escape') {
        return;
    }

    const dropdown = event.composedPath().find(element => element.tagName === 'FLUENT-DROPDOWN');
    const list = dropdown?.querySelector('fluent-listbox:popover-open');
    if (list) {
        event.preventDefault();
        list.hidePopover();
    }
}, true);

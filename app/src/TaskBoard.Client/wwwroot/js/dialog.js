// Fluent UI dialogs need two things added: an accessible name, and an Escape key that only closes
// the innermost thing.

export function setUp(element, label) {
    const host = element.closest('fluent-dialog');
    const dialog = host?.shadowRoot?.querySelector('dialog');
    if (!dialog) {
        return;
    }

    dialog.setAttribute('role', 'dialog');
    dialog.setAttribute('aria-label', label);

    // Inside a small form, a picker or an open dropdown, Escape closes that and not the whole
    // dialog with everything typed into it.
    const inner = '.inline-form, .picker, fluent-dropdown:has([aria-expanded="true"])';
    host.addEventListener('keydown', event => {
        if (event.key === 'Escape' && event.composedPath().some(node => node.matches?.(inner))) {
            event.preventDefault();
        }
    }, true);
}

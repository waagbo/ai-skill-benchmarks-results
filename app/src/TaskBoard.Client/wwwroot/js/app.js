window.taskBoard = {
    focus: id => document.getElementById(id)?.focus()
};

// Fluent UI swallows Escape when a dialog must not close by itself, so Blazor never sees the key.
// This listener runs first and presses the dialog's own close button, which can ask before closing.
window.addEventListener('keydown', event => {
    if (event.key !== 'Escape' || !(event.target instanceof Element)) return;
    // An open dropdown closes itself first.
    if (event.target.closest('[aria-expanded="true"]')) return;
    event.target.closest('fluent-dialog')?.querySelector('[data-close]')?.click();
}, true);

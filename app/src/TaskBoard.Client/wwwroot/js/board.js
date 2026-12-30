// Shift+arrow moves a focused card. Stop the browser from also scrolling or selecting.
document.addEventListener('keydown', e => {
    if (e.shiftKey && e.key.startsWith('Arrow') && e.target.closest?.('.card-slot')) e.preventDefault();
});
// Escape in a dialog cancels the open one-field form, or asks the dialog to close. An open list keeps its Escape.
document.addEventListener('keydown', e => {
    if (e.key !== 'Escape' || e.target.closest?.('fluent-dropdown')) return;
    // The focus can be on the page itself, after the button that had it went away.
    const dialog = e.target.closest?.('.dialog') ?? document.querySelector('.dialog');
    if (!dialog) return;
    e.preventDefault();
    (e.target.closest?.('.name-form')?.querySelector('.cancel') ?? dialog.querySelector('.escape')).click();
}, true);
window.taskBoard = {
    // After a move the card is drawn again, so the focus has to be put back.
    focus: id => requestAnimationFrame(() => document.getElementById(id)?.focus()),
};

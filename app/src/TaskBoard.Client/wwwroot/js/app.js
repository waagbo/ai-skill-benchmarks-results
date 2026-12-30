// The browser draws the card under the pointer from a picture it takes right after "dragstart".
// Tilt and outline the card for that instant, as in the reference design.
document.addEventListener('dragstart', event => {
  const card = event.target.querySelector?.('.card');
  if (card) {
    card.classList.add('lifted');
    setTimeout(() => card.classList.remove('lifted'));
  }
});

// Escape in something open inside a dialog closes that, not the dialog and its unsaved edits.
document.addEventListener('keydown', event => {
  const inside = selector => event.target.closest?.(selector);
  if (event.key === 'Escape'
      && (inside('.popover-body, .add-form, fluent-menu-list')
          || inside('fluent-dropdown')?.querySelector('fluent-listbox:popover-open'))) {
    event.preventDefault();
  }
}, true);

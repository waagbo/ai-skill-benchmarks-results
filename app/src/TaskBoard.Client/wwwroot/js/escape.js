// Escape closes an open list or small form inside a dialog, not the dialog with everything typed into it.
document.addEventListener('keydown', event => {
  if (event.key !== 'Escape') return;

  // The form closes itself; this only keeps the key from also closing the dialog.
  if (event.target.closest?.('fluent-dialog form[data-escape]')) event.preventDefault();

  const dropdown = event.target.closest?.('fluent-dialog fluent-dropdown');
  if (dropdown?.open) {
    event.preventDefault();
    event.stopPropagation();
    dropdown.listbox?.hidePopover();
  }
}, true);

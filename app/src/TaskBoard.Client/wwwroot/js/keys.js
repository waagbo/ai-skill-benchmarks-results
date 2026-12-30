// Two keyboard fixes that Blazor cannot make, because it cannot cancel a key conditionally.
//
// 1. Esc closes the innermost thing that is open (a list, a small form, a popover), not the dialog
//    around it, which would throw the user's edits away.
// 2. Enter opens a closed Fluent dropdown. Without this the dropdown opens on keydown and the
//    button's own click closes it again.
document.addEventListener('keydown', event => {
  if (event.key !== 'Escape' && event.key !== 'Enter') {
    return;
  }

  const target = event.target;
  const dropdown = target.closest?.('fluent-dropdown');
  const listOpen = dropdown?.querySelector('fluent-listbox:popover-open');
  const cancel = event.key === 'Escape'
    ? listOpen || target.closest?.('[data-escape-local]')
    : dropdown && !listOpen;

  if (cancel) {
    event.preventDefault();
  }
}, true);

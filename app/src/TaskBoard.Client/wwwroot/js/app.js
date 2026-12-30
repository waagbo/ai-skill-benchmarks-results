// The little that Blazor cannot do by itself.
window.taskBoard = {
  focusById: id => document.getElementById(id)?.focus(),
  // The dialog service offers no way to give its dialog an accessible name.
  nameDialog: (content, name) => content.closest('fluent-dialog')?.setAttribute('aria-label', name),
};

// Give the picture that follows the pointer the look of a lifted card. Setting data is what makes
// Firefox start a drag at all.
document.addEventListener('dragstart', event => {
  const card = event.target.querySelector?.('[data-testid="card"]');
  if (!card) return;
  event.dataTransfer.setData('text/plain', card.dataset.cardTitle);
  card.classList.add('carried');
  setTimeout(() => card.classList.remove('carried'));
}, true);

// On a card, Shift+arrows move it and Space opens it; neither should also scroll the page.
document.addEventListener('keydown', event => {
  if (event.target.matches?.('[data-testid="card"]') && (event.key === ' ' || (event.shiftKey && event.key.startsWith('Arrow'))))
    event.preventDefault();
});

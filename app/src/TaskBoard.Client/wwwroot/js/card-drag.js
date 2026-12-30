// What dragging a Card needs from the browser that Blazor's own drag events don't give. Load after Blazor.

// "@oncarddragover": a dragover that says which half of the Card the pointer is over.
Blazor.registerCustomEventType('carddragover', {
    browserEventName: 'dragover',
    createEventArgs: event => {
        const box = event.target.closest?.('[data-card-id]')?.getBoundingClientRect();
        return { lowerHalf: !!box && event.clientY > box.top + box.height / 2 };
    }
});

document.addEventListener('dragstart', event => {
    const card = event.target.closest?.('[data-card-id]');
    if (!card) return;
    // Firefox starts no drag without data.
    event.dataTransfer.setData('text/plain', '');
    // The outline that marks the landing place is as tall as the Card.
    document.documentElement.style.setProperty('--tb-dragged-height', `${card.offsetHeight}px`);
    // Tilted for the moment in which the browser takes its picture of what is dragged.
    const tile = card.querySelector('.card-tile');
    tile.classList.add('card-tile--held');
    setTimeout(() => tile.classList.remove('card-tile--held'));
}, true);

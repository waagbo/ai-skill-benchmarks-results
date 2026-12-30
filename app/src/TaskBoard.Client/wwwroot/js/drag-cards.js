// What Blazor cannot do from C# when a Card is dragged.
document.addEventListener('dragstart', event => {
    const card = event.target.querySelector?.(':scope > [data-drag-card] > [data-testid="card"]');
    if (!card) {
        return;
    }

    // Firefox starts a drag only if it carries data. A type of our own, so that nothing else accepts it.
    event.dataTransfer.setData('application/x-task-board-card', '');
    event.dataTransfer.effectAllowed = 'move';

    // The picture that follows the pointer is taken now: tilted, with a blue border.
    card.style.transform = 'rotate(3deg)';
    card.style.outline = '2px solid #0f6cbd';
    requestAnimationFrame(() => {
        card.style.transform = '';
        card.style.outline = '';
    });
});

// Draws the dragged Card: a copy of it follows the pointer, tilted and outlined (.card-lifted in app.css), in place of
// the browser's own see-through drag image, and the landing places are given its height (--lifted-card-height). The
// drag itself is the FluentDragContainer's.
(() => {
    const noImage = new Image();
    noImage.src = 'data:image/gif;base64,R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7';

    let lifted = null;
    let grab = { x: 0, y: 0 };

    const follow = event => {
        if (!lifted) return;
        lifted.style.left = `${event.clientX - grab.x}px`;
        lifted.style.top = `${event.clientY - grab.y}px`;
    };

    const putDown = () => {
        lifted?.remove();
        lifted = null;
    };

    document.addEventListener('dragstart', event => {
        putDown();
        const tile = event.target.closest?.('.card-slot')?.querySelector('.card-tile');
        if (!tile) return;

        const box = tile.getBoundingClientRect();
        grab = { x: event.clientX - box.left, y: event.clientY - box.top };
        lifted = tile.cloneNode(true);
        // So that the copy is not taken for a second Card.
        for (const node of [lifted, ...lifted.querySelectorAll('*')]) {
            for (const name of ['id', 'data-testid', 'data-card-id', 'data-card-title']) node.removeAttribute(name);
        }
        lifted.classList.add('card-lifted');
        lifted.setAttribute('aria-hidden', 'true');
        lifted.style.width = `${box.width}px`;
        follow(event);
        document.body.append(lifted);

        document.documentElement.style.setProperty('--lifted-card-height', `${box.height}px`);
        event.dataTransfer.setDragImage(noImage, 0, 0);
        // Firefox starts no drag that carries nothing.
        event.dataTransfer.setData('application/x-task-board-card', '');
    }, true);

    document.addEventListener('dragover', follow, true);
    document.addEventListener('drop', putDown, true);
    document.addEventListener('dragend', putDown, true);
    // In case the Card left the page during the drag, and the end of the drag with it.
    document.addEventListener('pointerdown', putDown, true);
})();

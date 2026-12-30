// Dragging cards with mouse, pen or touch, and moving them with Alt + arrow keys.
//
// This file only works out where the pointer is. The board itself is drawn by Blazor, which is told
// about the drag and renders the gap the card would drop into. The only element created here is the
// copy of the card that follows the pointer.

const DRAG_THRESHOLD = 5;      // pixels a mouse moves before a press becomes a drag
const LONG_PRESS_MS = 250;     // how long a finger rests before it picks up a card (else it scrolls)
const LONG_PRESS_SLOP = 8;     // movement allowed during that time
const TOLERANCE = 2;           // treats "exactly on the middle of a card" the same despite rounding
const LIST_GAP = 7;            // half the space between two lists
const SCROLL_EDGE = 60;        // distance from the edge at which the board starts scrolling
const SCROLL_STEP = 12;

export function init(canvas, board) {
    let press = null;
    let drag = null;
    const listeners = new AbortController();
    const options = { signal: listeners.signal };

    const cardOf = target => target instanceof Element ? target.closest('[data-card-id]') : null;

    // Positions relative to the board's content, so they stay valid while it scrolls.
    function toContent(clientX, clientY) {
        const view = canvas.getBoundingClientRect();
        return { x: clientX - view.left + canvas.scrollLeft, y: clientY - view.top + canvas.scrollTop };
    }

    // Where everything is when the drag starts. Measuring once keeps the drop position from jumping
    // back and forth as the gap moves the cards around.
    function measure(cardId) {
        let origin = null;
        const lists = Array.from(canvas.querySelectorAll('[data-list-id]'), list => {
            const rect = list.getBoundingClientRect();
            const topLeft = toContent(rect.left, rect.top);
            const cards = Array.from(list.querySelectorAll('[data-card-id]'));
            const originIndex = cards.findIndex(card => card.dataset.cardId === cardId);
            if (originIndex >= 0) {
                origin = { listId: list.dataset.listId, index: originIndex };
            }

            const others = cards
                .map((card, index) => {
                    const box = card.getBoundingClientRect();
                    return {
                        middle: toContent(0, box.top + box.height / 2).y,
                        belowOrigin: originIndex >= 0 && index > originIndex,
                    };
                })
                .filter((_, index) => index !== originIndex);

            return { id: list.dataset.listId, left: topLeft.x, right: topLeft.x + rect.width, top: topLeft.y, others };
        });
        return { lists, origin };
    }

    // The list and position under the pointer. Anywhere else means "leave the card where it was".
    function locate(clientX, clientY) {
        const view = canvas.getBoundingClientRect();
        const { x, y } = toContent(clientX, clientY);
        const list = drag.layout.lists.find(l => x >= l.left - LIST_GAP && x <= l.right + LIST_GAP);
        if (!list || y < list.top || clientY < view.top) {
            return drag.layout.origin;
        }

        // A card passes another one when the pointer reaches the other card's middle.
        const index = list.others.filter(other => other.belowOrigin
            ? y >= other.middle - TOLERANCE
            : y > other.middle + TOLERANCE).length;
        return { listId: list.id, index };
    }

    function start() {
        const card = press.card;
        const cardId = card.dataset.cardId;
        const rect = card.getBoundingClientRect();
        const layout = measure(cardId);

        const ghost = card.cloneNode(true);
        for (const element of [ghost, ...ghost.querySelectorAll('*')]) {
            for (const name of ['id', 'data-testid', 'data-card-id', 'data-card-title', 'tabindex']) {
                element.removeAttribute(name);
            }
        }
        ghost.classList.add('drag-ghost');
        ghost.setAttribute('aria-hidden', 'true');
        ghost.style.width = `${rect.width}px`;
        document.body.append(ghost);
        document.body.classList.add('dragging-card');

        drag = {
            ghost,
            layout,
            target: layout.origin,
            offsetX: press.x - rect.left,
            offsetY: press.y - rect.top,
            x: press.x,
            y: press.y,
            frame: requestAnimationFrame(autoScroll),
        };
        place();
        board.invokeMethodAsync('OnDragStart', cardId, layout.origin.listId, layout.origin.index, rect.height);
    }

    function place() {
        drag.ghost.style.transform =
            `translate(${drag.x - drag.offsetX}px, ${drag.y - drag.offsetY}px) rotate(3deg)`;
    }

    function retarget() {
        const target = locate(drag.x, drag.y);
        if (target.listId !== drag.target.listId || target.index !== drag.target.index) {
            drag.target = target;
            board.invokeMethodAsync('OnDragOver', target.listId, target.index);
        }
    }

    function moveTo(x, y) {
        drag.x = x;
        drag.y = y;
        place();
        retarget();
    }

    function autoScroll() {
        const view = canvas.getBoundingClientRect();
        const step = (position, start, end) =>
            position < start + SCROLL_EDGE ? -SCROLL_STEP : position > end - SCROLL_EDGE ? SCROLL_STEP : 0;
        const before = canvas.scrollLeft + canvas.scrollTop;
        canvas.scrollBy(step(drag.x, view.left, view.right), step(drag.y, view.top, view.bottom));
        if (canvas.scrollLeft + canvas.scrollTop !== before) {
            retarget();
        }
        drag.frame = requestAnimationFrame(autoScroll);
    }

    // Removes the copy and stops listening. Safe to call when nothing is being dragged.
    function finish() {
        if (drag) {
            cancelAnimationFrame(drag.frame);
            drag.ghost.remove();
            document.body.classList.remove('dragging-card');
            drag = null;
        }
        if (press) {
            clearTimeout(press.timer);
            press.listeners.abort();
            press = null;
        }
    }

    function cancel() {
        const wasDragging = drag !== null;
        finish();
        if (wasDragging) {
            board.invokeMethodAsync('OnDragCancel');
        }
    }

    // Releasing a dragged card must not also open it.
    function swallowNextClick() {
        const swallow = event => {
            event.stopPropagation();
            event.preventDefault();
        };
        window.addEventListener('click', swallow, { capture: true, once: true });
        setTimeout(() => window.removeEventListener('click', swallow, { capture: true }), 0);
    }

    canvas.addEventListener('pointerdown', event => {
        const card = cardOf(event.target);
        if (!card || event.button !== 0 || !event.isPrimary || press) {
            return;
        }

        press = {
            card,
            id: event.pointerId,
            x: event.clientX,
            y: event.clientY,
            touch: event.pointerType === 'touch',
            listeners: new AbortController(),
        };
        if (press.touch) {
            press.timer = setTimeout(start, LONG_PRESS_MS);
        }

        const during = { signal: press.listeners.signal };
        window.addEventListener('pointermove', move => {
            if (move.pointerId !== press.id) {
                return;
            }
            if (!drag) {
                const distance = Math.hypot(move.clientX - press.x, move.clientY - press.y);
                if (press.touch) {
                    if (distance > LONG_PRESS_SLOP) {
                        finish(); // the finger is scrolling
                    }
                    return;
                }
                if (distance < DRAG_THRESHOLD) {
                    return;
                }
                start();
            }
            moveTo(move.clientX, move.clientY);
        }, during);

        window.addEventListener('pointerup', up => {
            if (up.pointerId !== press.id) {
                return;
            }
            if (!drag) {
                finish(); // an ordinary click
                return;
            }
            moveTo(up.clientX, up.clientY);
            const { target } = drag;
            swallowNextClick();
            finish();
            board.invokeMethodAsync('OnDrop', target.listId, target.index);
        }, during);

        window.addEventListener('pointercancel', cancel, during);
        window.addEventListener('keydown', key => {
            if (key.key === 'Escape' && drag) {
                // The button is still down; letting go of it over a card must not open that card.
                window.addEventListener('pointerup', swallowNextClick, { capture: true, once: true });
                cancel();
            }
        }, during);
    }, options);

    // Once a card is picked up, moving the finger must move the card, not scroll the page.
    canvas.addEventListener('touchmove', event => {
        if (drag) {
            event.preventDefault();
        }
    }, { ...options, passive: false });

    canvas.addEventListener('contextmenu', event => {
        if (drag || press?.touch) {
            event.preventDefault();
        }
    }, options);

    canvas.addEventListener('dragstart', event => event.preventDefault(), options);

    canvas.addEventListener('keydown', event => {
        const card = cardOf(event.target);
        if (!card) {
            return;
        }
        if (event.altKey && event.key.startsWith('Arrow')) {
            event.preventDefault(); // Alt + Left would otherwise go back a page
            board.invokeMethodAsync('OnKeyboardMove', card.dataset.cardId, event.key.substring('Arrow'.length));
        } else if (event.key === ' ') {
            event.preventDefault(); // Space opens the card and must not scroll the board
        }
    }, options);

    // In the card dialog, Escape inside a small form or an open list closes just that. Left alone, the
    // browser would close the whole dialog as well and throw the user's edits away.
    document.addEventListener('keydown', event => {
        const keepsEscape = event.key === 'Escape' && event.composedPath().some(element =>
            element instanceof Element && (element.matches('.inline-form, .picker') || element.open === true
                && element.matches('fluent-dropdown')));
        if (keepsEscape) {
            event.preventDefault();
        }
    }, { ...options, capture: true });

    return {
        focusCard(cardId) {
            canvas.querySelector(`[data-card-id="${CSS.escape(cardId)}"]`)?.focus();
        },
        focusAddCard(listId) {
            canvas.querySelector(`[data-list-id="${CSS.escape(listId)}"] [data-testid="card-add"]`)?.focus();
        },
        dispose() {
            finish();
            listeners.abort();
        },
    };
}

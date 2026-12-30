import type { Column, Filter } from '../types.js';
import { el } from './dom.js';
import { createDelayed } from './toolbar.js';

export interface FilterHandlers {
  filter(field: string): Filter | undefined;
  /** An empty filter removes it. */
  change(field: string, filter: Filter): void;
  typingDelay(): number;
}

interface Open {
  column: Column;
  button: HTMLButtonElement;
  panel: HTMLElement;
  /** Shows the filter in the fields. */
  show(): void;
  close(): void;
}

/**
 * The one open filter. It is a popover, so that it lies above everything and nothing clips it.
 * It is in the page only while it is open.
 */
export function createFilterPanel(container: HTMLElement, handlers: FilterHandlers) {
  let open: Open | undefined;
  const typing = createDelayed();
  /** The filter last shown in the panel. Unset when it has to be shown again. */
  let shown: string | undefined;
  const current = (field: string) => JSON.stringify(handlers.filter(field) ?? null);

  function close(returnFocus = false): void {
    if (!open) return;
    typing.flush();
    const { button, close } = open;
    open = undefined;
    close();
    button.setAttribute('aria-expanded', 'false');
    if (returnFocus) button.focus();
  }

  function toggle(column: Column, button: HTMLButtonElement): void {
    const same = open?.button === button;
    close();
    if (!same) show(column, button);
  }

  function show(column: Column, button: HTMLButtonElement): void {
    const panel = el(
      'div',
      {
        class: 'filter-panel',
        popover: 'manual',
        role: 'dialog',
        // A click beside the fields keeps the focus in the panel, so that Escape still closes it.
        tabindex: '-1',
        'aria-label': `Filter ${column.header}`,
        'data-testid': 'filter-panel',
        part: 'filter-panel',
      },
      el('p', { class: 'title' }, column.header),
    );
    const { body, showFilter } = fields(column, handlers, typing.run);
    panel.append(body);

    const place = () => {
      const anchor = button.getBoundingClientRect();
      const { offsetWidth: width, offsetHeight: height } = panel;
      const right = document.documentElement.clientWidth - width - 8;
      panel.style.left = `${Math.max(8, Math.min(anchor.left - 16, right))}px`;
      panel.style.top = `${Math.max(8, Math.min(anchor.bottom + 6, window.innerHeight - height - 8))}px`;
    };
    const pressed = (event: Event) => {
      const path = event.composedPath();
      if (!path.includes(panel) && !path.includes(button)) close();
    };
    panel.addEventListener('keydown', (event) => tabAsAfterButton(event, panel, button, close));
    container.append(panel);
    panel.showPopover();
    showFilter(handlers.filter(column.field));
    shown = current(column.field);
    place();
    button.setAttribute('aria-expanded', 'true');
    document.addEventListener('pointerdown', pressed, true);
    window.addEventListener('scroll', place, true);
    window.addEventListener('resize', place);

    open = {
      column,
      button,
      panel,
      show: () => showFilter(handlers.filter(column.field)),
      close: () => {
        document.removeEventListener('pointerdown', pressed, true);
        window.removeEventListener('scroll', place, true);
        window.removeEventListener('resize', place);
        panel.remove();
      },
    };
    panel.querySelector('input')?.focus();
  }

  return {
    toggle,
    close,
    /** Escape closes the filter wherever the focus is in the table. */
    keydown(event: KeyboardEvent): void {
      if (event.key !== 'Escape' || !open) return;
      event.preventDefault();
      event.stopPropagation();
      close(true);
    },
    /** Shows a filter that was changed elsewhere. Otherwise what is being typed is left alone. */
    update(): void {
      if (!open || typing.waiting()) return;
      const filter = current(open.column.field);
      if (filter === shown) return;
      open.show();
      shown = filter;
    },
    cancelTyping(): void {
      typing.cancel();
      shown = undefined;
    },
  };
}

/** The panel is at the end of the shadow root; Tab treats it as if it followed its button. */
function tabAsAfterButton(
  event: KeyboardEvent,
  panel: HTMLElement,
  button: HTMLButtonElement,
  close: () => void,
): void {
  if (event.key !== 'Tab') return;
  const inputs = [...panel.querySelectorAll('input')];
  const active = (panel.getRootNode() as ShadowRoot).activeElement;
  if (event.shiftKey && (active === inputs[0] || active === panel)) {
    event.preventDefault();
    button.focus();
  } else if (!event.shiftKey && active === inputs.at(-1)) {
    // The browser goes on from the button to what comes after it.
    close();
    button.focus();
  }
}

type Run = (action: () => void, delay: number) => void;

function fields(column: Column, handlers: FilterHandlers, run: Run) {
  const { field, header } = column;
  const change = (filter: Filter) => handlers.change(field, filter);
  const type = column.type ?? 'text';

  if (type === 'status') {
    const boxes = (column.choices ?? []).map((choice) =>
      el('input', { type: 'checkbox', 'data-testid': 'filter-option', 'data-value': choice.value }),
    );
    const body = el(
      'div',
      { class: 'choices', role: 'group', 'aria-label': header },
      ...boxes.map((box, index) =>
        el('label', {}, box, column.choices?.[index]?.label ?? box.dataset.value ?? ''),
      ),
    );
    body.addEventListener('change', () => {
      const values = boxes.filter((box) => box.checked).map((box) => box.dataset.value ?? '');
      change({ field, type: 'choices', values });
    });
    const showFilter = (filter: Filter | undefined) => {
      const values = filter?.type === 'choices' ? filter.values : [];
      for (const box of boxes) box.checked = values.includes(box.dataset.value ?? '');
    };
    return { body, showFilter };
  }

  if (type === 'text') {
    const input = el('input', {
      type: 'text',
      'data-testid': 'filter-text',
      'aria-label': `${header} contains`,
      autocomplete: 'off',
    });
    input.addEventListener('input', () =>
      run(() => change({ field, type: 'text', text: input.value }), handlers.typingDelay()),
    );
    const showFilter = (filter: Filter | undefined) => {
      const text = filter?.type === 'text' ? filter.text : '';
      if (input.value !== text) input.value = text;
    };
    return { body: el('div', {}, input), showFilter };
  }

  const end = (name: 'from' | 'to') =>
    el('input', {
      type,
      step: type === 'number' ? 'any' : null,
      // Without it, Chrome takes a year of up to six digits.
      max: type === 'date' ? '9999-12-31' : null,
      'data-testid': `filter-${name}`,
    });
  const from = end('from');
  const to = end('to');
  const body = el('div', { class: 'range' }, el('label', {}, 'From', from), el('label', {}, 'To', to));
  body.addEventListener('input', () => {
    run(() => {
      // Half-typed input is left alone: a lone minus sign, or a year on its way to four digits.
      const unfinished = (input: HTMLInputElement) =>
        input.validity.badInput || (type === 'date' && input.value !== '' && input.value < '1000');
      if (unfinished(from) || unfinished(to)) return;
      const read = ({ value }: HTMLInputElement) =>
        value === '' ? null : type === 'number' ? Number(value) : value;
      change({ field, type: 'range', from: read(from), to: read(to) });
    }, handlers.typingDelay());
  });
  const showFilter = (filter: Filter | undefined) => {
    for (const [input, value] of [
      [from, filter?.type === 'range' ? filter.from : null],
      [to, filter?.type === 'range' ? filter.to : null],
    ] as const) {
      // Assigning only a different value leaves alone what is being typed.
      const same =
        type === 'number' ? Number(input.value) === value && input.value !== '' : input.value === value;
      if (!same && !input.validity.badInput) input.value = value === null ? '' : String(value);
    }
  };
  return { body, showFilter };
}

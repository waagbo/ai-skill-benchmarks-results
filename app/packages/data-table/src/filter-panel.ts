// The one open filter. It floats above the page, so that the scrolling area does not cut it off.
import { h } from './dom.ts';
import { day, number } from './format.ts';
import type { Column, Filter } from './types.ts';
import { MAX_TEXT } from './view.ts';

/** `typed` says that more key strokes may follow at once. */
type Changed = (filter: Filter | undefined, typed: boolean) => void;

interface Fields {
  element: HTMLElement;
  /** Makes the fields show this filter. Those that show it already are not touched. */
  show(filter: Filter | undefined): void;
}

export class FilterPanel {
  readonly #root: ShadowRoot;
  #panel: HTMLElement | undefined;
  #button: HTMLButtonElement | undefined;
  #listeners: AbortController | undefined;
  #fields: Fields | undefined;

  /** The field whose filter is open. */
  field: string | undefined;

  constructor(root: ShadowRoot) {
    this.#root = root;
  }

  toggle(column: Column, button: HTMLButtonElement, filter: Filter | undefined, changed: Changed): void {
    const wasOpen = this.field === column.field;
    this.close();
    if (wasOpen) return;
    this.field = column.field;
    this.#button = button;
    const range = column.type === 'number' || column.type === 'date';
    this.#fields = fields(column, changed);
    this.#fields.show(filter);
    const panel = h(
      'div',
      { class: range ? 'panel range' : 'panel', 'data-testid': 'filter-panel', role: 'dialog', 'aria-label': `Filter ${column.header}`, popover: 'manual' },
      this.#edge(),
      h('h2', {}, column.header),
      this.#fields.element,
      this.#edge(),
    );
    this.#panel = panel;
    this.#root.append(panel);
    panel.showPopover();
    button.setAttribute('aria-expanded', 'true');
    this.position();
    panel.querySelector('input')?.focus({ preventScroll: true });

    this.#listeners = new AbortController();
    const { signal } = this.#listeners;
    document.addEventListener(
      'keydown',
      event => {
        if (event.key !== 'Escape') return;
        event.preventDefault();
        event.stopPropagation();
        this.close(true);
      },
      { signal, capture: true },
    );
    document.addEventListener(
      'pointerdown',
      event => {
        const path = event.composedPath();
        if (!path.includes(panel) && !path.includes(button)) this.close();
      },
      { signal, capture: true },
    );
    window.addEventListener('resize', () => this.position(), { signal });
    window.addEventListener('scroll', () => this.position(), { signal, capture: true, passive: true });
    this.#root.querySelector('.scroller')?.addEventListener('scroll', () => this.position(), { signal, passive: true });
  }

  /** Tab past the first or the last field leaves the filter: it closes, and its button is next. */
  #edge(): HTMLElement {
    const edge = h('span', { class: 'sr-only', tabindex: 0 });
    edge.addEventListener('focus', () => this.close(true));
    return edge;
  }

  /** Puts the panel under its button, inside the window. */
  position(): void {
    if (!this.#panel || !this.#button) return;
    const button = this.#button.getBoundingClientRect();
    const { offsetWidth, offsetHeight } = this.#panel;
    const clamp = (value: number, max: number) => Math.max(8, Math.min(value, max - 8));
    this.#panel.style.left = `${clamp(button.left - 16, window.innerWidth - offsetWidth)}px`;
    this.#panel.style.top = `${clamp(button.bottom + 4, window.innerHeight - offsetHeight)}px`;
  }

  /** Shows a filter that the application has set, in the fields that are open. */
  show(filter: Filter | undefined): void {
    this.#fields?.show(filter);
  }

  close(refocus = false): void {
    if (!this.#panel) return;
    this.#listeners!.abort();
    this.#panel.remove();
    this.#panel = undefined;
    this.#fields = undefined;
    this.field = undefined;
    this.#button!.setAttribute('aria-expanded', 'false');
    if (refocus) this.#button!.focus();
    this.#button = undefined;
  }
}

function fields(column: Column, changed: Changed): Fields {
  if (column.type === 'status') return choices(column, changed);
  if (column.type === 'number' || column.type === 'date') return range(column, changed);
  const input = h('input', { type: 'text', 'data-testid': 'filter-text', maxlength: MAX_TEXT, 'aria-label': `${column.header} contains`, autocomplete: 'off' });
  input.addEventListener('input', () => changed(input.value ? { text: input.value } : undefined, true));
  return {
    element: h('div', {}, input),
    show: filter => {
      const text = String(filter?.text ?? '');
      if (input.value !== text) input.value = text;
    },
  };
}

function choices(column: Column, changed: Changed): Fields {
  const set = h('fieldset', {}, h('legend', { class: 'sr-only' }, column.header));
  const boxes = (column.choices ?? []).map(choice => {
    const box = h('input', { type: 'checkbox', 'data-testid': 'filter-option', 'data-value': choice.value });
    box.addEventListener('change', () => {
      const values = boxes.filter(b => b.checked).map(b => b.dataset.value!);
      changed(values.length ? { values } : undefined, false);
    });
    set.append(h('label', { class: 'choice' }, box, choice.label ?? choice.value));
    return box;
  });
  return {
    element: set,
    show: filter => {
      const chosen = Array.isArray(filter?.values) ? filter.values : [];
      for (const box of boxes) box.checked = chosen.includes(box.dataset.value!);
    },
  };
}

function range(column: Column, changed: Changed): Fields {
  const date = column.type === 'date';
  const parse: (value: unknown) => string | number | null = date ? day : number;
  const read = (input: HTMLInputElement) => parse(input.value) ?? undefined;
  const [from, to] = (['from', 'to'] as const).map(end => {
    const input = h('input', date ? { type: 'date', max: '9999-12-31' } : { type: 'number', step: 'any' });
    input.dataset.testid = `filter-${end}`;
    return input;
  }) as [HTMLInputElement, HTMLInputElement];
  for (const input of [from, to]) {
    input.addEventListener('input', () => {
      const ends = { from: read(from), to: read(to) };
      const chosen = Object.fromEntries(Object.entries(ends).filter(([, v]) => v !== undefined));
      changed(Object.keys(chosen).length ? chosen : undefined, true);
    });
  }
  return {
    element: h('div', { class: 'ends' }, h('label', {}, 'From', from), h('label', {}, 'To', to)),
    // By what a field means: half typed, it reads as empty, and writing to it would wipe it.
    show: filter => {
      for (const [input, value] of [[from, filter?.from], [to, filter?.to]] as const) {
        const wanted = parse(value);
        if (parse(input.value) !== wanted) input.value = String(wanted ?? '');
      }
    },
  };
}

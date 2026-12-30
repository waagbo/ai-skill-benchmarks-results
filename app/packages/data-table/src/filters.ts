/** The filter of each column type: its fields and the text that describes it. */
import { h } from './dom.ts';
import type { Choice, Column, Filter } from './types.ts';
import { formatDate, formatNumber, numberValue } from './values.ts';

export function filterTypeOf(column: Column): Filter['type'] {
  if (column.type === 'status') return 'choices';
  return column.type ?? 'text';
}

/** A date while it is being typed has a year like 0002, which would empty the table for a moment. */
function typedDate(value: string): string | null {
  return /^\d{4}-\d{2}-\d{2}$/.test(value) && value >= '1000' ? value : null;
}

function describeRange(from: string | null, to: string | null): string {
  if (from !== null && to !== null) return `${from} – ${to}`;
  return from !== null ? `from ${from}` : `up to ${to}`;
}

export function describeFilter(column: Column, filter: Filter, choices: ReadonlyArray<Choice>): string {
  switch (filter.type) {
    case 'text':
      return `${column.header}: “${filter.value}”`;
    case 'choices': {
      const labels = filter.values.map((value) => choices.find((choice) => choice.value === value)?.label ?? value);
      return `${column.header}: ${labels.join(', ')}`;
    }
    case 'number': {
      const format = (value: number | null) => (value === null ? null : formatNumber(value, column.decimals));
      return `${column.header}: ${describeRange(format(filter.from), format(filter.to))}`;
    }
    case 'date': {
      const format = (value: string | null) => (value === null ? null : formatDate(value));
      return `${column.header}: ${describeRange(format(filter.from), format(filter.to))}`;
    }
  }
}

type OnChange = (filter: Filter | null, typing: boolean) => void;

function textFields(column: Column, current: Filter | undefined, onChange: OnChange): HTMLElement {
  const input = h('input', {
    type: 'text',
    'data-testid': 'filter-text',
    'aria-label': `${column.header} contains`,
    autocomplete: 'off',
    spellcheck: 'false',
  });
  if (current?.type === 'text') input.value = current.value;
  input.addEventListener('input', () => {
    const { value } = input;
    onChange(value === '' ? null : { type: 'text', field: column.field, value }, true);
  });
  return input;
}

function choiceFields(
  column: Column,
  current: Filter | undefined,
  choices: ReadonlyArray<Choice>,
  onChange: OnChange,
): HTMLElement {
  const selected = new Set(current?.type === 'choices' ? current.values : []);
  const boxes = choices.map((choice) => {
    const box = h('input', { type: 'checkbox', 'data-testid': 'filter-option', 'data-value': choice.value });
    box.checked = selected.has(choice.value);
    return box;
  });

  const group = h(
    'fieldset',
    { class: 'choices' },
    h('legend', { class: 'sr-only' }, column.header),
    ...boxes.map((box, index) => {
      const choice = choices[index] as Choice;
      return h('label', { class: 'choice' }, box, h('span', {}, choice.label ?? choice.value));
    }),
  );

  group.addEventListener('input', () => {
    // In the order of the choices, not in the order of the clicks.
    const values = boxes.filter((box) => box.checked).map((box) => box.dataset['value'] as string);
    onChange(values.length === 0 ? null : { type: 'choices', field: column.field, values }, false);
  });
  return group;
}

function rangeFields(column: Column, current: Filter | undefined, onChange: OnChange): HTMLElement {
  const type = column.type === 'date' ? 'date' : 'number';
  const range = current?.type === 'number' || current?.type === 'date' ? current : undefined;

  const [from, to] = (['from', 'to'] as const).map((end) => {
    const input = h('input', {
      type,
      'data-testid': `filter-${end}`,
      step: type === 'number' ? 'any' : null,
    });
    const value = range?.[end];
    if (value !== null && value !== undefined) input.value = String(value);
    return input;
  }) as [HTMLInputElement, HTMLInputElement];

  const changed = () => {
    const filter: Filter =
      type === 'date'
        ? { type, field: column.field, from: typedDate(from.value), to: typedDate(to.value) }
        : { type, field: column.field, from: numberValue(from.value), to: numberValue(to.value) };
    onChange(filter.from === null && filter.to === null ? null : filter, true);
  };
  from.addEventListener('input', changed);
  to.addEventListener('input', changed);

  return h('div', { class: 'range' }, h('label', {}, 'From', from), h('label', {}, 'To', to));
}

export function createFilterPanel(
  column: Column,
  current: Filter | undefined,
  choices: ReadonlyArray<Choice>,
  onChange: OnChange,
): HTMLDivElement {
  const type = filterTypeOf(column);
  const fields =
    type === 'text'
      ? textFields(column, current, onChange)
      : type === 'choices'
        ? choiceFields(column, current, choices, onChange)
        : rangeFields(column, current, onChange);

  return h(
    'div',
    {
      class: 'panel',
      role: 'dialog',
      'aria-label': `Filter ${column.header}`,
      'data-testid': 'filter-panel',
      popover: 'manual',
    },
    h('h2', { 'aria-hidden': 'true' }, column.header),
    fields,
  );
}

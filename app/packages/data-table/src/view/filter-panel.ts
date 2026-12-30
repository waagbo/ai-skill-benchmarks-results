/** The open filter of one column. Every change applies at once. */
import type { Choice, Column, Filter } from '../types.ts';
import { h } from './dom.ts';

export interface FilterPanelOptions {
  column: Column;
  filter: Filter | undefined;
  /** For a status column. */
  choices: readonly Choice[];
  /** `typing` is true while the user may still be writing the value. */
  onChange: (filter: Filter, typing: boolean) => void;
}

export function createFilterPanel(options: FilterPanelOptions): HTMLDivElement {
  const { column } = options;
  const panel = h(
    'div',
    {
      class: 'panel',
      'data-testid': 'filter-panel',
      role: 'dialog',
      'aria-label': `Filter ${column.header}`,
      tabindex: '-1',
    },
    h('div', { class: 'panel-title', 'aria-hidden': 'true' }, column.header),
  );

  switch (column.type) {
    case 'status':
      panel.append(createChoices(options));
      break;
    case 'number':
    case 'date':
      panel.append(createRange(options, column.type));
      break;
    default:
      panel.append(createText(options));
  }
  return panel;
}

function createText({ column, filter, onChange }: FilterPanelOptions): HTMLInputElement {
  const input = h('input', {
    type: 'text',
    'data-testid': 'filter-text',
    'aria-label': `${column.header} contains`,
    autocomplete: 'off',
  });
  if (filter?.type === 'text') input.value = filter.text;
  input.addEventListener('input', () => {
    onChange({ type: 'text', field: column.field, text: input.value }, true);
  });
  return input;
}

function createChoices({ column, filter, choices, onChange }: FilterPanelOptions): HTMLFieldSetElement {
  const selected = new Set(filter?.type === 'choices' ? filter.values : []);
  const boxes = choices.map((choice) => {
    const box = h('input', { type: 'checkbox', 'data-testid': 'filter-option', 'data-value': choice.value });
    box.checked = selected.has(choice.value);
    return box;
  });
  const list = h(
    'fieldset',
    {},
    h('legend', { class: 'sr-only' }, column.header),
    ...choices.map((choice, index) =>
      h('label', { class: 'choice' }, boxes[index]!, choice.label ?? choice.value),
    ),
  );
  list.addEventListener('change', () => {
    const values = boxes.filter((box) => box.checked).map((box) => box.dataset.value!);
    onChange({ type: 'choices', field: column.field, values }, false);
  });
  return list;
}

function createRange({ column, filter, onChange }: FilterPanelOptions, type: 'number' | 'date'): HTMLDivElement {
  const current = filter?.type === type ? filter : undefined;
  const end = (label: string, testId: string, value: string | number | undefined) => {
    const input = h('input', {
      type,
      'data-testid': testId,
      step: type === 'number' ? 'any' : undefined,
      max: type === 'date' ? '9999-12-31' : undefined,
    });
    input.value = value === undefined ? '' : String(value);
    return { input, label: h('label', { class: 'end' }, label, input) };
  };
  const from = end('From', 'filter-from', current?.from);
  const to = end('To', 'filter-to', current?.to);

  const numberIn = (input: HTMLInputElement) =>
    Number.isFinite(input.valueAsNumber) ? input.valueAsNumber : undefined;
  // While a year is typed, a date field passes through years such as 0002, and it
  // accepts years of five digits. Only a year of four digits is a date to filter by.
  const dayIn = (input: HTMLInputElement) =>
    /^[1-9]\d{3}-\d\d-\d\d$/.test(input.value) ? input.value : undefined;

  const change = () => {
    onChange(
      type === 'number'
        ? { type, field: column.field, from: numberIn(from.input), to: numberIn(to.input) }
        : { type, field: column.field, from: dayIn(from.input), to: dayIn(to.input) },
      true,
    );
  };
  from.input.addEventListener('input', change);
  to.input.addEventListener('input', change);
  return h('div', { class: 'range' }, from.label, to.label);
}

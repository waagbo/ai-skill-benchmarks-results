// What the Column filter of each Column type looks like: the fields in its panel, and its words as an Active filter.
// A type that is not listed here has no filter. What a filter keeps is up to the query logic (query.ts).
import { formatValue } from './format.ts';
import type { Filter } from './query.ts';
import type { Column, ColumnType } from './types.ts';

/** What a filter asks for, apart from in which column. */
export type Condition = Omit<Filter, 'field'>;

export interface FilterKind {
  /** Whether the condition is one of this kind. */
  fits(condition: Condition): boolean;
  /**
   * The fields of the panel, showing the condition. `change` takes the new one, or nothing when none is left.
   * `typed` says that more typing may follow.
   */
  fields(
    column: Column,
    condition: Condition | undefined,
    change: (condition: Condition | undefined, typed?: boolean) => void,
  ): HTMLElement[];
  /** The condition in words, to follow the column's name. */
  describe(column: Column, condition: Condition, locale: string | undefined): string;
}

const text: FilterKind = {
  fits: (condition) => condition.text !== undefined,
  fields(column, condition, change) {
    const input = document.createElement('input');
    // Not a search field: Escape would empty that, and here it only closes the panel.
    input.type = 'text';
    input.dataset.testid = 'filter-text';
    input.setAttribute('aria-label', `${column.header} contains`);
    input.value = condition?.text ?? '';
    input.addEventListener('input', () => {
      const text = input.value.trim();
      change(text ? { text } : undefined, true);
    });
    return [input];
  },
  describe: (_column, { text }) => `“${text}”`,
};

const choices: FilterKind = {
  fits: (condition) => condition.values !== undefined,
  fields(column, condition, change) {
    const all = column.choices ?? [];
    const chosen = new Set(condition?.values);
    return all.map(({ value, label }) => {
      const box = document.createElement('input');
      box.type = 'checkbox';
      box.dataset.testid = 'filter-option';
      box.dataset.value = value;
      box.checked = chosen.has(value);
      box.addEventListener('change', () => {
        if (box.checked) chosen.add(value);
        else chosen.delete(value);
        const values = all.map((choice) => choice.value).filter((value) => chosen.has(value));
        change(values.length ? { values } : undefined);
      });
      const line = document.createElement('label');
      line.append(box, label ?? value);
      return line;
    });
  },
  describe: (column, { values = [] }, locale) => values.map((value) => formatValue(value, column, locale)).join(', '),
};

/** A range of numbers or of dates: its two ends in native fields, either of which may be left empty. */
function range(type: 'number' | 'date'): FilterKind {
  return {
    fits: ({ from, to }) => typeof (from ?? to) === (type === 'number' ? 'number' : 'string'),
    fields(_column, condition, change) {
      const line = document.createElement('div');
      line.className = 'range';
      const ends = (['from', 'to'] as const).map((end) => {
        const input = document.createElement('input');
        input.type = type;
        input.dataset.testid = `filter-${end}`;
        if (type === 'number') input.step = 'any';
        // A year then takes no more than four digits.
        else input.max = '9999-12-31';
        input.value = String(condition?.[end] ?? '');
        input.addEventListener('input', () => {
          const range: Condition = {};
          for (const { end, input } of ends) {
            // A field holds nothing while what is in it is not yet a number or a date.
            if (input.value) range[end] = type === 'number' ? input.valueAsNumber : input.value;
          }
          change(Object.keys(range).length ? range : undefined, true);
        });
        const name = document.createElement('span');
        name.textContent = end === 'from' ? 'From' : 'To';
        const label = document.createElement('label');
        label.append(name, input);
        line.append(label);
        return { end, input };
      });
      return [line];
    },
    describe(column, { from, to }, locale) {
      const write = (end: unknown) => formatValue(end, column, locale);
      if (from === undefined) return `up to ${write(to)}`;
      if (to === undefined) return `from ${write(from)}`;
      return `${write(from)} – ${write(to)}`;
    },
  };
}

const kinds: Partial<Record<ColumnType, FilterKind>> = {
  text,
  status: choices,
  number: range('number'),
  date: range('date'),
};

export const filterKind = (column: Column): FilterKind | undefined => kinds[column.type ?? 'text'];

// Which rows are near view. All rows have one height; an open row has more below it.
export interface Scroll {
  count: number;
  rowHeight: number;
  /** For each open row its index and the height below it, by index. */
  open: readonly (readonly [number, number])[];
  scrollTop: number;
  height: number;
  /** Rows drawn beyond the view on each side. */
  overscan: number;
}

export interface Window {
  /** The first row to draw, and the one after the last. */
  start: number;
  end: number;
  /** The height of the rows that are not drawn, above and below. */
  before: number;
  after: number;
}

export function windowOf({ count, rowHeight, open, scrollTop, height, overscan }: Scroll): Window {
  if (!count) return { start: 0, end: 0, before: 0, after: 0 };
  const offset = (index: number) => open.reduce((sum, [i, extra]) => (i < index ? sum + extra : sum), index * rowHeight);
  const indexAt = (y: number) => {
    let extras = 0;
    let index: number | undefined;
    for (const [i, extra] of open) {
      if (y < (i + 1) * rowHeight + extras + extra) {
        index = Math.min(i, Math.floor((y - extras) / rowHeight));
        break;
      }
      extras += extra;
    }
    index ??= Math.floor((y - extras) / rowHeight);
    return Math.max(0, Math.min(count - 1, index));
  };
  const total = offset(count);
  const top = Math.max(0, Math.min(scrollTop, total - height));
  const start = Math.max(0, indexAt(top) - overscan);
  const end = Math.min(count, indexAt(top + height) + 1 + overscan);
  return { start, end, before: offset(start), after: total - offset(end) };
}

/**
 * Which rows to render when there are too many to render them all.
 * All rows have the same height, except that open rows have a nested table below.
 */

/** The nested table below one row. */
export interface Extra {
  index: number;
  height: number;
}

/** The distance from the top of the first row to the top of the row at `index`. Extras are ordered by index. */
export function offsetOf(index: number, rowHeight: number, extras: ReadonlyArray<Extra>): number {
  let offset = index * rowHeight;
  for (const extra of extras) {
    if (extra.index >= index) break;
    offset += extra.height;
  }
  return offset;
}

/** The row that covers the distance `y` from the top, counting its nested table. */
export function indexAt(y: number, count: number, rowHeight: number, extras: ReadonlyArray<Extra>): number {
  let low = 0;
  let high = Math.max(0, count - 1);
  while (low < high) {
    const middle = (low + high) >> 1;
    if (offsetOf(middle + 1, rowHeight, extras) > y) high = middle;
    else low = middle + 1;
  }
  return low;
}

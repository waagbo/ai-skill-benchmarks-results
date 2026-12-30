/**
 * Where rows of one height are, when some have something open under them.
 * `open` maps the index of a row to the extra height under it.
 */
export function createPositions(count: number, rowHeight: number, open: ReadonlyMap<number, number>) {
  const indices = [...open.keys()].sort((a, b) => a - b);
  const sums = [0];
  for (const index of indices) sums.push((sums[sums.length - 1] as number) + (open.get(index) as number));

  /** The number of open rows before the row. */
  function openBefore(index: number): number {
    let low = 0;
    let high = indices.length;
    while (low < high) {
      const middle = (low + high) >> 1;
      if ((indices[middle] as number) < index) low = middle + 1;
      else high = middle;
    }
    return low;
  }

  const offset = (index: number) => index * rowHeight + (sums[openBefore(index)] as number);

  /** The row at a distance from the top. */
  function indexAt(y: number): number {
    let low = 0;
    let high = Math.max(count - 1, 0);
    while (low < high) {
      const middle = (low + high + 1) >> 1;
      if (offset(middle) <= y) low = middle;
      else high = middle - 1;
    }
    return low;
  }

  return { offset, indexAt, openBefore, total: offset(count) };
}

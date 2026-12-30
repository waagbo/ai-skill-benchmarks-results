import type { PageSize } from '../types.js';

export interface Page {
  page: number;
  pages: number;
  /** Index of the first row on the page, and of the one after the last. */
  start: number;
  end: number;
}

/** A page past the end becomes the last page. */
export function paginate(total: number, page: number, pageSize: PageSize): Page {
  const size = pageSize === 'all' ? Math.max(total, 1) : pageSize;
  const pages = Math.max(1, Math.ceil(total / size));
  const inRange = Math.min(Math.max(page, 1), pages);
  const start = (inRange - 1) * size;
  return { page: inRange, pages, start, end: Math.min(start + size, total) };
}

/** E.g. '1–25 of 10,000', or '0–0 of 0'. */
export function pageInfoText(total: number, start: number, end: number, locale = 'en-US'): string {
  const number = new Intl.NumberFormat(locale);
  const first = end > start ? start + 1 : 0;
  return `${number.format(first)}–${number.format(end)} of ${number.format(total)}`;
}

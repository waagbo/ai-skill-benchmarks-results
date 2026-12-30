import type { Column, NestedTable, Row, TableQuery } from '../types.js';
import { createFilter } from './filter.js';
import { paginate, type Page } from './page.js';
import { createSearch } from './search.js';
import { createSorter } from './sort.js';

export interface Result {
  /** The rows of the page. */
  rows: readonly Row[];
  total: number;
  page: Page;
}

/** Searches, filters, sorts and pages in the browser. Made again when the rows or the columns change. */
export function createLocalSource(rows: readonly Row[], columns: readonly Column[], nested?: NestedTable) {
  const sorter = createSorter(rows, columns);
  const searcher = createSearch(rows, columns, nested);
  const filterer = createFilter(rows, columns);
  // Each step is kept, so that turning a page neither searches nor sorts again.
  let order: { key: string; indices: number[] } | undefined;
  let matching: { key: string; indices: number[] } | undefined;

  return (query: TableQuery): Result => {
    const sortKey = JSON.stringify(query.sort);
    if (order?.key !== sortKey) order = { key: sortKey, indices: sorter(query.sort) };

    const matchKey = JSON.stringify([query.sort, query.search, query.filters]);
    if (matching?.key !== matchKey) {
      let { indices } = order;
      for (const test of [filterer(query.filters), searcher(query.search)]) {
        if (test) indices = indices.filter(test);
      }
      matching = { key: matchKey, indices };
    }

    const { indices } = matching;
    const page = paginate(indices.length, query.page, query.pageSize);
    return {
      rows: indices.slice(page.start, page.end).map((index) => rows[index] as Row),
      total: indices.length,
      page,
    };
  };
}

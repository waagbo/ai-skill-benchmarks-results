// The demo's columns are plain JavaScript, as a user of the table would write them.
declare module '*/shared/orders.js' {
  export const columns: import('../../packages/data-table/src/types.ts').Column[];
}

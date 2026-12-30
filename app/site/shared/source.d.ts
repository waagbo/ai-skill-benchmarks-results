import type { DataSource, Row } from 'data-table-element';

export declare const fromServer: () => boolean;
export declare const queryOrders: DataSource;
export declare function fetchOrders(): Promise<Row[]>;

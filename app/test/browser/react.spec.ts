import { test } from '@playwright/test';
import { expectFirstPageOfOrders } from './orders.ts';

test('the React demo shows the first 25 orders', async ({ page }) => {
  for (const address of ['/demo/react', '/demo/react?source=browser']) {
    await page.goto(address);
    await expectFirstPageOfOrders(page);
  }
});

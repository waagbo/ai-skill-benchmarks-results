import { test } from '@playwright/test';
import { expectFirstPageOfOrders } from './orders.ts';

test('the Blazor demo shows the first 25 orders', async ({ page }) => {
  for (const address of ['/demo/blazor', '/demo/blazor?source=browser']) {
    await page.goto(address);
    await expectFirstPageOfOrders(page);
  }
});

import { test as setup } from '@playwright/test';

const MOCK_IMAGE_URL = 'https://via.placeholder.com/400x300.jpg';

setup('mock external resources', async ({ browser }) => {
  const context = await browser.newContext();
  const page = await context.newPage();
  
  await context.close();
});

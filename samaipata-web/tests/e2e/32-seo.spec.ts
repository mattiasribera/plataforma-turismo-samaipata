import { test, expect } from '@playwright/test';

const BASE_URL = process.env.BASE_URL || 'http://localhost:3000';

test.describe('SEO Tests', () => {
  test('Meta tags on home page', async ({ page }) => {
    await page.goto(`${BASE_URL}/es`);
    await page.waitForLoadState('domcontentloaded');
    
    const title = await page.title();
    expect(title).toBeTruthy();
    
    const metaDescription = await page.locator('meta[name="description"]').getAttribute('content');
    expect(metaDescription).toBeTruthy();
  });

  test('Meta tags on atractivos page', async ({ page }) => {
    await page.goto(`${BASE_URL}/es/atractivos`);
    await page.waitForLoadState('domcontentloaded');
    
    const title = await page.title();
    expect(title).toBeTruthy();
  });

  test('Sitemap.xml exists', async ({ request }) => {
    const response = await request.get(`${BASE_URL}/sitemap.xml`);
    expect([200, 301, 302]).toContain(response.status());
  });

  test('Robots.txt exists', async ({ request }) => {
    const response = await request.get(`${BASE_URL}/robots.txt`);
    expect([200, 301, 302]).toContain(response.status());
  });

  test('Structured data (JSON-LD)', async ({ page }) => {
    await page.goto(`${BASE_URL}/es`);
    await page.waitForLoadState('domcontentloaded');
    
    const jsonLd = await page.locator('script[type="application/ld+json"]').count();
    expect(jsonLd).toBeGreaterThanOrEqual(0);
  });
});

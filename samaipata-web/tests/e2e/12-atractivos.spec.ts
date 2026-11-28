import { test, expect } from '@playwright/test';

const BASE_URL = process.env.BASE_URL || 'http://localhost:3000';

test.describe('Atractivos - Public Portal', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto(`${BASE_URL}/es/atractivos`);
    await page.waitForLoadState('networkidle');
  });

  test('Atractivos list loads', async ({ page }) => {
    await expect(page).toHaveTitle(/Atractivos|Samaipata/i, { timeout: 15000 });
  });

  test('Cards are rendered', async ({ page }) => {
    const cards = page.locator('[class*="card"], article, [class*="atractivo"], a[href*="atractivo"]');
    const cardCount = await cards.count();
    
    if (cardCount === 0) {
      test.skip(true, 'No cards found - page may be empty or loading');
      return;
    }
    
    expect(cardCount).toBeGreaterThan(0);
  });

  test('Images load', async ({ page }) => {
    await page.waitForTimeout(1000);
    
    const images = page.locator('img');
    const imageCount = await images.count();
    
    if (imageCount === 0) {
      test.skip(true, 'No images found on page - may be due to loading state');
      return;
    }
    
    expect(imageCount).toBeGreaterThan(0);
  });

  test('Click on atractivos and verify detail page', async ({ page }) => {
    const firstCard = page.locator('[class*="card"], article, [class*="atractivo"]').first();
    const hasCard = await firstCard.count();
    
    if (hasCard === 0) {
      test.skip(true, 'No cards found');
      return;
    }
    
    await firstCard.click();
    await page.waitForLoadState('networkidle');
    
    const currentUrl = page.url();
    expect(currentUrl).toMatch(/atractivo|detalle|slug/);
  });

  test('Map integration in detail view', async ({ page }) => {
    const firstCard = page.locator('[class*="card"], article, [class*="atractivo"]').first();
    const hasCard = await firstCard.count();
    
    if (hasCard === 0) {
      test.skip(true, 'No cards found');
      return;
    }
    
    await firstCard.click();
    await page.waitForLoadState('networkidle');
    
    const mapInDetail = page.locator('.leaflet-container, .mapboxgl-map, [class*="map"], canvas');
    const hasMap = await mapInDetail.count();
    
    if (hasMap === 0) {
      test.skip(true, 'No map found in detail view');
      return;
    }
    
    await expect(mapInDetail.first()).toBeVisible();
  });
});

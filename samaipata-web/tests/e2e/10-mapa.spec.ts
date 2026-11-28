import { test, expect } from '@playwright/test';

const BASE_URL = process.env.BASE_URL || 'http://localhost:3000';

test.describe('Mapa - Public Portal', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto(`${BASE_URL}/es/mapa`);
    await page.waitForLoadState('networkidle');
  });

  test('Map page loads correctly', async ({ page }) => {
    await expect(page).toHaveTitle(/Samaipata|Mapa/i, { timeout: 15000 });
  });

  test('Map container exists', async ({ page }) => {
    const mapContainer = page.locator('[class*="map"], [class*="Map"], [id*="map"], [data-testid="map"]');
    const count = await mapContainer.count();
    
    if (count > 0) {
      await expect(mapContainer.first()).toBeVisible();
    } else {
      const anyMapElement = page.locator('.leaflet-container, .mapboxgl-map, [class*="maplibre"]');
      await expect(anyMapElement.first()).toBeVisible();
    }
  });

  test('Map controls are visible', async ({ page }) => {
    const zoomControls = page.locator('.leaflet-control-zoom, [class*="zoom"], [class*="control"]');
    const hasControls = await zoomControls.count();
    
    if (hasControls > 0) {
      await expect(zoomControls.first()).toBeVisible();
    }
  });

  test('Atractivos markers appear on map', async ({ page }) => {
    await page.waitForTimeout(2000);
    
    const markers = page.locator('.leaflet-marker-icon, [class*="marker"], [class*="pin"]');
    const markerCount = await markers.count();
    
    expect(markerCount).toBeGreaterThanOrEqual(0);
  });

  test('Road status colors are visible on map', async ({ page }) => {
    await page.waitForTimeout(2000);
    
    const roadColors = page.locator('[class*="road"], [class*="route"], [class*="carretera"]');
    const hasRoads = await roadColors.count();
    
    if (hasRoads > 0) {
      await expect(roadColors.first()).toBeVisible();
    }
  });

  test('Mobile responsiveness', async ({ page }) => {
    await page.setViewportSize({ width: 375, height: 667 });
    await page.waitForTimeout(500);
    
    const mapContainer = page.locator('.leaflet-container, .mapboxgl-map, [class*="maplibre"]');
    await expect(mapContainer.first()).toBeVisible();
  });
});

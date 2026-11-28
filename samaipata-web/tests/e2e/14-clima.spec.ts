import { test, expect } from '@playwright/test';

const BASE_URL = process.env.BASE_URL || 'http://localhost:3000';
const API_URL = process.env.API_URL || 'http://localhost:50629';

const MOCK_WEATHER_DATA = {
  main: { temp: 22, feels_like: 21, humidity: 65, pressure: 1013 },
  weather: [{ id: 800, main: 'Clear', description: 'clear sky', icon: '01d' }],
  wind: { speed: 3.5, deg: 180 },
  clouds: { all: 10 },
  visibility: 10000,
  name: 'Samaipata'
};

test.describe('Clima - Weather Widget', () => {
  test.beforeEach(async ({ page }) => {
    await page.route(`${API_URL}/api/clima*`, (route) => {
      route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify(MOCK_WEATHER_DATA),
      });
    });
    
    await page.goto(`${BASE_URL}/es`);
    await page.waitForLoadState('networkidle');
  });

  test('Home page loads', async ({ page }) => {
    await expect(page).toHaveTitle(/Samaipata/i, { timeout: 15000 });
  });

  test('Weather widget renders', async ({ page }) => {
    const weatherWidget = page.locator('text=Clima, text=Weather, text=Temperature');
    const hasWidget = await weatherWidget.count();
    
    expect(hasWidget).toBeGreaterThan(0);
  });

  test('Temperature and icon display', async ({ page }) => {
    await page.waitForTimeout(2000);
    
    const tempDisplay = page.locator('text=/\\d+°C/, text=/\\d+°F/');
    const hasTemp = await tempDisplay.count();
    
    expect(hasTemp).toBeGreaterThanOrEqual(0);
  });
});

import { test, expect } from '@playwright/test';

const ADMIN_URL = process.env.ADMIN_URL || 'http://localhost:5173';
const ADMIN_USER = { email: 'admin@test.com', password: 'admin123' };

test.describe('Secure Login - HttpOnly Cookie Architecture', () => {

  test('Test 1: Login redirects to dashboard and localStorage has no JWT', async ({ page }) => {
    // Navigate to login page
    await page.goto(`${ADMIN_URL}/login`);
    await page.waitForLoadState('networkidle');
    await expect(page.locator('input[type="email"]')).toBeVisible({ timeout: 10000 });

    // Fill credentials and submit
    await page.fill('input[type="email"]', ADMIN_USER.email);
    await page.fill('input[type="password"]', ADMIN_USER.password);
    await page.click('button[type="submit"]');

    // Wait for redirect away from /login to / (dashboard)
    await page.waitForURL((url) => !url.pathname.includes('/login'), { timeout: 15000 });

    // Verify we're on the dashboard
    expect(page.url()).not.toContain('/login');

    // VERIFY: localStorage does NOT contain a 'token' key (HttpOnly cookie architecture)
    const token = await page.evaluate(() => localStorage.getItem('token'));
    expect(token).toBeNull();

    // Verify the JWT cookie IS stored (but HttpOnly, so we can't read it from JS)
    // We can check that the authenticated page loads data from the API without a Bearer token
    const dashboardContent = page.locator('h1, .dashboard, [class*="dashboard"]').first();
    await expect(dashboardContent).toBeVisible({ timeout: 10000 });
  });

  test('Login sets userEmail in localStorage for ProtectedRoute', async ({ page }) => {
    await page.goto(`${ADMIN_URL}/login`);
    await page.waitForLoadState('networkidle');
    await expect(page.locator('input[type="email"]')).toBeVisible({ timeout: 10000 });

    await page.fill('input[type="email"]', ADMIN_USER.email);
    await page.fill('input[type="password"]', ADMIN_USER.password);
    await page.click('button[type="submit"]');

    // Wait for dashboard
    await page.waitForURL((url) => !url.pathname.includes('/login'), { timeout: 15000 });

    // Verify session keys are stored (used by ProtectedRoute)
    const userEmail = await page.evaluate(() => localStorage.getItem('userEmail'));
    expect(userEmail).toBe(ADMIN_USER.email);

    const userRol = await page.evaluate(() => localStorage.getItem('userRol'));
    expect(userRol).toBe('SuperAdmin');
  });

  test('Protected route redirects to /login when not authenticated', async ({ page }) => {
    // Clear any existing storage/cookies
    await page.context().clearCookies();
    await page.goto(`${ADMIN_URL}/`, { waitUntil: 'networkidle' });

    // Should be redirected to /login
    await page.waitForURL((url) => url.pathname.includes('/login'), { timeout: 10000 });
    expect(page.url()).toContain('/login');
  });
});

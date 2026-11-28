import { test, expect } from '@playwright/test';

const ADMIN_URL = process.env.ADMIN_URL || 'http://localhost:5173';

test.describe('Editor Role Permissions', () => {
  test('Editor should not see delete button on Atractivos page', async ({ page }) => {
    await page.goto(`${ADMIN_URL}/atractivos`);
    await expect(page.locator('h1:has-text("Atractivos")')).toBeVisible();
    
    const deleteButton = page.locator('button:has-text("Eliminar"), button:has-text("Delete")');
    await expect(deleteButton).toHaveCount(0);
    await expect(deleteButton).not.toBeVisible();
  });

  test('Editor should be denied access to Usuarios page', async ({ page }) => {
    await page.goto(`${ADMIN_URL}/usuarios`);
    await page.waitForLoadState('networkidle');
    await page.waitForTimeout(2000);
    
    // The API returns 403 for Editors trying to access users
    // The frontend shows an error message instead of blocking navigation
    const has403Error = await page.locator('text=403').isVisible().catch(() => false);
    const hasErrorMessage = await page.locator('text=Error al cargar usuarios').isVisible().catch(() => false);
    
    expect(has403Error || hasErrorMessage).toBe(true);
  });
});

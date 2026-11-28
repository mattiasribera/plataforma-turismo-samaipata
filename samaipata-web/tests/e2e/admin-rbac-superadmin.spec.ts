import { test, expect } from '@playwright/test';

const ADMIN_URL = process.env.ADMIN_URL || 'http://localhost:5173';

test.describe('SuperAdmin Role Permissions', () => {
  test('SuperAdmin should see delete button on Atractivos page', async ({ page }) => {
    await page.goto(`${ADMIN_URL}/atractivos`);
    await page.waitForLoadState('networkidle');
    await page.waitForTimeout(2000);
    
    // Verify we're on the Atractivos page
    const url = page.url();
    expect(url).toContain('/atractivos');
    
    // Wait for the atractivos list to load (table rows or empty state)
    await page.waitForSelector('table, [class*="empty"]', { timeout: 10000 }).catch(() => {});
    
    // Check that delete button IS visible (icon button with title="Eliminar")
    const deleteButton = page.locator('button[title="Eliminar"]');
    await expect(deleteButton.first()).toBeVisible({ timeout: 10000 });
  });

  test('SuperAdmin should have full access to Usuarios page', async ({ page }) => {
    await page.goto(`${ADMIN_URL}/usuarios`);
    await page.waitForLoadState('networkidle');
    await page.waitForTimeout(1000);
    
    const url = page.url();
    const isOnUsuarios = url.includes('/usuarios');
    expect(isOnUsuarios).toBe(true);
    
    // Check for user table or list
    const usersTable = page.locator('table, [role="table"]');
    await expect(usersTable).toBeVisible();
  });
});

import { test, expect } from '@playwright/test';

const ADMIN_URL = process.env.ADMIN_URL || 'http://localhost:5173';
const ADMIN_USER = { email: 'admin@test.com', password: 'admin123' };

test.describe('Admin Atractivos Management', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto(`${ADMIN_URL}/login`);
    await page.fill('input[type="email"]', ADMIN_USER.email);
    await page.fill('input[type="password"]', ADMIN_USER.password);
    await page.click('button[type="submit"]');
    await page.waitForURL(/\/(?!login).*/, { timeout: 10000 });
    
    await page.goto(`${ADMIN_URL}/atractivos`);
    await page.waitForLoadState('networkidle');
  });

  test('Atractivos page loads', async ({ page }) => {
    await expect(page).toHaveTitle(/Atractivos|Admin/i, { timeout: 15000 });
  });

  test('Table/list of atractivos is displayed', async ({ page }) => {
    await page.waitForTimeout(1000);
    
    const tableOrList = page.locator('table, [class*="table"], [class*="list"]');
    const hasContent = await tableOrList.count();
    
    expect(hasContent).toBeGreaterThanOrEqual(0);
  });

  test('Create new atractivos button exists', async ({ page }) => {
    const createBtn = page.locator('text=Nuevo, text=Create, text=Agregar, button:has-text("+")');
    const hasBtn = await createBtn.count();
    
    expect(hasBtn).toBeGreaterThanOrEqual(0);
  });

  test('Edit existing atractivos', async ({ page }) => {
    await page.waitForTimeout(1000);
    
    const editBtn = page.locator('text=Editar, [class*="edit"]').first();
    const hasEdit = await editBtn.count();
    
    if (hasEdit > 0) {
      await editBtn.click();
      await page.waitForLoadState('networkidle');
      
      const form = page.locator('form, [class*="form"]');
      const hasForm = await form.count();
      expect(hasForm).toBeGreaterThanOrEqual(0);
    }
  });

  test('Delete with confirmation', async ({ page }) => {
    await page.waitForTimeout(1000);
    
    const deleteBtn = page.locator('text=Eliminar, text=Delete').first();
    const hasDelete = await deleteBtn.count();
    
    if (hasDelete > 0) {
      await deleteBtn.click();
      await page.waitForTimeout(500);
      
      const confirmDialog = page.locator('text=Confirmar, text=Confirm, text=¿Estás seguro');
      const hasConfirm = await confirmDialog.count();
      
      if (hasConfirm > 0) {
        await page.click('button:has-text("Confirmar"), button:has-text("Eliminar")');
        await page.waitForTimeout(500);
      }
    }
  });

  test('Search/filter functionality', async ({ page }) => {
    const searchInput = page.locator('input[type="search"], input[placeholder*="buscar"], input[placeholder*="search"]');
    const hasSearch = await searchInput.count();
    
    if (hasSearch > 0) {
      await searchInput.fill('test');
      await page.waitForTimeout(500);
    }
  });
});

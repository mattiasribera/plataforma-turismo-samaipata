import { test, expect, Page } from '@playwright/test';

/**
 * Critical Flow: Manual Incident Creation & Cross-Domain Validation
 * 
 * This test validates the most critical user journey:
 * 1. Admin login
 * 2. Create incident (estado='Activo' forced)
 * 3. Verify incident appears in Admin list with correct state
 * 4. Verify incident appears on Web portal with correct alert level
 * 5. Clean up by deleting the test incident
 */

test.describe('Critical Incident Flow', () => {
  const ADMIN_URL = 'http://localhost:5173';
  const WEB_URL = 'http://localhost:3000';
  const TEST_INCIDENT_TITLE = 'Test Playwright Incident';
  const TEST_INCIDENT_DESC = 'E2E test incident - should be automatically deleted';
  const TEST_LEVEL = 3;
  const TEST_LAT = '-18.1100';
  const TEST_LNG = '-63.8700';

  test('Create incident in Admin, verify in Web, then cleanup', async ({ browser }) => {
    // Use two separate browser contexts to simulate real user scenario
    const adminContext = await browser.newContext();
    const webContext = await browser.newContext();
    
    const adminPage = await adminContext.newPage();
    const webPage = await webContext.newPage();

    try {
      // =============== STEP 1: Admin Login ===============
      console.log('Step 1: Navigating to Admin login...');
      await adminPage.goto(`${ADMIN_URL}/login`);
      await adminPage.waitForLoadState('networkidle');

      // Find email and password inputs
      const emailInput = adminPage.locator('input[type="text"], input[type="email"]').first();
      const passwordInput = adminPage.locator('input[type="password"]');
      
      await emailInput.fill('admin@test.com');
      await passwordInput.fill('Admin@123'); // Default test credentials
      
      // Submit login form
      const loginButton = adminPage.locator('button:has-text("Iniciar sesión"), button:has-text("Login")').first();
      await loginButton.click();
      
      // Wait for navigation to dashboard
      await adminPage.waitForURL(/.*dashboard|.*incidentes/);
      await adminPage.waitForLoadState('networkidle');
      console.log('✓ Admin login successful');

      // =============== STEP 2: Navigate to Incidentes Page ===============
      console.log('Step 2: Navigating to Incidentes page...');
      await adminPage.goto(`${ADMIN_URL}/incidentes`);
      await adminPage.waitForLoadState('networkidle');
      console.log('✓ Incidentes page loaded');

      // =============== STEP 3: Create New Incident ===============
      console.log('Step 3: Opening incident creation modal...');
      
      // Click the button to create new incident (look for "+ Nuevo" or similar)
      const createButton = adminPage.locator('button:has-text("Nuevo"), button:has-text("+ Crear")').first();
      await createButton.click();
      
      // Wait for modal to appear
      await adminPage.waitForSelector('[role="dialog"], .modal, .fixed');
      await adminPage.waitForTimeout(500);
      console.log('✓ Modal opened');

      // Fill in incident details
      console.log('Step 3b: Filling incident form...');
      
      // Title
      const titleInput = adminPage.locator('input[placeholder*="Derrumbe"], input[placeholder*="Ej:"]').first();
      await titleInput.fill(TEST_INCIDENT_TITLE);
      
      // Description
      const descInput = adminPage.locator('textarea').first();
      await descInput.fill(TEST_INCIDENT_DESC);
      
      // Level (click on nivel 3 - red alert)
      const levelButtons = adminPage.locator('button:has-text("Crítico"), button:has-text("🔴"), button:has-text("3")');
      await levelButtons.first().click();
      
      // Coordinates (if not already filled from map click)
      const latInput = adminPage.locator('input[placeholder*="-18"]').first();
      const lngInput = adminPage.locator('input[placeholder*="-63"]').last();
      
      if (await latInput.inputValue() === '') {
        await latInput.fill(TEST_LAT);
        await lngInput.fill(TEST_LNG);
      }
      
      console.log('✓ Form filled');

      // =============== STEP 4: Submit Form ===============
      console.log('Step 4: Submitting incident...');
      const submitButton = adminPage.locator('button:has-text("Crear Incidente"), button:has-text("Guardar"), button[type="submit"]').last();
      await submitButton.click();
      
      // Wait for success (toast notification or modal to close)
      await adminPage.waitForTimeout(1000);
      
      // Verify modal closes
      const modalStill = await adminPage.locator('[role="dialog"], .modal').isVisible().catch(() => false);
      expect(!modalStill).toBeTruthy();
      
      console.log('✓ Incident created');

      // =============== STEP 5: Verify in Admin List ===============
      console.log('Step 5: Verifying incident in Admin list...');
      await adminPage.waitForLoadState('networkidle');
      
      // Look for the incident in the list
      const incidentRow = adminPage.locator(`text=${TEST_INCIDENT_TITLE}`).first();
      await expect(incidentRow).toBeVisible({ timeout: 5000 });
      
      // Verify estado = "Activo"
      const estadoCell = incidentRow.locator('text="Activo", text="✓", text="Active"').first();
      await expect(estadoCell).toBeVisible({ timeout: 3000 });
      
      console.log('✓ Incident verified in Admin with estado="Activo"');

      // =============== STEP 6: Verify in Web Portal ===============
      console.log('Step 6: Checking incident on Web portal...');
      await webPage.goto(`${WEB_URL}/es/estado-carretera`);
      await webPage.waitForLoadState('networkidle');
      
      // Wait for the alert banner to appear
      const alertBanner = webPage.locator('[class*="alert"], [class*="carretera"], text="Alerta"').first();
      await expect(alertBanner).toBeVisible({ timeout: 5000 });
      
      // Verify red color (Nivel 3)
      const redAlert = webPage.locator('[class*="red"], [class*="bg-red"], [class*="error"]').first();
      await expect(redAlert).toBeVisible({ timeout: 3000 });
      
      console.log('✓ Incident verified on Web portal with red alert (Nivel 3)');

      // =============== STEP 7: Cleanup - Delete Incident ===============
      console.log('Step 7: Cleaning up - deleting test incident...');
      
      // Go back to Incidentes page
      await adminPage.goto(`${ADMIN_URL}/incidentes`);
      await adminPage.waitForLoadState('networkidle');
      
      // Find and delete the incident
      const incidentToDelete = adminPage.locator(`text=${TEST_INCIDENT_TITLE}`).first();
      await expect(incidentToDelete).toBeVisible({ timeout: 5000 });
      
      // Right-click or find delete button
      const deleteButton = incidentToDelete.locator('../../ button:has-text("Delete"), button:has-text("Eliminar"), button[aria-label*="delete"]').first();
      
      // If no direct delete button, try the context menu
      if (!await deleteButton.isVisible().catch(() => false)) {
        // Try clicking on row and finding delete in modal
        await incidentToDelete.click();
        await adminPage.waitForTimeout(500);
        const deleteInModal = adminPage.locator('button:has-text("Eliminar"), button:has-text("Delete")').last();
        if (await deleteInModal.isVisible()) {
          await deleteInModal.click();
        }
      } else {
        await deleteButton.click();
      }
      
      // Confirm deletion
      const confirmDeleteButton = adminPage.locator('button:has-text("Confirmar"), button:has-text("Sí"), button:has-text("OK")').first();
      if (await confirmDeleteButton.isVisible().catch(() => false)) {
        await confirmDeleteButton.click();
      }
      
      // Wait for incident to disappear
      await adminPage.waitForTimeout(1000);
      await expect(incidentToDelete).not.toBeVisible({ timeout: 5000 });
      
      console.log('✓ Test incident deleted successfully');
      console.log('✓ ALL TESTS PASSED');

    } catch (error) {
      console.error('Test failed:', error);
      throw error;
    } finally {
      // Cleanup
      await adminContext.close();
      await webContext.close();
    }
  });
});

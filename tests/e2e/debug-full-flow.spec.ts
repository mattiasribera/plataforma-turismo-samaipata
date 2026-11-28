import { test } from '@playwright/test';

test('Debug: Full flow inspection', async ({ browser }) => {
  const context = await browser.newContext();
  const page = await context.newPage();

  try {
    // 1. Login
    console.log('\n=== STEP 1: LOGIN ===');
    await page.goto('http://localhost:5173/login', { waitUntil: 'networkidle' });
    
    const emailInput = page.locator('input[type="email"]');
    const passwordInput = page.locator('input[type="password"]');
    const loginButton = page.locator('button');
    
    console.log('Email input visible:', await emailInput.isVisible());
    console.log('Password input visible:', await passwordInput.isVisible());
    console.log('Login button text:', await loginButton.textContent());
    
    if (await emailInput.isVisible()) {
      console.log('Filling email...');
      await emailInput.fill('admin@test.com');
      await passwordInput.fill('Admin@123');
      await loginButton.click();
      await page.waitForTimeout(3000);
    }
    
    // 2. Check current page
    console.log('\n=== STEP 2: AFTER LOGIN ===');
    const currentUrl = page.url();
    console.log('Current URL:', currentUrl);
    console.log('Page title:', await page.title());
    
    // 3. Navigate to incidentes
    if (!currentUrl.includes('/incidentes')) {
      console.log('Navigating to /incidentes');
      await page.goto('http://localhost:5173/incidentes', { waitUntil: 'networkidle' });
      await page.waitForTimeout(2000);
    }
    
    console.log('\n=== STEP 3: INCIDENTES PAGE ===');
    console.log('Current URL:', page.url());
    
    // Count UI elements
    const allButtons = await page.locator('button').count();
    const allSelects = await page.locator('select').count();
    const allInputs = await page.locator('input').count();
    const allTextareas = await page.locator('textarea').count();
    
    console.log('Total buttons:', allButtons);
    console.log('Total selects:', allSelects);
    console.log('Total inputs:', allInputs);
    console.log('Total textareas:', allTextareas);
    
    // Try to find create button
    const buttons = page.locator('button');
    for (let i = 0; i < Math.min(10, allButtons); i++) {
      const text = await buttons.nth(i).textContent();
      console.log(`  Button ${i}: "${text}"`);
    }
    
    // Look for any visible modal or form
    const modals = await page.locator('[class*="modal"], [class*="dialog"], [role="dialog"]').count();
    console.log('Modals/Dialogs visible:', modals);
    
    // Try clicking on map area to create incident
    console.log('\n=== STEP 4: TRY MAP INTERACTION ===');
    const mapContainers = await page.locator('[class*="map"]').count();
    console.log('Map containers found:', mapContainers);
    
    if (mapContainers > 0) {
      const mapElement = page.locator('[class*="map"]').first();
      const mapVisible = await mapElement.isVisible();
      console.log('First map container visible:', mapVisible);
      
      if (mapVisible) {
        // Get bounding box
        const box = await mapElement.boundingBox();
        if (box) {
          console.log('Map bounding box:', box);
          // Try clicking in the middle
          await page.click('[class*="map"]', {
            position: { x: box.width / 2, y: box.height / 2 },
            button: 'right'
          });
          await page.waitForTimeout(1000);
        }
      }
    }
    
    // Check if modal opened
    const dialogAfterClick = await page.locator('[role="dialog"]').count();
    console.log('Dialogs after map click:', dialogAfterClick);
    
  } catch (error) {
    console.error('Error:', error);
  } finally {
    await context.close();
  }
});

import { test } from '@playwright/test';

test('Debug: Inspect Admin UI elements', async ({ browser }) => {
  const context = await browser.newContext();
  const page = await context.newPage();

  try {
    // Navigate to login
    await page.goto('http://localhost:5173/login', { waitUntil: 'networkidle' });
    
    console.log('\n=== LOGIN PAGE ===');
    console.log('All inputs:', await page.locator('input').count());
    console.log('Email input (type=email):', await page.locator('input[type="email"]').count());
    console.log('Password input:', await page.locator('input[type="password"]').count());
    console.log('All buttons:', await page.locator('button').count());
    
    // Get HTML of login form
    const loginForm = await page.locator('form').innerHTML();
    console.log('Login form HTML (first 500 chars):', loginForm.substring(0, 500));
    
  } finally {
    await context.close();
  }
});

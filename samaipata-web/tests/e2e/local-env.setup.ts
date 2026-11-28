import { test as setup } from '@playwright/test';

setup('configure local environment', async ({}) => {
  process.env.BASE_URL = process.env.BASE_URL || 'http://localhost:3000';
  process.env.ADMIN_URL = process.env.ADMIN_URL || 'http://localhost:5173';
  process.env.API_URL = process.env.API_URL || 'http://localhost:50629/api';
  
  console.log('Local environment configured:');
  console.log(`  BASE_URL: ${process.env.BASE_URL}`);
  console.log(`  ADMIN_URL: ${process.env.ADMIN_URL}`);
  console.log(`  API_URL: ${process.env.API_URL}`);
});

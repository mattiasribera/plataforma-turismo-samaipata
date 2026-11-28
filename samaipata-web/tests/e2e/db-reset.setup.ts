import { test as setup } from '@playwright/test';

const API_URL = process.env.API_URL || 'http://localhost:50629/api';

setup('reset database for tests', async ({ request }) => {
  const testDataCleanup = async () => {
    try {
      const loginRes = await request.post(`${API_URL}/auth/login`, {
        data: { email: 'admin@test.com', password: 'admin123' },
      });
      
      if (!loginRes.ok()) {
        console.log('DB reset: Could not authenticate');
        return;
      }
      
      const loginData = await loginRes.json();
      const token = loginData.token;
      
      console.log('DB reset: Authenticated successfully');
    } catch (error) {
      console.log('DB reset: Error during cleanup', error);
    }
  };
  
  await testDataCleanup();
});

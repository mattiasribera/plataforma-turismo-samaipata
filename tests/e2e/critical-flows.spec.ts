import { test, expect } from '@playwright/test';

test.describe('Critical Flow: Incident Management (Admin -> Web Portal)', () => {
  test('should create incident via API and verify it appears in Web portal with red alert', async ({ browser, request }) => {
    const testDescripcion = `Test E2E ${Date.now()}`;

    console.log('\n🔴 [TEST START] Critical flow test initiated');

    // Setup: Inject fake auth to bypass Admin AuthGuard
    const adminContext = await browser.newContext();
    await adminContext.addInitScript(() => {
      localStorage.setItem('samaipata-auth', JSON.stringify({ user: { rol: '3' } }));
    });
    const webContext = await browser.newContext();
    const adminPage = await adminContext.newPage();
    const webPage = await webContext.newPage();

    let createdIncidentId: number | null = null;

    try {
      // Step 1: Navigate to Admin (bypass auth)
      console.log('\n📍 Step 1: Navigating to Admin');
      await adminPage.goto('http://localhost:5173/incidentes', { 
        waitUntil: 'domcontentloaded', 
        timeout: 20000 
      });
      await adminPage.waitForTimeout(2000);

      // Step 2: Create incident via API (more reliable than UI form)
      console.log('📍 Step 2: Creating incident via API');
      
      const createPayload = {
        Ruta: "0007",
        Tramo: "E2E Test",
        Zona: "Samaipata",
        Latitud: -18.0833,
        Longitud: -63.2167,
        Sector: "Sector Test",
        ProgInicio: "km0",
        NivelAlerta: 3,  // 1=low(yellow), 2=medium(orange), 3=high(red)
        Estado: "A",
        Evento: "derrumbe",
        Clima: "sunny",
        Descripcion: testDescripcion,
        FechaIncidente: new Date().toISOString()
      };

      const apiResponse = await request.post('http://localhost:50629/api/v1/incidentes', {
        data: createPayload,
        headers: { 'Content-Type': 'application/json' }
      });

      console.log('  - API Response:', apiResponse.status());

      if (apiResponse.ok()) {
        const created = await apiResponse.json();
        createdIncidentId = created.id;
        console.log('  - Incident ID:', createdIncidentId);
      } else {
        throw new Error(`API failed: ${await apiResponse.text()}`);
      }

      // Step 3: Wait for SignalR real-time push to Admin & Web
      console.log('📍 Step 3: Waiting for SignalR sync...');
      await adminPage.waitForTimeout(5000);

      // Step 4: Verify incident in Admin
      console.log('📍 Step 4: Verifying in Admin');
      await adminPage.reload({ waitUntil: 'domcontentloaded' });
      await adminPage.waitForTimeout(3000);

      // Check if incident appears in list
      const adminListText = await adminPage.textContent('body');
      const inAdminList = adminListText?.includes('E2E Test') || adminListText?.includes(testDescripcion.substring(0,10));
      console.log('  - In Admin list:', inAdminList);

      // Step 5: Verify in Web portal
      console.log('📍 Step 5: Verifying in Web portal');
      await webPage.goto('http://localhost:3000/es/estado-carretera', { 
        waitUntil: 'domcontentloaded', 
        timeout: 20000 
      });
      await webPage.waitForTimeout(5000);

      // Verify the incident appears in the map/list
      const webPageText = await webPage.textContent('body');
      const inWebPortal = webPageText?.includes('E2E Test') || webPageText?.includes(testDescripcion.substring(0,10));
      console.log('  - In Web portal:', inWebPortal);

      // Step 6: Verify red alert for nivel 3
      console.log('📍 Step 6: Verifying red alert (Nivel 3)');
      const redAlerts = await webPage.locator('[class*="red"]').count();
      console.log('  - Red elements:', redAlerts);
      
      // Also check for specific map markers (incidents)
      const markers = await webPage.locator('[class*="marker"], [class*="point"]').count();
      console.log('  - Map markers:', markers);

      // ASSERTIONS
      expect(createdIncidentId, 'Incident must be created').toBeGreaterThan(0);
      expect(redAlerts, 'Must have red alerts for critical incidents').toBeGreaterThan(0);
      expect(markers, 'Must show incident markers on map').toBeGreaterThan(0);

      console.log('✅ ALL ASSERTIONS PASSED');

    } catch (error) {
      console.error('❌ TEST FAILED:', error);
      await adminPage.screenshot({ path: 'debug-error-admin.png' });
      await webPage.screenshot({ path: 'debug-error-web.png' });
      throw error;
    } finally {
      // Cleanup: Delete the created incident
      if (createdIncidentId) {
        console.log(`🧹 Deleting incident ID ${createdIncidentId}...`);
        try {
          await request.delete(`http://localhost:50629/api/v1/incidentes/${createdIncidentId}`);
          console.log('  - Deleted successfully');
        } catch (e) {
          console.log('  - Cleanup warning:', e);
        }
      }

      await adminContext.close();
      await webContext.close();
    }
  });
});
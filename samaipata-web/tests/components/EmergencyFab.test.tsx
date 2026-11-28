import { render, screen } from '@testing-library/react';
import { EmergencyFab } from '@/components/shared/EmergencyFab';

describe('EmergencyFab', () => {
  it('exposes an accessible name and a touch target of at least 44px', () => {
    render(<EmergencyFab />);
    const button = screen.getByRole('button', { name: 'Emergencias' });
    // w-14/h-14 = 56px, above the 44px WCAG 2.5.5 target size
    expect(button.className).toContain('w-14');
    expect(button.className).toContain('h-14');
  });

  it('sits above the mobile bottom navigation and keeps the desktop position', () => {
    render(<EmergencyFab />);
    const button = screen.getByRole('button', { name: 'Emergencias' });
    // The mobile BottomNav is ~100px tall (+ safe area); the FAB must clear it below md
    expect(button.className).toContain('bottom-[calc(6.75rem+var(--sai-bottom,0px))]');
    expect(button.className).toContain('md:bottom-6');
    expect(button.className).not.toMatch(/(^|\s)bottom-6(\s|$)/);
  });
});

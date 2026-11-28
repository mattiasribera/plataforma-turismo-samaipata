/**
 * Z-Index Constants - Hero Section
 *
 * Centralized z-index management to avoid magic numbers and conflicts.
 * Use these constants throughout the application for consistent layering.
 *
 * Layer Structure (from bottom to top):
 * 0   - Base/Background
 * 10  - Primary overlay (darkening)
 * 20  - Secondary overlay (gradient)
 * 50  - Main content
 * 60  - Floating widgets
 * 100+ - Global modals, toasts, popovers
 */

export const Z_INDEX = {
  // Hero Section
  HERO_SLIDER: 0,
  HERO_OVERLAY_PRIMARY: 10,
  HERO_OVERLAY_SECONDARY: 20,
  HERO_CONTENT: 50,
  HERO_WIDGET: 60,

  // Global
  DROPDOWN: 40,
  STICKY_HEADER: 45,
  FLOATING_WIDGET: 60,
  MODAL_BACKDROP: 100,
  MODAL: 101,
  TOAST: 110,
  TOOLTIP: 120,
} as const;

export type ZIndexKey = keyof typeof Z_INDEX;

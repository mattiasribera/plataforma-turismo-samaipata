/**
 * WhatsApp link helpers.
 *
 * wa.me only accepts the full international number as digits (no "+", spaces
 * or dashes). Entities without a real number must not render a WhatsApp CTA,
 * so these helpers return null instead of falling back to a fake number.
 */

const BOLIVIA_COUNTRY_CODE = '591';
const LOCAL_NUMBER_LENGTH = 8;
const MIN_INTERNATIONAL_LENGTH = BOLIVIA_COUNTRY_CODE.length + LOCAL_NUMBER_LENGTH;

/** Placeholder values such as "+59100000000" or "00000000". */
const PLACEHOLDER_PATTERN = /^(591)?0+$/;

/**
 * Normalizes a phone number to the digits-only international format used by
 * wa.me. 8-digit local numbers get the Bolivian country code. Returns null for
 * empty, placeholder or too-short values.
 */
export function normalizeWhatsAppNumber(phone: string | null | undefined): string | null {
  if (!phone) return null;

  const digits = phone.replace(/\D/g, '');
  if (!digits || PLACEHOLDER_PATTERN.test(digits)) return null;

  const international = digits.length === LOCAL_NUMBER_LENGTH ? `${BOLIVIA_COUNTRY_CODE}${digits}` : digits;
  return international.length >= MIN_INTERNATIONAL_LENGTH ? international : null;
}

/** Builds a wa.me link with a prefilled message, or null when there is no real number. */
export function buildWhatsAppLink(phone: string | null | undefined, message: string): string | null {
  const number = normalizeWhatsAppNumber(phone);
  if (!number) return null;
  return `https://wa.me/${number}?text=${encodeURIComponent(message)}`;
}

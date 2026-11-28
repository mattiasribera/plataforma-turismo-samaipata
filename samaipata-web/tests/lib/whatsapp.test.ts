import { buildWhatsAppLink, normalizeWhatsAppNumber } from '@/lib/whatsapp';

describe('normalizeWhatsAppNumber', () => {
  it('strips non-digits from an international number', () => {
    expect(normalizeWhatsAppNumber('+591 777-88999')).toBe('59177788999');
  });

  it('prefixes the Bolivian country code to 8-digit local numbers', () => {
    expect(normalizeWhatsAppNumber('77788999')).toBe('59177788999');
  });

  it.each([undefined, null, '', '   ', '+'])('returns null for empty value %p', (value) => {
    expect(normalizeWhatsAppNumber(value)).toBeNull();
  });

  it.each(['+59100000000', '59100000000', '00000000'])('returns null for placeholder %p', (value) => {
    expect(normalizeWhatsAppNumber(value)).toBeNull();
  });

  it.each(['123', '+591 123', '1234567'])('returns null for too-short number %p', (value) => {
    expect(normalizeWhatsAppNumber(value)).toBeNull();
  });
});

describe('buildWhatsAppLink', () => {
  it('builds a wa.me link with digits only and an encoded message', () => {
    expect(buildWhatsAppLink('+591 77788999', 'Hola, ¿info?')).toBe(
      `https://wa.me/59177788999?text=${encodeURIComponent('Hola, ¿info?')}`
    );
  });

  it('returns null when the number is the placeholder', () => {
    expect(buildWhatsAppLink('+59100000000', 'Hola')).toBeNull();
  });

  it('returns null when the number is missing', () => {
    expect(buildWhatsAppLink(undefined, 'Hola')).toBeNull();
  });
});

/**
 * Server-side HTML sanitizer.
 * No jsdom dependency — safe for Vercel serverless.
 * Strips <script>, event handlers, javascript: URIs, and other XSS vectors
 * while preserving safe content tags.
 */
const SAFE_TAGS = new Set([
  'p', 'br', 'b', 'i', 'u', 'em', 'strong', 'small', 'sub', 'sup',
  'ul', 'ol', 'li', 'dl', 'dt', 'dd',
  'h1', 'h2', 'h3', 'h4', 'h5', 'h6',
  'blockquote', 'pre', 'code', 'hr',
  'div', 'span', 'section',
  'a', 'img',
  'table', 'thead', 'tbody', 'tr', 'th', 'td',
  'mark',
]);

const SAFE_ATTRS = new Set([
  'href', 'src', 'alt', 'title', 'width', 'height',
  'class', 'id', 'style', 'target', 'rel',
  'lang', 'dir', 'align', 'valign',
]);

export function sanitizeHtml(html: string): string {
  return html
    // Remove <script> blocks entirely
    .replace(/<script\b[^>]*>[\s\S]*?<\/script\s*>/gi, '')
    // Remove </?style> blocks
    .replace(/<style\b[^>]*>[\s\S]*?<\/style\s*>/gi, '')
    // Remove event handlers (onclick, onload, etc.)
    .replace(/\s+on\w+\s*=\s*(?:"[^"]*"|'[^']*'|[^\s>]+)/gi, '')
    // Remove javascript: in href/src
    .replace(/(href|src)\s*=\s*(?:"|')\s*javascript\s*:/gi, '$1=""')
    // Strip dangerous tags
    .replace(/<\/?([a-zA-Z][a-zA-Z0-9]*)\b[^>]*>/gi, (match, tag) => {
      const lower = tag.toLowerCase();
      if (SAFE_TAGS.has(lower)) {
        // Only keep safe attributes
        if (match.startsWith('</')) return match;
        return match.replace(/\s*([a-zA-Z-]+)\s*=\s*(?:"[^"]*"|'[^']*')/gi, (attrMatch, attrName) => {
          return SAFE_ATTRS.has(attrName.toLowerCase()) ? attrMatch : '';
        });
      }
      // Encode dangerous tags as text
      return match
        .replace(/</g, '&lt;')
        .replace(/>/g, '&gt;');
    })
    .trim();
}

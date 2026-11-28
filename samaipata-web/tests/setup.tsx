import '@testing-library/jest-dom';

// Mock next/navigation
vi.mock('next/navigation', () => ({
  useRouter: () => ({ push: vi.fn(), replace: vi.fn(), back: vi.fn() }),
  usePathname: () => '/',
  useSearchParams: () => new URLSearchParams(),
}));

// Mock next/image
vi.mock('next/image', () => ({
  default: (props: any) => {
    const { fill, priority, ...rest } = props;
    return <img {...rest} />;
  },
}));

// Mock next/link
vi.mock('next/link', () => ({
  default: ({ children, ...props }: any) => <a {...props}>{children}</a>,
}));

// Mock framer-motion (passthrough, sin animacion)
vi.mock('framer-motion', () => ({
  motion: new Proxy({}, {
    get: () => (props: any) => {
      const { initial, animate, exit, whileInView, whileHover, viewport, transition, layout, layoutId, onMouseEnter, onMouseLeave, ...rest } = props;
      return rest.children || <div {...rest} />;
    },
  }),
  AnimatePresence: (props: any) => props.children,
  useInView: () => true,
  useScroll: () => ({ scrollYProgress: { useTransform: () => ({ get: () => 0 }) } }),
  useTransform: () => ({ get: () => 0 }),
}));

// Mock window.matchMedia
Object.defineProperty(window, 'matchMedia', {
  writable: true,
  value: vi.fn().mockImplementation((query: string) => ({
    matches: false,
    media: query,
    onchange: null,
    addListener: vi.fn(),
    removeListener: vi.fn(),
    addEventListener: vi.fn(),
    removeEventListener: vi.fn(),
    dispatchEvent: vi.fn(),
  })),
});

// Mock IntersectionObserver
vi.stubGlobal('IntersectionObserver', vi.fn(() => ({
  observe: vi.fn(),
  unobserve: vi.fn(),
  disconnect: vi.fn(),
})));

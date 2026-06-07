import type { Config } from 'tailwindcss';

const config: Config = {
  content: [
    './pages/**/*.{js,ts,jsx,tsx,mdx}',
    './components/**/*.{js,ts,jsx,tsx,mdx}',
    './app/**/*.{js,ts,jsx,tsx,mdx}',
  ],
  darkMode: 'class',
  theme: {
    extend: {
      colors: {
        // CSS-var–backed design tokens — use as bg-page, text-muted, border-border, etc.
        page:      'var(--color-bg-page)',
        card:      'var(--color-bg-card)',
        elevated:  'var(--color-bg-elevated)',
        'text-primary': 'var(--color-text-primary)',
        'text-muted':   'var(--color-text-muted)',
        accent:    'var(--color-accent)',
        'accent-success':     'var(--color-accent-success)',
        'accent-warning':     'var(--color-accent-warning)',
        'accent-destructive': 'var(--color-accent-destructive)',
        border:    'var(--color-border)',
        // Legacy surface aliases kept for backward compat
        surface: {
          DEFAULT:  'var(--color-bg-page)',
          card:     'var(--color-bg-card)',
          elevated: 'var(--color-bg-elevated)',
          border:   'var(--color-border)',
        },
      },
      animation: {
        'slide-in':  'slideIn 0.25s ease-out',
        'pulse-dot': 'pulseDot 1.2s ease-in-out infinite',
      },
      keyframes: {
        slideIn: {
          '0%':   { opacity: '0', transform: 'translateY(8px)' },
          '100%': { opacity: '1', transform: 'translateY(0)' },
        },
        pulseDot: {
          '0%, 100%': { opacity: '1' },
          '50%':      { opacity: '0.3' },
        },
      },
      borderRadius: {
        // Align with design system spec
        tag:   '4px',
        btn:   '8px',
        card:  '12px',
        full:  '9999px',
      },
      boxShadow: {
        sm: 'var(--shadow-sm)',
        md: 'var(--shadow-md)',
      },
    },
  },
  plugins: [],
};
export default config;

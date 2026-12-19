import type { Config } from 'tailwindcss'

export default {
  content: ['./index.html', './src/**/*.{ts,tsx}'],
  theme: {
    extend: {
      colors: {
        // Paleta sólida baseada na logo HL Soft (Azul Royal, Ciano, Prata Metálico e Grafite)
        'hl-blue': {
          DEFAULT: '#0048D9',
          hover: '#0038AD',
          soft: '#E6EEFF',
          text: '#003399',
        },
        'hl-cyan': {
          DEFAULT: '#0099FF',
          hover: '#007ACC',
          soft: '#E0F2FE',
          text: '#0369A1',
        },
        'hl-silver': {
          DEFAULT: '#64748B',
          light: '#E2E8F0',
          surface: '#F1F5F9',
          dark: '#334155',
        },
        // Tokens NexOpera mapeados para o esquema de cores sólido da HL Soft
        'nex-accent': {
          DEFAULT: '#0048D9',
          hover: '#0038AD',
          soft: '#E6EEFF',
          text: '#003399',
        },
        'nex-yellow': {
          DEFAULT: '#0099FF',
          hover: '#007ACC',
          soft: '#E0F2FE',
          text: '#0369A1',
        },
        'nex-dark': {
          DEFAULT: '#0B1324',
          surface: '#162036',
          border: '#24324D',
          muted: '#475569',
        },
      },
      fontFamily: {
        sans: ['Inter', 'system-ui', '-apple-system', 'sans-serif'],
      },
    },
  },
  plugins: [],
} satisfies Config

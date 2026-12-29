import react from '@vitejs/plugin-react';
import { defineConfig } from 'vitest/config';

export default defineConfig({
  plugins: [react()],
  server: {
    // The browser only talks to this address, so the backend needs no CORS.
    proxy: { '/api': process.env.BACKEND_URL ?? 'http://localhost:5102' },
  },
  test: { environment: 'jsdom', setupFiles: './src/test-setup.ts' },
});

import react from '@vitejs/plugin-react'
import path from 'node:path'
import { defineConfig } from 'vite'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  resolve: {
    alias: {
      '@': path.resolve(import.meta.dirname, 'src'),
    },
  },
  // The admin panel takes Vite's default 5173, so both apps can run side by side.
  server: { port: 5174, strictPort: true },
  preview: { port: 4174, strictPort: true },
})

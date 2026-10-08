import react from '@vitejs/plugin-react'
import path from 'node:path'
import { defineConfig, loadEnv } from 'vite'

// https://vite.dev/config/
export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), '')

  // Without it every AdminApi request silently goes to the dev server's own origin.
  if (!env.VITE_FIXTURES_API_URL) {
    throw new Error('VITE_FIXTURES_API_URL is not set. Define it in .env or .env.local.')
  }

  return {
    plugins: [react()],
    resolve: {
      alias: {
        '@': path.resolve(import.meta.dirname, 'src'),
      },
    },
  }
})

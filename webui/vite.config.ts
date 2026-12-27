import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'
import tailwindcss from '@tailwindcss/vite'

// The app is loaded from a local folder by the Windows app (WebView2), so every path is relative.
export default defineConfig({
  base: './',
  plugins: [react(), tailwindcss()],
  build: { outDir: 'dist', target: 'chrome110', sourcemap: false, chunkSizeWarningLimit: 900 },
})

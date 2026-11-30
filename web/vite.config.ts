import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

export default defineConfig({
  plugins: [react()],
  server: {
    // Permite abrir DashGo por el túnel https (para probar en teléfonos con GPS).
    allowedHosts: ['.trycloudflare.com'],
    proxy: {
      '/api': {
        target: 'http://localhost:8080',
        changeOrigin: true,
        // Le dice a la API la IP real de quien llama, para el límite de peticiones por IP.
        xfwd: true,
      },
    },
  },
})
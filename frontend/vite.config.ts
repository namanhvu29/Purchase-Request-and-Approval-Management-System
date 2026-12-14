import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

// Khi chạy trên máy, chuyển /api và /health sang backend ASP.NET Core ở cổng 5080,
// nên không cần cấu hình CORS cho localhost.
export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    proxy: {
      '/api': 'http://localhost:5080',
      '/health': 'http://localhost:5080',
    },
  },
})

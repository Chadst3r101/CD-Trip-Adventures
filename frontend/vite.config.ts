import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

const API = process.env.API_URL ?? 'http://localhost:5080';

export default defineConfig({
  plugins: [react()],
  server: {
    // host:true binds 0.0.0.0 so a phone on the same Wi-Fi can reach the dev server.
    host: true,
    port: 5173,
    proxy: { '/api': { target: API, changeOrigin: true } },
  },
  build: {
    // Ship straight into the API's wwwroot so one process serves the whole app.
    outDir: '../backend/DavandChad.Api/wwwroot',
    emptyOutDir: true,
  },
});

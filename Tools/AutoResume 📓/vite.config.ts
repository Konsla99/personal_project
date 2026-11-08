import react from '@vitejs/plugin-react';
import { resolve } from 'node:path';
import { defineConfig } from 'vitest/config';
import { createLocalResumeSourcesPlugin } from './src/features/import/local-source-server.ts';
import { loadLocalSourceConfig } from './src/features/import/local-source-config.ts';

const { sources: localSources } = loadLocalSourceConfig();
const localSiteUrls = resolve(process.cwd(), 'site-urls.local.json');

export default defineConfig({
  plugins: [react(), createLocalResumeSourcesPlugin(localSources, localSiteUrls)],
  server: {
    host: 'localhost',
    port: 4173,
    strictPort: true,
  },
  preview: {
    host: 'localhost',
    port: 4173,
    strictPort: true,
  },
  test: {
    environment: 'jsdom',
    globals: true,
  },
});

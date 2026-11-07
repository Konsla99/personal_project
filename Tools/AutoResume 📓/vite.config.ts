import react from '@vitejs/plugin-react';
import { resolve } from 'node:path';
import { defineConfig } from 'vitest/config';
import { createLocalResumeSourcesPlugin } from './src/features/import/local-source-server.ts';

const localSources = [
  { sourceLabel: 'Konsla99 · 일반 이력서', filePath: 'D:\\git_hub_repository\\Konsla99.git.io\\portfolio_input.md' },
  { sourceLabel: 'Konsla99 · AI 특화 이력서', filePath: 'D:\\git_hub_repository\\Konsla99.git.io\\other_input.md' },
  { sourceLabel: 'AI PPT 로컬 대체본 · 일반 이력서', filePath: 'D:\\AI\\ppt\\input\\portfolio_input.md' },
  { sourceLabel: 'AI PPT 로컬 대체본 · AI 특화 이력서', filePath: 'D:\\AI\\ppt\\input\\portfolio_AI_input.md' },
];
const localSiteUrls = resolve(process.cwd(), 'site-urls.local.json');

export default defineConfig({
  plugins: [react(), createLocalResumeSourcesPlugin(localSources, localSiteUrls)],
  server: {
    host: 'localhost',
    port: 4173,
    strictPort: true,
  },
  preview: {
    host: '127.0.0.1',
    port: 4173,
    strictPort: true,
  },
  test: {
    environment: 'jsdom',
    globals: true,
  },
});

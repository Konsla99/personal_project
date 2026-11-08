import { readFile, stat } from 'node:fs/promises';
import { basename } from 'node:path';
import type { PreviewServer, Plugin, ViteDevServer } from 'vite';
import { normalizeSiteUrlOverrides } from '../sites/catalog.ts';
import type { LocalResumeSource } from './local-source-config.ts';

type ViteHttpServer = Pick<ViteDevServer, 'middlewares'> | Pick<PreviewServer, 'middlewares'>;

interface LocalRequestHeaders {
  headers: { host?: string; origin?: string };
}

interface JsonResponse {
  setHeader: (name: string, value: string) => unknown;
}

function isAllowedLocalRequest(request: LocalRequestHeaders) {
  const host = request.headers.host ?? '';
  const origin = request.headers.origin;
  return ['localhost:4173', '127.0.0.1:4173'].includes(host) &&
    (!origin || ['http://localhost:4173', 'http://127.0.0.1:4173'].includes(origin));
}

function setJsonHeaders(response: JsonResponse) {
  response.setHeader('Content-Type', 'application/json; charset=utf-8');
  response.setHeader('Cache-Control', 'no-store, max-age=0');
  response.setHeader('X-Content-Type-Options', 'nosniff');
}

function registerSourceEndpoint(server: ViteHttpServer, sources: readonly LocalResumeSource[]) {
  server.middlewares.use('/__autoresume/sources', (request, response, next) => {
    if (request.url?.split('?')[0] !== '/' || request.method !== 'GET') {
      next();
      return;
    }

    if (!isAllowedLocalRequest(request)) {
      response.statusCode = 403;
      response.end('Local AutoResume origin required.');
      return;
    }

    if (sources.length === 0) {
      response.statusCode = 404;
      setJsonHeaders(response);
      response.end(JSON.stringify({ error: '지정된 Markdown 파일이 없습니다. 앱에서 각 파일을 직접 선택해 주세요.' }));
      return;
    }

    Promise.all(sources.map(async (source) => {
      const [text, metadata] = await Promise.all([
        readFile(source.filePath, 'utf8'),
        stat(source.filePath),
      ]);
      return { sourceLabel: source.sourceLabel, fileName: basename(source.filePath), lastModified: metadata.mtimeMs, text };
    })).then((sourceResults) => {
      response.statusCode = 200;
      setJsonHeaders(response);
      response.end(JSON.stringify(sourceResults));
    }).catch(() => {
      response.statusCode = 404;
      setJsonHeaders(response);
      response.end(JSON.stringify({ error: '지정된 Markdown 파일을 읽지 못했습니다. 앱에서 각 파일을 직접 선택해 주세요.' }));
    });
  });
}

function registerSiteUrlEndpoint(server: ViteHttpServer, siteUrlsPath: string) {
  server.middlewares.use('/__autoresume/site-urls', (request, response, next) => {
    if (request.url?.split('?')[0] !== '/' || request.method !== 'GET') {
      next();
      return;
    }

    if (!isAllowedLocalRequest(request)) {
      response.statusCode = 403;
      response.end('Local AutoResume origin required.');
      return;
    }

    readFile(siteUrlsPath, 'utf8').then((contents) => {
      let parsed: unknown;
      try {
        parsed = JSON.parse(contents.replace(/^\uFEFF/, ''));
      } catch {
        parsed = {};
      }
      response.statusCode = 200;
      setJsonHeaders(response);
      response.end(JSON.stringify(normalizeSiteUrlOverrides(parsed)));
    }).catch(() => {
      response.statusCode = 200;
      setJsonHeaders(response);
      response.end('{}');
    });
  });
}

export function createLocalResumeSourcesPlugin(sources: readonly LocalResumeSource[], siteUrlsPath?: string): Plugin {
  return {
    name: 'autoresume-local-source-import',
    configureServer(server) {
      registerSourceEndpoint(server, sources);
      if (siteUrlsPath) registerSiteUrlEndpoint(server, siteUrlsPath);
    },
    configurePreviewServer(server) {
      registerSourceEndpoint(server, sources);
      if (siteUrlsPath) registerSiteUrlEndpoint(server, siteUrlsPath);
    },
  };
}

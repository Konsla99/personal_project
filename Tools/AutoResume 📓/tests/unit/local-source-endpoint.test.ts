import { resolve } from 'node:path';
import type { PreviewServer, Plugin } from 'vite';
import { describe, expect, it } from 'vitest';
import { createLocalResumeSourcesPlugin } from '../../src/features/import/local-source-server';

interface TestRequest {
  url?: string;
  method?: string;
  headers: { host?: string; origin?: string };
}

interface TestResponse {
  statusCode: number;
  headers: Record<string, string>;
  body: string;
  setHeader: (name: string, value: string) => void;
  end: (body?: string) => void;
}

type TestMiddleware = (request: TestRequest, response: TestResponse, next: () => void) => void;

function registerPreviewMiddleware(sources: Array<{ sourceLabel: string; filePath: string }>) {
  const registrations: Array<{ route: string; handler: TestMiddleware }> = [];
  const plugin = createLocalResumeSourcesPlugin(sources);
  const hook = plugin.configurePreviewServer as Plugin['configurePreviewServer'];
  const configure = typeof hook === 'function' ? hook : hook?.handler;
  if (!configure) throw new Error('Preview middleware hook is not configured.');

  const server = {
    middlewares: {
      use: (route: string, handler: TestMiddleware) => registrations.push({ route, handler }),
    },
  } as unknown as PreviewServer;
  Reflect.apply(configure, {}, [server]);
  const registration = registrations[0];
  if (!registration) throw new Error('Source middleware was not registered.');
  return registration;
}

function registerPreviewRoute(
  sources: Array<{ sourceLabel: string; filePath: string }>,
  siteUrlsPath: string,
  route: string,
) {
  const registrations: Array<{ route: string; handler: TestMiddleware }> = [];
  const plugin = createLocalResumeSourcesPlugin(sources, siteUrlsPath);
  const hook = plugin.configurePreviewServer as Plugin['configurePreviewServer'];
  const configure = typeof hook === 'function' ? hook : hook?.handler;
  if (!configure) throw new Error('Preview middleware hook is not configured.');
  const server = {
    middlewares: {
      use: (registeredRoute: string, handler: TestMiddleware) => registrations.push({ route: registeredRoute, handler }),
    },
  } as unknown as PreviewServer;
  Reflect.apply(configure, {}, [server]);
  return registrations.find((registration) => registration.route === route) ?? null;
}

function makeResponse() {
  let complete!: () => void;
  const done = new Promise<void>((resolveDone) => { complete = resolveDone; });
  const response: TestResponse = {
    statusCode: 0,
    headers: {},
    body: '',
    setHeader(name, value) { this.headers[name.toLowerCase()] = value; },
    end(body = '') { this.body = body; complete(); },
  };
  return { response, done };
}

async function dispatch(handler: TestMiddleware, request: TestRequest) {
  const { response, done } = makeResponse();
  let passedToNext = false;
  handler(request, response, () => { passedToNext = true; });
  if (!passedToNext) await done;
  return { response, passedToNext };
}

const fixturePath = resolve(process.cwd(), 'tests/fixtures/autoresume-source.md');
const siteUrlsFixturePath = resolve(process.cwd(), 'tests/fixtures/site-urls.synthetic.json');

describe('local resume source endpoint', () => {
  it('asks for manual file selection when no local source config is present', async () => {
    const { handler } = registerPreviewMiddleware([]);
    const { response } = await dispatch(handler, {
      url: '/',
      method: 'GET',
      headers: { host: 'localhost:4173', origin: 'http://localhost:4173' },
    });

    expect(response.statusCode).toBe(404);
    expect(response.headers['cache-control']).toBe('no-store, max-age=0');
    expect(JSON.parse(response.body)).toEqual({ error: '지정된 Markdown 파일이 없습니다. 앱에서 각 파일을 직접 선택해 주세요.' });
  });

  it('serves local source metadata with no-store headers from the preview server', async () => {
    const { route, handler } = registerPreviewMiddleware([{ sourceLabel: 'Fixture source', filePath: fixturePath }]);
    const { response, passedToNext } = await dispatch(handler, {
      url: '/',
      method: 'GET',
      headers: { host: 'localhost:4173', origin: 'http://localhost:4173' },
    });

    expect(route).toBe('/__autoresume/sources');
    expect(passedToNext).toBe(false);
    expect(response.statusCode).toBe(200);
    expect(response.headers['cache-control']).toBe('no-store, max-age=0');
    expect(response.headers['x-content-type-options']).toBe('nosniff');
    expect(JSON.parse(response.body)).toEqual([{
      sourceLabel: 'Fixture source',
      fileName: 'autoresume-source.md',
      lastModified: expect.any(Number),
      text: '# Local import fixture\nsynthetic fixture content\n',
    }]);
  });

  it('rejects an external request origin before returning source text', async () => {
    const { handler } = registerPreviewMiddleware([{ sourceLabel: 'Fixture source', filePath: fixturePath }]);
    const { response, passedToNext } = await dispatch(handler, {
      url: '/',
      method: 'GET',
      headers: { host: 'localhost:4173', origin: 'https://external.example' },
    });

    expect(passedToNext).toBe(false);
    expect(response.statusCode).toBe(403);
    expect(response.body).not.toContain('synthetic fixture content');
  });

  it('rejects a non-local source host before attempting to read source files', async () => {
    const missingSourcePath = resolve(process.cwd(), 'tests/fixtures/missing-private-source.md');
    const { handler } = registerPreviewMiddleware([{ sourceLabel: 'Private source', filePath: missingSourcePath }]);
    const { response, passedToNext } = await dispatch(handler, {
      url: '/',
      method: 'GET',
      headers: { host: 'external.example', origin: 'https://external.example' },
    });

    expect(passedToNext).toBe(false);
    expect(response.statusCode).toBe(403);
  });

  it.each([
    { url: '/unexpected', method: 'GET' },
    { url: '/', method: 'POST' },
  ])('passes unsupported path/method to the next middleware', async ({ url, method }) => {
    const { handler } = registerPreviewMiddleware([{ sourceLabel: 'Fixture source', filePath: fixturePath }]);
    const { response, passedToNext } = await dispatch(handler, {
      url,
      method,
      headers: { host: 'localhost:4173', origin: 'http://localhost:4173' },
    });

    expect(passedToNext).toBe(true);
    expect(response.statusCode).toBe(0);
    expect(response.body).toBe('');
  });

  it('serves valid per-site edit URLs from the local-only runtime config', async () => {
    const registration = registerPreviewRoute([], siteUrlsFixturePath, '/__autoresume/site-urls');
    expect(registration?.route).toBe('/__autoresume/site-urls');
    if (!registration) return;

    const { response, passedToNext } = await dispatch(registration.handler, {
      url: '/',
      method: 'GET',
      headers: { host: 'localhost:4173', origin: 'http://localhost:4173' },
    });

    expect(passedToNext).toBe(false);
    expect(response.statusCode).toBe(200);
    expect(response.headers['cache-control']).toBe('no-store, max-age=0');
    expect(JSON.parse(response.body)).toEqual({
      jobkorea: 'https://www.jobkorea.co.kr/User/Resume/Edit?RNo=fixture',
      saramin: 'https://www.saramin.co.kr/zf_user/member/resume-manage/edit?res_idx=fixture',
      catch: 'https://www.catch.co.kr/Member/Resume/fixture',
      remember: 'https://profile.rememberapp.co.kr/',
      wanted: 'https://www.wanted.co.kr/cv/fixture',
    });
  });

  it('rejects a non-local host before reading the private site URL config', async () => {
    const missingConfigPath = resolve(process.cwd(), 'tests/fixtures/missing-private-site-urls.json');
    const registration = registerPreviewRoute([], missingConfigPath, '/__autoresume/site-urls');
    expect(registration?.route).toBe('/__autoresume/site-urls');
    if (!registration) return;

    const { response, passedToNext } = await dispatch(registration.handler, {
      url: '/',
      method: 'GET',
      headers: { host: 'external.example', origin: 'https://external.example' },
    });

    expect(passedToNext).toBe(false);
    expect(response.statusCode).toBe(403);
  });
});

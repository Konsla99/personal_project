export const POLICY_STATUS = Object.freeze({
  jobkorea: 'user-directed',
  saramin: 'user-directed',
  catch: 'user-directed',
  remember: 'user-directed',
  wanted: 'permission-required',
});

export const SITE_HOSTS = Object.freeze({
  jobkorea: ['www.jobkorea.co.kr'],
  saramin: ['www.saramin.co.kr'],
  catch: ['www.catch.co.kr'],
  remember: ['profile.rememberapp.co.kr'],
  wanted: ['www.wanted.co.kr'],
});

export function allowedSiteUrl(siteId, rawUrl) {
  if (!Object.hasOwn(SITE_HOSTS, siteId)) return false;
  try {
    const url = new URL(rawUrl);
    return url.protocol === 'https:' && SITE_HOSTS[siteId].includes(url.hostname);
  } catch {
    return false;
  }
}

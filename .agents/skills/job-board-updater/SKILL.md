---
name: job-board-updater
description: Use when the user asks to collect, refresh, verify, classify, or update job postings in APP/job-board/data/jobs.json from named job sites using browser computer use.
---

# Job Board Updater

Use this workflow to refresh the job board from approved public job sources. Keep source permissions, factual accuracy, and the distinction between source content and the site's own editorial notes visible in every update.

## Before opening a source

1. Read `APP/job-board/AGENTS.md`, `APP/job-board/data/source-policy.json`, and `APP/job-board/data/jobs.json`.
2. Match each requested site to an entry in `source-policy.json`. Proceed only when `automationAccess` is `authorized`. `postingMetadataReuse` covers posting facts such as title, company, location, requirements, and deadline; `editorialSummaryReuse` covers displayed summaries; `imageReuse` covers images; and `commercialUse` must be `authorized` before enabling ads on content from that source.
3. Treat a missing entry or any `pending` status as not authorized. Do not browse the site through computer use to collect postings, add or refresh its records, or embed its images. Report the source and the missing permission. A URL supplied by the user is not evidence of permission to automate collection or republish content.
4. Set a permission field to `authorized` only after explicit written permission or a clear license covers that exact use. Record the date, evidence URL, and scope for automated access, metadata, summaries, images, and commercial use separately. A general permission to view or link to a page does not authorize every other use.
5. If a source has `automationAccess: "blocked_without_prior_consent"`, do not access it through computer use, APIs, HTTP requests, browser developer tools, or another automated method. Continue only after explicit permission is recorded with its scope, date, and evidence in `source-policy.json`.

Current source decisions:

| Source | Current decision | Evidence |
|---|---|---|
| IN THIS WORK | Pending for automation, metadata, summaries, images, and commercial use | Homepage shows `© All rights reserved`; no separate reuse permission was confirmed. |
| Saramin | Automated access is blocked without prior explicit consent | The company-member terms prohibit automated database access and collection without prior consent. |

The user-provided screenshots may inform category and filter design. They do not authorize collecting or republishing source postings.

## Browser collection workflow

When a source is authorized, use the available `computer-use:computer-use` skill and browser UI to navigate the source's visible search and job detail pages. The requested workflow is computer use, so do not substitute APIs, `fetch`, `curl`, hidden endpoints, direct HTML parsing, or a database export. Do not bypass sign-in, CAPTCHA, rate limits, or access controls. If a page blocks access or requires an unapproved account, stop for that source.

For each candidate:

1. Record the source URL, source name, and the date checked in Asia/Seoul.
2. Confirm the title, company, role, industry, location, career level, stated years of experience, employment type, deadline, and status from the visible source page. Check the official application page separately. Never submit an application, create an account, or send a form.
3. Save only fields allowed by the source policy. Use `null` for unstated years or deadlines. Use `미확인` when status cannot be confirmed; absence from a search result is not proof that a job has closed.
4. Write a short, independent editorial summary. Do not reproduce paragraphs or make a near-copy by changing a few words. Keep the source facts and the site's own preparation advice distinct.
5. Add only independently authored or permission-cleared resources. Keep their title, type, URL, and source. Do not copy article text, images, or company branding unless the relevant reuse permission is authorized.

## Update `jobs.json`

- Use `APP/job-board/data/jobs.json` as the only job-content source of truth.
- De-duplicate by normalized source URL first, then compare company and title. Update an existing record when it is the same posting; preserve its stable `id` and unrelated fields.
- Use only existing industry and occupation categories when they fit. Add a category only when the posting cannot be classified accurately with the current vocabulary.
- Keep `sourceUrl` as the original posting and `applyUrl` as the direct official application page when available. Do not replace one with a search-results page.
- Set `verifiedAt` to the actual review date. Never infer a deadline, years of experience, or open status.
- Keep `contentRightsStatus` and `media.rightsStatus` as `pending` until explicit reuse scope and evidence are recorded. Do not embed a pending image. Link to the source page instead.
- Do not change advertising settings, publish the site, deploy a database, or contact a source owner as part of a refresh.

## Report the result

Return a compact change report with:

1. Sources checked and skipped, including the reason for each skipped source.
2. Postings added, updated, unchanged, or needing a manual decision.
3. Any missing fields or permission evidence.
4. The files changed.

If no source is authorized, leave `jobs.json` unchanged and report that the update is waiting for source permission.

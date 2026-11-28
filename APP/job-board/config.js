// Provider settings stay isolated from job-board data and UI.
// ads.js loads AdSense only after approval, publisher ID and ad-unit IDs are set.
window.CAREER_MAP_CONFIG = Object.freeze({
  ads: { enabled: false, provider: "adsense", publisherId: "", slots: { listingTop: "", listingBottom: "", detail: "" } },
  dataUrl: "./data/jobs.json",
  communityApi: { base: "/api" }
});

const placements = {
  "listing-top": "listingTop",
  "listing-bottom": "listingBottom",
  detail: "detail"
};

function ready() {
  return new Promise(resolve => {
    if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", resolve, { once: true });
    else resolve();
  });
}

function refresh() {
  const ads = window.CAREER_MAP_CONFIG?.ads;
  if (!ads?.enabled || ads.provider !== "adsense" || !/^ca-pub-\d+$/.test(ads.publisherId || "")) return;

  const targets = [...document.querySelectorAll(".ad-slot[data-ad-placement]")].flatMap(container => {
    const key = placements[container.dataset.adPlacement];
    const slotId = key ? ads.slots?.[key] : "";
    if (!slotId || !/^\d+$/.test(slotId) || container.dataset.adInitialized === "true") return [];

    const unit = document.createElement("ins");
    unit.className = "adsbygoogle";
    unit.style.display = "block";
    unit.dataset.adClient = ads.publisherId;
    unit.dataset.adSlot = slotId;
    unit.dataset.adFormat = "auto";
    unit.dataset.fullWidthResponsive = "true";
    container.replaceChildren(unit);
    container.hidden = false;
    container.dataset.adInitialized = "true";
    return [unit];
  });

  if (!targets.length) return;
  if (!document.querySelector('script[data-career-map-ads="true"]')) {
    const script = document.createElement("script");
    script.async = true;
    script.crossOrigin = "anonymous";
    script.dataset.careerMapAds = "true";
    script.src = `https://pagead2.googlesyndication.com/pagead/js/adsbygoogle.js?client=${encodeURIComponent(ads.publisherId)}`;
    document.head.append(script);
  }

  window.adsbygoogle = window.adsbygoogle || [];
  for (const _target of targets) {
    try { window.adsbygoogle.push({}); }
    catch { /* Leave the slot empty if the approved provider script is unavailable. */ }
  }
}

window.CAREER_MAP_ADS = Object.freeze({ refresh });
ready().then(refresh);

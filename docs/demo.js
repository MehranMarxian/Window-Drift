const repositoryFallback = "https://github.com/mehranmarxian/Window-Drift";

function resolveRepositoryUrl() {
  const hostMatch = window.location.hostname.match(/^([^.]+)\.github\.io$/i);
  const repositoryName = window.location.pathname.split("/").filter(Boolean)[0];

  if (hostMatch && repositoryName) {
    return `https://github.com/${hostMatch[1]}/${repositoryName}`;
  }

  return repositoryFallback;
}

const repositoryUrl = resolveRepositoryUrl();
document.querySelectorAll(".repo-link").forEach((link) => {
  link.href = repositoryUrl;
});
document.querySelectorAll(".release-link").forEach((link) => {
  link.href = `${repositoryUrl}/releases/latest`;
});

const desktop = document.querySelector("#desktop-demo");
const windows = [...document.querySelectorAll(".demo-window")];
const reduceMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;

const movers = windows.map((element, index) => ({
  element,
  x: 0,
  y: 0,
  vx: (index % 2 === 0 ? 1 : -1) * Number(element.dataset.speed),
  vy: (index === 1 ? 1 : -1) * Number(element.dataset.speed) * 0.62
}));

let previousTime = performance.now();

function animate(time) {
  const elapsed = Math.min((time - previousTime) / 16.67, 2);
  previousTime = time;

  movers.forEach((mover) => {
    mover.x += mover.vx * elapsed;
    mover.y += mover.vy * elapsed;

    const bounds = desktop.getBoundingClientRect();
    const windowBounds = mover.element.getBoundingClientRect();
    const maxX = Math.max(10, bounds.width * 0.055);
    const maxY = Math.max(8, bounds.height * 0.055);

    if (mover.x <= -maxX || mover.x >= maxX) {
      mover.x = Math.max(-maxX, Math.min(maxX, mover.x));
      mover.vx *= -1;
    }

    if (mover.y <= -maxY || mover.y >= maxY) {
      mover.y = Math.max(-maxY, Math.min(maxY, mover.y));
      mover.vy *= -1;
    }

    if (windowBounds.width > 0) {
      mover.element.style.transform = `translate3d(${mover.x}px, ${mover.y}px, 0)`;
    }
  });

  requestAnimationFrame(animate);
}

if (!reduceMotion && desktop) {
  requestAnimationFrame(animate);
}

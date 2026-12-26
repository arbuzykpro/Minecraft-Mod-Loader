// ---------- Background image fallback ----------
(function () {
  const bg = document.getElementById('bgImage');
  if (!bg) return;
  const img = new Image();
  img.src = 'assets/mc-bg.webp';
  img.onerror = () => { bg.style.display = 'none'; };
  img.onload = () => { bg.style.opacity = '0.55'; };
})();

// ---------- Loading screen ----------
window.addEventListener('load', () => {
  setTimeout(() => {
    const loader = document.getElementById('loader');
    if (loader) loader.classList.add('hidden');
  }, 1200);
});

// ---------- Custom cursor ----------
(function () {
  const cursor = document.getElementById('cursor');
  const dot = document.getElementById('cursorDot');
  if (!cursor || !dot) return;
  let mx = 0, my = 0, cx = 0, cy = 0;
  document.addEventListener('mousemove', e => { mx = e.clientX; my = e.clientY; });
  function loop() {
    cx += (mx - cx) * 0.15;
    cy += (my - cy) * 0.15;
    cursor.style.left = cx + 'px';
    cursor.style.top = cy + 'px';
    dot.style.left = mx + 'px';
    dot.style.top = my + 'px';
    requestAnimationFrame(loop);
  }
  loop();
  document.querySelectorAll('a, button, .btn, .feature, .stat, .step').forEach(el => {
    el.addEventListener('mouseenter', () => { cursor.style.width = '44px'; cursor.style.height = '44px'; cursor.style.background = 'rgba(61,181,74,0.1)'; });
    el.addEventListener('mouseleave', () => { cursor.style.width = '20px'; cursor.style.height = '20px'; cursor.style.background = 'transparent'; });
  });
})();

// ---------- Floating 3D cubes ----------
(function () {
  const field = document.getElementById('cubeField');
  if (!field) return;
  const N = 12;
  for (let i = 0; i < N; i++) {
    const cube = document.createElement('div');
    cube.className = 'cube';
    cube.style.left = (Math.random() * 100) + 'vw';
    cube.style.animationDuration = (12 + Math.random() * 18) + 's';
    cube.style.animationDelay = (-Math.random() * 25) + 's';
    cube.innerHTML = '<div class="cube-face front"></div><div class="cube-face back"></div><div class="cube-face right"></div><div class="cube-face left"></div><div class="cube-face top"></div><div class="cube-face bottom"></div>';
    field.appendChild(cube);
  }
})();

// ---------- Particles ----------
(function () {
  const box = document.getElementById('particles');
  if (!box) return;
  const colors = ['#3db54a', '#5cff7a', '#7c5cff', '#00e5ff', '#ff5c9d'];
  const N = 50;
  for (let i = 0; i < N; i++) {
    const p = document.createElement('div');
    p.className = 'particle';
    const size = 2 + Math.random() * 6;
    p.style.width = size + 'px';
    p.style.height = size + 'px';
    p.style.left = Math.random() * 100 + 'vw';
    p.style.background = colors[Math.floor(Math.random() * colors.length)];
    p.style.boxShadow = '0 0 12px ' + p.style.background;
    p.style.animationDuration = (6 + Math.random() * 12) + 's';
    p.style.animationDelay = (-Math.random() * 18) + 's';
    p.style.opacity = (0.3 + Math.random() * 0.6).toFixed(2);
    box.appendChild(p);
  }
})();

// ---------- Mouse-tracking tilt on cards ----------
(function () {
  document.querySelectorAll('.tilt').forEach(card => {
    card.addEventListener('mousemove', e => {
      const rect = card.getBoundingClientRect();
      const x = (e.clientX - rect.left) / rect.width - 0.5;
      const y = (e.clientY - rect.top) / rect.height - 0.5;
      card.style.transform = `perspective(800px) rotateY(${x * 12}deg) rotateX(${-y * 12}deg) translateZ(10px)`;
      // update glow position
      card.style.setProperty('--mx', (x * 100 + 50) + '%');
      card.style.setProperty('--my', (y * 100 + 50) + '%');
    });
    card.addEventListener('mouseleave', () => {
      card.style.transform = '';
    });
  });
  // Feature cards glow tracking
  document.querySelectorAll('.feature').forEach(card => {
    card.addEventListener('mousemove', e => {
      const rect = card.getBoundingClientRect();
      const x = ((e.clientX - rect.left) / rect.width) * 100;
      const y = ((e.clientY - rect.top) / rect.height) * 100;
      card.style.setProperty('--mx', x + '%');
      card.style.setProperty('--my', y + '%');
    });
  });
})();

// ---------- Scroll progress bar ----------
(function () {
  const bar = document.getElementById('scrollProgress');
  if (!bar) return;
  window.addEventListener('scroll', () => {
    const scrollTop = window.scrollY;
    const docHeight = document.documentElement.scrollHeight - window.innerHeight;
    const pct = docHeight > 0 ? (scrollTop / docHeight) * 100 : 0;
    bar.style.width = pct + '%';
  });
})();

// ---------- Mobile nav ----------
function closeMobileNav() {
  document.getElementById('hamburger').classList.remove('active');
  document.getElementById('mobileNav').classList.remove('active');
}
(function () {
  const hb = document.getElementById('hamburger');
  const mn = document.getElementById('mobileNav');
  if (!hb || !mn) return;
  hb.addEventListener('click', () => {
    hb.classList.toggle('active');
    mn.classList.toggle('active');
  });
})();

// ---------- Scroll reveal ----------
function setupReveal() {
  const io = new IntersectionObserver((entries) => {
    entries.forEach(e => {
      if (e.isIntersecting) {
        e.target.classList.add('visible');
        io.unobserve(e.target);
      }
    });
  }, { threshold: 0.12 });
  document.querySelectorAll('.reveal').forEach(el => io.observe(el));
}

// ---------- Version / Download wiring ----------
async function loadVersion() {
  try {
    const res = await fetch('version.json', { cache: 'no-store' });
    if (!res.ok) throw new Error('no version.json');
    const v = await res.json();
    applyVersion(v);
  } catch (e) {
    console.warn('version.json not loaded:', e);
  }
}

function applyVersion(v) {
  if (v.version) {
    const badge = document.getElementById('versionBadge');
    if (badge) badge.textContent = 'v' + v.version;
  }
  if (v.downloadUrl) {
    document.querySelectorAll('#downloadBtn, #downloadBtn2').forEach(a => {
      a.href = v.downloadUrl;
      a.setAttribute('download', '');
    });
  }
  if (v.fileSize) {
    const fs = document.getElementById('fileSize');
    if (fs) fs.textContent = v.fileSize;
  }
  if (v.changelog && Array.isArray(v.changelog)) {
    const box = document.getElementById('changelogBox');
    if (box) {
      box.innerHTML = v.changelog.map(c => `
        <div class="changelog-item">
          <div class="changelog-head">
            <span class="changelog-version">v${escapeHtml(c.version)}</span>
            <span class="changelog-date">${escapeHtml(c.date)}</span>
          </div>
          <ul>${(c.items || []).map(i => `<li>${escapeHtml(i)}</li>`).join('')}</ul>
        </div>
      `).join('');
    }
  }
}

function escapeHtml(s) {
  return String(s).replace(/[&<>"']/g, ch => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[ch]));
}

// ---------- 3D parallax on hero ----------
(function () {
  const hero = document.querySelector('.hero');
  if (!hero) return;
  document.addEventListener('mousemove', e => {
    const x = (e.clientX / window.innerWidth - 0.5) * 2;
    const y = (e.clientY / window.innerHeight - 0.5) * 2;
    hero.style.transform = `perspective(1000px) rotateY(${x * 3}deg) rotateX(${-y * 3}deg)`;
  });
})();

// ---------- Magnetic buttons ----------
(function () {
  document.querySelectorAll('.btn').forEach(btn => {
    btn.addEventListener('mousemove', e => {
      const rect = btn.getBoundingClientRect();
      const x = e.clientX - rect.left - rect.width / 2;
      const y = e.clientY - rect.top - rect.height / 2;
      btn.style.transform = `translate(${x * 0.2}px, ${y * 0.2}px)`;
    });
    btn.addEventListener('mouseleave', () => {
      btn.style.transform = '';
    });
  });
})();

loadVersion();
setupReveal();
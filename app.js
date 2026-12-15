/**
 * Windows 11 Analog Clock Widgets - Client Renderer & Controller
 * Supports 8 vector SVG themes, per-clock IANA time zones, custom labels,
 * cached Intl formatters / DOM refs, and dual mode (browser canvas or WebView2 widget).
 */
(() => {
  'use strict';

  const STORAGE_KEY = 'win11_modern_clocks_v1';

  const THEMES = [
    { id: 'Glass', label: 'Glassmorphism' },
    { id: 'Neon', label: 'Modern Neon' },
    { id: 'SwissLight', label: 'Swiss Minimalist Light' },
    { id: 'TitaniumChrono', label: 'Titanium Chronograph' },
    { id: 'PastelClay', label: 'Pastel Claymorphism' },
    { id: 'ClassicLuxury', label: 'Classic Luxury Gold' },
    { id: 'RetroPilot', label: 'Retro Pilot' },
    { id: 'MinimalFrosted', label: 'Minimal Frosted White' }
  ];

  const ACCENT_PALETTE = [
    { name: 'Cyan', hex: '#38BDF8' },
    { name: 'Neon Violet', hex: '#A855F7' },
    { name: 'Rose', hex: '#F43F5E' },
    { name: 'Emerald', hex: '#34D399' },
    { name: 'Gold', hex: '#EAB308' },
    { name: 'Tangerine', hex: '#F97316' },
    { name: 'Swiss Red', hex: '#DC2626' },
    { name: 'Ice White', hex: '#F8FAFC' }
  ];

  const BG_PALETTE = [
    { name: 'Theme Default', hex: '' },
    { name: 'Clay Base', hex: '#F0F4F9' },
    { name: 'Clay Blue', hex: '#DBEAFE' },
    { name: 'Clay Mint', hex: '#DCFCE7' },
    { name: 'Clay Lavender', hex: '#F3E8FF' },
    { name: 'Clay Cyan', hex: '#CFFAFE' },
    { name: 'Clay Amber', hex: '#FEF3C7' },
    { name: 'Clay Rose', hex: '#FFE4E6' },
    { name: 'Midnight Navy', hex: '#0F172A' },
    { name: 'Charcoal Dark', hex: '#18181B' },
    { name: 'Deep Obsidian', hex: '#090D16' }
  ];

  const QUICK_TIMEZONES = [
    { label: 'Local System Time', id: Intl.DateTimeFormat().resolvedOptions().timeZone, city: '' },
    { label: 'Tehran (IRST)', id: 'Asia/Tehran', city: 'TEHRAN' },
    { label: 'Dubai (GST)', id: 'Asia/Dubai', city: 'DUBAI' },
    { label: 'London (GMT/BST)', id: 'Europe/London', city: 'LONDON' },
    { label: 'Berlin (CET/CEST)', id: 'Europe/Berlin', city: 'BERLIN' },
    { label: 'New York (EST/EDT)', id: 'America/New_York', city: 'NYC' },
    { label: 'Tokyo (JST)', id: 'Asia/Tokyo', city: 'TOKYO' },
    { label: 'UTC', id: 'UTC', city: 'UTC' }
  ];

  const SIZES = [
    { label: 'Small (160 px)', value: 160 },
    { label: 'Medium (220 px)', value: 220 },
    { label: 'Large (280 px)', value: 280 },
    { label: 'Extra Large (340 px)', value: 340 }
  ];

  const OPACITIES = [
    { label: '100%', value: 1.0 },
    { label: '85%', value: 0.85 },
    { label: '70%', value: 0.70 },
    { label: '50%', value: 0.50 }
  ];

  const stage = document.getElementById('desktop-stage');
  const contextMenu = document.getElementById('context-menu');
  const addClockBtn = document.getElementById('add-clock-btn');
  const tzModal = document.getElementById('tz-modal');
  const tzLabelInput = document.getElementById('tz-label-input');
  const tzSearchInput = document.getElementById('tz-search-input');
  const tzList = document.getElementById('tz-list');
  const tzCancelBtn = document.getElementById('tz-cancel-btn');
  const tzApplyBtn = document.getElementById('tz-apply-btn');

  const isDesktopWidget = new URLSearchParams(window.location.search).get('widget') === '1';
  if (isDesktopWidget) {
    document.body.classList.add('widget-mode');
  }

  let clocks = [];
  const clockElements = new Map();
  // Cache DOM child nodes and Intl.DateTimeFormat per clock to avoid per-frame allocations.
  const clockDomRefs = new Map();
  const formatterCache = new Map();
  let activeTzClockId = null;
  let selectedTzInModal = null;
  let loopTimerId = null;
  let loopRafId = null;

  function uid() {
    return Math.random().toString(36).slice(2, 10) + Date.now().toString(36);
  }

  function hexToRgb(hex) {
    const m = /^#?([a-f\d]{2})([a-f\d]{2})([a-f\d]{2})$/i.exec(hex || '');
    return m ? { r: parseInt(m[1], 16), g: parseInt(m[2], 16), b: parseInt(m[3], 16) } : { r: 56, g: 189, b: 248 };
  }

  function isLightColor(hex) {
    const { r, g, b } = hexToRgb(hex);
    return (0.299 * r + 0.587 * g + 0.114 * b) / 255 > 0.58;
  }

  function shade(hex, factor) {
    const { r, g, b } = hexToRgb(hex);
    const clamp = (v) => Math.max(0, Math.min(255, Math.round(v)));
    if (factor >= 0) {
      return `rgb(${clamp(r + (255 - r) * factor)}, ${clamp(g + (255 - g) * factor)}, ${clamp(b + (255 - b) * factor)})`;
    }
    return `rgb(${clamp(r * (1 + factor))}, ${clamp(g * (1 + factor))}, ${clamp(b * (1 + factor))})`;
  }

  function loadClocks() {
    try {
      const raw = localStorage.getItem(STORAGE_KEY);
      if (raw) {
        const parsed = JSON.parse(raw);
        if (Array.isArray(parsed) && parsed.length > 0) {
          return parsed;
        }
      }
    } catch {}
    return [createDefaultClock(0, 'Glass')];
  }

  function createDefaultClock(index, theme = 'Glass') {
    const size = 240;
    const margin = 16;
    const step = size + 16;
    const cols = Math.max(1, Math.floor((window.innerWidth - margin * 2) / step));
    const col = index % cols;
    const row = Math.floor(index / cols);

    return {
      id: uid(),
      theme,
      accent: theme === 'SwissLight' ? '#DC2626' : '#38BDF8',
      bg: '',
      size,
      left: window.innerWidth - size - margin - col * step,
      top: margin + row * step,
      timeZone: Intl.DateTimeFormat().resolvedOptions().timeZone,
      label: '',
      labelMode: 'none', // 'none' | 'timezone' | 'custom'
      labelStyle: 'subtle', // 'subtle' | 'bold'
      showDate: true,
      smoothSeconds: true,
      lockPosition: false,
      opacity: 1.0
    };
  }

  function saveClocks() {
    try {
      localStorage.setItem(STORAGE_KEY, JSON.stringify(clocks));
    } catch {}
  }

  function clampPosition(cfg) {
    const margin = 2;
    const maxX = Math.max(margin, window.innerWidth - cfg.size - margin);
    const maxY = Math.max(margin, window.innerHeight - cfg.size - margin);
    cfg.left = Math.max(margin, Math.min(maxX, cfg.left));
    cfg.top = Math.max(margin, Math.min(maxY, cfg.top));
  }

  function applyCustomBg(dialEl, cfg) {
    if (!cfg.bg) {
      dialEl.style.background = '';
      return;
    }
    const { r, g, b } = hexToRgb(cfg.bg);
    if (cfg.theme === 'Glass' || cfg.theme === 'MinimalFrosted') {
      dialEl.style.background = `radial-gradient(circle at 28% 22%, rgba(${r},${g},${b},0.65) 0%, rgba(${r},${g},${b},0.82) 100%)`;
    } else if (cfg.theme === 'PastelClay') {
      dialEl.style.background = `linear-gradient(145deg, ${shade(cfg.bg, 0.14)} 0%, ${cfg.bg} 55%, ${shade(cfg.bg, -0.07)} 100%)`;
    } else if (cfg.theme === 'SwissLight') {
      dialEl.style.background = `radial-gradient(circle at 32% 28%, ${shade(cfg.bg, 0.08)} 0%, ${cfg.bg} 100%)`;
    } else {
      dialEl.style.background = `radial-gradient(circle at 42% 35%, ${shade(cfg.bg, 0.08)} 0%, ${shade(cfg.bg, -0.25)} 100%)`;
    }
  }

  function buildClockSvg(cfg) {
    const theme = cfg.theme;
    const accent = cfg.accent || '#38BDF8';
    const rgb = hexToRgb(accent);
    const neonSec = accent.toUpperCase() === '#A855F7' ? '#38BDF8' : '#A855F7';
    const neonSecRgb = hexToRgb(neonSec);

    const customIsLight = cfg.bg
      ? isLightColor(cfg.bg)
      : (theme === 'SwissLight' || theme === 'PastelClay' || theme === 'MinimalFrosted');
    const primaryInk = theme === 'ClassicLuxury'
      ? '#E7C675'
      : (customIsLight ? '#0F172A' : '#FFFFFF');
    const mutedInk = theme === 'ClassicLuxury'
      ? 'rgba(231,198,117,0.45)'
      : (customIsLight ? 'rgba(15,23,42,0.45)' : 'rgba(255,255,255,0.45)');

    let out = `<defs>
      <filter id="handShadow-${cfg.id}" x="-30%" y="-30%" width="160%" height="160%">
        <feDropShadow dx="0" dy="2" stdDeviation="2.2" flood-color="#000000" flood-opacity="0.38"/>
      </filter>
      <filter id="secGlow-${cfg.id}" x="-40%" y="-40%" width="180%" height="180%">
        <feDropShadow dx="0" dy="0" stdDeviation="2.5" flood-color="${accent}" flood-opacity="0.8"/>
      </filter>
    </defs>`;

    out += `<circle cx="100" cy="100" r="88" fill="none" stroke="${customIsLight ? 'rgba(15,23,42,0.07)' : 'rgba(255,255,255,0.09)'}" stroke-width="0.9"/>`;

    if (theme === 'PastelClay') {
      for (let i = 0; i < 12; i++) {
        const ang = (i * 30) * Math.PI / 180;
        const isQ = i % 3 === 0;
        const cx = 100 + 80 * Math.sin(ang);
        const cy = 100 - 80 * Math.cos(ang);
        out += `<circle cx="${cx}" cy="${cy}" r="${isQ ? 3.5 : 2.1}" fill="${isQ ? accent : mutedInk}" />`;
      }
    } else if (theme === 'RetroPilot') {
      for (let i = 0; i < 60; i++) {
        const ang = (i * 6) * Math.PI / 180;
        const isMajor = i % 5 === 0;
        const r2 = 88.5;
        const r1 = isMajor ? 77 : 83.5;
        const x1 = 100 + r1 * Math.sin(ang), y1 = 100 - r1 * Math.cos(ang);
        const x2 = 100 + r2 * Math.sin(ang), y2 = 100 - r2 * Math.cos(ang);
        out += `<line x1="${x1}" y1="${y1}" x2="${x2}" y2="${y2}" stroke="${isMajor ? accent : mutedInk}" stroke-width="${isMajor ? 2.2 : 0.9}" stroke-linecap="round" />`;
      }
      // Pilot 12 o'clock triangle + 3/6/9 numerals
      out += `<polygon points="100,26 95,35 105,35" fill="${accent}" />`;
      out += `<text x="166" y="104" text-anchor="middle" font-size="13" font-weight="700" fill="${primaryInk}">3</text>`;
      out += `<text x="100" y="170" text-anchor="middle" font-size="13" font-weight="700" fill="${primaryInk}">6</text>`;
      out += `<text x="34" y="104" text-anchor="middle" font-size="13" font-weight="700" fill="${primaryInk}">9</text>`;
    } else {
      for (let i = 0; i < 60; i++) {
        const ang = (i * 6) * Math.PI / 180;
        const isMajor = i % 5 === 0;
        const r2 = 88.5;
        const r1 = isMajor ? (theme === 'SwissLight' ? 74 : 76.5) : 83;
        const x1 = 100 + r1 * Math.sin(ang), y1 = 100 - r1 * Math.cos(ang);
        const x2 = 100 + r2 * Math.sin(ang), y2 = 100 - r2 * Math.cos(ang);
        const stroke = isMajor
          ? (theme === 'Neon' || theme === 'TitaniumChrono' ? accent : primaryInk)
          : (theme === 'Neon' ? `rgba(${neonSecRgb.r},${neonSecRgb.g},${neonSecRgb.b},0.5)` : mutedInk);
        out += `<line x1="${x1}" y1="${y1}" x2="${x2}" y2="${y2}" stroke="${stroke}" stroke-width="${isMajor ? (theme === 'SwissLight' ? 3 : 2.4) : 0.9}" stroke-linecap="round" />`;
      }
    }

    const displayLabel = cfg.labelMode === 'timezone'
      ? (cfg.timeZone || '').split('/').pop().replace(/_/g, ' ').toUpperCase()
      : (cfg.labelMode === 'none' ? '' : (cfg.label || '').trim().toUpperCase());

    if (displayLabel) {
      const isBold = cfg.labelStyle === 'bold';
      if (isBold) {
        const badgeBg = customIsLight ? 'rgba(15,23,42,0.12)' : 'rgba(255,255,255,0.16)';
        const w = Math.min(116, Math.max(48, displayLabel.length * 6.5 + 16));
        out += `<rect x="${100 - w / 2}" y="58" width="${w}" height="15" rx="7.5" fill="${badgeBg}" />`;
        out += `<text x="100" y="68.3" text-anchor="middle" font-size="8.2" font-weight="800" letter-spacing="0.8" fill="${theme === 'Neon' ? accent : primaryInk}">${displayLabel}</text>`;
      } else {
        out += `<text x="100" y="68" text-anchor="middle" font-size="8.2" font-weight="600" letter-spacing="1.0" fill="${primaryInk}" fill-opacity="0.42">${displayLabel}</text>`;
      }
    }

    if (cfg.showDate) {
      if (theme === 'SwissLight' || theme === 'TitaniumChrono') {
        const boxBg = theme === 'SwissLight' ? (customIsLight ? '#E2E8F0' : 'rgba(255,255,255,0.14)') : '#111318';
        const boxStroke = theme === 'SwissLight' ? '#94A3B8' : '#475569';
        out += `<rect x="135" y="91" width="22" height="18" rx="3.5" fill="${boxBg}" stroke="${boxStroke}" stroke-width="0.9" />`;
        out += `<text class="date-txt" x="146" y="103.5" text-anchor="middle" font-size="10.5" font-weight="700" fill="${primaryInk}"></text>`;
      } else {
        const pillBg = theme === 'Neon' ? `rgba(${rgb.r},${rgb.g},${rgb.b},0.16)` : (customIsLight ? 'rgba(15,23,42,0.08)' : 'rgba(255,255,255,0.14)');
        const pillStroke = theme === 'Neon' ? `rgba(${rgb.r},${rgb.g},${rgb.b},0.55)` : (customIsLight ? 'rgba(15,23,42,0.14)' : 'rgba(255,255,255,0.28)');
        out += `<rect x="72" y="135" width="56" height="17" rx="8.5" fill="${pillBg}" stroke="${pillStroke}" stroke-width="0.8" />`;
        out += `<text class="date-txt" x="100" y="146.5" text-anchor="middle" font-size="8.8" font-weight="600" letter-spacing="0.6" fill="${primaryInk}"></text>`;
      }
    }

    if (theme === 'TitaniumChrono') {
      out += `<circle cx="100" cy="142" r="24" fill="#101217" stroke="#475569" stroke-width="1.2" />`;
      for (let j = 0; j < 12; j++) {
        const a = (j * 30) * Math.PI / 180;
        out += `<line x1="${100 + 18.5 * Math.sin(a)}" y1="${142 - 18.5 * Math.cos(a)}" x2="${100 + 22 * Math.sin(a)}" y2="${142 - 22 * Math.cos(a)}" stroke="#94A3B8" stroke-width="${j % 3 === 0 ? 1.2 : 0.7}" stroke-linecap="round" />`;
      }
      const secColor = accent;
      out += `<path class="sub-sec" d="M 99.3,147 L 99.65,121 L 100,118.5 L 100.35,121 L 100.7,147 Z" fill="${secColor}" />`;
      out += `<circle cx="100" cy="142" r="2.8" fill="${secColor}" />`;
    }

    // Keep hour and minute hands in the same cohesive tone per dial; only the second hand uses the user's chosen color.
    const hourFill = primaryInk;
    const minFill = theme === 'ClassicLuxury'
      ? '#F3D999'
      : (customIsLight ? '#1E293B' : '#E2E8F0');
    const secColor = accent;
    const handOutline = customIsLight ? 'rgba(255,255,255,0.35)' : 'rgba(0,0,0,0.32)';
    const spineHighlight = customIsLight ? 'rgba(255,255,255,0.28)' : 'rgba(255,255,255,0.55)';

    // Crisp multi-faceted vector watch hands with subtle edge separation (zero rasterized blur).
    out += `<g class="hand-h">
      <path d="M 96.7,110 L 97.8,50 L 100,43 L 102.2,50 L 103.3,110 Z" fill="${hourFill}" stroke="${handOutline}" stroke-width="0.6" stroke-linejoin="round" />
      <line x1="100" y1="92" x2="100" y2="52" stroke="${spineHighlight}" stroke-width="1.1" stroke-linecap="round" />
    </g>`;
    out += `<g class="hand-m">
      <path d="M 97.6,112 L 98.6,27 L 100,19.5 L 101.4,27 L 102.4,112 Z" fill="${minFill}" stroke="${handOutline}" stroke-width="0.55" stroke-linejoin="round" />
      <line x1="100" y1="92" x2="100" y2="30" stroke="${spineHighlight}" stroke-width="0.9" stroke-linecap="round" />
    </g>`;

    if (theme !== 'TitaniumChrono') {
      out += `<g class="hand-s">
        <path d="M 99.0,119 L 99.55,19 L 100,14 L 100.45,19 L 101.0,119 Z" fill="${secColor}" />
        ${theme === 'SwissLight' ? `<circle cx="100" cy="30" r="4.6" fill="${secColor}" />` : ''}
      </g>`;
    }

    out += `<circle cx="100" cy="100" r="4.8" fill="${secColor}" stroke="${handOutline}" stroke-width="0.6" />`;
    out += `<circle cx="100" cy="100" r="2.0" fill="${primaryInk}" />`;

    return out;
  }

  function renderClockElement(cfg) {
    let el = clockElements.get(cfg.id);
    if (!el) {
      el = document.createElement('div');
      el.className = 'clock-widget';
      el.innerHTML = `<div class="dial"><svg viewBox="0 0 200 200" shape-rendering="geometricPrecision"></svg></div>`;
      attachWidgetEvents(el, cfg.id);
      stage.appendChild(el);
      clockElements.set(cfg.id, el);
    }

    clampPosition(cfg);
    el.className = `clock-widget theme-${cfg.theme}${cfg.lockPosition ? ' locked' : ''}`;
    el.style.width = `${cfg.size}px`;
    el.style.height = `${cfg.size}px`;
    el.style.left = `${cfg.left}px`;
    el.style.top = `${cfg.top}px`;
    el.style.opacity = String(cfg.opacity);

    const accent = cfg.accent || '#38BDF8';
    const rgb = hexToRgb(accent);
    const neonSec = accent.toUpperCase() === '#A855F7' ? '#38BDF8' : '#A855F7';
    const neonSecRgb = hexToRgb(neonSec);
    el.style.setProperty('--accent', accent);
    el.style.setProperty('--accent-glow', `rgba(${rgb.r},${rgb.g},${rgb.b},0.55)`);
    el.style.setProperty('--neon-secondary', neonSec);
    el.style.setProperty('--neon-secondary-glow', `rgba(${neonSecRgb.r},${neonSecRgb.g},${neonSecRgb.b},0.38)`);

    const dialEl = el.querySelector('.dial');
    applyCustomBg(dialEl, cfg);
    const svgEl = el.querySelector('svg');
    svgEl.innerHTML = buildClockSvg(cfg);

    // Cache DOM child nodes so animation frames do zero querySelector calls.
    clockDomRefs.set(cfg.id, {
      hh: svgEl.querySelector('.hand-h'),
      hm: svgEl.querySelector('.hand-m'),
      hs: svgEl.querySelector('.hand-s'),
      sub: svgEl.querySelector('.sub-sec'),
      dt: svgEl.querySelector('.date-txt'),
      lastDay: '',
      lastSec: -1,
      lastEpochSec: -1,
      cachedParts: null
    });
  }

  function attachWidgetEvents(el, clockId) {
    if (isDesktopWidget) {
      let dragging = false;
      let lastX = 0, lastY = 0;

      el.addEventListener('pointerdown', (e) => {
        if (e.button !== 0) return;
        dragging = true;
        lastX = e.screenX;
        lastY = e.screenY;
        el.setPointerCapture(e.pointerId);
      });

      el.addEventListener('pointermove', (e) => {
        if (!dragging) return;
        const dx = e.screenX - lastX;
        const dy = e.screenY - lastY;
        if (dx !== 0 || dy !== 0) {
          lastX = e.screenX;
          lastY = e.screenY;
          window.chrome?.webview?.postMessage(JSON.stringify({ type: 'move', dx, dy }));
        }
      });

      const endWinDrag = (e) => {
        if (!dragging) return;
        dragging = false;
        try { el.releasePointerCapture(e.pointerId); } catch {}
        window.chrome?.webview?.postMessage(JSON.stringify({ type: 'moveEnd' }));
      };
      el.addEventListener('pointerup', endWinDrag);
      el.addEventListener('pointercancel', endWinDrag);

      document.addEventListener('contextmenu', (e) => {
        e.preventDefault();
        window.chrome?.webview?.postMessage(JSON.stringify({ type: 'menu' }));
      });
      return;
    }

    let dragging = false;
    let startX = 0, startY = 0;
    let origLeft = 0, origTop = 0;

    el.addEventListener('pointerdown', (e) => {
      if (e.button !== 0) return;
      hideContextMenu();
      const cfg = clocks.find(c => c.id === clockId);
      if (!cfg || cfg.lockPosition) return;
      dragging = true;
      startX = e.clientX;
      startY = e.clientY;
      origLeft = cfg.left;
      origTop = cfg.top;
      el.classList.add('dragging');
      el.setPointerCapture(e.pointerId);
    });

    el.addEventListener('pointermove', (e) => {
      if (!dragging) return;
      const cfg = clocks.find(c => c.id === clockId);
      if (!cfg) return;
      cfg.left = origLeft + (e.clientX - startX);
      cfg.top = origTop + (e.clientY - startY);
      clampPosition(cfg);
      el.style.left = `${cfg.left}px`;
      el.style.top = `${cfg.top}px`;
    });

    const endDrag = () => {
      if (!dragging) return;
      dragging = false;
      el.classList.remove('dragging');
      saveClocks();
    };
    el.addEventListener('pointerup', endDrag);
    el.addEventListener('pointercancel', endDrag);

    el.addEventListener('contextmenu', (e) => {
      e.preventDefault();
      e.stopPropagation();
      showContextMenu(e.clientX, e.clientY, clockId);
    });
  }

  function getFormatter(timeZone) {
    let fmt = formatterCache.get(timeZone);
    if (!fmt) {
      fmt = new Intl.DateTimeFormat('en-US', {
        timeZone,
        hour12: false,
        weekday: 'short',
        day: '2-digit',
        hour: '2-digit',
        minute: '2-digit',
        second: '2-digit'
      });
      formatterCache.set(timeZone, fmt);
    }
    return fmt;
  }

  function getTimeParts(now, timeZone) {
    try {
      const fmt = getFormatter(timeZone);
      const parts = fmt.formatToParts(now);
      let h = 0, m = 0, s = 0, day = '01', weekday = 'MON';
      for (let i = 0; i < parts.length; i++) {
        const p = parts[i];
        if (p.type === 'hour') h = parseInt(p.value, 10) % 24;
        else if (p.type === 'minute') m = parseInt(p.value, 10);
        else if (p.type === 'second') s = parseInt(p.value, 10);
        else if (p.type === 'day') day = p.value;
        else if (p.type === 'weekday') weekday = p.value.toUpperCase();
      }
      return { h, m, s, day, weekday };
    } catch {
      return {
        h: now.getHours(),
        m: now.getMinutes(),
        s: now.getSeconds(),
        day: String(now.getDate()).padStart(2, '0'),
        weekday: ['SUN', 'MON', 'TUE', 'WED', 'THU', 'FRI', 'SAT'][now.getDay()]
      };
    }
  }

  function updateAllClocks() {
    const nowMs = Date.now();
    const epochSec = Math.floor(nowMs / 1000);
    const ms = nowMs % 1000;
    let nowDate = null;

    for (let i = 0; i < clocks.length; i++) {
      const cfg = clocks[i];
      const refs = clockDomRefs.get(cfg.id);
      if (!refs) continue;

      if (refs.lastEpochSec !== epochSec || !refs.cachedParts) {
        if (!nowDate) nowDate = new Date(nowMs);
        refs.cachedParts = getTimeParts(nowDate, cfg.timeZone);
        refs.lastEpochSec = epochSec;
      }

      const t = refs.cachedParts;
      if (!cfg.smoothSeconds && t.s === refs.lastSec) continue;
      refs.lastSec = t.s;

      const s = cfg.smoothSeconds ? t.s + ms / 1000 : t.s;
      const m = t.m + s / 60;
      const h = (t.h % 12) + m / 60;

      if (refs.hh) refs.hh.setAttribute('transform', `rotate(${h * 30} 100 100)`);
      if (refs.hm) refs.hm.setAttribute('transform', `rotate(${m * 6} 100 100)`);
      if (refs.hs) refs.hs.setAttribute('transform', `rotate(${s * 6} 100 100)`);
      if (refs.sub) refs.sub.setAttribute('transform', `rotate(${s * 6} 100 142)`);

      if (refs.dt && refs.lastDay !== t.day) {
        refs.lastDay = t.day;
        if (cfg.theme === 'SwissLight' || cfg.theme === 'TitaniumChrono') {
          refs.dt.textContent = parseInt(t.day, 10);
        } else {
          refs.dt.textContent = `${t.weekday} ${t.day}`;
        }
      }
    }
  }

  function startRenderLoop() {
    if (loopRafId) { cancelAnimationFrame(loopRafId); loopRafId = null; }
    if (loopTimerId) { clearInterval(loopTimerId); loopTimerId = null; }

    const anySmooth = clocks.some(c => c.smoothSeconds);
    if (anySmooth) {
      const tick = () => {
        updateAllClocks();
        loopRafId = requestAnimationFrame(tick);
      };
      loopRafId = requestAnimationFrame(tick);
    } else {
      updateAllClocks();
      loopTimerId = setInterval(updateAllClocks, 250);
    }
  }

  /* ================= CONTEXT MENU ================= */
  function hideContextMenu() {
    contextMenu.classList.add('hidden');
    contextMenu.innerHTML = '';
  }

  function createMenuItem(label, { checked = false, swatch = null, disabled = false, onClick = null, submenuItems = null } = {}) {
    const item = document.createElement('div');
    item.className = `menu-item${disabled ? ' disabled' : ''}`;

    const left = document.createElement('div');
    left.className = 'menu-item-left';

    const checkSpan = document.createElement('span');
    checkSpan.className = 'menu-check';
    checkSpan.textContent = checked ? '✓' : '';
    left.appendChild(checkSpan);

    if (swatch !== null) {
      const dot = document.createElement('span');
      dot.className = 'menu-swatch';
      dot.style.background = swatch || 'transparent';
      left.appendChild(dot);
    }

    const text = document.createElement('span');
    text.textContent = label;
    left.appendChild(text);
    item.appendChild(left);

    if (submenuItems) {
      const arrow = document.createElement('span');
      arrow.textContent = '›';
      arrow.style.opacity = '0.6';
      item.appendChild(arrow);

      const sub = document.createElement('div');
      sub.className = 'submenu';
      for (const child of submenuItems) {
        sub.appendChild(child);
      }
      item.appendChild(sub);
    } else if (onClick) {
      item.addEventListener('click', (e) => {
        e.stopPropagation();
        hideContextMenu();
        onClick();
      });
    }

    return item;
  }

  function createSep() {
    const sep = document.createElement('div');
    sep.className = 'menu-sep';
    return sep;
  }

  function showContextMenu(x, y, clockId) {
    const cfg = clocks.find(c => c.id === clockId);
    if (!cfg) return;

    contextMenu.innerHTML = '';

    // Theme
    contextMenu.appendChild(createMenuItem('Theme', {
      submenuItems: THEMES.map(t => createMenuItem(t.label, {
        checked: cfg.theme === t.id,
        onClick: () => {
          cfg.theme = t.id;
          if (t.id === 'SwissLight' && cfg.accent === '#38BDF8') cfg.accent = '#DC2626';
          renderClockElement(cfg);
          saveClocks();
        }
      }))
    }));

    // Second Hand Color
    contextMenu.appendChild(createMenuItem('Second Hand Color', {
      submenuItems: ACCENT_PALETTE.map(p => createMenuItem(p.name, {
        checked: cfg.accent.toUpperCase() === p.hex.toUpperCase(),
        swatch: p.hex,
        onClick: () => {
          cfg.accent = p.hex;
          renderClockElement(cfg);
          saveClocks();
        }
      }))
    }));

    // Background Color
    contextMenu.appendChild(createMenuItem('Background Color', {
      submenuItems: BG_PALETTE.map(p => createMenuItem(p.name, {
        checked: (cfg.bg || '').toUpperCase() === p.hex.toUpperCase(),
        swatch: p.hex,
        onClick: () => {
          cfg.bg = p.hex;
          renderClockElement(cfg);
          saveClocks();
        }
      }))
    }));

    // Time Zone
    const tzChildren = QUICK_TIMEZONES.map(tz => createMenuItem(tz.label, {
      checked: cfg.timeZone === tz.id,
      onClick: () => {
        cfg.timeZone = tz.id;
        cfg.label = tz.city;
        renderClockElement(cfg);
        saveClocks();
      }
    }));
    tzChildren.push(createSep());
    tzChildren.push(createMenuItem('More Time Zones & Label...', {
      onClick: () => openTzModal(cfg.id)
    }));
    contextMenu.appendChild(createMenuItem('Time Zone', { submenuItems: tzChildren }));

    // Label submenu
    contextMenu.appendChild(createMenuItem('Label', {
      submenuItems: [
        createMenuItem('Off (No Label)', {
          checked: (cfg.labelMode || 'none') === 'none',
          onClick: () => { cfg.labelMode = 'none'; renderClockElement(cfg); saveClocks(); }
        }),
        createMenuItem('Use Time Zone Name', {
          checked: cfg.labelMode === 'timezone',
          onClick: () => { cfg.labelMode = 'timezone'; renderClockElement(cfg); saveClocks(); }
        }),
        createMenuItem('Custom Name...', {
          checked: cfg.labelMode === 'custom',
          onClick: () => openTzModal(cfg.id)
        }),
        createSep(),
        createMenuItem('Subtle (Faint)', {
          checked: (cfg.labelStyle || 'subtle') !== 'bold',
          onClick: () => { cfg.labelStyle = 'subtle'; renderClockElement(cfg); saveClocks(); }
        }),
        createMenuItem('Bold (Strong)', {
          checked: cfg.labelStyle === 'bold',
          onClick: () => { cfg.labelStyle = 'bold'; renderClockElement(cfg); saveClocks(); }
        })
      ]
    }));

    // Size
    contextMenu.appendChild(createMenuItem('Size', {
      submenuItems: SIZES.map(s => createMenuItem(s.label, {
        checked: cfg.size === s.value,
        onClick: () => {
          cfg.size = s.value;
          renderClockElement(cfg);
          saveClocks();
        }
      }))
    }));

    // Opacity
    contextMenu.appendChild(createMenuItem('Opacity', {
      submenuItems: OPACITIES.map(o => createMenuItem(o.label, {
        checked: Math.abs(cfg.opacity - o.value) < 0.05,
        onClick: () => {
          cfg.opacity = o.value;
          renderClockElement(cfg);
          saveClocks();
        }
      }))
    }));

    contextMenu.appendChild(createSep());

    contextMenu.appendChild(createMenuItem('Show Date', {
      checked: cfg.showDate,
      onClick: () => {
        cfg.showDate = !cfg.showDate;
        renderClockElement(cfg);
        saveClocks();
      }
    }));

    contextMenu.appendChild(createMenuItem('Smooth Second Hand', {
      checked: cfg.smoothSeconds,
      onClick: () => {
        cfg.smoothSeconds = !cfg.smoothSeconds;
        saveClocks();
      }
    }));

    contextMenu.appendChild(createMenuItem('Lock Position', {
      checked: cfg.lockPosition,
      onClick: () => {
        cfg.lockPosition = !cfg.lockPosition;
        renderClockElement(cfg);
        saveClocks();
      }
    }));

    contextMenu.appendChild(createSep());

    contextMenu.appendChild(createMenuItem('Add New Clock', {
      onClick: addNewClock
    }));

    contextMenu.appendChild(createMenuItem('Remove This Clock', {
      disabled: clocks.length <= 1,
      onClick: () => removeClock(cfg.id)
    }));

    contextMenu.appendChild(createSep());
    contextMenu.appendChild(createMenuItem('About (GitHub)', {
      onClick: () => window.open('https://github.com/AmirRezaEskandarani/windows-clock-widget-modern', '_blank', 'noopener')
    }));

    contextMenu.classList.remove('hidden');
    const rect = contextMenu.getBoundingClientRect();
    const menuX = Math.min(x, window.innerWidth - rect.width - 8);
    const menuY = Math.min(y, window.innerHeight - rect.height - 8);
    contextMenu.style.left = `${Math.max(8, menuX)}px`;
    contextMenu.style.top = `${Math.max(8, menuY)}px`;

    const flipLeft = menuX + rect.width + 210 > window.innerWidth;
    contextMenu.querySelectorAll('.submenu').forEach(sub => {
      sub.classList.toggle('flip-left', flipLeft);
    });
  }

  document.addEventListener('click', (e) => {
    if (!contextMenu.contains(e.target)) {
      hideContextMenu();
    }
  });

  function addNewClock() {
    const last = clocks[clocks.length - 1];
    const idx = THEMES.findIndex(t => t.id === last?.theme);
    const nextTheme = THEMES[(idx + 1) % THEMES.length].id;
    const cfg = createDefaultClock(clocks.length, nextTheme);
    if (last) cfg.size = last.size;
    clocks.push(cfg);
    renderClockElement(cfg);
    saveClocks();
  }

  function removeClock(id) {
    if (clocks.length <= 1) return;
    clocks = clocks.filter(c => c.id !== id);
    clockDomRefs.delete(id);
    const el = clockElements.get(id);
    if (el) {
      el.remove();
      clockElements.delete(id);
    }
    saveClocks();
  }

  /* ================= TIME ZONE MODAL ================= */
  const ALL_TIMEZONES = typeof Intl.supportedValuesOf === 'function'
    ? Intl.supportedValuesOf('timeZone')
    : QUICK_TIMEZONES.map(q => q.id);

  function renderTzList(query) {
    const q = (query || '').trim().toLowerCase();
    const filtered = q
      ? ALL_TIMEZONES.filter(tz => tz.toLowerCase().includes(q))
      : ALL_TIMEZONES;

    const now = new Date();
    tzList.innerHTML = '';
    for (const tz of filtered.slice(0, 120)) {
      const row = document.createElement('div');
      row.className = `tz-row${tz === selectedTzInModal ? ' selected' : ''}`;
      const t = getTimeParts(now, tz);
      const timeStr = `${String(t.h).padStart(2, '0')}:${String(t.m).padStart(2, '0')}`;
      row.innerHTML = `<span>${tz}</span><span class="tz-time">${timeStr}</span>`;
      row.addEventListener('click', () => {
        selectedTzInModal = tz;
        tzList.querySelectorAll('.tz-row').forEach(r => r.classList.remove('selected'));
        row.classList.add('selected');
      });
      row.addEventListener('dblclick', () => {
        selectedTzInModal = tz;
        applyTzModal();
      });
      tzList.appendChild(row);
    }
  }

  function openTzModal(clockId) {
    const cfg = clocks.find(c => c.id === clockId);
    if (!cfg) return;
    activeTzClockId = clockId;
    selectedTzInModal = cfg.timeZone;
    tzLabelInput.value = cfg.label || '';
    tzSearchInput.value = '';
    renderTzList('');
    tzModal.classList.remove('hidden');
  }

  function applyTzModal() {
    const cfg = clocks.find(c => c.id === activeTzClockId);
    if (cfg) {
      if (selectedTzInModal) cfg.timeZone = selectedTzInModal;
      cfg.label = tzLabelInput.value.trim();
      cfg.labelMode = cfg.label ? 'custom' : 'none';
      renderClockElement(cfg);
      saveClocks();
    }
    tzModal.classList.add('hidden');
  }

  tzSearchInput.addEventListener('input', () => renderTzList(tzSearchInput.value));
  tzCancelBtn.addEventListener('click', () => tzModal.classList.add('hidden'));
  tzApplyBtn.addEventListener('click', applyTzModal);
  addClockBtn.addEventListener('click', addNewClock);

  window.addEventListener('resize', () => {
    for (const cfg of clocks) {
      renderClockElement(cfg);
    }
    saveClocks();
  });

  // Expose desktop widget API for WebView2 host
  window.applyWidgetConfig = function(cfg) {
    if (clocks.length === 1 && clockElements.has(clocks[0].id) && clocks[0].id !== cfg.id) {
      const oldId = clocks[0].id;
      const existingEl = clockElements.get(oldId);
      clockElements.delete(oldId);
      clockDomRefs.delete(oldId);
      clockElements.set(cfg.id, existingEl);
    }
    clocks = [cfg];
    renderClockElement(cfg);
    startRenderLoop();
  };

  // Init
  if (isDesktopWidget) {
    clocks = [createDefaultClock(0, 'Glass')];
    renderClockElement(clocks[0]);
  } else {
    clocks = loadClocks();
    for (const cfg of clocks) {
      renderClockElement(cfg);
    }
  }
  startRenderLoop();
})();

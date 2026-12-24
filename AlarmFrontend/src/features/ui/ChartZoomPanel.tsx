// src/features/ui/ChartZoomPanel.tsx
//
// ApexCharts-style zoom toolbar for any chart (works with react-apexcharts,
// Recharts, ...). The chart ALWAYS starts at 100% showing all data.
//
// Toolbar (always visible). In the normal view it floats on the right side of
// the card's title row, so it takes NO extra space from the chart. The parent
// card must be `position: relative` (SectionCard is).
//   [ 100% ]  [ + ]  [ - ]  [ drag-zoom ]  [ pan ]  [ home/reset ]  [ full screen ]
//
// Interaction
//   - Drag-zoom tool (default): drag a rectangle on the chart -> zooms to that area
//   - Pan tool (or hold Shift while dragging): drag to move around when zoomed
//   - + / - buttons, or Ctrl/Cmd + mouse wheel / trackpad pinch: zoom in / out
//   - Reset (home): back to 100%, all data visible
//   - Full screen (Esc to close)
//   - Scrollbars appear ONLY while zoomed in; nothing is scrollable at 100%
//
// The chart is rendered through a render-prop that receives the exact pixel
// size to use, so the chart simply becomes bigger when zoomed.
//
// Long charts: pass minContentHeight / minContentWidth (px at 100% zoom). If the
// chart needs more room than the panel has, the panel keeps its fixed size and
// scrolls inside (scrollbar appears only when there is something to scroll).

import React, {
  useCallback,
  useEffect,
  useLayoutEffect,
  useRef,
  useState,
} from 'react';
import { createPortal } from 'react-dom';
import {
  BoxSelect,
  Hand,
  Home,
  Maximize2,
  Minimize2,
  ZoomIn,
  ZoomOut,
} from 'lucide-react';

export interface ChartSize {
  /** Pixel width the chart should render with */
  width: number;
  /** Pixel height the chart should render with */
  height: number;
  /** Current zoom factor (1 = 100%) */
  zoom: number;
}

interface ChartZoomPanelProps {
  children: (size: ChartSize) => React.ReactNode;
  /** Which direction grows when zooming. Default: both */
  axis?: 'x' | 'y' | 'both';
  maxZoom?: number;
  /** Chart never gets narrower than this at 100% zoom (px). Gives a horizontal scrollbar. */
  minContentWidth?: number;
  /** Chart never gets shorter than this at 100% zoom (px). Gives a vertical scrollbar. */
  minContentHeight?: number;
  /** Shown in the header while in full screen */
  title?: string;
  /** Height of the chart panel, e.g. "h-[312px]" */
  className?: string;
  /**
   * Where the toolbar floats in the normal view (positioned against the
   * nearest `relative` ancestor, i.e. the card). Default: right side of the
   * card's title row.
   */
  toolbarClassName?: string;
}

type Tool = 'zoom' | 'pan';

interface Rect {
  x: number;
  y: number;
  w: number;
  h: number;
}

const MIN_ZOOM = 1;
const BUTTON_STEP = 1.5;
const MIN_SELECTION_PX = 12;

const clamp = (v: number, min: number, max: number) =>
  Math.min(max, Math.max(min, v));

/* Thickness of the thin scrollbar on this browser / OS (0 for overlay bars) */
function measureScrollbarSize(): number {
  if (typeof document === 'undefined') return 0;

  const probe = document.createElement('div');

  probe.style.cssText =
    'position:absolute;top:-9999px;width:60px;height:60px;overflow:scroll;scrollbar-width:thin;';

  document.body.appendChild(probe);

  const size = probe.offsetWidth - probe.clientWidth;

  document.body.removeChild(probe);

  return size;
}

const iconBtn =
  'flex h-6 w-6 items-center justify-center rounded text-slate-500 transition hover:bg-slate-100 hover:text-slate-800 focus:outline-none focus-visible:ring-2 focus-visible:ring-sky-400 disabled:cursor-not-allowed disabled:opacity-35 disabled:hover:bg-transparent disabled:hover:text-slate-500';

const iconBtnActive = 'bg-sky-50 !text-sky-600 hover:bg-sky-100';

export default function ChartZoomPanel({
  children,
  axis = 'both',
  maxZoom = 8,
  minContentWidth = 0,
  minContentHeight = 0,
  title,
  className = 'h-[312px]',
  toolbarClassName = 'absolute right-4 top-[13px] z-20',
}: ChartZoomPanelProps) {
  const regionRef = useRef<HTMLDivElement | null>(null);
  const scrollRef = useRef<HTMLDivElement | null>(null);

  const [zoom, setZoom] = useState(MIN_ZOOM);
  const zoomRef = useRef(MIN_ZOOM);
  const pendingScroll = useRef<{ left: number; top: number } | null>(null);

  const [viewport, setViewport] = useState({ width: 0, height: 0 });
  const [tool, setTool] = useState<Tool>('zoom');
  const [fullscreen, setFullscreen] = useState(false);
  const [dragging, setDragging] = useState(false);
  const [selection, setSelection] = useState<Rect | null>(null);

  const [scrollbar] = useState(measureScrollbarSize);

  const zoomed = zoom > MIN_ZOOM;

  /* ---------------------------------------------------------------- */
  /* Measure the visible chart area                                    */
  /* ---------------------------------------------------------------- */

  useEffect(() => {
    const el = regionRef.current;
    if (!el) return;

    const update = () =>
      setViewport({ width: el.clientWidth, height: el.clientHeight });

    update();

    const ro = new ResizeObserver(update);
    ro.observe(el);

    return () => ro.disconnect();
  }, [fullscreen]);

  /* ---------------------------------------------------------------- */
  /* Zoom core                                                         */
  /* `focus` decides where the view ends up after the zoom changes.    */
  /* ---------------------------------------------------------------- */

  const commitZoom = useCallback(
    (
      next: number,
      focus: (
        el: HTMLDivElement,
        rx: number,
        ry: number
      ) => { left: number; top: number }
    ) => {
      let target = clamp(next, MIN_ZOOM, maxZoom);

      // snap back to exactly 100% so the scrollbars disappear cleanly
      if (target < 1.03) target = MIN_ZOOM;

      target = Math.round(target * 1000) / 1000;

      const prev = zoomRef.current;

      if (target === prev) return;

      const el = scrollRef.current;

      if (el) {
        const ratio = target / prev;

        pendingScroll.current = focus(
          el,
          axis === 'y' ? 1 : ratio,
          axis === 'x' ? 1 : ratio
        );
      }

      zoomRef.current = target;
      setZoom(target);
    },
    [axis, maxZoom]
  );

  /* Zoom keeping a point (default: centre of the view) where it is */
  const zoomAround = useCallback(
    (next: number, fx?: number, fy?: number) =>
      commitZoom(next, (el, rx, ry) => {
        const x = fx ?? el.clientWidth / 2;
        const y = fy ?? el.clientHeight / 2;

        return {
          left: (el.scrollLeft + x) * rx - x,
          top: (el.scrollTop + y) * ry - y,
        };
      }),
    [commitZoom]
  );

  /* Zoom so that a dragged rectangle fills the view */
  const zoomToRect = useCallback(
    (sel: Rect) => {
      const el = scrollRef.current;
      if (!el) return;

      const needW = axis !== 'y';
      const needH = axis !== 'x';

      if (
        (needW && sel.w < MIN_SELECTION_PX) ||
        (needH && sel.h < MIN_SELECTION_PX)
      ) {
        return;
      }

      const fx = needW ? el.clientWidth / sel.w : Infinity;
      const fy = needH ? el.clientHeight / sel.h : Infinity;

      commitZoom(zoomRef.current * Math.min(fx, fy), (e, rx, ry) => ({
        left: (e.scrollLeft + sel.x + sel.w / 2) * rx - e.clientWidth / 2,
        top: (e.scrollTop + sel.y + sel.h / 2) * ry - e.clientHeight / 2,
      }));
    },
    [axis, commitZoom]
  );

  // Apply the scroll position AFTER the new size is laid out -> no jump
  useLayoutEffect(() => {
    const el = scrollRef.current;
    const pending = pendingScroll.current;

    if (el && pending) {
      el.scrollLeft = pending.left;
      el.scrollTop = pending.top;
    }

    pendingScroll.current = null;
  }, [zoom]);

  const reset = useCallback(() => {
    const el = scrollRef.current;

    if (zoomRef.current === MIN_ZOOM) {
      el?.scrollTo({ left: 0, top: 0 });
      return;
    }

    pendingScroll.current = { left: 0, top: 0 };
    zoomRef.current = MIN_ZOOM;
    setZoom(MIN_ZOOM);
  }, []);

  const zoomIn = () => zoomAround(zoomRef.current * BUTTON_STEP);
  const zoomOut = () => zoomAround(zoomRef.current / BUTTON_STEP);

  /* ---------------------------------------------------------------- */
  /* Ctrl / Cmd + wheel (and trackpad pinch)                           */
  /* Plain wheel is left alone so the page keeps scrolling normally.   */
  /* ---------------------------------------------------------------- */

  useEffect(() => {
    const el = scrollRef.current;
    if (!el) return;

    let raf = 0;
    let acc: { factor: number; x: number; y: number } | null = null;

    const flush = () => {
      raf = 0;

      const a = acc;
      acc = null;

      if (a) zoomAround(zoomRef.current * a.factor, a.x, a.y);
    };

    const onWheel = (e: WheelEvent) => {
      if (!e.ctrlKey && !e.metaKey) return;

      e.preventDefault();

      const rect = el.getBoundingClientRect();
      const rawDelta = e.deltaMode === 1 ? e.deltaY * 33 : e.deltaY;
      const delta = clamp(rawDelta, -120, 120);

      acc = {
        factor: (acc?.factor ?? 1) * Math.exp(-delta * 0.002),
        x: e.clientX - rect.left,
        y: e.clientY - rect.top,
      };

      // one update per animation frame keeps big charts smooth
      if (!raf) raf = requestAnimationFrame(flush);
    };

    el.addEventListener('wheel', onWheel, { passive: false });

    return () => {
      el.removeEventListener('wheel', onWheel);
      if (raf) cancelAnimationFrame(raf);
    };
  }, [zoomAround, fullscreen]);

  /* ---------------------------------------------------------------- */
  /* Mouse drag: select-to-zoom  /  pan                                */
  /* (touch keeps native scrolling; use the +/- buttons to zoom)       */
  /* ---------------------------------------------------------------- */

  const cleanupDrag = useRef<(() => void) | null>(null);

  useEffect(() => () => cleanupDrag.current?.(), []);

  const onPointerDown = (e: React.PointerEvent<HTMLDivElement>) => {
    const el = scrollRef.current;

    if (!el || e.button !== 0 || e.pointerType === 'touch') return;

    const box = el.getBoundingClientRect();

    // ignore clicks on the scrollbars themselves
    if (
      e.clientX - box.left >= el.clientWidth ||
      e.clientY - box.top >= el.clientHeight
    ) {
      return;
    }

    const kind: Tool = tool === 'pan' || e.shiftKey ? 'pan' : 'zoom';

    // nothing to pan when the content fits
    if (
      kind === 'pan' &&
      el.scrollWidth <= el.clientWidth &&
      el.scrollHeight <= el.clientHeight
    ) {
      return;
    }

    const start = {
      x: e.clientX,
      y: e.clientY,
      left: el.scrollLeft,
      top: el.scrollTop,
    };

    let active = false;
    let lastSel: Rect | null = null;

    const toLocal = (cx: number, cy: number) => ({
      x: clamp(cx - box.left, 0, el.clientWidth),
      y: clamp(cy - box.top, 0, el.clientHeight),
    });

    const onMove = (ev: PointerEvent) => {
      const dx = ev.clientX - start.x;
      const dy = ev.clientY - start.y;

      // small threshold so plain clicks and tooltips keep working
      if (!active) {
        if (Math.hypot(dx, dy) < 5) return;

        active = true;
        setDragging(true);
      }

      if (kind === 'pan') {
        el.scrollLeft = start.left - dx;
        el.scrollTop = start.top - dy;
        return;
      }

      const a = toLocal(start.x, start.y);
      const b = toLocal(ev.clientX, ev.clientY);

      let rect: Rect = {
        x: Math.min(a.x, b.x),
        y: Math.min(a.y, b.y),
        w: Math.abs(a.x - b.x),
        h: Math.abs(a.y - b.y),
      };

      // like ApexCharts: x-only charts select a full-height band, etc.
      if (axis === 'x') rect = { ...rect, y: 0, h: el.clientHeight };
      if (axis === 'y') rect = { ...rect, x: 0, w: el.clientWidth };

      lastSel = rect;
      setSelection(rect);
    };

    const stop = () => {
      window.removeEventListener('pointermove', onMove);
      window.removeEventListener('pointerup', onUp);
      window.removeEventListener('pointercancel', onCancel);
      cleanupDrag.current = null;

      setDragging(false);
      setSelection(null);
    };

    const onUp = () => {
      stop();

      if (active && kind === 'zoom' && lastSel) zoomToRect(lastSel);
    };

    const onCancel = () => stop();

    window.addEventListener('pointermove', onMove);
    window.addEventListener('pointerup', onUp);
    window.addEventListener('pointercancel', onCancel);

    cleanupDrag.current = stop;
  };

  /* ---------------------------------------------------------------- */
  /* Full screen                                                       */
  /* ---------------------------------------------------------------- */

  const toggleFullscreen = () => {
    // start the other mode clean: 100%, everything visible
    zoomRef.current = MIN_ZOOM;
    pendingScroll.current = null;
    setZoom(MIN_ZOOM);
    setFullscreen((v) => !v);
  };

  useEffect(() => {
    if (!fullscreen) return;

    const onKey = (e: KeyboardEvent) => {
      if (e.key === 'Escape') {
        zoomRef.current = MIN_ZOOM;
        pendingScroll.current = null;
        setZoom(MIN_ZOOM);
        setFullscreen(false);
      }
    };

    const prevOverflow = document.body.style.overflow;

    document.body.style.overflow = 'hidden';
    document.addEventListener('keydown', onKey);

    return () => {
      document.body.style.overflow = prevOverflow;
      document.removeEventListener('keydown', onKey);
    };
  }, [fullscreen]);

  /* ---------------------------------------------------------------- */
  /* Sizes                                                             */
  /*                                                                   */
  /* The direction that is NOT zoomed keeps room for the scrollbar of  */
  /* the other direction, so zooming never creates a second, useless   */
  /* scrollbar.                                                        */
  /* ---------------------------------------------------------------- */

  const availWidth = viewport.width - (axis !== 'x' ? scrollbar : 0);
  const availHeight = viewport.height - (axis !== 'y' ? scrollbar : 0);

  const zoomX = axis === 'y' ? 1 : zoom;
  const zoomY = axis === 'x' ? 1 : zoom;

  const baseWidth = Math.max(
    axis === 'x' ? viewport.width : availWidth,
    minContentWidth
  );

  const baseHeight = Math.max(
    axis === 'y' ? viewport.height : availHeight,
    minContentHeight
  );

  const contentWidth = Math.round(baseWidth * zoomX);
  const contentHeight = Math.round(baseHeight * zoomY);

  /* Scrollbars only exist when there is really something to scroll */
  const scrollable =
    zoomed ||
    contentWidth > viewport.width + 1 ||
    contentHeight > viewport.height + 1;

  const ready = viewport.width > 0 && viewport.height > 0;

  const compact = !fullscreen && viewport.width > 0 && viewport.width < 440;

  const cursor = dragging
    ? tool === 'pan'
      ? 'cursor-grabbing'
      : 'cursor-crosshair'
    : tool === 'pan'
      ? scrollable
        ? 'cursor-grab'
        : 'cursor-default'
      : 'cursor-crosshair';

  /* ---------------------------------------------------------------- */
  /* Render                                                            */
  /* ---------------------------------------------------------------- */

  const toolbar = (
    <div className="flex shrink-0 items-center gap-0.5 rounded-md border border-slate-200 bg-white p-0.5 shadow-sm">
      {!compact && (
        <>
          <span
            className="w-11 select-none text-center text-[11px] font-semibold tabular-nums text-slate-500"
            title="Current zoom. Ctrl + scroll also zooms."
            aria-live="polite"
          >
            {Math.round(zoom * 100)}%
          </span>

          <span className="mx-0.5 h-4 w-px bg-slate-200" />
        </>
      )}

      <button
        type="button"
        className={iconBtn}
        onClick={zoomIn}
        disabled={zoom >= maxZoom}
        title="Zoom in"
        aria-label="Zoom in"
      >
        <ZoomIn size={15} />
      </button>

      <button
        type="button"
        className={iconBtn}
        onClick={zoomOut}
        disabled={!zoomed}
        title="Zoom out"
        aria-label="Zoom out"
      >
        <ZoomOut size={15} />
      </button>

      <span className="mx-0.5 h-4 w-px bg-slate-200" />

      <button
        type="button"
        className={`${iconBtn} ${tool === 'zoom' ? iconBtnActive : ''}`}
        onClick={() => setTool('zoom')}
        aria-pressed={tool === 'zoom'}
        title="Drag to zoom into an area"
        aria-label="Drag to zoom"
      >
        <BoxSelect size={15} />
      </button>

      <button
        type="button"
        className={`${iconBtn} ${tool === 'pan' ? iconBtnActive : ''}`}
        onClick={() => setTool('pan')}
        aria-pressed={tool === 'pan'}
        title="Pan: drag to move (or hold Shift while dragging)"
        aria-label="Pan"
      >
        <Hand size={15} />
      </button>

      <span className="mx-0.5 h-4 w-px bg-slate-200" />

      <button
        type="button"
        className={iconBtn}
        onClick={reset}
        title="Reset zoom (show all data)"
        aria-label="Reset zoom"
      >
        <Home size={15} />
      </button>

      <button
        type="button"
        className={iconBtn}
        onClick={toggleFullscreen}
        title={fullscreen ? 'Exit full screen (Esc)' : 'Full screen'}
        aria-label={fullscreen ? 'Exit full screen' : 'Full screen'}
      >
        {fullscreen ? <Minimize2 size={15} /> : <Maximize2 size={15} />}
      </button>
    </div>
  );

  const panel = (
    <div
      className={
        fullscreen
          ? 'fixed inset-0 z-50 flex flex-col bg-white p-4'
          : `flex w-full flex-col ${className}`
      }
      role={fullscreen ? 'dialog' : undefined}
      aria-modal={fullscreen ? true : undefined}
      aria-label={fullscreen ? (title ?? 'Chart') : undefined}
    >
      {/* Full screen: toolbar sits in a header row next to the title */}
      {fullscreen && (
        <div className="flex h-8 shrink-0 items-center justify-between gap-3 pb-2">
          <div className="min-w-0 truncate text-[16px] font-semibold text-slate-700">
            {title}
          </div>

          {toolbar}
        </div>
      )}

      {/* Normal view: toolbar floats on the title row of the card (no extra space) */}
      {!fullscreen && <div className={toolbarClassName}>{toolbar}</div>}

      {/* Chart area */}
      <div ref={regionRef} className="relative min-h-0 flex-1">
        <div
          ref={scrollRef}
          onPointerDown={onPointerDown}
          style={{
            overflow: scrollable ? 'auto' : 'hidden',
            // when only the long list scrolls, let the page scroll on at the ends
            overscrollBehavior: zoomed ? 'contain' : 'auto',
            scrollbarWidth: 'thin',
            scrollbarColor: '#cbd5e1 transparent',
          }}
          className={`absolute inset-0 select-none ${cursor}`}
        >
          {ready && (
            <div style={{ width: contentWidth, height: contentHeight }}>
              {children({ width: contentWidth, height: contentHeight, zoom })}
            </div>
          )}
        </div>

        {/* Drag-zoom selection rectangle */}
        {selection && (
          <div
            aria-hidden="true"
            className="pointer-events-none absolute z-10 rounded-[2px] border border-sky-500 bg-sky-500/10"
            style={{
              left: selection.x,
              top: selection.y,
              width: selection.w,
              height: selection.h,
            }}
          />
        )}
      </div>
    </div>
  );

  return fullscreen ? createPortal(panel, document.body) : panel;
}

// src/pages/public/PublicCriticalDashboard.tsx

import { useCallback, useEffect, useMemo, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import {
  Clock,
  Maximize,
  Minimize,
  RefreshCw,
  ShieldCheck,
  Siren,
  Wifi,
  WifiOff,
} from 'lucide-react';

import SelectDropdown, { type Option } from '../ui/SelectDropdown';
import {
  fetchPublicCollectors,
  type PublicCollector,
} from '../../features/public/publicCollectorApi';
import { buildCollectorKey } from '../../features/public/publicCriticalSignalRService';
import { usePublicCriticalAlarms } from '../../features/public/usePublicCriticalAlarms';
import type {
  CriticalAlarm,
  CriticalConnectionState,
} from '../../features/lib/criticalAlarmModels';

const LAST_COLLECTOR_KEY = 'publicCriticalDashboard.collectorId';

/* ------------------------------------------------------------------ */
/* Helpers */
/* ------------------------------------------------------------------ */

function readStoredCollectorId(): string | null {
  try {
    return localStorage.getItem(LAST_COLLECTOR_KEY);
  } catch {
    return null;
  }
}

function storeCollectorId(id: string) {
  try {
    localStorage.setItem(LAST_COLLECTOR_KEY, id);
  } catch {
    /* ignore */
  }
}

function formatDateTime(value: string | null | undefined): string {
  if (!value || value === '-') return '-';

  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return value;

  return date.toLocaleString(undefined, {
    day: '2-digit',
    month: 'short',
    hour: '2-digit',
    minute: '2-digit',
    second: '2-digit',
  });
}

function timeAgo(iso: string, now: number): string {
  const diff = Math.max(0, Math.floor((now - Date.parse(iso)) / 1000));

  if (diff < 10) return 'Just now';
  if (diff < 60) return `${diff}s ago`;
  if (diff < 3600) return `${Math.floor(diff / 60)} min ago`;
  if (diff < 86400) return `${Math.floor(diff / 3600)} hr ago`;
  return `${Math.floor(diff / 86400)} d ago`;
}

function getConnectionMeta(state: CriticalConnectionState) {
  switch (state) {
    case 'Connected':
      return {
        label: 'Live',
        className: 'border-emerald-200 bg-emerald-50 text-emerald-700',
        dot: 'bg-emerald-500',
        Icon: Wifi,
        spin: false,
      };
    case 'Connecting':
    case 'Reconnecting':
      return {
        label: state,
        className: 'border-amber-200 bg-amber-50 text-amber-700',
        dot: 'bg-amber-500',
        Icon: RefreshCw,
        spin: true,
      };
    default:
      return {
        label: 'Disconnected',
        className: 'border-red-200 bg-red-50 text-red-700',
        dot: 'bg-red-500',
        Icon: WifiOff,
        spin: false,
      };
  }
}

/* ------------------------------------------------------------------ */
/* Alarm card: one simple red style for every active alarm */
/* ------------------------------------------------------------------ */

function AlarmCard({ alarm, now }: { alarm: CriticalAlarm; now: number }) {
  const isAcked = alarm.acked === true;

  return (
    <article
      className={`relative overflow-hidden rounded-xl border-2 border-red-500 bg-red-50 shadow-sm ${
        isAcked ? 'alarm-card-in' : 'alarm-card-pulse'
      }`}
    >
      <div className="absolute inset-y-0 left-0 w-2 bg-red-600" />

      <div className="py-4 pl-6 pr-5">
        <div className="flex items-start justify-between gap-3">
          <span className="inline-flex items-center rounded-md bg-red-600 px-2.5 py-1 text-xs font-bold text-white">
            {isAcked ? 'ACTIVE · Acknowledged' : 'ACTIVE'}
          </span>

          <span className="flex shrink-0 items-center gap-1 text-sm font-semibold text-slate-600">
            <Clock size={14} />
            {timeAgo(alarm.receivedAt, now)}
          </span>
        </div>

        <h2
          className="mt-3 break-words text-2xl font-extrabold leading-tight text-red-900"
          title={alarm.sourceName}
        >
          {alarm.sourceName}
        </h2>

        <p className="mt-2 break-words text-lg font-semibold leading-snug text-red-700">
          {alarm.message}
        </p>

        <dl className="mt-4 grid grid-cols-2 gap-x-4 gap-y-2 border-t border-black/10 pt-3 text-sm">
          <div className="min-w-0">
            <dt className="text-xs font-semibold text-slate-500">Condition</dt>
            <dd
              className="truncate font-semibold text-slate-800"
              title={alarm.conditionName}
            >
              {alarm.conditionName}
            </dd>
          </div>

          <div className="min-w-0">
            <dt className="text-xs font-semibold text-slate-500">Server</dt>
            <dd
              className="truncate font-semibold text-slate-800"
              title={alarm.serverName}
            >
              {alarm.serverName}
            </dd>
          </div>

          <div className="col-span-2">
            <dt className="text-xs font-semibold text-slate-500">Event time</dt>
            <dd className="font-semibold text-slate-800">
              {formatDateTime(alarm.eventTimestamp)}
            </dd>
          </div>
        </dl>
      </div>
    </article>
  );
}

function EmptyState({
  iconBg,
  icon,
  title,
  text,
}: {
  iconBg: string;
  icon: React.ReactNode;
  title: string;
  text: string;
}) {
  return (
    <div className="flex h-full min-h-[320px] flex-col items-center justify-center text-center">
      <div
        className={`flex h-20 w-20 items-center justify-center rounded-full ${iconBg}`}
      >
        {icon}
      </div>
      <p className="mt-4 text-2xl font-bold text-slate-700">{title}</p>
      <p className="mt-1 max-w-md text-sm text-slate-500">{text}</p>
    </div>
  );
}

/* ------------------------------------------------------------------ */
/* Page */
/* ------------------------------------------------------------------ */

export default function PublicCriticalDashboard() {
  const [searchParams, setSearchParams] = useSearchParams();

  /* ---------- Collectors ---------- */
  const [collectors, setCollectors] = useState<PublicCollector[]>([]);
  const [collectorLoading, setCollectorLoading] = useState(true);
  const [collectorError, setCollectorError] = useState<string | null>(null);

  const loadCollectors = useCallback(async () => {
    setCollectorLoading(true);
    setCollectorError(null);

    try {
      setCollectors(await fetchPublicCollectors());
    } catch (error) {
      console.error('Public collector list failed:', error);
      setCollectors([]);
      setCollectorError(
        error instanceof Error ? error.message : 'Failed to load collectors'
      );
    } finally {
      setCollectorLoading(false);
    }
  }, []);

  useEffect(() => {
    void loadCollectors();
  }, [loadCollectors]);

  /* Selected collector: URL > last used > the only one available */
  const urlCollectorId = searchParams.get('collectorId');

  const selected = useMemo(() => {
    const wanted = urlCollectorId ?? readStoredCollectorId();
    const found = collectors.find((c) => String(c.collectorId) === wanted);

    if (found) return found;
    if (collectors.length === 1) return collectors[0];
    return null;
  }, [collectors, urlCollectorId]);

  const collectorKey = selected
    ? buildCollectorKey(selected.collectorName, selected.collectorId)
    : null;

  const options: Option[] = useMemo(
    () =>
      collectors.map((c) => ({ value: c.collectorId, label: c.collectorName })),
    [collectors]
  );

  const selectedOption = useMemo(
    () => options.find((o) => o.value === selected?.collectorId) ?? null,
    [options, selected]
  );

  const handleSelect = (opt: Option | null) => {
    if (!opt) return;

    const id = String(opt.value);
    storeCollectorId(id);
    setSearchParams({ collectorId: id }, { replace: true });
  };

  /* ---------- Live alarms ---------- */
  const { alarms, connectionState, reconnect } =
    usePublicCriticalAlarms(collectorKey);

  /* Only ACTIVE alarms are shown. When an alarm returns to normal
     (active === false) it disappears from the screen automatically. */
  const activeAlarms = useMemo(
    () => alarms.filter((a) => a.active === true),
    [alarms]
  );

  /* Keeps the "x min ago" labels fresh */
  const [now, setNow] = useState(() => Date.now());
  useEffect(() => {
    const id = window.setInterval(() => setNow(Date.now()), 15_000);
    return () => window.clearInterval(id);
  }, []);

  /* ---------- Fullscreen ---------- */
  const [isFullscreen, setIsFullscreen] = useState(false);
  useEffect(() => {
    const onChange = () => setIsFullscreen(Boolean(document.fullscreenElement));
    document.addEventListener('fullscreenchange', onChange);
    return () => document.removeEventListener('fullscreenchange', onChange);
  }, []);

  const toggleFullscreen = () => {
    if (document.fullscreenElement) void document.exitFullscreen();
    else
      void document.documentElement.requestFullscreen().catch(() => undefined);
  };

  const connection = getConnectionMeta(connectionState);
  const ConnectionIcon = connection.Icon;

  return (
    <div className="flex h-screen flex-col overflow-hidden bg-slate-100">
      {/* ================= HEADER ================= */}
      <header className="relative z-30 shrink-0 border-b border-slate-200 bg-white px-5 py-3 shadow-sm">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <div className="flex min-w-0 items-center gap-3">
            <div className="flex h-12 w-12 shrink-0 items-center justify-center rounded-full bg-red-50">
              <Siren size={26} className="text-red-600" />
            </div>

            <div className="min-w-0">
              <h1 className="truncate text-xl font-bold leading-tight text-slate-800">
                Digital Annunciator
              </h1>
              <p className="text-xs text-slate-500">
                {selected
                  ? `Live critical alarms for ${selected.collectorName}`
                  : 'Select a collector to start monitoring'}
              </p>
            </div>
          </div>

          <div className="flex flex-wrap items-end gap-2">
            {selected && (
              <div
                className={`flex h-9 items-center rounded-full px-4 text-sm font-bold ${
                  activeAlarms.length > 0
                    ? 'bg-red-600 text-white'
                    : 'bg-emerald-100 text-emerald-700'
                }`}
              >
                {activeAlarms.length > 0
                  ? `${activeAlarms.length} Active`
                  : 'All normal'}
              </div>
            )}

            <div className="w-[260px]">
              <SelectDropdown
                label="Collector"
                options={options}
                value={selectedOption}
                onChange={(opt) => handleSelect(opt as Option | null)}
                isLoading={collectorLoading}
                isDisabled={collectorLoading || collectors.length === 0}
                isClearable={false}
                placeholder={
                  collectorLoading
                    ? 'Loading collectors...'
                    : collectors.length === 0
                      ? 'No collectors available'
                      : 'Select collector'
                }
                menuPortalTarget={document.body}
                styles={{
                  menuPortal: (base) => ({ ...base, zIndex: 50 }),
                }}
              />
            </div>

            <div
              className={`flex h-9 items-center gap-1.5 rounded-full border px-4 text-xs font-bold ${connection.className}`}
              role="status"
            >
              <span className={`h-2.5 w-2.5 rounded-full ${connection.dot}`} />
              <ConnectionIcon
                size={14}
                className={connection.spin ? 'animate-spin' : ''}
              />
              {connection.label}
            </div>

            {connectionState === 'Disconnected' && (
              <button
                type="button"
                onClick={reconnect}
                className="flex h-9 items-center gap-1.5 rounded-lg border border-slate-300 bg-white px-3 text-xs font-semibold text-slate-700 hover:bg-slate-50"
              >
                <RefreshCw size={14} />
                Reconnect
              </button>
            )}

            <button
              type="button"
              onClick={toggleFullscreen}
              title={isFullscreen ? 'Exit full screen' : 'Full screen'}
              aria-label={isFullscreen ? 'Exit full screen' : 'Full screen'}
              className="flex h-9 w-9 items-center justify-center rounded-lg border border-slate-300 bg-white text-slate-600 hover:bg-slate-50"
            >
              {isFullscreen ? <Minimize size={18} /> : <Maximize size={18} />}
            </button>
          </div>
        </div>
      </header>

      {/* ================= BANNERS ================= */}
      {collectorError && (
        <div
          role="alert"
          className="mx-5 mt-3 flex shrink-0 items-center justify-between rounded-lg border border-red-200 bg-red-50 px-4 py-2 text-sm font-medium text-red-700"
        >
          <span>Could not load collectors: {collectorError}</span>
          <button
            type="button"
            onClick={() => void loadCollectors()}
            className="rounded-md border border-red-300 bg-white px-3 py-1 text-xs font-semibold hover:bg-red-100"
          >
            Retry
          </button>
        </div>
      )}

      {selected && connectionState === 'Disconnected' && (
        <div
          role="alert"
          className="mx-5 mt-3 shrink-0 rounded-lg border border-red-200 bg-red-50 px-4 py-2 text-sm font-semibold text-red-700"
        >
          Connection lost. New alarms may be missed until it reconnects.
        </div>
      )}

      {connectionState === 'Reconnecting' && (
        <div className="mx-5 mt-3 shrink-0 rounded-lg border border-amber-200 bg-amber-50 px-4 py-2 text-sm font-semibold text-amber-700">
          Connection lost. Reconnecting automatically...
        </div>
      )}

      {/* ================= CARDS ================= */}
      <main className="min-h-0 flex-1 overflow-y-auto px-5 py-4">
        {!selected ? (
          <EmptyState
            iconBg="bg-slate-200"
            icon={<Siren size={34} className="text-slate-400" />}
            title="Select a collector"
            text="Choose a collector from the dropdown above. Its critical alarms will appear here live."
          />
        ) : activeAlarms.length === 0 ? (
          <EmptyState
            iconBg="bg-emerald-100"
            icon={<ShieldCheck size={34} className="text-emerald-600" />}
            title="No critical alarms"
            text="Everything is normal. New critical alarms will appear here instantly."
          />
        ) : (
          <div className="grid grid-cols-1 gap-4 md:grid-cols-2 xl:grid-cols-3 2xl:grid-cols-4">
            {activeAlarms.map((alarm) => (
              <AlarmCard key={alarm.id} alarm={alarm} now={now} />
            ))}
          </div>
        )}
      </main>

      {/* ================= FOOTER ================= */}
      <footer className="flex shrink-0 items-center justify-between border-t border-slate-200 bg-white px-5 py-2 text-xs font-medium text-slate-500">
        <span className="flex items-center gap-2">
          <span className={`h-2 w-2 rounded-full ${connection.dot}`} />
          Live critical alarms via SignalR
        </span>

        <span>{activeAlarms.length.toLocaleString()} active</span>
      </footer>
    </div>
  );
}

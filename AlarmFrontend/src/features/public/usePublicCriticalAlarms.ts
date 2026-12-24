import { useCallback, useEffect, useRef, useState } from 'react';

import type {
  CriticalAlarm,
  CriticalConnectionState,
} from '../lib/criticalAlarmModels';
import {
  createPublicAlarmClient,
  type PublicAlarmClient,
} from './publicCriticalSignalRService';

const MAX_ALARMS = 200;

/* ------------------------------------------------------------------ */
/* Payload normalization (login-wala hook jevu j, key names case-insensitive) */
/* ------------------------------------------------------------------ */

let sequence = 0;

function pick(obj: Record<string, unknown>, keys: string[]): unknown {
  const lower = new Map<string, unknown>();
  for (const [k, v] of Object.entries(obj)) lower.set(k.toLowerCase(), v);

  for (const key of keys) {
    const value = lower.get(key.toLowerCase());
    if (value !== undefined && value !== null) return value;
  }
  return undefined;
}

function toText(value: unknown): string {
  if (typeof value === 'string' && value.trim() !== '') return value;
  if (typeof value === 'number') return String(value);
  return '-';
}

function toNullableText(value: unknown): string | null {
  if (typeof value === 'string' && value.trim() !== '') return value.trim();
  if (typeof value === 'number') return String(value);
  return null;
}

function toBool(value: unknown): boolean | null {
  if (typeof value === 'boolean') return value;
  if (value === 1 || value === 0) return value === 1;

  if (typeof value === 'string') {
    const v = value.trim().toLowerCase();
    if (v === 'true' || v === '1') return true;
    if (v === 'false' || v === '0') return false;
  }
  return null;
}

function normalize(raw: unknown): CriticalAlarm | null {
  if (!raw || typeof raw !== 'object') return null;

  const data = raw as Record<string, unknown>;
  sequence += 1;

  const priority = pick(data, ['priority', 'priorityName']);
  const sourceTable = toText(pick(data, ['sourceTable']));
  const eventId = toText(pick(data, ['eventId', 'eventID']));
  const notificationId = toText(pick(data, ['id']));

  const uniquePart =
    notificationId !== '-'
      ? notificationId
      : eventId !== '-'
        ? eventId
        : `${Date.now()}-${sequence}`;

  return {
    id: `${sourceTable}-${uniquePart}`,
    receivedAt: new Date().toISOString(),
    sourceTable,
    eventId,
    sourceName: toText(pick(data, ['sourceName'])),
    message: toText(pick(data, ['message'])),
    conditionName: toText(pick(data, ['conditionName'])),
    serverName: toText(pick(data, ['serverName'])),
    eventTimestamp: toText(pick(data, ['eventTimeStamp', 'eventTimestamp'])),
    priority:
      typeof priority === 'string' || typeof priority === 'number'
        ? String(priority)
        : null,
    active: toBool(pick(data, ['active'])),
    acked: toBool(pick(data, ['acked'])),
    collectorId: toNullableText(pick(data, ['collectorId', 'collectorID'])),
    collectorName: toNullableText(pick(data, ['collectorName'])),
  };
}

/* ------------------------------------------------------------------ */
/* Hook */
/* ------------------------------------------------------------------ */

interface Options {
  /** Navi alarms aave tyare (sound mate) */
  onNewAlarms?: (alarms: CriticalAlarm[]) => void;
}

export function usePublicCriticalAlarms(
  collectorKey: string | null,
  { onNewAlarms }: Options = {}
) {
  const [alarms, setAlarms] = useState<CriticalAlarm[]>([]);
  const [connectionState, setConnectionState] =
    useState<CriticalConnectionState>('Disconnected');
  const [lastAlarmAt, setLastAlarmAt] = useState<string | null>(null);

  const clientRef = useRef<PublicAlarmClient | null>(null);
  const keyRef = useRef<string | null>(collectorKey);
  const onNewRef = useRef(onNewAlarms);

  useEffect(() => {
    onNewRef.current = onNewAlarms;
  });

  /* 1) Connection: page mount par ek j var */
  useEffect(() => {
    const client = createPublicAlarmClient({
      onAlarm: (payload) => {
        const list = Array.isArray(payload) ? payload : [payload];
        const incoming = list
          .map(normalize)
          .filter((a): a is CriticalAlarm => a !== null);

        if (incoming.length === 0) return;

        setAlarms((prev) => {
          const seen = new Set(prev.map((a) => a.id));
          const fresh = incoming.filter((a) => {
            if (seen.has(a.id)) return false;
            seen.add(a.id);
            return true;
          });

          if (fresh.length === 0) return prev;

          onNewRef.current?.(fresh);
          return [...[...fresh].reverse(), ...prev].slice(0, MAX_ALARMS);
        });

        setLastAlarmAt(new Date().toISOString());
      },
      onStateChange: setConnectionState,
    });

    clientRef.current = client;
    void client.setCollector(keyRef.current).then(() => client.start());

    return () => {
      clientRef.current = null;
      void client.stop();
    };
  }, []);

  /* 2) Collector badlay tyare: junu clear + group switch */
  useEffect(() => {
    keyRef.current = collectorKey;
    setAlarms([]);
    setLastAlarmAt(null);
    void clientRef.current?.setCollector(collectorKey);
  }, [collectorKey]);

  const clear = useCallback(() => setAlarms([]), []);
  const reconnect = useCallback(() => clientRef.current?.reconnect(), []);

  return { alarms, connectionState, lastAlarmAt, clear, reconnect };
}

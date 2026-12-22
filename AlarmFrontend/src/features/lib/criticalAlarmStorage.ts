// src/features/lib/criticalAlarmStorage.ts

import type { CriticalAlarm } from './criticalAlarmModels';

const STORAGE_KEY = 'criticalAlarms';
const MAX_AGE_MS = 24 * 60 * 60 * 1000; // 24 kalak thi juna alarms drop

export function loadPersistedAlarms(): CriticalAlarm[] {
  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    const parsed: unknown = raw ? JSON.parse(raw) : [];

    if (!Array.isArray(parsed)) return [];

    const now = Date.now();

    return (parsed as CriticalAlarm[]).filter(
      (a) =>
        a &&
        typeof a.id === 'string' &&
        now - Date.parse(a.receivedAt) < MAX_AGE_MS
    );
  } catch {
    return [];
  }
}

export function persistAlarms(alarms: CriticalAlarm[]): void {
  try {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(alarms));
  } catch {
    /* storage full / unavailable - ignore */
  }
}

export function clearPersistedAlarms(): void {
  try {
    localStorage.removeItem(STORAGE_KEY);
  } catch {
    /* ignore */
  }
}

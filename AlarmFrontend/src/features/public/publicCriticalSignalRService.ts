import * as signalR from '@microsoft/signalr';

import type { CriticalConnectionState } from '../lib/criticalAlarmModels';

/* Backend ni jem: app.MapHub<NotificationHub>("/notificationHub") */
const HUB_PATH = '/notificationHub';
const HUB_EVENT = 'CriticalAlarm';
const JOIN_METHOD = 'JoinTable';
const LEAVE_METHOD = 'LeaveTable';

const RETRY_DELAYS = [0, 2000, 5000, 10000, 30000];
const START_RETRY_DELAY_MS = 5000;

const reconnectPolicy: signalR.IRetryPolicy = {
  nextRetryDelayInMilliseconds: (ctx) =>
    RETRY_DELAYS[Math.min(ctx.previousRetryCount, RETRY_DELAYS.length - 1)],
};

/** "ConnectorRockwellDB" + 11 -> "ConnectorRockwellDB_11" (login-wala page jevo j) */
export function buildCollectorKey(name: string, id: number): string {
  return `${name.trim()}_${id}`;
}

function getHubUrl(): string {
  const apiBaseUrl = window.APP_CONFIG?.API_BASE_URL;

  if (!apiBaseUrl) {
    throw new Error(
      'API_BASE_URL is not available. config.json load nathi thayu.'
    );
  }

  return `${apiBaseUrl.replace(/\/api\/?$/, '')}${HUB_PATH}`;
}

interface ClientHandlers {
  onAlarm: (payload: unknown) => void;
  onStateChange: (state: CriticalConnectionState) => void;
}

export interface PublicAlarmClient {
  start: () => Promise<void>;
  /** Collector badlo: junu group leave, navu join. null = kai nahi. */
  setCollector: (key: string | null) => Promise<void>;
  reconnect: () => void;
  stop: () => Promise<void>;
}

/*
 * Factory: darek page mount par potanu alag connection.
 * accessTokenFactory nathi -> Authorization / access_token jatu j nathi.
 */
export function createPublicAlarmClient(h: ClientHandlers): PublicAlarmClient {
  let conn: signalR.HubConnection | null = null;
  let stopped = false;
  let retryTimer: ReturnType<typeof setTimeout> | null = null;
  let currentKey: string | null = null;

  const clearRetry = () => {
    if (retryTimer) {
      clearTimeout(retryTimer);
      retryTimer = null;
    }
  };

  const invokeIfConnected = async (method: string, key: string) => {
    const c = conn;
    if (!c || c.state !== signalR.HubConnectionState.Connected) return;

    try {
      await c.invoke(method, key);
    } catch (error) {
      console.error(`[PublicAlarmSignalR] ${method} failed (${key}):`, error);
    }
  };

  const scheduleRetry = () => {
    if (stopped || retryTimer) return;

    retryTimer = setTimeout(() => {
      retryTimer = null;
      void connect();
    }, START_RETRY_DELAY_MS);
  };

  const build = (hubUrl: string): signalR.HubConnection => {
    const c = new signalR.HubConnectionBuilder()
      .withUrl(hubUrl, {
        /* Login-wala page jevo j transport (already tamara server par chale che) */
        transport: signalR.HttpTransportType.LongPolling,
      })
      .withAutomaticReconnect(reconnectPolicy)
      .configureLogging(signalR.LogLevel.Warning)
      .build();

    c.keepAliveIntervalInMilliseconds = 15000;
    c.serverTimeoutInMilliseconds = 45000;

    c.on(HUB_EVENT, (...args: unknown[]) => {
      if (conn !== c) return;
      args.forEach((arg) => h.onAlarm(arg));
    });

    c.onreconnecting(() => {
      if (conn === c) h.onStateChange('Reconnecting');
    });

    c.onreconnected(() => {
      if (conn !== c) return;
      h.onStateChange('Connected');
      if (currentKey) void invokeIfConnected(JOIN_METHOD, currentKey);
    });

    c.onclose(() => {
      if (conn !== c) return;
      h.onStateChange('Disconnected');
      scheduleRetry();
    });

    return c;
  };

  async function connect(): Promise<void> {
    if (stopped) return;

    if (!conn) {
      try {
        conn = build(getHubUrl());
      } catch (error) {
        console.error('[PublicAlarmSignalR] cannot build connection:', error);
        h.onStateChange('Disconnected');
        scheduleRetry();
        return;
      }
    }

    const c = conn;
    if (c.state !== signalR.HubConnectionState.Disconnected) return;

    clearRetry();
    h.onStateChange('Connecting');

    try {
      await c.start();
      if (stopped || conn !== c) return;

      h.onStateChange('Connected');
      if (currentKey) await invokeIfConnected(JOIN_METHOD, currentKey);
    } catch (error) {
      if (stopped || conn !== c) return;

      console.error('[PublicAlarmSignalR] connection failed:', error);
      h.onStateChange('Disconnected');
      scheduleRetry();
    }
  }

  return {
    start: () => connect(),

    async setCollector(key) {
      const previous = currentKey;
      currentKey = key;

      if (previous && previous !== key) {
        await invokeIfConnected(LEAVE_METHOD, previous);
      }
      if (key) {
        await invokeIfConnected(JOIN_METHOD, key);
      }
    },

    reconnect() {
      clearRetry();
      void connect();
    },

    async stop() {
      stopped = true;
      clearRetry();

      const c = conn;
      conn = null;

      if (c) await c.stop().catch(() => undefined);
    },
  };
}

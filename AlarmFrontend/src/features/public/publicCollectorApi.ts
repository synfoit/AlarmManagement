import axios from 'axios';

export interface PublicCollector {
  collectorId: number;
  collectorName: string;
}

/* Plain axios: Authorization header nathi, interceptor nathi */
export async function fetchPublicCollectors(): Promise<PublicCollector[]> {
  const base = window.APP_CONFIG?.API_BASE_URL;

  if (!base) {
    throw new Error(
      'API_BASE_URL is not available. config.json load nathi thayu.'
    );
  }

  const res = await axios.get<unknown>(
    `${base.replace(/\/+$/, '')}/collector-configs/data`,
    { params: { includeInactive: false } }
  );

  const json = res.data;
  const raw: unknown[] = Array.isArray(json)
    ? json
    : typeof json === 'object' &&
        json !== null &&
        Array.isArray((json as { data?: unknown }).data)
      ? (json as { data: unknown[] }).data
      : [];

  return raw
    .map((item) => {
      if (typeof item !== 'object' || item === null) return null;
      const o = item as Record<string, unknown>;

      const collectorId = Number(o.collectorId);
      const collectorName = String(o.collectorName ?? '').trim();

      if (!Number.isFinite(collectorId) || !collectorName) return null;
      return { collectorId, collectorName } satisfies PublicCollector;
    })
    .filter((c): c is PublicCollector => c !== null);
}

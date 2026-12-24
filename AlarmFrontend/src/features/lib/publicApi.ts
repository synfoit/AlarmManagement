// src/features/lib/publicApi.ts
import axios from 'axios';

export function createPublicApi(resource: string) {
  const getUrl = (path = '') => {
    const base = window.APP_CONFIG?.API_BASE_URL;
    if (!base) throw new Error('API_BASE_URL not loaded');
    return `${base.replace(/\/+$/, '')}/${resource}/${path.replace(/^\/+/, '')}`.replace(
      /\/$/,
      ''
    );
  };

  return {
    // Authorization header nathi
    get: <T>(path = '', params?: Record<string, unknown>) =>
      axios.get<T>(getUrl(path), { params }),
  };
}

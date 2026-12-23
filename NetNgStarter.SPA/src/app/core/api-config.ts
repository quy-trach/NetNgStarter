import { environment } from '../../environments/environment';

export const apiBaseUrl = environment.apiBaseUrl;

export function resolveImageUrl(url?: string | null): string {
  if (!url) return '';
  if (
    url.startsWith('http://') ||
    url.startsWith('https://') ||
    url.startsWith('data:') ||
    url.startsWith('blob:')
  ) {
    return url;
  }
  const baseUrlWithoutApi = apiBaseUrl.replace(/\/api\/?$/, '');
  return `${baseUrlWithoutApi}${url.startsWith('/') ? '' : '/'}${url}`;
}

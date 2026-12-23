/**
 * Shared Excel & PDF utility for enterprise file download and base64 parsing.
 * Aligned with NetNgStarter and IIE_System project standards.
 */

/**
 * Convert base64 string to Blob safely across all TypeScript and browser versions.
 */
function base64ToBlob(base64: string, mimeType: string): Blob {
  const byteCharacters = atob(base64);
  const byteNumbers = new Uint8Array(byteCharacters.length);
  for (let i = 0; i < byteCharacters.length; i++) {
    byteNumbers[i] = byteCharacters.charCodeAt(i);
  }
  return new Blob([byteNumbers.buffer as ArrayBuffer], { type: mimeType });
}

/**
 * Trigger browser file download from Blob.
 */
function downloadBlob(blob: Blob, fullFileName: string): void {
  if (blob.size === 0) {
    console.warn('Export payload is empty.');
    return;
  }

  const url = window.URL.createObjectURL(blob);
  const link = document.createElement('a');
  link.href = url;
  link.setAttribute('download', fullFileName);
  document.body.appendChild(link);
  link.click();
  document.body.removeChild(link);
  window.URL.revokeObjectURL(url);
}

/**
 * Download Excel (.xlsx) file from either Blob or Base64 string.
 * @param result Blob or Base64 string from backend API
 * @param fileName File name without extension
 * @param type File extension, defaults to 'xlsx'
 */
export function exportExcel(result: Blob | string, fileName: string, type: string = 'xlsx'): void {
  const blob =
    typeof result === 'string'
      ? base64ToBlob(result, 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet')
      : result;
  downloadBlob(blob, `${fileName}.${type}`);
}

/**
 * Download PDF (.pdf) file from either Blob or Base64 string.
 * @param result Blob or Base64 string from backend API
 * @param fileName File name without extension
 */
export function exportPdf(result: Blob | string, fileName: string): void {
  const blob =
    typeof result === 'string'
      ? base64ToBlob(result, 'application/pdf')
      : result;
  downloadBlob(blob, `${fileName}.pdf`);
}

/**
 * Generate standardized file name with timestamp: Prefix_YYYYMMDD_HHmmss
 */
export function getExcelFileName(prefix: string): string {
  const now = new Date();
  const pad = (n: number) => n.toString().padStart(2, '0');
  const timestamp = `${now.getFullYear()}${pad(now.getMonth() + 1)}${pad(now.getDate())}_${pad(now.getHours())}${pad(now.getMinutes())}${pad(now.getSeconds())}`;
  return `${prefix}_${timestamp}`;
}

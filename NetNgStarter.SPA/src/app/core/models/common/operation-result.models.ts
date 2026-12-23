export interface OperationResult<T = any> {
  success: boolean;
  message?: string | null;
  data?: T;
}

export interface ExcelDownloadData {
  excel: string; // Base64 encoded byte array
  fileName?: string;
}

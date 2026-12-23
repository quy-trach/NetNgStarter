export interface FileUploadResult {
  url: string;
  fileName: string;
  contentType: string;
  size: number;
  folder: string;
}

export interface ImageUploadConfig {
  aspectRatio?: number;
  folder?: string;
  maxFileSize?: number;
  label?: string;
  helperText?: string;
  acceptedTypes?: string[];
}

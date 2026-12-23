import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { apiBaseUrl } from '../api-config';
import { FileUploadResult } from '../models/common/media.models';

@Injectable({ providedIn: 'root' })
export class MediaService {
  private readonly http = inject(HttpClient);
  private readonly mediaUrl = `${apiBaseUrl}/media`;

  uploadMedia(
    file: Blob | File,
    folder = 'general',
    customFileName?: string,
  ): Observable<FileUploadResult> {
    const formData = new FormData();
    const fileName =
      customFileName ||
      (file instanceof File ? file.name : `media_${Date.now()}.jpg`);
    formData.append('file', file, fileName);
    formData.append('folder', folder);

    return this.http.post<FileUploadResult>(`${this.mediaUrl}/upload`, formData);
  }

  deleteMedia(url: string): Observable<void> {
    return this.http.delete<void>(this.mediaUrl, { body: { url } });
  }
}

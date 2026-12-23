# NetNgStarter — Engineering & UI Development Standards (Mandatory Rules)

Tài liệu này là **Single Source of Truth** cho mọi dự án khởi tạo từ bộ khung **NetNgStarter (.NET 10 + Angular 19)**.

---

## 1. Quy tắc Git (BẮT BUỘC TUÂN THỦ 100%)
- **TUYỆT ĐỐI KHÔNG TỰ Ý CHẠY `git commit` HOẶC `git push`**:
  - Sau khi sửa/tạo file, chỉ chạy build/test xác nhận không lỗi, báo cáo ngắn gọn và chờ người dùng kiểm tra.
  - Chỉ chạy `git commit` / `git push` khi người dùng ra lệnh rõ ràng trong lượt hiện tại (*"commit đi"*, *"push đi"*, *"thao tác git đi"*).
- **KHÔNG track file nhạy cảm hoặc sinh ra khi chạy**: `appsettings.json` (chỉ track `appsettings.example.json`), `Logs/`, `wwwroot/uploads/*`, và file `.sql` lẻ (`*.sql` đã chặn trong `.gitignore`). Mọi thay đổi schema DB quản lý qua **EF Core Migrations**.

---

## 2. Clean Architecture & Backend Standards (.NET 10)
- **Tách lớp nghiêm ngặt**: `Domain` (Entity thuần) → `Application` (MediatR CQRS, DTOs, Interfaces, Utilities) → `Infrastructure` (`NetNgStarterDbContext`, Stores, Caching, Storage) → `Api` (FastEndpoints REPR, Validators, Middleware, Auth).
- **Route & Swagger Tag chuẩn**:
  - Group FastEndpoints luôn bắt đầu bằng `"api/"` (VD: `Configure("api/3.1/products", ...)`).
  - Swagger Tag theo chuẩn `"0X. <Module> - X.Y <Feature>"` (VD: `"02. Security - 2.1 Accounts"`).
- **Bảo mật & Toàn vẹn**:
  - Mọi endpoint nghiệp vụ bắt buộc gắn `Policies("Authenticated")` và kiểm tra quyền bằng `mediator.HasPermissionAsync(actorUserId, "<FUNCTION_CODE>", PermissionAction.<Action>, ct)`.
  - Query chỉ đọc dùng `.AsNoTracking()`; phân trang chạy trên SQL (`CountAsync` → `Skip`/`Take`).
  - Mọi giao dịch nhiều bảng dùng `BeginTransactionAsync` bắt buộc bọc trong `dbContext.Database.CreateExecutionStrategy().ExecuteAsync(...)` (do đã bật `EnableRetryOnFailure`).
  - Dùng `DateTime.UtcNow` ở Backend (chuyển đổi múi giờ hiển thị tại Frontend).

---

## 3. Frontend Standards & Shared UI Kit (Angular 19)
- **Ưu tiên 100% Shared UI trong `src/app/shared/ui/`** — không tự viết lại component rời hoặc dùng `<select>` / `<input type="date">` HTML thô:
  - `<app-modal>` (tự quản lý khóa cuộn background), `<app-custom-select>`, `<app-date-picker>`, `<app-currency-input>`, `<app-image-uploader>` (cropper + lightbox), `<app-pagination>`, `<app-empty-state>`, `<app-loading-spinner>`, `<app-page-header>`, `ToastNotificationService`, `ConfirmationService`.
- **Single Source of Truth cho CSS**:
  - Dùng biến màu `--app-*` từ `src/styles.scss` và pattern dùng chung từ `src/app/shared/styles/crud-patterns.scss` (`.filter-card`, `.crud-table`, `.status-badge`, `.btn-action-group`, `.card-toolbar`, `.audit-info-panel`).
  - Không tự ý sửa file CSS dùng chung khi làm module nghiệp vụ con nếu chưa có sự đồng ý của người dùng.
  - Mỗi component tách đủ 3 file `.ts`, `.html`, `.scss` (không dùng inline `styles: [...]`), giữ component SCSS dưới `10 kB`.
- **Đa ngôn ngữ (i18n VI/EN)**:
  - Không hardcode text hiển thị; mọi key phải tồn tại đồng bộ 100% ở cả `vi.json` và `en.json`.
  - Mọi thao tác ngôn ngữ đi qua `CommonService` (đã đăng ký `provideAppInitializer` nạp sẵn trước khi app boot).
- **Service URL**: `apiBaseUrl` trong `src/app/core/api-config.ts` đã kết thúc bằng `/api` — service chỉ nối `${apiBaseUrl}/x.y/...` (không lặp `/api/`).

---

## 4. Xuất báo cáo Excel & PDF (`Aspose.Cells` / `ExcelUtility`)
- Đặt các file mẫu `.xlsx` theo từng phân hệ trong `NetNgStarter.Api/Resources/Template/<Module>/<Feature>/` và đọc đường dẫn qua `AppPath.Template(...)`.
- Dùng `ExcelUtility.DownloadExcel(...)` kèm `ConfigDownload` để cấu hình định dạng xuất (`SaveFormat.Xlsx` / `SaveFormat.Pdf`), khổ giấy (`PaperSize`), hướng trang (`PageOrientation`), tự co giãn cột/hàng (`IsAutoFitColumn`, `IsAutoFitRows`) và vị trí hàng tiêu đề/dữ liệu tùy chọn (`HeaderRowIndex`, `DataStartRowIndex`).
- `ExcelUtility` đã tích hợp sẵn **RAM Template Cache**, **Aspose Background Warm-up** và **`SemaphoreSlim` (giới hạn 3 luồng xuất đồng thời)** để bảo vệ bộ nhớ.
- Luôn kiểm tra quyền `EXPORT_EXCEL` / `EXPORT_PDF` ở cả Backend Endpoint lẫn Frontend (`*hasPermission`).
- Không commit file bản quyền thương mại (`*.lic`) lên Git công khai (`*.lic` đã được loại trừ trong `.gitignore`).

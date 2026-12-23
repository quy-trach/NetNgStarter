# NetNgStarter CRUD Standard Template (Mẫu chuẩn danh sách & CRUD)

Thư mục này là **Mẫu chuẩn kiến trúc và giao diện người dùng (UI/UX Pattern)** dành cho tất cả các tính năng danh sách và CRUD trong hệ thống **NetNgStarter**.

---

## 📁 Cấu trúc thư mục mẫu

```
_template_crud/
├── template-routing.module.ts   # Routing cho Danh sách (''), Thêm mới ('new'), Xem (':id/view'), Sửa (':id/edit')
├── template.module.ts           # Khai báo NgModule và import SharedModule
├── main/                        # Màn hình danh sách (List view)
│   ├── template-main.component.ts
│   └── template-main.component.html
├── form/                        # Màn hình nhập liệu (Create / Edit / View form)
│   ├── template-form.component.ts
│   └── template-form.component.html
└── README.md                    # Tài liệu hướng dẫn
```

---

## 🚀 3 Bước để tạo chức năng mới từ mẫu này

### Bước 1: Copy thư mục và đổi tên
Ví dụ khi tạo chức năng **3.1 Quản lý sản phẩm** (`3.1_products`):
1. Copy toàn bộ thư mục `_template_crud/` vào `src/app/features/3-catalog/3.1_products/`.
2. Đổi tên các file:
   - `template-routing.module.ts` -> `product-routing.module.ts`
   - `template.module.ts` -> `product.module.ts`
   - `template-main.component.*` -> `product-main.component.*`
   - `template-form.component.*` -> `product-form.component.*`

### Bước 2: Khai báo Model & Service
1. Tạo Model tại `src/app/core/models/3-catalog/3.1_product.models.ts` và export qua `core/models/index.ts`.
2. Tạo API service `s_3_1_product.service.ts` kế thừa các endpoint backend.

### Bước 3: Đăng ký Router
1. Trong router của module cha (`catalog-routing.module.ts`):
   ```typescript
   {
     path: 'products',
     loadChildren: () => import('./3.1_products/product.module').then(m => m.ProductModule)
   }
   ```
2. Đăng ký module cha vào `app-routing.module.ts` với `canActivate: [AuthGuard]`.

---

## 🎨 Các thành phần UI chuẩn có sẵn

1. **`app-page-header`**: Header đầu trang gồm Breadcrumb / Eyebrow, Tiêu đề trang, Mô tả và nút bấm thao tác (Thêm mới, Làm mới, v.v.).
2. **`filter-card`**: Khung tìm kiếm từ khóa kèm Icon, Dropdown bộ lọc trạng thái và nút "Tìm kiếm" / "Làm mới".
3. **`crud-table`**: Bảng dữ liệu chuẩn Enterprise:
   - Cột STT: `.col-index`
   - Cột Trạng thái: `.col-status` với `.status-badge` (`.status-active`, `.status-inactive`)
   - Cột Thao tác: `.col-actions` với `.btn-action-group` (`.btn-view`, `.btn-edit`, `.btn-delete`)
4. **`app-empty-state`**: Hiển thị khi không có dữ liệu kèm icon minh họa và nút gọi hành động.
5. **`app-pagination`**: Phân trang tích hợp sẵn ở chân bảng.
6. **`form-card` & `form-grid-2`**:
   - Nhãn phẳng `.form-label` kèm dấu sao đỏ `.required-mark`.
   - Ô nhập `.input-icon-group` có icon trợ giúp và nút ẩn/hiện mật khẩu.
   - Báo lỗi tức thì tại chân ô nhập `.invalid-feedback`.

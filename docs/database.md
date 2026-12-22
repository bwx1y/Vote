# Dokumentasi Database

Backend `Vote` menggunakan **MySQL** dengan **Entity Framework Core 8** (`Pomelo.EntityFrameworkCore.MySql`). Skema dibuat saat aplikasi pertama kali berjalan melalui `EnsureCreated()` berdasarkan konfigurasi di `Vote.Infrastructure/Persistence/`.

## Entity Relationship Diagram (ERD)

```mermaid
erDiagram
    admins ||--o{ election_admins : "assigned to"
    elections ||--o{ election_admins : "managed by"
    elections ||--o{ election_voters : "has"
    voters ||--o{ election_voters : "registered in"
    elections ||--o{ candidates : "has"
    elections ||--o{ votes : "receives"
    candidates ||--o{ votes : "receives"
    admins ||--o{ refresh_tokens : "owns"
    voters ||--o{ refresh_tokens : "owns"

    admins {
        char(36) Id PK
        varchar(150) username UK
        varchar(250) hash_password
        varchar(50) role
        tinyint(1) is_deleted
        datetime(6) deleted_at
        tinyint(1) ActiveFlag "STORED"
        datetime(6) CreatedAt
        datetime(6) ModifiedAt
    }

    voters {
        char(36) Id PK
        varchar(150) identifier
        varchar(150) hash_password
        varchar(150) full_name
        varchar(150) group_label
        tinyint(1) is_deleted
        datetime(6) deleted_at
        datetime(6) CreatedAt
        datetime(6) ModifiedAt
    }

    elections {
        char(36) Id PK
        varchar(150) title
        varchar(50) slug UK
        varchar(50) status
        datetime(6) start_at
        datetime(6) end_at
        json portal_settings
        tinyint(1) is_deleted
        datetime(6) deleted_at
        tinyint(1) ActiveFlag "STORED"
        datetime(6) CreatedAt
        datetime(6) ModifiedAt
    }

    election_admins {
        char(36) election_id PK,FK
        char(36) admin_id PK,FK
        datetime(6) AssignedAt
    }

    election_voters {
        char(36) Id PK
        char(36) election_id FK
        char(36) voter_id FK
        datetime(6) CreatedAt
        datetime(6) ModifiedAt
    }

    candidates {
        char(36) Id PK
        char(36) election_id FK
        int OrderNumber
        varchar(100) name UK
        varchar(100) picture_url
        text description
        tinyint(1) is_deleted
        datetime(6) deleted_at
        tinyint(1) ActiveFlag "STORED"
        datetime(6) CreatedAt
        datetime(6) ModifiedAt
    }

    votes {
        char(36) Id PK
        char(36) candidate_id FK
        char(36) election_id FK
        datetime(6) CreatedAt
        datetime(6) ModifiedAt
    }

    refresh_tokens {
        char(36) Id PK
        char(36) admin_id FK
        char(36) voter_id FK
        longtext TokenHash
        datetime(6) ExpiresAtUtc
        datetime(6) RevokedAtUtc
        datetime(6) CreatedAt
        datetime(6) ModifiedAt
    }
```

## Konvensi Umum

### 1. Kolom Dasar (`BaseEntity`)
Semua entity kecuali `election_admins` mewarisi `BaseEntity`:
- `Id` (`Guid` / `CHAR(36)`, Primary Key)
- `CreatedAt` (`DateTime`, `NOT NULL`, default UTC saat pembuatan)
- `ModifiedAt` (`DateTime?`, `NULL`, diperbarui saat mutasi)

> Catatan: Properti dari `BaseEntity` maupun properti yang tidak memakai `.HasColumnName(...)` menggunakan nama PascalCase bawaan EF Core (`Id`, `CreatedAt`, `ModifiedAt`, `OrderNumber`, `AssignedAt`, `TokenHash`, `ExpiresAtUtc`, `RevokedAtUtc`).

### 2. Soft Delete & `ActiveFlag` (`SoftDeletableEntity`)
Tabel `admins`, `voters`, `elections`, dan `candidates` mendukung soft delete:
- Kolom tambahan: `is_deleted` (`bool`, `NOT NULL`, default `false`, ber-index) dan `deleted_at` (`DateTime?`, `NULL`).
- `SoftDeleteInterceptor` otomatis mengubah `context.Remove(entity)` menjadi `UPDATE` dengan `is_deleted = 1` dan `deleted_at = UTC_NOW`.
- Global query filter `!e.IsDeleted` menyembunyikan baris yang sudah dihapus di seluruh query EF Core.
- Untuk tabel dengan unique index pada data soft-deletable (`admins.username`, `elections.slug`, `candidates.name`), `HasSoftDeleteUniqueIndex` menambahkan computed column `ActiveFlag` (`IF(is_deleted = 0, 1, NULL) STORED`) dan memasang composite unique index `(kolom, ActiveFlag)` sehingga nilai yang sudah di-soft-delete bisa dipakai ulang.

---

## Detail Tabel

### 1. `admins`
Menyimpan akun pengelola (`SuperAdmin` dan `Admin`).

| Kolom | Tipe | Null | Keterangan |
| --- | --- | --- | --- |
| `Id` | `CHAR(36)` | NO | Primary Key |
| `username` | `VARCHAR(150)` | NO | Username login |
| `hash_password` | `VARCHAR(250)` | NO | Hash BCrypt |
| `role` | `VARCHAR(50)` | NO | Enum `AdminRole`: `SuperAdmin`, `Admin` |
| `is_deleted` | `TINYINT(1)` | NO | Default `0`, indexed |
| `deleted_at` | `DATETIME(6)` | YES | Waktu soft-delete |
| `ActiveFlag` | `TINYINT(1)` | YES | Computed `STORED`: `IF(is_deleted = 0, 1, NULL)` |
| `CreatedAt` | `DATETIME(6)` | NO | Waktu dibuat |
| `ModifiedAt` | `DATETIME(6)` | YES | Waktu diubah |

- **Unique Index**: `(username, ActiveFlag)`

### 2. `voters`
Menyimpan akun pemilih.

| Kolom | Tipe | Null | Keterangan |
| --- | --- | --- | --- |
| `Id` | `CHAR(36)` | NO | Primary Key |
| `identifier` | `VARCHAR(150)` | NO | Identitas login voter (mis. NIM/NIK) |
| `hash_password` | `VARCHAR(150)` | NO | Hash BCrypt |
| `full_name` | `VARCHAR(150)` | NO | Nama lengkap voter |
| `group_label` | `VARCHAR(150)` | NO | Label kelompok/unit (mis. kelas/fakultas) |
| `is_deleted` | `TINYINT(1)` | NO | Default `0`, indexed |
| `deleted_at` | `DATETIME(6)` | YES | Waktu soft-delete |
| `CreatedAt` | `DATETIME(6)` | NO | Waktu dibuat |
| `ModifiedAt` | `DATETIME(6)` | YES | Waktu diubah |

### 3. `elections`
Menyimpan data pemilihan (tenant) beserta konfigurasi tampilan portal dalam format JSON.

| Kolom | Tipe | Null | Keterangan |
| --- | --- | --- | --- |
| `Id` | `CHAR(36)` | NO | Primary Key |
| `title` | `VARCHAR(150)` | NO | Judul pemilihan |
| `slug` | `VARCHAR(50)` | NO | Subdomain tenant (`<slug>.<base>`) |
| `status` | `VARCHAR(50)` | NO | Enum `ElectionStatus`: `Draft`, `Active`, `Closed` |
| `start_at` | `DATETIME(6)` | NO | Waktu mulai pemilihan |
| `end_at` | `DATETIME(6)` | NO | Waktu berakhir pemilihan |
| `portal_settings` | `JSON` | NO | Objek JSON `ElectionPortalSettings` |
| `is_deleted` | `TINYINT(1)` | NO | Default `0`, indexed |
| `deleted_at` | `DATETIME(6)` | YES | Waktu soft-delete |
| `ActiveFlag` | `TINYINT(1)` | YES | Computed `STORED`: `IF(is_deleted = 0, 1, NULL)` |
| `CreatedAt` | `DATETIME(6)` | NO | Waktu dibuat |
| `ModifiedAt` | `DATETIME(6)` | YES | Waktu diubah |

- **Unique Index**: `(slug, ActiveFlag)`

#### Struktur JSON `portal_settings` (`ElectionPortalSettings`)

| Key JSON | Tipe & Batas | Wajib | Default | Keterangan |
| --- | --- | --- | --- | --- |
| `portal_title` | `string` (max 120) | Ya | - | Judul pada portal pemilihan |
| `login_subtitle` | `string` (max 255) | Tidak | `null` | Subjudul di halaman login |
| `logo_url` | `string` (max 500) | Tidak | `null` | URL/key logo portal |
| `favicon_url` | `string` (max 500) | Tidak | `null` | URL/key favicon portal |
| `theme_preset` | `string` (max 32) | Ya | `"indigo"` | Preset tema UI |
| `custom_primary_hex` | `string` (max 7) | Tidak | `null` | Warna primer hex `#RRGGBB` |
| `border_radius` | `string` (max 16) | Ya | `"0.5rem"` | Radius sudut komponen UI |
| `default_mode` | `string` (max 10) | Ya | `"dark"` | Mode tampilan awal (`dark` / `light`) |
| `support_contact` | `string` (max 255) | Tidak | `null` | Kontak bantuan panitia |

### 4. `election_admins`
Tabel relasi many-to-many antara `elections` dan `admins` (panitia admin per pemilihan). Tidak memakai soft delete (`DELETE` menghapus baris secara fisik).

| Kolom | Tipe | Null | Keterangan |
| --- | --- | --- | --- |
| `election_id` | `CHAR(36)` | NO | Composite PK, FK -> `elections.Id` (`RESTRICT`) |
| `admin_id` | `CHAR(36)` | NO | Composite PK, FK -> `admins.Id` (`RESTRICT`) |
| `AssignedAt` | `DATETIME(6)` | NO | Waktu admin ditugaskan |

- **Query Filter**: `!e.Admin.IsDeleted && !e.Election.IsDeleted`

### 5. `election_voters`
Tabel relasi many-to-many antara `elections` dan `voters` (daftar pemilih tetap per pemilihan).

| Kolom | Tipe | Null | Keterangan |
| --- | --- | --- | --- |
| `Id` | `CHAR(36)` | NO | Primary Key |
| `election_id` | `CHAR(36)` | NO | FK -> `elections.Id` (`CASCADE`) |
| `voter_id` | `CHAR(36)` | NO | FK -> `voters.Id` (`CASCADE`) |
| `has_voted` | `TINYINT(1)` | NO | Default `0`, status sudah voting pada pemilihan ini |
| `voted_at` | `DATETIME(6)` | YES | Waktu pemilih mengirimkan suara |
| `CreatedAt` | `DATETIME(6)` | NO | Waktu didaftarkan |
| `ModifiedAt` | `DATETIME(6)` | YES | Waktu diubah |

- **Unique Index**: `(election_id, voter_id)`
- **Query Filter**: `!e.Election.IsDeleted && !e.Voter.IsDeleted`

### 6. `candidates`
Menyimpan daftar kandidat pada suatu pemilihan.

| Kolom | Tipe | Null | Keterangan |
| --- | --- | --- | --- |
| `Id` | `CHAR(36)` | NO | Primary Key |
| `election_id` | `CHAR(36)` | NO | FK -> `elections.Id` (`CASCADE`) |
| `OrderNumber` | `INT` | NO | Nomor urut kandidat |
| `name` | `VARCHAR(100)` | NO | Nama kandidat |
| `picture_url` | `VARCHAR(100)` | NO | URL atau S3 object key foto kandidat |
| `description` | `TEXT` | YES/NO | Visi, misi, atau deskripsi kandidat |
| `is_deleted` | `TINYINT(1)` | NO | Default `0`, indexed |
| `deleted_at` | `DATETIME(6)` | YES | Waktu soft-delete |
| `ActiveFlag` | `TINYINT(1)` | YES | Computed `STORED`: `IF(is_deleted = 0, 1, NULL)` |
| `CreatedAt` | `DATETIME(6)` | NO | Waktu dibuat |
| `ModifiedAt` | `DATETIME(6)` | YES | Waktu diubah |

- **Unique Index**: `(name, ActiveFlag)`
- **Principal Key Tambahan**: `(Id, election_id)` (digunakan oleh `votes` untuk menjaga integritas lintas tabel)
- **Query Filter**: `!e.IsDeleted && !e.Election.IsDeleted`

### 7. `votes`
Menyimpan suara masuk tanpa menyimpan `voter_id` (anonim).

| Kolom | Tipe | Null | Keterangan |
| --- | --- | --- | --- |
| `Id` | `CHAR(36)` | NO | Primary Key |
| `candidate_id` | `CHAR(36)` | NO | FK komposit -> `candidates.Id` (`CASCADE`) |
| `election_id` | `CHAR(36)` | NO | FK komposit -> `candidates.election_id` & FK -> `elections.Id` (`CASCADE`) |
| `CreatedAt` | `DATETIME(6)` | NO | Waktu suara dicatat |
| `ModifiedAt` | `DATETIME(6)` | YES | Waktu diubah |

- **Composite FK**: `(candidate_id, election_id)` -> `candidates(Id, election_id)` memastikan suara hanya bisa masuk ke kandidat yang memang milik pemilihan tersebut.
- **Query Filter**: `!e.Candidate.IsDeleted && !e.Election.IsDeleted`

### 8. `refresh_tokens`
Menyimpan refresh token milik `Admin` atau `Voter` (tepat satu pemilik per baris).

| Kolom | Tipe | Null | Keterangan |
| --- | --- | --- | --- |
| `Id` | `CHAR(36)` | NO | Primary Key (dipakai juga sebagai prefix token client) |
| `admin_id` | `CHAR(36)` | YES | FK -> `admins.Id` (`ClientNoAction`) |
| `voter_id` | `CHAR(36)` | YES | FK -> `voters.Id` (`ClientNoAction`) |
| `TokenHash` | `LONGTEXT` | NO | SHA-256 hash dari secret refresh token |
| `ExpiresAtUtc` | `DATETIME(6)` | NO | Waktu kedaluwarsa token |
| `RevokedAtUtc` | `DATETIME(6)` | YES | Waktu token dicabut (Concurrency Token) |
| `CreatedAt` | `DATETIME(6)` | NO | Waktu dibuat |
| `ModifiedAt` | `DATETIME(6)` | YES | Waktu diubah |

- **Check Constraint**: `ck_refresh_tokens_exactly_one_owner` -> `(admin_id IS NOT NULL AND voter_id IS NULL) OR (admin_id IS NULL AND voter_id IS NOT NULL)`
- **Query Filter**: `(e.Admin != null && !e.Admin.IsDeleted) || (e.Voter != null && !e.Voter.IsDeleted)`

---

## Catatan Operasional

- **Belum ada EF Migrations**: `EnsureCreated()` hanya membuat tabel saat database kosong dan tidak mengubah tabel yang sudah ada. Perubahan model setelah database dibuat memerlukan drop & recreate database atau `ALTER TABLE` manual (atau mulai menggunakan `dotnet ef migrations`).
- **Bootstrap SuperAdmin**: Saat startup, jika `BootstrapSuperAdmin:Password` diisi dan belum ada row `admins` dengan `role = 'SuperAdmin'`, aplikasi otomatis membuat akun `superadmin`.

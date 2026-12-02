# TaskFlow — ASP.NET Core & React Kanban Görev Yönetimi

[![CI](https://github.com/emirhandemir0/taskflow-dotnet-react/actions/workflows/ci.yml/badge.svg)](https://github.com/emirhandemir0/taskflow-dotnet-react/actions/workflows/ci.yml)

Kullanıcı bazlı proje ve Kanban görev yönetimi sunan uçtan uca **ASP.NET Core (.NET 10) Web API + React (Vite)** uygulaması.

> **Özellikler:** PBKDF2 parola özetleme, JWT Bearer kimlik doğrulama, EF Core SQLite kalıcılığı, kullanıcı sahiplik kontrolü, OpenAPI şeması (`/openapi/v1.json`), xUnit birim/entegrasyon testleri ve 3 sütunlu Kanban arayüzü (`Yapılacak` · `Devam Ediyor` · `Tamamlandı`).

---

## Mimari

```mermaid
flowchart LR
    UI["React + Vite Frontend\n(Kanban Panosu)"] -->|REST + JWT Bearer| API["ASP.NET Core Web API\n(Controllers + Services)"]
    API --> AUTH["JwtTokenService &\nPBKDF2 PasswordHasher"]
    API --> EF["EF Core DbContext\n(SQLite)"]
    TESTS["xUnit Test Suite\n(In-Memory SQLite)"] --> API
```

---

## API Uç Noktaları

| Yöntem | Uç Nokta | Açıklama | Yetki |
|---|---|---|---|
| `GET` | `/api/health` | Servis sağlık kontrolü | Açık |
| `POST` | `/api/auth/register` | Yeni kullanıcı kaydı ve JWT üretimi | Açık |
| `POST` | `/api/auth/login` | Giriş ve JWT üretimi | Açık |
| `GET` | `/api/projects` | Kullanıcının projelerini listeler | JWT |
| `POST` | `/api/projects` | Yeni proje oluşturur | JWT |
| `DELETE` | `/api/projects/{id}` | Projeyi ve bağlı görevlerini siler | JWT |
| `GET` | `/api/projects/{projectId}/tasks` | Projeye ait görevleri listeler | JWT |
| `POST` | `/api/projects/{projectId}/tasks` | Projeye yeni görev ekler | JWT |
| `PATCH` | `/api/tasks/{id}` | Görev başlığı, açıklaması, durumu veya önceliğini günceller | JWT |
| `DELETE` | `/api/tasks/{id}` | Görevi siler | JWT |

---

## Yerel Kurulum ve Çalıştırma

### 1. Backend (ASP.NET Core Web API)

```bash
cd backend
dotnet test
dotnet run --project TaskFlow.Api
```

- Varsayılan adres: `http://localhost:5099` (veya terminaldeki dinleme adresi)
- Açılışta otomatik demo kullanıcı oluşturulur: `demo@taskflow.local` / `Demo1234!`

### 2. Frontend (React + Vite)

```bash
cd frontend
npm install
npm run dev
```

- Tarayıcıda `http://localhost:5173` adresini açın ve **"Demo Hesabı Doldur"** butonuyla tek tıkla giriş yapın.

---

## Lisans

MIT — [Emirhan Demir](https://github.com/emirhandemir0)

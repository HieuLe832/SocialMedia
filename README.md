# SocialMedia

SocialMedia là ứng dụng mạng xã hội có giao diện tiếng Việt. Người dùng có thể theo dõi nhau, chia sẻ bài viết kèm ảnh và nhắn tin riêng. Trang **Hệ thống** tại `/system` cho phép xem sơ đồ kiến trúc và tìm hiểu đường đi của một yêu cầu từ trình duyệt đến cơ sở dữ liệu ngay cả khi chưa đăng nhập.

## Tính năng

- **Bảng tin** — Đăng bài, thêm ảnh, thích, bình luận và lưu bài để đọc lại.
- **Khám phá** — Tìm người dùng, theo dõi tài khoản và tùy chỉnh ảnh đại diện trên trang cá nhân.
- **Thông báo** — Chuông và hộp thông báo cập nhật qua RabbitMQ và SignalR khi có lượt thích, bình luận, trả lời hoặc theo dõi mới.
- **Trò chuyện** — Gửi tin nhắn riêng và xem trạng thái trực tuyến được cập nhật theo thời gian thực qua SignalR.
- **Kiểm duyệt** — Người dùng có thể báo cáo nội dung. Kiểm duyệt viên xử lý báo cáo tại `/moderation`.

## Chạy trên máy phát triển

### Windows

Cài Git, .NET SDK 10, Node.js 22 kèm npm, Windows Terminal và Docker Desktop. Khởi động Docker Desktop, mở PowerShell tại thư mục gốc của repo và chạy:

```powershell
.\start-dev.ps1
```

[Script PowerShell](start-dev.ps1) mở một cửa sổ Windows Terminal với hai khung song song. Khung bên trái tạo `.env` nếu cần, khởi động các dịch vụ trong Compose và chạy migration trước khi khởi động API. Khung bên phải cài các gói npm và chạy Vite.

Nếu chính sách PowerShell chặn script, có thể chạy `powershell.exe -ExecutionPolicy Bypass -File .\start-dev.ps1`. Để chạy riêng từng dịch vụ, dùng `-Mode Backend` hoặc `-Mode Frontend`. Khi muốn dừng, nhấn `Ctrl+C` ở mỗi khung và chạy `docker compose stop`.

### Linux hoặc WSL

Các lệnh dưới đây dùng Bash trên Linux hoặc WSL. Cài Git, .NET SDK 10, Node.js 22 kèm npm, Docker có Compose v2 hỗ trợ `--wait`, OpenSSL và tmux. Khởi động Docker trước khi chạy.

```bash
git clone https://github.com/HieuLe832/SocialMedia.git
cd SocialMedia
./start-dev.sh
```

[Lệnh khởi động](start-dev.sh) mở hai khung trong phiên tmux `socialmedia-dev`. Một khung cài các gói npm và chạy Vite. Khung còn lại tạo `.env` từ [mẫu](.env.example) nếu tệp chưa tồn tại, sinh khóa ký JWT, khởi động PostgreSQL 17 và RabbitMQ theo cấu hình mẫu, áp dụng migration của EF Core rồi chạy API.

Nếu không dùng tmux, mở hai terminal ở thư mục gốc và chạy `./start-dev.sh --backend` ở một terminal, `./start-dev.sh --frontend` ở terminal còn lại.

| Dịch vụ | Địa chỉ mặc định |
| --- | --- |
| Giao diện React | [http://localhost:5173](http://localhost:5173) |
| API ASP.NET Core | `http://localhost:5080/api/v1` |
| Đặc tả OpenAPI trong môi trường Development | [http://localhost:5080/openapi/v1.json](http://localhost:5080/openapi/v1.json) |
| PostgreSQL | `127.0.0.1:55432` |

**Thử lần đầu** — Đợi API khởi động, mở [trang đăng ký](http://localhost:5173/register) và tạo tài khoản. Đăng một bài có ảnh, chọn **Lưu** rồi mở **Đã lưu** để xem lại. Để thử nhắn tin, đăng ký tài khoản thứ hai trong cửa sổ riêng tư và tìm tài khoản đầu tiên trong **Khám phá**.

### Thử thông báo qua RabbitMQ

Với tệp `.env` mới, hai script khởi động đã bật RabbitMQ. Nếu đang dùng `.env` cũ, thêm hai dòng sau rồi chạy lại script để áp dụng migration và khởi động broker cục bộ.

```dotenv
COMPOSE_PROFILES=rabbitmq
RabbitMQ__Uri=amqp://socialmedia:socialmedia_local_dev@127.0.0.1:5672
```

Mở **Thông báo** ở tài khoản thứ nhất. Dùng cửa sổ riêng tư đăng nhập tài khoản thứ hai và theo dõi tài khoản thứ nhất. Hộp thông báo và số chưa đọc sẽ tự cập nhật. Mở [Hệ thống → RabbitMQ](http://localhost:5173/system) để thử các tình huống minh họa. Trang này không đọc hàng đợi thật.

- Chạy `docker compose stop rabbitmq` rồi dùng tài khoản thứ hai thích một bài viết của tài khoản thứ nhất. API vẫn ghi được thông báo. Trang đang mở kiểm tra lại mỗi 30 giây. Chạy `docker compose start rabbitmq` để worker gửi tiếp các bản ghi đang chờ.
- Để tắt tích hợp, để trống cả hai biến rồi khởi động lại. Khi đó hệ thống giữ cách tải định kỳ như bản demo Docker. Muốn dùng broker riêng, chỉ đặt `RabbitMQ__Uri` và dùng vhost riêng cho từng môi trường. Nếu đổi `RABBITMQ_USER`, `RABBITMQ_PASSWORD` hay `RABBITMQ_PORT` của Compose, cập nhật cả URI. Thông tin mẫu chỉ dùng tại máy phát triển.
- PostgreSQL lưu cờ `PendingDelivery` trong cùng giao dịch với thông báo. Migration đặt cờ của dữ liệu cũ thành false. Có thể theo dõi tồn đọng bằng `SELECT count(*) FROM "Notifications" WHERE "PendingDelivery"`. Để quay lui, dừng API rồi đưa EF về `20261225051630_AddUserLastSeenAt`. Thao tác này xóa cờ và chỉ mục, giữ nguyên hộp thông báo nhưng mất trạng thái gửi đang chờ.
- [Worker](backend/SocialMedia.Infrastructure/Notifications/RabbitNotificationWorker.cs) phát ID thông báo và ID người nhận qua exchange fanout `notifications.changed.v1`. Mỗi API có hàng đợi tạm riêng, giới hạn 1.000 tín hiệu và thời gian sống 30 giây. Xác nhận từ broker chỉ đảm bảo khâu phát. Trình duyệt có thể bỏ lỡ hoặc nhận lặp tín hiệu nên luôn đọc lại số chưa đọc từ API.

#### Hai worker cùng gửi thông báo

Mở **Hệ thống → RabbitMQ → Hai worker** để xem ví dụ 51 thông báo. Hoặc chạy [kiểm thử tích hợp](backend/SocialMedia.Tests/Integration/NotificationOutboxTests.cs) với PostgreSQL bằng `dotnet test SocialMedia.slnx --filter FullyQualifiedName~NotificationOutboxTests` sau khi đặt `SOCIALMEDIA_TEST_POSTGRES` như hướng dẫn bên dưới.

1. [Outbox](backend/SocialMedia.Infrastructure/Notifications/NotificationOutbox.cs) dùng một câu lệnh PostgreSQL để chọn tối đa 50 dòng theo `CreatedAt, Id` và ghi mã cùng thời hạn giữ lô (lease). `FOR UPDATE SKIP LOCKED` giúp worker B bỏ qua những dòng A đang khóa. Khi câu lệnh kết thúc, PostgreSQL nhả khóa. Lease còn hiệu lực nên B vẫn có thể lấy bản thứ 51 trong khi A chờ RabbitMQ.
2. Worker dành tối đa 20 giây để nhận và phát một lô, trong đó mỗi lần chờ xác nhận có giới hạn 10 giây. Nếu lỗi giữa lô, worker ghi nhận phần đã được xác nhận và trả phần còn lại về hàng chờ trong một lần cập nhật.
3. Nếu worker dừng đột ngột hoặc không ghi được kết quả, worker khác có thể nhận lại lô sau 30 giây tính từ lúc nhận. Mã lease mới ngăn worker cũ ghi đè kết quả. Tín hiệu vẫn có thể đến lặp hoặc sai thứ tự nếu broker đã nhận trước khi worker dừng. Trình duyệt luôn tải lại số chưa đọc từ API.

**Nâng cấp và quay lui** — Áp dụng migration `20261226151726_LeaseNotificationBatches` trước khi chạy API mới. Hai cột mới cho phép null nên các thông báo đang chờ vẫn gửi được. Worker cũ không kiểm tra lease, hãy dừng chúng trước khi bật worker mới để hạn chế gửi trùng. Để quay lui, dừng các API rồi đưa EF về `20261226143212_AddNotificationOutbox` và chạy lại phiên bản trước. Cờ `PendingDelivery` được giữ nguyên, các lô còn dở có thể phát lại.

### Thử xử lý đồng thời

Mở [Hệ thống](http://localhost:5173/system) → **Xử lý đồng thời**, chọn **4 tác vụ** rồi bấm **Chạy thí nghiệm**. So sánh ba biểu đồ trên cùng thang thời gian. Ở cách ghi đè, cả bốn tác vụ đọc 0 và ghi 1. Với phép tăng nguyên tử, hãy tìm tác vụ ghi 1 đầu tiên rồi lần theo các giá trị tới 4.

Bài viết ngay dưới biểu đồ giải thích [mã chạy thí nghiệm](backend/SocialMedia.Application/ConcurrencyLab.cs) và cách [PostgreSQL xử lý yêu cầu thích bài lặp lại](backend/SocialMedia.Infrastructure/Posts/EfPostLikes.cs). Mục **Nhật ký thay đổi** cũng có đường dẫn đến thí nghiệm.

Mỗi lần chạy gọi `POST /api/v1/system/concurrency` với `{"workers":4}`. API nhận từ 2 đến 8 tác vụ và mặc định giới hạn 12 lần chạy mỗi phút cho mỗi IP. Bạn không cần đăng nhập. Mỗi bộ đếm chỉ tồn tại trong lần chạy đó. Khoảng chờ 80 ms mô phỏng I/O để dễ quan sát, nên thời gian đo được không phản ánh hiệu năng cơ sở dữ liệu.

### Cấu hình và dừng dịch vụ

- Nếu đổi cổng, tên cơ sở dữ liệu hoặc thông tin đăng nhập PostgreSQL trong `.env`, cập nhật cả `ConnectionStrings__DefaultConnection`. Giữ `Auth__SigningKey` bí mật và không commit `.env`.
- [Vite](frontend/vite.config.ts) chuyển tiếp `/api` và `/uploads` đến API. Nếu API dùng cổng khác, đặt `SOCIALMEDIA_API_TARGET` trong `frontend/.env.local` rồi khởi động lại Vite.
- Để tách khỏi tmux và giữ ứng dụng chạy, nhấn `Ctrl+B` rồi `D`. Quay lại bằng `tmux attach -t socialmedia-dev`.
- Để dừng, chạy `tmux kill-session -t socialmedia-dev` hoặc nhấn `Ctrl+C` ở từng terminal nếu chạy riêng. Sau đó chạy `docker compose stop` để dừng các dịch vụ và giữ dữ liệu.

## Kiểm thử

Trên Windows, chạy `powershell.exe -ExecutionPolicy Bypass -File .\tests\start-dev.Tests.ps1` từ thư mục gốc để kiểm thử script khởi động.

Chạy từ thư mục gốc. Các bài kiểm thử giao diện với Vitest và bước build không cần API đang chạy.

```bash
cd frontend
npm ci
npm test
npm run build
cd ..
```

Kiểm thử tích hợp và Playwright cần máy chủ PostgreSQL cho phép tài khoản kiểm thử **tạo cơ sở dữ liệu**. Bộ kiểm thử tạo và xóa cơ sở dữ liệu tạm. Chỉ dùng máy chủ dành cho phát triển hoặc kiểm thử.

Sau khi chạy `start-dev.sh`, có thể dùng lại PostgreSQL cục bộ và chuỗi kết nối trong `.env` ở thư mục gốc.

```bash
docker compose up -d --wait
source .env
export SOCIALMEDIA_TEST_RABBITMQ="${RabbitMQ__Uri:-}"
export SOCIALMEDIA_TEST_POSTGRES="$ConnectionStrings__DefaultConnection"

dotnet restore SocialMedia.slnx
dotnet test SocialMedia.slnx --no-restore --configuration Release

cd frontend
npx playwright install --with-deps chromium
npm run test:e2e
```

Nếu không đặt `SOCIALMEDIA_TEST_RABBITMQ`, bộ kiểm thử bỏ qua hai bài cần broker thật. Dùng broker phát triển hoặc kiểm thử riêng.

[Script Playwright](frontend/tests/run-e2e.sh) tự khởi động API riêng trên cổng `5087`. Xem [quy trình CI](.github/workflows/test.yml) để biết cách chạy kiểm thử trên GitHub Actions.

## Chạy bản demo bằng Docker

Bản demo đóng gói cả giao diện, API và PostgreSQL. Chỉ cần Git, Bash, OpenSSL và Docker Compose v2. Chạy từ thư mục gốc của repo.

```bash
./deploy/scripts/prepare.sh
./deploy/scripts/demo.sh up -d --build
./deploy/scripts/ca.sh .demo/root.crt
curl --cacert .demo/root.crt https://localhost:8443/
```

Mở [https://localhost:8443](https://localhost:8443). Caddy dùng chứng chỉ do CA nội bộ cấp nên trình duyệt có thể cảnh báo nếu chưa tin cậy CA này. Lệnh `curl` ở trên dùng chứng chỉ CA của bản demo để xác minh kết nối. Dừng các dịch vụ bằng `./deploy/scripts/demo.sh down`.

## Cấu trúc mã nguồn

| Thư mục | Nội dung |
| --- | --- |
| [frontend/src](frontend/src) | Giao diện React và TypeScript, định tuyến, truy vấn dữ liệu với TanStack Query và kết nối SignalR |
| [SocialMedia.Api](backend/SocialMedia.Api) | API HTTP, xác thực, cấu hình dịch vụ và các hub SignalR |
| [SocialMedia.Application](backend/SocialMedia.Application) | Các chức năng ứng dụng và giao diện dịch vụ |
| [SocialMedia.Domain](backend/SocialMedia.Domain) | Thực thể và quy tắc nghiệp vụ |
| [SocialMedia.Infrastructure](backend/SocialMedia.Infrastructure) | Truy cập PostgreSQL bằng EF Core và quản lý migration |
| [SocialMedia.Tests](backend/SocialMedia.Tests) và [frontend/tests](frontend/tests) | Kiểm thử backend, giao diện và luồng sử dụng trên trình duyệt |
| [deploy](deploy) | Dockerfile, cấu hình Caddy, giám sát, sao lưu và khôi phục bản demo |

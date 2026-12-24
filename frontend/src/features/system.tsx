import { useState } from "react";
import { Link } from "react-router-dom";
import {
  Activity,
  ArrowLeft,
  Database,
  Globe,
  Layers,
  Network,
  Server,
  Split,
  type LucideIcon,
} from "lucide-react";
import { Brand } from "../components/ui";
import { ActivityMap, type RequestFlow } from "./system-activity";
import { Architecture } from "./system-architecture";
import "./system.css";

const views = [
  { id: "activity", label: "Hoạt động", Icon: Activity },
  { id: "deployment", label: "Triển khai", Icon: Network },
  { id: "architecture", label: "Clean Architecture", Icon: Layers },
  { id: "requests", label: "Luồng request", Icon: Split },
] as const;

const flows: RequestFlow[] = [
  {
    label: "Bảng tin",
    endpoint: "GET /api/v1/feed",
    result: "200 OK · PostPageResponse",
    steps: [
      ["Frontend", "Feed / TanStack Query", "Gửi cursor và limit qua ApiClient, kèm Bearer token."],
      ["API", "PostsController.Feed", "Xác thực JWT và session, kiểm tra tham số rồi lấy viewer ID."],
      ["Application", "IPostQueries.FeedAsync", "Port định nghĩa hợp đồng đọc bảng tin."],
      ["Infrastructure", "EfPostQueries + Visibility", "Lọc bài viết nhìn thấy của bản thân và người đang theo dõi, tính like/comment/bookmark."],
      ["PostgreSQL", "SQL projection", "Sắp xếp CreatedAt, Id giảm dần và đọc thêm một dòng để tạo cursor tiếp theo."],
    ],
  },
  {
    label: "Đăng bài",
    endpoint: "POST /api/v1/posts",
    result: "201 Created · PostResponse",
    steps: [
      ["Frontend", "Post composer", "Gửi nội dung bài viết qua ApiClient."],
      ["API", "PostsController.Create", "Xác thực người dùng, kiểm tra WritePostRequest."],
      ["Application", "PostCommands.CreateAsync", "Chuẩn hóa nội dung, cấp ID và thời điểm; gọi IPostWrites."],
      ["Domain", "ContentRules", "Kiểm tra nội dung và độ dài hợp lệ."],
      ["Infrastructure", "EfPostWrites + EfPostQueries", "Lưu bài viết bằng EF Core, sau đó đọc lại read model."],
      ["PostgreSQL", "Posts", "Ghi dữ liệu bài viết và truy vấn bản ghi để trả về client."],
    ],
  },
  {
    label: "Kiểm duyệt",
    endpoint: "PATCH /api/v1/moderation/reports/{id}",
    result: "200 OK · ReportResponse",
    steps: [
      ["Frontend", "Moderation", "Moderator gửi quyết định cùng ghi chú."],
      ["API", "ReportsController.Resolve", "Kiểm tra JWT, session và quyền Moderator."],
      ["Application", "ReportCommands", "Chuẩn hóa ghi chú, gọi IReportStore.ResolveAsync."],
      ["Infrastructure", "EfReportStore.ResolveAsync", "Mở transaction, đọc report và đánh giá quyết định."],
      ["Domain", "ReportDecisionPolicy", "Xác định hành động hợp lệ cho loại đối tượng báo cáo."],
      ["PostgreSQL", "Reports + target", "Conditional update giành quyền xử lý report; ẩn nội dung hoặc vô hiệu tài khoản, thu hồi session trong cùng transaction."],
    ],
  },
  {
    label: "Đăng nhập",
    endpoint: "POST /api/v1/auth/login",
    result: "200 OK · JWT + refresh cookie",
    steps: [
      ["Frontend", "AuthPage", "Gửi tên đăng nhập/email và mật khẩu qua HTTPS."],
      ["API", "AuthController.Login", "Kiểm tra dữ liệu và điều phối đăng nhập."],
      ["Application", "Authentication.LoginAsync", "Chuẩn hóa login rồi gọi IAuthenticationStore."],
      ["Infrastructure", "IdentityAuthentication", "Kiểm tra password, lockout, tài khoản đang hoạt động; cấp token qua TokenService."],
      ["PostgreSQL", "Users + Sessions", "Lưu session và hash refresh token. Các request Bearer tiếp theo kiểm tra session còn hiệu lực."],
    ],
  },
];

function Node({
  Icon,
  name,
  detail,
}: {
  Icon: LucideIcon;
  name: string;
  detail: string;
}) {
  return (
    <div className="system-node">
      <Icon size={25} aria-hidden="true" />
      <strong>{name}</strong>
      <span>{detail}</span>
    </div>
  );
}

function Connector({ label }: { label: string }) {
  return (
    <div className="system-connector">
      <span>{label}</span>
      <i aria-hidden="true" />
    </div>
  );
}

function Deployment() {
  return (
    <>
      <section className="system-panel">
        <div className="system-section-heading">
          <div>
            <h2>Kiến trúc triển khai</h2>
            <p>Docker Compose production demo · một Web API và PostgreSQL</p>
          </div>
          <code>compose.demo.yaml</code>
        </div>
        <div className="system-deployment">
          <Node Icon={Globe} name="Trình duyệt" detail="React 18 · TypeScript · TanStack Query" />
          <Connector label="HTTPS" />
          <div className="system-boundary">
            <span className="system-boundary-label">Mạng proxy</span>
            <Node Icon={Server} name="Caddy / web" detail="React SPA · TLS · reverse proxy" />
            <Connector label="/api · uploads" />
            <Node Icon={Layers} name=".NET 10 / API" detail="ASP.NET Core · REST · JWT · proxy + data" />
          </div>
          <Connector label="EF Core" />
          <div className="system-boundary system-data-boundary">
            <span className="system-boundary-label">Mạng data nội bộ</span>
            <Node Icon={Database} name="PostgreSQL 17" detail="Dữ liệu nghiệp vụ · Identity · sessions" />
            <div className="system-secondary-node">
              <strong>migrate</strong>
              <span>Chạy trước API · EF migrations</span>
            </div>
          </div>
        </div>
        <div className="system-storage">
          <Database size={19} aria-hidden="true" />
          <p>
            <strong>Persistent volumes</strong> · PostgreSQL lưu database, API lưu ảnh avatar trong volume riêng.
          </p>
        </div>
      </section>
      <section className="system-panel">
        <div className="system-section-heading">
          <div>
            <h2><Activity size={21} /> Observability</h2>
            <p>Profile monitoring tùy chọn trong Docker Compose</p>
          </div>
          <code>monitoring</code>
        </div>
        <div className="system-monitor-grid">
          <div className="system-monitor-source">
            <div>
              <strong>API</strong>
              <small>OTLP metrics · HTTP, DB, runtime</small>
            </div>
            <div>
              <strong>Caddy</strong>
              <small>Prometheus scrape · :2020/metrics</small>
            </div>
            <div>
              <strong>Blackbox exporter</strong>
              <small>Probes · HTTPS, live, ready</small>
            </div>
          </div>
          <Connector label="Metrics" />
          <Node Icon={Database} name="Prometheus" detail="Chuỗi thời gian · thu thập metrics" />
          <Connector label="Dữ liệu truy vấn" />
          <Node Icon={Activity} name="Grafana" detail="Dashboards · alert rules · localhost:3001" />
        </div>
        <p className="system-note">Health checks trên cổng nội bộ API :8081. Sơ đồ mô tả cấu hình triển khai, trạng thái runtime được theo dõi trong Grafana.</p>
      </section>
    </>
  );
}

function Requests() {
  const [flow, setFlow] = useState(flows[0]);
  return (
    <section className="system-panel">
      <div className="system-section-heading">
        <div>
          <h2>Request đi qua backend như thế nào?</h2>
          <p>Chọn một tác vụ để lần theo các thành phần thực tế.</p>
        </div>
      </div>
      <div className="system-flow-options" role="group" aria-label="Tác vụ minh họa">
        {flows.map((item) => (
          <button key={item.label} aria-pressed={flow === item} onClick={() => setFlow(item)}>
            {item.label}
          </button>
        ))}
      </div>
      <div className="system-endpoint"><code>{flow.endpoint}</code></div>
      <ol className="system-steps">
        {flow.steps.map(([layer, name, detail]) => (
          <li key={name}>
            <span className="system-step-layer">{layer}</span>
            <div>
              <strong>{name}</strong>
              <p>{detail}</p>
            </div>
          </li>
        ))}
      </ol>
      <div className="system-response">
        <span>↳ Trả về frontend</span>
        <code>{flow.result}</code>
      </div>
    </section>
  );
}

export function SystemPage() {
  const [view, setView] = useState<(typeof views)[number]["id"]>("activity");
  return (
    <div className="system-page">
      <header className="system-header">
        <Brand />
        <Link to="/" className="btn secondary">
          <ArrowLeft size={17} /> Về Mạch
        </Link>
      </header>
      <main className="system-main">
        <div className="system-intro">
          <div>
            <h1>Kiến trúc hệ thống</h1>
            <p>Khám phá cách Mạch xử lý dữ liệu, request và vận hành.</p>
          </div>
          <div className="system-summary">
            <div><strong>50</strong><span>REST operations</span></div>
            <div><strong>4</strong><span>Backend projects</span></div>
            <div><strong>1</strong><span>PostgreSQL DB</span></div>
          </div>
        </div>
        <nav className="system-view-nav" aria-label="Sơ đồ hệ thống">
          {views.map(({ id, label, Icon }) => (
            <button key={id} aria-pressed={view === id} onClick={() => setView(id)}>
              <Icon size={19} aria-hidden="true" /> {label}
            </button>
          ))}
        </nav>
        {view === "activity" && <ActivityMap flows={flows} />}
        {view === "deployment" && <Deployment />}
        {view === "architecture" && <Architecture />}
        {view === "requests" && <Requests />}
      </main>
      <footer className="system-footer">Mạch · Tài liệu kiến trúc tương tác</footer>
    </div>
  );
}

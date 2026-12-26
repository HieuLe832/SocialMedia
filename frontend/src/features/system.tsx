import { useState } from "react";
import { Link } from "react-router-dom";
import { ArrowLeft } from "lucide-react";
import { MachIcon, type MachIconName } from "../components/MachIcon";
import { ActivityMap, layerIcons, type RequestFlow } from "./system-activity";
import { Architecture } from "./system-architecture";
import { Changelog } from "./system-changelog";
import { ConcurrencyLab } from "./system-concurrency";
import "./system.css";

const views = [
  { id: "activity", label: "Hoạt động", icon: "metrics" },
  { id: "deployment", label: "Triển khai", icon: "network" },
  { id: "architecture", label: "Clean Architecture", icon: "layers" },
  { id: "requests", label: "Luồng request", icon: "flow" },
  { id: "concurrency", label: "Xử lý đồng thời", icon: "probe" },
  { id: "rabbit", label: "RabbitMQ", icon: "bell" },
  { id: "changelog", label: "Nhật ký thay đổi", icon: "compose" },
] as const;

const flows: RequestFlow[] = [
  {
    label: "Bảng tin",
    endpoint: "GET /api/v1/feed",
    result: "200 OK · PostPageResponse",
    steps: [
      [
        "Frontend",
        "Feed / TanStack Query",
        "Gửi cursor và limit qua ApiClient, kèm Bearer token.",
      ],
      [
        "API",
        "PostsController.Feed",
        "Xác thực JWT và session, kiểm tra tham số rồi lấy viewer ID.",
      ],
      [
        "Application",
        "IPostQueries.FeedAsync",
        "Port định nghĩa hợp đồng đọc bảng tin.",
      ],
      [
        "Infrastructure",
        "EfPostQueries + Visibility",
        "Lọc bài viết nhìn thấy của bản thân và người đang theo dõi, tính like/comment/bookmark.",
      ],
      [
        "PostgreSQL",
        "SQL projection",
        "Sắp xếp CreatedAt, Id giảm dần và đọc thêm một dòng để tạo cursor tiếp theo.",
      ],
    ],
  },
  {
    label: "Đăng bài",
    endpoint: "POST /api/v1/posts",
    result: "201 Created · PostResponse",
    steps: [
      ["Frontend", "Post composer", "Gửi nội dung bài viết qua ApiClient."],
      [
        "API",
        "PostsController.Create",
        "Xác thực người dùng, kiểm tra WritePostRequest.",
      ],
      [
        "Application",
        "PostCommands.CreateAsync",
        "Chuẩn hóa nội dung, cấp ID và thời điểm; gọi IPostWrites.",
      ],
      ["Domain", "ContentRules", "Kiểm tra nội dung và độ dài hợp lệ."],
      [
        "Infrastructure",
        "EfPostWrites + EfPostQueries",
        "Lưu bài viết bằng EF Core, sau đó đọc lại read model.",
      ],
      [
        "PostgreSQL",
        "Posts",
        "Ghi dữ liệu bài viết và truy vấn bản ghi để trả về client.",
      ],
    ],
  },
  {
    label: "Kiểm duyệt",
    endpoint: "PATCH /api/v1/moderation/reports/{id}",
    result: "200 OK · ReportResponse",
    steps: [
      ["Frontend", "Moderation", "Moderator gửi quyết định cùng ghi chú."],
      [
        "API",
        "ReportsController.Resolve",
        "Kiểm tra JWT, session và quyền Moderator.",
      ],
      [
        "Application",
        "ReportCommands",
        "Chuẩn hóa ghi chú, gọi IReportStore.ResolveAsync.",
      ],
      [
        "Infrastructure",
        "EfReportStore.ResolveAsync",
        "Mở transaction, đọc report và đánh giá quyết định.",
      ],
      [
        "Domain",
        "ReportDecisionPolicy",
        "Xác định hành động hợp lệ cho loại đối tượng báo cáo.",
      ],
      [
        "PostgreSQL",
        "Reports + target",
        "Conditional update giành quyền xử lý report; ẩn nội dung hoặc vô hiệu tài khoản, thu hồi session trong cùng transaction.",
      ],
    ],
  },
  {
    label: "Đăng nhập",
    endpoint: "POST /api/v1/auth/login",
    result: "200 OK · JWT + refresh cookie",
    steps: [
      [
        "Frontend",
        "AuthPage",
        "Gửi tên đăng nhập/email và mật khẩu qua HTTPS.",
      ],
      [
        "API",
        "AuthController.Login",
        "Kiểm tra dữ liệu và điều phối đăng nhập.",
      ],
      [
        "Application",
        "Authentication.LoginAsync",
        "Chuẩn hóa login rồi gọi IAuthenticationStore.",
      ],
      [
        "Infrastructure",
        "IdentityAuthentication",
        "Kiểm tra password, lockout, tài khoản đang hoạt động; cấp token qua TokenService.",
      ],
      [
        "PostgreSQL",
        "Users + Sessions",
        "Lưu session và hash refresh token. Các request Bearer tiếp theo kiểm tra session còn hiệu lực.",
      ],
    ],
  },
];

function Node({
  icon,
  name,
  detail,
}: {
  icon: MachIconName;
  name: string;
  detail: string;
}) {
  return (
    <div className="system-node">
      <MachIcon name={icon} size={32} />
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
          <Node
            icon="browser"
            name="Trình duyệt"
            detail="React 18 · TypeScript · TanStack Query"
          />
          <Connector label="HTTPS" />
          <div className="system-boundary">
            <span className="system-boundary-label">Mạng proxy</span>
            <Node
              icon="server"
              name="Caddy / web"
              detail="React SPA · TLS · reverse proxy"
            />
            <Connector label="/api · uploads" />
            <Node
              icon="api"
              name=".NET 10 / API"
              detail="ASP.NET Core · REST · JWT · proxy + data"
            />
          </div>
          <Connector label="EF Core" />
          <div className="system-boundary system-data-boundary">
            <span className="system-boundary-label">Mạng data nội bộ</span>
            <Node
              icon="database"
              name="PostgreSQL 17"
              detail="Dữ liệu nghiệp vụ · Identity · sessions"
            />
            <div className="system-secondary-node">
              <strong>migrate</strong>
              <span>Chạy trước API · EF migrations</span>
            </div>
          </div>
        </div>
        <div className="system-storage">
          <MachIcon name="storage" size={26} />
          <p>
            <strong>Persistent volumes</strong> · PostgreSQL lưu database, API
            lưu ảnh avatar trong volume riêng.
          </p>
        </div>
      </section>
      <section className="system-panel">
        <div className="system-section-heading">
          <div>
            <h2>
              <MachIcon name="metrics" size={27} /> Observability
            </h2>
            <p>Profile monitoring tùy chọn trong Docker Compose</p>
          </div>
          <code>monitoring</code>
        </div>
        <div className="system-monitor-grid">
          <div className="system-monitor-source">
            <div>
              <MachIcon name="api" size={27} />
              <strong>API</strong>
              <small>OTLP metrics · HTTP, DB, runtime</small>
            </div>
            <div>
              <MachIcon name="server" size={27} />
              <strong>Caddy</strong>
              <small>Prometheus scrape · :2020/metrics</small>
            </div>
            <div>
              <MachIcon name="probe" size={27} />
              <strong>Blackbox exporter</strong>
              <small>Probes · HTTPS, live, ready</small>
            </div>
          </div>
          <Connector label="Metrics" />
          <Node
            icon="metrics"
            name="Prometheus"
            detail="Chuỗi thời gian · thu thập metrics"
          />
          <Connector label="Dữ liệu truy vấn" />
          <Node
            icon="dashboard"
            name="Grafana"
            detail="Dashboards · alert rules · localhost:3001"
          />
        </div>
        <p className="system-note">
          Health checks trên cổng nội bộ API :8081. Sơ đồ mô tả cấu hình triển
          khai, trạng thái runtime được theo dõi trong Grafana.
        </p>
      </section>
    </>
  );
}

function FlowSteps({ steps }: { steps: RequestFlow["steps"] }) {
  return (
    <ol className="system-steps">
      {steps.map(([layer, name, detail]) => (
        <li key={name}>
          <span className="system-step-layer">
            <MachIcon name={layerIcons[layer]} size={24} /> {layer}
          </span>
          <div>
            <strong>{name}</strong>
            <p>{detail}</p>
          </div>
        </li>
      ))}
    </ol>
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
      <div
        className="system-flow-options"
        role="group"
        aria-label="Tác vụ minh họa"
      >
        {flows.map((item) => (
          <button
            key={item.label}
            aria-pressed={flow === item}
            onClick={() => setFlow(item)}
          >
            {item.label}
          </button>
        ))}
      </div>
      <div className="system-endpoint">
        <code>{flow.endpoint}</code>
      </div>
      <FlowSteps steps={flow.steps} />
      <div className="system-response">
        <span>↳ Trả về frontend</span>
        <code>{flow.result}</code>
      </div>
    </section>
  );
}

export function SystemPage() {
  type View = (typeof views)[number]["id"];
  const [view, setView] = useState<View>("activity");
  const [scenario, select] = useState(scenarios[0]);

  function openView(id: View, initial?: "workers") {
    setView(id);
    select(initial === "workers" ? workersScenario : scenarios[0]);
  }

  return (
    <div className="system-page">
      <header className="system-header">
        <Link to="/" className="btn secondary">
          <ArrowLeft size={17} /> Về trang chủ
        </Link>
      </header>
      <main className="system-main">
        <div className="system-intro">
          <div>
            <h1>Kiến trúc hệ thống</h1>
            <p>Theo dõi luồng xử lý dữ liệu và hoạt động của hệ thống.</p>
          </div>
          <div className="system-summary">
            <div>
              <MachIcon name="api" size={25} />
              <span>
                <strong>53</strong> REST operations
              </span>
            </div>
            <div>
              <MachIcon name="layers" size={25} />
              <span>
                <strong>4</strong> Backend projects
              </span>
            </div>
            <div>
              <MachIcon name="database" size={25} />
              <span>
                <strong>1</strong> PostgreSQL DB
              </span>
            </div>
          </div>
        </div>
        <nav className="system-view-nav" aria-label="Sơ đồ hệ thống">
          {views.map(({ id, label, icon }) => (
            <button
              key={id}
              aria-pressed={view === id}
              onClick={() => openView(id)}
            >
              <MachIcon name={icon} size={24} /> {label}
            </button>
          ))}
        </nav>
        {view === "activity" && <ActivityMap flows={flows} />}
        {view === "deployment" && <Deployment />}
        {view === "architecture" && <Architecture />}
        {view === "requests" && <Requests />}
        {view === "concurrency" && <ConcurrencyLab />}
        {view === "rabbit" && (
          <NotificationFlow scenario={scenario} select={select} />
        )}
        {view === "changelog" && <Changelog openView={openView} />}
      </main>
    </div>
  );
}

const workersScenario = {
  label: "Hai worker",
  publish:
    "Có 51 thông báo chờ gửi. Worker A nhận 50 bản đầu. Nhờ SKIP LOCKED, B bỏ qua các dòng A đang khóa. Sau khi A nhả khóa, quyền giữ lô (lease) vẫn có hiệu lực trong 30 giây.",
  delivery:
    "B gửi bản thứ 51 ngay cả khi A còn chờ xác nhận. RabbitMQ chuyển tín hiệu đến cả hai máy chủ để Bình nhận được cập nhật dù đang kết nối với máy nào.",
  result:
    "Nếu A dừng đột ngột, B có thể nhận lại lô khi lease hết hạn. B lấy mã mới nên xác nhận đến muộn từ A không thể xóa cờ chờ gửi của B.",
};

const scenarios = [
  {
    label: "Bình thường",
    delivery:
      "Mỗi máy chủ API có một hàng đợi riêng. Máy chủ có kết nối của Bình kiểm tra quyền xem rồi gửi tín hiệu NotificationsChanged cho Bình.",
    publish:
      "Worker nhận tối đa 50 bản ghi đang chờ. Cuối lô, worker chỉ bỏ cờ chờ gửi cho những sự kiện RabbitMQ đã xác nhận.",
    result:
      "Chuông và hộp thông báo cùng tải lại. Một lượt thích mới làm số chưa đọc tăng từ 0 lên 1.",
  },
  {
    label: "Mất kết nối",
    delivery:
      "Trong lúc chờ, SignalR không nhận được tín hiệu mới. Bình vẫn có thể mở hộp thông báo vì API đọc trực tiếp từ PostgreSQL.",
    publish:
      "RabbitMQ tạm ngừng. Cờ chờ gửi vẫn còn trong PostgreSQL. Worker thử kết nối lại sau 5 giây, còn yêu cầu thích bài đã hoàn tất.",
    result:
      "Giao diện vẫn kiểm tra mỗi 30 giây. Khi kết nối phục hồi, sự kiện đến muộn chỉ yêu cầu đọc lại dữ liệu.",
  },
  {
    label: "Gửi trùng",
    delivery:
      "Cùng một ID có thể đến hai lần. Trước mỗi lần gửi, máy chủ kiểm tra Bình còn được xem thông báo hay không, kể cả khi Bình vừa chặn An.",
    publish:
      "Worker dừng sau khi RabbitMQ nhận sự kiện nhưng trước khi bỏ cờ. Khi hết thời hạn giữ lô, worker khác có thể phát lại cùng một ID.",
    result:
      "Trình duyệt đọc số chưa đọc từ API, không cộng thêm theo từng sự kiện. Hai lần gửi vẫn chỉ có một lượt thích.",
  },
  workersScenario,
];

type Scenario = (typeof scenarios)[number];

function NotificationFlow({
  scenario,
  select,
}: {
  scenario: Scenario;
  select: (scenario: Scenario) => void;
}) {
  return (
    <section className="system-panel">
      <div className="system-section-heading">
        <div>
          <h2>Từ lượt thích đến chuông thông báo</h2>
          <p>
            Minh họa khi bật RabbitMQ. Chọn tình huống để xem điều gì xảy ra sau
            khi An thích bài của Bình. Bình luận và lượt theo dõi cũng đi theo
            luồng này.
          </p>
        </div>
      </div>
      <div
        className="system-flow-options"
        role="group"
        aria-label="Tình huống gửi thông báo"
      >
        {scenarios.map((item) => (
          <button
            key={item.label}
            aria-pressed={item === scenario}
            onClick={() => select(item)}
          >
            {item.label}
          </button>
        ))}
      </div>
      <div aria-live="polite">
        <FlowSteps
          steps={[
            [
              "PostgreSQL",
              "Transactional Outbox",
              "Lượt thích và thông báo có cờ PendingDelivery được lưu trong cùng giao dịch. Nếu giao dịch thất bại, cả hai đều bị hủy.",
            ],
            [
              "Infrastructure",
              "RabbitMQ · Publisher confirms",
              scenario.publish,
            ],
            ["API", "Fanout và SignalR", scenario.delivery],
            [
              "Frontend",
              "TanStack Query",
              "Trình duyệt chỉ nhận tín hiệu, không nhận nội dung riêng tư. Các tín hiệu trong 250 ms được gộp lại để tải lại dữ liệu từ API.",
            ],
          ]}
        />
        <div className="system-response">
          <span>{scenario.result}</span>
        </div>
      </div>
    </section>
  );
}

import {
  useEffect,
  useLayoutEffect,
  useRef,
  useState,
  useSyncExternalStore,
} from "react";
import { Link } from "react-router-dom";
import {
  Activity, ArrowUpRight, Code2, Database, Globe, HardDrive,
  Layers, Play, Radar, Server, ShieldCheck, Square,
} from "lucide-react";
import { requestActivity } from "../api/activity";
import "./system-activity.css";

type FlowLayer = "Frontend" | "API" | "Application" | "Domain" | "Infrastructure" | "PostgreSQL";

export interface RequestFlow {
  label: string;
  endpoint: string;
  result: string;
  steps: [layer: FlowLayer, name: string, detail: string][];
}

const nodes = [
  {
    id: "frontend",
    label: "React",
    sub: "Trình duyệt",
    icon: Globe,
    wide: [12, 15],
    narrow: [17, 10],
    detail: "ApiClient · TanStack Query",
    text: "Gửi REST request cùng access token trong bộ nhớ và đọc HTTP response.",
  },
  {
    id: "proxy",
    label: "HTTP proxy",
    sub: "Vite / Caddy",
    icon: Server,
    wide: [35, 15],
    narrow: [50, 10],
    detail: "Same-origin reverse proxy",
    text: "Vite proxy ở development, Caddy phục vụ SPA và chuyển /api trong production.",
  },
  {
    id: "api",
    label: "ASP.NET API",
    sub: ".NET 10",
    icon: Radar,
    wide: [50, 39],
    narrow: [50, 30],
    detail: "JWT · Controllers · Middleware",
    text: "Điểm vào backend, kiểm tra JWT, session và quyền. Controller gọi các use case và port qua DI.",
  },
  {
    id: "application",
    label: "Application",
    sub: "Use cases",
    icon: Layers,
    wide: [74, 15],
    narrow: [83, 30],
    detail: "Commands · Queries · Ports",
    text: "Điều phối nghiệp vụ và khai báo hợp đồng với adapter.",
  },
  {
    id: "domain",
    label: "Domain",
    sub: "Business rules",
    icon: ShieldCheck,
    wide: [88, 40],
    narrow: [83, 52],
    detail: "ContentRules · ReportDecisionPolicy",
    text: "Các quy tắc C# thuần để kiểm tra nội dung, thông báo và quyết định kiểm duyệt.",
  },
  {
    id: "infrastructure",
    label: "Infrastructure",
    sub: "EF adapters",
    icon: Code2,
    wide: [68, 64],
    narrow: [50, 52],
    detail: "EF Core · Identity",
    text: "Hiện thực port của Application; dùng PostgreSQL để đọc/ghi và kiểm tra session.",
  },
  {
    id: "postgres",
    label: "PostgreSQL 17",
    sub: "Persistent data",
    icon: Database,
    wide: [88, 83],
    narrow: [83, 76],
    detail: "AppDbContext · Npgsql",
    text: "Lưu bài viết, tài khoản, quan hệ, notification, conversation và report.",
  },
  {
    id: "avatars",
    label: "Avatar volume",
    sub: "File storage",
    icon: HardDrive,
    wide: [53, 86],
    narrow: [50, 76],
    detail: "AvatarStorage",
    text: "File ảnh avatar được lưu trên volume riêng qua adapter IAvatarStorage.",
  },
  {
    id: "prometheus",
    label: "Prometheus",
    sub: "Metrics",
    icon: Activity,
    wide: [25, 64],
    narrow: [17, 52],
    detail: "OTLP · scrape",
    text: "Thu thập số đo HTTP, database và runtime từ profile monitoring tùy chọn.",
  },
  {
    id: "grafana",
    label: "Grafana",
    sub: "Dashboards",
    icon: Activity,
    wide: [12, 86],
    narrow: [17, 76],
    detail: "PromQL · Alert rules",
    text: "Đọc chuỗi thời gian từ Prometheus để hiển thị dashboard và cảnh báo.",
  },
  {
    id: "blackbox",
    label: "Blackbox",
    sub: "Health probes",
    icon: Radar,
    wide: [12, 39],
    narrow: [17, 30],
    detail: "HTTPS · live · ready",
    text: "Kiểm tra HTTPS của Caddy và health check trên cổng nội bộ API.",
  },
] as const;

type NodeId = (typeof nodes)[number]["id"];
const connections: [NodeId, NodeId][] = [
  ["frontend", "proxy"], ["proxy", "api"], ["api", "application"],
  ["api", "infrastructure"], ["application", "domain"], ["application", "infrastructure"],
  ["infrastructure", "domain"], ["infrastructure", "postgres"], ["infrastructure", "avatars"],
  ["api", "prometheus"], ["proxy", "prometheus"], ["blackbox", "prometheus"], ["prometheus", "grafana"],
];

const layerNodes: Record<FlowLayer, NodeId> = {
  Frontend: "frontend", API: "api", Application: "application",
  Domain: "domain", Infrastructure: "infrastructure", PostgreSQL: "postgres",
};

function replayPath(flow: RequestFlow, index: number): NodeId[] {
  if (index === 0) return ["frontend"];
  if (index === flow.steps.length) return ["postgres", "infrastructure", "application", "api", "proxy", "frontend"];
  const from = layerNodes[flow.steps[index - 1][0]];
  const to = layerNodes[flow.steps[index][0]];
  if (from === "frontend" && to === "api") return [from, "proxy", to];
  if (from === "domain" && to === "postgres") return [from, "infrastructure", to];
  if (from === "domain" && to === "infrastructure") return [from, "application", to];
  return [from, to];
}

function SystemGraph({
  selected, onSelect, path, pulseKey, tone,
}: {
  selected: NodeId;
  onSelect: (id: NodeId) => void;
  path: NodeId[];
  pulseKey: string;
  tone: "normal" | "error";
}) {
  const ref = useRef<HTMLDivElement>(null);
  const [size, setSize] = useState({ width: 780, height: 520 });

  useLayoutEffect(() => {
    const element = ref.current!;
    const measure = () => {
      if (element.clientWidth && element.clientHeight)
        setSize({ width: element.clientWidth, height: element.clientHeight });
    };
    measure();
    if (typeof ResizeObserver === "undefined") return;
    const observer = new ResizeObserver(measure);
    observer.observe(element);
    return () => observer.disconnect();
  }, []);

  const narrow = size.width < 560;
  function point(id: NodeId) {
    const node = nodes.find((item) => item.id === id)!;
    const [x, y] = narrow ? node.narrow : node.wide;
    return { x, y };
  }

  const pulseEdges = path.slice(1).map((to, index) => [path[index], to] as [NodeId, NodeId]);
  return (
    <div className={"activity-graph" + (narrow ? " compact" : "")} ref={ref} aria-label="Bản đồ các thành phần hệ thống">
      <div className="activity-graph-caption">
        <span>MẠCH / SYSTEM MAP</span><span>HTTP + BACKEND</span>
      </div>
      {connections.map(([a, b]) => {
        const start = point(a), end = point(b);
        const dx = (end.x - start.x) * size.width / 100;
        const dy = (end.y - start.y) * size.height / 100;
        const matching = pulseEdges.map(([from, to], index) => ({ from, to, index }))
          .filter(({ from, to }) => (from === a && to === b) || (from === b && to === a));
        return (
          <div
            className={"activity-edge" + (matching.length ? " illuminated" : "")}
            key={a + b}
            aria-hidden="true"
            style={{ left: start.x + "%", top: start.y + "%", width: Math.hypot(dx, dy), transform: "rotate(" + Math.atan2(dy, dx) + "rad)" }}
          >
            {matching.map(({ from, index }) => (
              <i key={pulseKey + index} className={"activity-packet tone-" + tone + (from === b ? " reverse" : "")}
                style={{ animationDelay: (index * 170) + "ms" }} />
            ))}
          </div>
        );
      })}
      {nodes.map(({ id, label, sub, icon: Icon }) => {
        const { x, y } = point(id);
        return (
          <button
            key={id} aria-label={label} aria-pressed={selected === id}
            className={"activity-node " + id + (path.includes(id) ? " active" : "")}
            onClick={() => onSelect(id)}
            style={{ left: x + "%", top: y + "%" }}
          >
            <Icon size={id === "api" ? 27 : 19} aria-hidden="true" />
            <span><strong>{label}</strong><small>{sub}</small></span>
          </button>
        );
      })}
      <div className="activity-legend"><i /> Đường kết nối <i className="packet" /> Request / response</div>
    </div>
  );
}

export function ActivityMap({ flows }: { flows: RequestFlow[] }) {
  const events = useSyncExternalStore(requestActivity.subscribe, requestActivity.snapshot);
  const [mode, setMode] = useState<"observe" | "replay">("observe");
  const [selected, setSelected] = useState<NodeId>("api");
  const [flow, setFlow] = useState(flows[0]);
  const [playing, setPlaying] = useState(false);
  const [step, setStep] = useState(-1);
  const [run, setRun] = useState(0);
  const latest = events[0];
  const descriptor = nodes.find((node) => node.id === selected)!;
  const finished = step === flow.steps.length;
  const livePath: NodeId[] = latest
    ? latest.status === 0 || latest.status >= 502
      ? ["frontend", "proxy", "frontend"]
      : ["frontend", "proxy", "api", "proxy", "frontend"]
    : [];
  const path = mode === "observe" ? livePath : step >= 0 ? replayPath(flow, step) : [];

  useEffect(() => {
    if (!playing) return;
    const timer = window.setTimeout(() => {
      setStep(step + 1);
      if (step + 1 === flow.steps.length) setPlaying(false);
    }, 1050);
    return () => window.clearTimeout(timer);
  }, [playing, step, flow]);

  function changeMode(value: "observe" | "replay") {
    setPlaying(false);
    setStep(-1);
    setMode(value);
  }

  return (
    <section className="system-panel activity-panel">
      <div className="activity-header">
        <div>
          <h2>Bản đồ hoạt động</h2>
          <p>Khám phá các kết nối và chuyển động của request qua Mạch.</p>
        </div>
        <div className="activity-mode" role="group" aria-label="Chế độ hoạt động">
          <button aria-pressed={mode === "observe"} onClick={() => changeMode("observe")}><span className="activity-dot" /> Quan sát HTTP</button>
          <button aria-pressed={mode === "replay"} onClick={() => changeMode("replay")}><Play size={15} /> Diễn tập</button>
        </div>
      </div>
      <div className="activity-toolbar">
        {mode === "observe" ? (
          <>
            <div><strong>{events.length}</strong> request gần nhất <span className="activity-toolbar-divider" /> <strong>{events.filter((e) => e.status >= 200 && e.status < 400).length}</strong> thành công</div>
            <Link to="/" target="_blank" rel="noopener" className="btn secondary small">Mở Mạch ở tab mới <ArrowUpRight size={14} /></Link>
          </>
        ) : (
          <>
            <div className="activity-scenarios" role="group" aria-label="Chọn luồng diễn tập">
              {flows.map((item) => (
                <button key={item.label} aria-pressed={flow === item} onClick={() => { setPlaying(false); setStep(-1); setFlow(item); }}>{item.label}</button>
              ))}
            </div>
            {playing ? (
              <button className="btn secondary small" onClick={() => setPlaying(false)}><Square size={14} /> Dừng diễn tập</button>
            ) : (
              <button className="btn primary small" onClick={() => { setRun(run + 1); setStep(0); setPlaying(true); }}><Play size={14} /> Chạy diễn tập</button>
            )}
          </>
        )}
      </div>
      <div className="activity-workspace">
        <SystemGraph selected={selected} onSelect={setSelected} path={path}
          pulseKey={mode === "observe" ? "live" + latest?.id : "sample" + run + "-" + step}
          tone={mode === "observe" && latest && (latest.status === 0 || latest.status >= 400) ? "error" : "normal"} />
        <aside className="activity-inspector">
          <div className="activity-component">
            <span className="activity-eyebrow">Thành phần đang xem</span>
            <h3>{descriptor.label}</h3>
            <code>{descriptor.detail}</code>
            <p>{descriptor.text}</p>
          </div>
          <div className="activity-log">
            <div className="activity-log-title">
              <h3>{mode === "observe" ? "HTTP gần đây" : "Diễn tiến request"}</h3>
              <span className="activity-eyebrow">{mode === "observe" ? "TRÌNH DUYỆT" : "MÔ PHỎNG"}</span>
            </div>
            {mode === "observe" ? (
              events.length ? <ol className="activity-events">
                {events.map((event) => (
                  <li key={event.id}>
                    <code>{event.method} {event.route}</code>
                    <div><span className={"activity-status " + (event.status >= 200 && event.status < 400 ? "status-ok" : "status-error")}>{event.status || "Mất kết nối"}</span><small>{event.durationMs} ms · {new Date(event.timestamp).toLocaleTimeString("vi-VN")}</small></div>
                  </li>
                ))}
              </ol> : <p className="activity-empty">Chưa có request trong phiên quan sát. Mở Mạch ở tab mới và tương tác để xem HTTP đi qua hệ thống.</p>
            ) : (
              <>
                <code className="activity-endpoint">{flow.endpoint}</code>
                {step < 0 ? <p className="activity-empty">Chọn tác vụ rồi chạy diễn tập để xem từng bước.</p> : (
                  <ol className="activity-events">
                    {finished && <li className="replay-current"><strong>{flow.result}</strong><small>Response về trình duyệt</small></li>}
                    {flow.steps.slice(0, step + 1).reverse().map(([layer, name, detail], index) => (
                      <li key={name} className={!finished && index === 0 ? "replay-current" : ""}>
                        <small>{layer}</small><strong>{name}</strong><p>{detail}</p>
                      </li>
                    ))}
                  </ol>
                )}
              </>
            )}
          </div>
        </aside>
      </div>
      <p className="activity-footnote">{mode === "observe"
        ? "Quan sát các request gần đây từ những tab Mạch cùng trình duyệt. Đường truyền chỉ biểu diễn HTTP; không thu nội dung, token hoặc dữ liệu cá nhân."
        : "Diễn tập dựa trên mã nguồn. Các xung và kết quả minh họa luồng thành công, không thực thi request thật."}</p>
    </section>
  );
}

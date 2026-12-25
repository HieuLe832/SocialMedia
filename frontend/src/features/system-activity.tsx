import {
  useEffect,
  useLayoutEffect,
  useRef,
  useState,
  useSyncExternalStore,
} from "react";
import { Link } from "react-router-dom";
import { ArrowUpRight, Play, Square } from "lucide-react";
import { AnimatedFace } from "../components/AnimatedFace";
import { MachIcon, type MachIconName } from "../components/MachIcon";
import { requestActivity } from "../api/activity";
import {
  groupRequests,
  useLiveActivity,
  type LiveActivityEvent,
} from "../api/live-activity";
import { useAuth } from "../app/auth";
import "./system-activity.css";

export type FlowLayer =
  | "Frontend"
  | "API"
  | "Application"
  | "Domain"
  | "Infrastructure"
  | "PostgreSQL";

export interface RequestFlow {
  label: string;
  endpoint: string;
  result: string;
  steps: [layer: FlowLayer, name: string, detail: string][];
}

export const layerIcons: Record<FlowLayer, MachIconName> = {
  Frontend: "browser",
  API: "api",
  Application: "layers",
  Domain: "shield",
  Infrastructure: "adapter",
  PostgreSQL: "database",
};

const nodes = [
  {
    id: "frontend",
    label: "React",
    sub: "Trình duyệt",
    icon: "browser",
    wide: [12, 15],
    narrow: [17, 10],
    detail: "ApiClient · TanStack Query",
    text: "Gửi REST request cùng access token trong bộ nhớ và đọc HTTP response.",
  },
  {
    id: "proxy",
    label: "HTTP proxy",
    sub: "Vite / Caddy",
    icon: "server",
    wide: [35, 15],
    narrow: [50, 10],
    detail: "Same-origin reverse proxy",
    text: "Vite proxy ở development, Caddy phục vụ SPA và chuyển /api trong production.",
  },
  {
    id: "api",
    label: "ASP.NET API",
    sub: ".NET 10",
    icon: "api",
    wide: [50, 39],
    narrow: [50, 30],
    detail: "JWT · Controllers · Middleware",
    text: "Điểm vào backend, kiểm tra JWT, session và quyền. Controller gọi các use case và port qua DI.",
  },
  {
    id: "application",
    label: "Application",
    sub: "Use cases",
    icon: "layers",
    wide: [74, 15],
    narrow: [83, 30],
    detail: "Commands · Queries · Ports",
    text: "Điều phối nghiệp vụ và khai báo hợp đồng với adapter.",
  },
  {
    id: "domain",
    label: "Domain",
    sub: "Business rules",
    icon: "shield",
    wide: [88, 40],
    narrow: [83, 52],
    detail: "ContentRules · ReportDecisionPolicy",
    text: "Các quy tắc C# thuần để kiểm tra nội dung, thông báo và quyết định kiểm duyệt.",
  },
  {
    id: "infrastructure",
    label: "Infrastructure",
    sub: "EF adapters",
    icon: "adapter",
    wide: [68, 64],
    narrow: [50, 52],
    detail: "EF Core · Identity",
    text: "Hiện thực port của Application; dùng PostgreSQL để đọc/ghi và kiểm tra session.",
  },
  {
    id: "postgres",
    label: "PostgreSQL 17",
    sub: "Persistent data",
    icon: "database",
    wide: [88, 83],
    narrow: [83, 76],
    detail: "AppDbContext · Npgsql",
    text: "Lưu bài viết, tài khoản, quan hệ, notification, conversation và report.",
  },
  {
    id: "avatars",
    label: "Avatar volume",
    sub: "File storage",
    icon: "storage",
    wide: [53, 86],
    narrow: [50, 76],
    detail: "AvatarStorage",
    text: "File ảnh avatar được lưu trên volume riêng qua adapter IAvatarStorage.",
  },
  {
    id: "prometheus",
    label: "Prometheus",
    sub: "Metrics",
    icon: "metrics",
    wide: [25, 64],
    narrow: [17, 52],
    detail: "OTLP · scrape",
    text: "Thu thập số đo HTTP, database và runtime từ profile monitoring tùy chọn.",
  },
  {
    id: "grafana",
    label: "Grafana",
    sub: "Dashboards",
    icon: "dashboard",
    wide: [12, 86],
    narrow: [17, 76],
    detail: "PromQL · Alert rules",
    text: "Đọc chuỗi thời gian từ Prometheus để hiển thị dashboard và cảnh báo.",
  },
  {
    id: "blackbox",
    label: "Blackbox",
    sub: "Health probes",
    icon: "probe",
    wide: [12, 39],
    narrow: [17, 30],
    detail: "HTTPS · live · ready",
    text: "Kiểm tra HTTPS của Caddy và health check trên cổng nội bộ API.",
  },
] as const;

type NodeId = (typeof nodes)[number]["id"];
const connections: [NodeId, NodeId][] = [
  ["frontend", "proxy"],
  ["proxy", "api"],
  ["api", "application"],
  ["api", "infrastructure"],
  ["application", "domain"],
  ["application", "infrastructure"],
  ["infrastructure", "domain"],
  ["infrastructure", "postgres"],
  ["infrastructure", "avatars"],
  ["api", "prometheus"],
  ["proxy", "prometheus"],
  ["blackbox", "prometheus"],
  ["prometheus", "grafana"],
];

const layerNodes: Record<FlowLayer, NodeId> = {
  Frontend: "frontend",
  API: "api",
  Application: "application",
  Domain: "domain",
  Infrastructure: "infrastructure",
  PostgreSQL: "postgres",
};

function replayPath(flow: RequestFlow, index: number): NodeId[] {
  if (index === 0) return ["frontend"];
  if (index === flow.steps.length)
    return [
      "postgres",
      "infrastructure",
      "application",
      "api",
      "proxy",
      "frontend",
    ];
  const from = layerNodes[flow.steps[index - 1][0]];
  const to = layerNodes[flow.steps[index][0]];
  if (from === "frontend" && to === "api") return [from, "proxy", to];
  if (from === "domain" && to === "postgres")
    return [from, "infrastructure", to];
  if (from === "domain" && to === "infrastructure")
    return [from, "application", to];
  return [from, to];
}

function SystemGraph({
  selected,
  onSelect,
  path,
  pulseKey,
  tone,
  liveEvents = [],
}: {
  selected: NodeId;
  onSelect: (id: NodeId) => void;
  path: NodeId[];
  pulseKey: string;
  tone: "normal" | "error";
  liveEvents?: LiveActivityEvent[];
}) {
  const ref = useRef<HTMLDivElement>(null);
  const [size, setSize] = useState({ width: 780, height: 520 });
  const [hovered, setHovered] = useState<NodeId | null>(null);
  const [settledPulse, setSettledPulse] = useState<string | null>(null);

  useEffect(() => {
    if (!path.length) return;
    const timer = window.setTimeout(() => setSettledPulse(pulseKey), 2400);
    return () => window.clearTimeout(timer);
  }, [pulseKey, path.length]);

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

  const narrow = size.width < 650;
  function point(id: NodeId) {
    const node = nodes.find((item) => item.id === id)!;
    const [x, y] = narrow ? node.narrow : node.wide;
    return { x, y };
  }

  const recentPath = settledPulse === pulseKey ? [] : path;
  const pulseEdges = recentPath.slice(1).map((to, index) => ({
    from: recentPath[index],
    to,
    key: pulseKey + index,
    delay: index * 170,
    tone,
  }));
  liveEvents.forEach((event, index) => {
    if (event.from && event.from !== event.layer)
      pulseEdges.push({
        from: event.from,
        to: event.layer,
        key: event.requestId + ":" + event.sequence,
        delay: index * 100,
        tone: "normal",
      });
  });
  const activeNodes = new Set([
    ...recentPath,
    ...liveEvents.flatMap((event) =>
      event.from ? [event.from, event.layer] : [event.layer],
    ),
  ]);
  const apiError = liveEvents.some(
    (event) => event.phase === "completed" && (event.status ?? 0) >= 400,
  );
  const latestTarget = [...liveEvents]
    .reverse()
    .map((event) => (event.layer === "api" ? event.from : event.layer))
    .find((id) => id && id !== "api");
  const target =
    latestTarget ??
    [...recentPath].reverse().find((id) => id !== "api") ??
    hovered;
  const apiPoint = point("api");
  const targetPoint = target ? point(target) : apiPoint;
  const dx = (targetPoint.x - apiPoint.x) * size.width;
  const dy = (targetPoint.y - apiPoint.y) * size.height;
  const distance = Math.hypot(dx, dy) || 1;
  const gaze = { x: dx / distance, y: dy / distance };
  const hasActivity = liveEvents.length > 0 || recentPath.length > 0;
  const hasError = apiError || (tone === "error" && recentPath.length > 0);
  const expression = hasError ? "error" : hasActivity ? "focused" : "idle";
  return (
    <div
      className={"activity-graph" + (narrow ? " compact" : "")}
      ref={ref}
      aria-label="Bản đồ các thành phần hệ thống"
    >
      {connections.map(([a, b]) => {
        const start = point(a),
          end = point(b);
        const dx = ((end.x - start.x) * size.width) / 100;
        const dy = ((end.y - start.y) * size.height) / 100;
        const matching = pulseEdges.filter(
          ({ from, to }) =>
            (from === a && to === b) || (from === b && to === a),
        );
        return (
          <div
            className={
              "activity-edge" + (matching.length ? " illuminated" : "")
            }
            key={a + b}
            aria-hidden="true"
            style={{
              left: start.x + "%",
              top: start.y + "%",
              width: Math.hypot(dx, dy),
              transform: "rotate(" + Math.atan2(dy, dx) + "rad)",
            }}
          >
            {matching.map(({ from, key, delay, tone }) => (
              <i
                key={key}
                className={
                  "activity-packet tone-" +
                  tone +
                  (from === b ? " reverse" : "")
                }
                style={{ animationDelay: delay + "ms" }}
              />
            ))}
          </div>
        );
      })}
      {nodes.map(({ id, label, sub, icon }) => {
        const { x, y } = point(id);
        return (
          <button
            key={id}
            aria-label={label}
            aria-pressed={selected === id}
            className={
              "activity-node " +
              id +
              (activeNodes.has(id) ? " active" : "") +
              (id === "api" && apiError ? " live-error" : "")
            }
            onClick={() => onSelect(id)}
            onPointerEnter={() => setHovered(id)}
            onPointerLeave={() => setHovered(null)}
            style={{ left: x + "%", top: y + "%" }}
          >
            {id === "api" ? (
              <AnimatedFace expression={expression} gaze={gaze} size={82} />
            ) : (
              <MachIcon name={icon} size={32} />
            )}
            <span>
              <strong>{label}</strong>
              <small>{sub}</small>
            </span>
          </button>
        );
      })}
      <div className="activity-legend">
        <i /> Đường kết nối <i className="packet" /> Request / response
      </div>
    </div>
  );
}

function LiveLog({ requests }: { requests: LiveActivityEvent[][] }) {
  if (!requests.length)
    return (
      <p className="activity-empty">
        Chưa có request từ server. Mở ứng dụng ở tab khác hoặc thiết bị khác để
        xem hoạt động.
      </p>
    );
  return (
    <ol className="activity-events live-events">
      {requests.map((trace) => {
        const first = trace[0];
        const completed = trace.find((event) => event.phase === "completed");
        return (
          <li key={first.requestId}>
            <code>
              {first.method} {first.route}
            </code>
            <div>
              <span
                className={
                  "activity-status " +
                  (completed?.status && completed.status < 400
                    ? "status-ok"
                    : completed
                      ? "status-error"
                      : "status-pending")
                }
              >
                {completed?.status ?? "Đang xử lý"}
              </span>
              <small>
                {completed?.durationMs != null
                  ? Math.round(completed.durationMs) + " ms · "
                  : ""}
                {new Date(first.timestamp).toLocaleTimeString("vi-VN")}
              </small>
            </div>
            <ol className="live-steps">
              {trace
                .filter((event) => event.phase === "entered")
                .map((event) => {
                  const node = nodes.find((item) => item.id === event.layer)!;
                  return (
                    <li key={event.sequence}>
                      <MachIcon name={node.icon} size={17} />
                      <div>
                        <small>
                          {node.label} · +
                          {Math.max(0, event.timestamp - first.timestamp)} ms
                        </small>
                        <strong>{event.operation}</strong>
                      </div>
                    </li>
                  );
                })}
            </ol>
          </li>
        );
      })}
    </ol>
  );
}

export function ActivityMap({ flows }: { flows: RequestFlow[] }) {
  const events = useSyncExternalStore(
    requestActivity.subscribe,
    requestActivity.snapshot,
  );
  const [mode, setMode] = useState<"live" | "observe" | "replay">("live");
  const { session, isModerator } = useAuth();
  const live = useLiveActivity(
    mode === "live",
    isModerator ? session?.accessToken : undefined,
  );
  const liveRequests = groupRequests(live.events);
  const newestLive = live.events[0];
  const [expiredPulse, setExpiredPulse] = useState<LiveActivityEvent>();
  const livePulses =
    newestLive && newestLive !== expiredPulse
      ? live.events
          .filter((event) => newestLive.receivedAt - event.receivedAt < 1200)
          .slice(0, 18)
          .reverse()
      : [];
  useEffect(() => {
    if (!newestLive) return;
    const timer = window.setTimeout(() => setExpiredPulse(newestLive), 3000);
    return () => window.clearTimeout(timer);
  }, [newestLive]);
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
  const path =
    mode === "live"
      ? []
      : mode === "observe"
        ? livePath
        : step >= 0
          ? replayPath(flow, step)
          : [];

  useEffect(() => {
    if (!playing) return;
    const timer = window.setTimeout(() => {
      setStep(step + 1);
      if (step + 1 === flow.steps.length) setPlaying(false);
    }, 1050);
    return () => window.clearTimeout(timer);
  }, [playing, step, flow]);

  function changeMode(value: "live" | "observe" | "replay") {
    setPlaying(false);
    setStep(-1);
    setMode(value);
  }

  return (
    <section className="system-panel activity-panel">
      <div className="activity-header">
        <div>
          <h2>Bản đồ hoạt động</h2>
          <p>Khám phá các kết nối và chuyển động của request qua hệ thống.</p>
        </div>
        <div
          className="activity-mode"
          role="group"
          aria-label="Chế độ hoạt động"
        >
          <button
            aria-pressed={mode === "live"}
            onClick={() => changeMode("live")}
          >
            <span className="activity-dot" /> Live
          </button>
          <button
            aria-pressed={mode === "observe"}
            onClick={() => changeMode("observe")}
          >
            Quan sát HTTP
          </button>
          <button
            aria-pressed={mode === "replay"}
            onClick={() => changeMode("replay")}
          >
            <Play size={15} /> Diễn tập
          </button>
        </div>
      </div>
      <div className="activity-toolbar">
        {mode === "live" ? (
          <>
            <div className="live-connection" role="status">
              <span className={"activity-dot " + live.status} />
              <span>
                {
                  {
                    connected: "Trực tuyến",
                    connecting: "Đang kết nối",
                    reconnecting: "Đang kết nối lại",
                    unavailable: "Mất kết nối",
                    restricted: "Cần quyền Moderator",
                  }[live.status]
                }
              </span>{" "}
              <span className="activity-toolbar-divider" />{" "}
              <strong>{liveRequests.length}</strong> request
            </div>
            {live.status === "unavailable" || live.status === "restricted" ? (
              <button className="btn secondary small" onClick={live.retry}>
                Kết nối lại
              </button>
            ) : (
              <Link
                to="/"
                target="_blank"
                rel="noopener"
                className="btn secondary small"
              >
                Mở trang chủ ở tab mới <ArrowUpRight size={14} />
              </Link>
            )}
          </>
        ) : mode === "observe" ? (
          <>
            <div>
              <strong>{events.length}</strong> request gần nhất{" "}
              <span className="activity-toolbar-divider" />{" "}
              <strong>
                {events.filter((e) => e.status >= 200 && e.status < 400).length}
              </strong>{" "}
              thành công
            </div>
            <Link
              to="/"
              target="_blank"
              rel="noopener"
              className="btn secondary small"
            >
              Mở trang chủ ở tab mới <ArrowUpRight size={14} />
            </Link>
          </>
        ) : (
          <>
            <div
              className="activity-scenarios"
              role="group"
              aria-label="Chọn luồng diễn tập"
            >
              {flows.map((item) => (
                <button
                  key={item.label}
                  aria-pressed={flow === item}
                  onClick={() => {
                    setPlaying(false);
                    setStep(-1);
                    setFlow(item);
                  }}
                >
                  {item.label}
                </button>
              ))}
            </div>
            {playing ? (
              <button
                className="btn secondary small"
                onClick={() => setPlaying(false)}
              >
                <Square size={14} /> Dừng diễn tập
              </button>
            ) : (
              <button
                className="btn primary small"
                onClick={() => {
                  setRun(run + 1);
                  setStep(0);
                  setPlaying(true);
                }}
              >
                <Play size={14} /> Chạy diễn tập
              </button>
            )}
          </>
        )}
      </div>
      <div className="activity-workspace">
        <SystemGraph
          selected={selected}
          onSelect={setSelected}
          path={path}
          pulseKey={
            mode === "observe"
              ? "http" + latest?.id
              : "sample" + run + "-" + step
          }
          liveEvents={mode === "live" ? livePulses : []}
          tone={
            mode === "observe" &&
            latest &&
            (latest.status === 0 || latest.status >= 400)
              ? "error"
              : "normal"
          }
        />
        <aside className="activity-inspector">
          <div className="activity-component">
            <span className="activity-eyebrow">Thành phần đang xem</span>
            <h3>
              <MachIcon name={descriptor.icon} size={36} /> {descriptor.label}
            </h3>
            <code>{descriptor.detail}</code>
            <p>{descriptor.text}</p>
          </div>
          <div className="activity-log">
            <div className="activity-log-title">
              <h3>
                {mode === "live"
                  ? "Request trực tiếp"
                  : mode === "observe"
                    ? "HTTP gần đây"
                    : "Diễn tiến request"}
              </h3>
              <span className="activity-eyebrow">
                {mode === "live"
                  ? "SIGNALR"
                  : mode === "observe"
                    ? "TRÌNH DUYỆT"
                    : "MÔ PHỎNG"}
              </span>
            </div>
            {mode === "live" ? (
              <LiveLog requests={liveRequests} />
            ) : mode === "observe" ? (
              events.length ? (
                <ol className="activity-events">
                  {events.map((event) => (
                    <li key={event.id}>
                      <code>
                        {event.method} {event.route}
                      </code>
                      <div>
                        <span
                          className={
                            "activity-status " +
                            (event.status >= 200 && event.status < 400
                              ? "status-ok"
                              : "status-error")
                          }
                        >
                          {event.status || "Mất kết nối"}
                        </span>
                        <small>
                          {event.durationMs} ms ·{" "}
                          {new Date(event.timestamp).toLocaleTimeString(
                            "vi-VN",
                          )}
                        </small>
                      </div>
                    </li>
                  ))}
                </ol>
              ) : (
                <p className="activity-empty">
                  Chưa có request trong phiên quan sát. Mở trang chủ ở tab mới
                  và tương tác để xem HTTP đi qua hệ thống.
                </p>
              )
            ) : (
              <>
                <code className="activity-endpoint">{flow.endpoint}</code>
                {step < 0 ? (
                  <p className="activity-empty">
                    Chọn tác vụ rồi chạy diễn tập để xem từng bước.
                  </p>
                ) : (
                  <ol className="activity-events">
                    {finished && (
                      <li className="replay-current">
                        <strong>{flow.result}</strong>
                        <small>Response về trình duyệt</small>
                      </li>
                    )}
                    {flow.steps
                      .slice(0, step + 1)
                      .reverse()
                      .map(([layer, name, detail], index) => (
                        <li
                          key={name}
                          className={
                            !finished && index === 0 ? "replay-current" : ""
                          }
                        >
                          <small className="activity-layer-label">
                            <MachIcon name={layerIcons[layer]} size={20} />
                            {layer}
                          </small>
                          <strong>{name}</strong>
                          <p>{detail}</p>
                        </li>
                      ))}
                  </ol>
                )}
              </>
            )}
          </div>
        </aside>
      </div>
      <p className="activity-footnote">
        {mode === "live"
          ? "Sự kiện thật từ backend qua SignalR. Graph sáng ở các lớp được ghi nhận; thời gian và trạng thái lấy từ request thực tế. Nhật ký lưu trong phiên trang, không chứa nội dung hoặc dữ liệu cá nhân."
          : mode === "observe"
            ? "Quan sát các request gần đây từ những tab ứng dụng cùng trình duyệt. Đường truyền chỉ biểu diễn HTTP; không thu nội dung, token hoặc dữ liệu cá nhân."
            : "Diễn tập dựa trên mã nguồn. Các xung và kết quả minh họa luồng thành công, không thực thi request thật."}
      </p>
    </section>
  );
}

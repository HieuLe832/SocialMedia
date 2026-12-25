import { useId, useState } from "react";
import {
  ArrowLeft,
  ArrowRight,
  ArrowRightLeft,
  CodeXml,
  FileCode2,
  RotateCcw,
  Route,
} from "lucide-react";
import { MachIcon } from "../components/MachIcon";
import "./system-architecture.css";

const projects = {
  API: {
    icon: "api",
    name: "SocialMedia.Api",
    role: "Giao tiếp HTTP",
    title: "Tiếp nhận yêu cầu",
    detail:
      "API xác thực người dùng, kiểm tra dữ liệu và gọi Application. Khi khởi động, Program.cs đăng ký các dịch vụ của Infrastructure.",
    examples: "PostsController · AuthController · ReportsController",
    file: "Program.cs",
    method: "PostsController.Create",
    action: "Nhận bài viết",
    step: "Sau khi xác thực và kiểm tra dữ liệu, controller chuyển ID tác giả và nội dung bài viết cho PostCommands.",
  },
  Infrastructure: {
    icon: "adapter",
    name: "SocialMedia.Infrastructure",
    role: "Dữ liệu & dịch vụ",
    title: "Kết nối với hệ thống bên ngoài",
    detail:
      "Infrastructure triển khai các interface của Application bằng EF Core, PostgreSQL và Identity. Khi xử lý báo cáo, EfReportStore dùng quy tắc từ Domain.",
    examples: "EfPostWrites · EfReportStore · AppDbContext",
    file: "ServiceRegistration.cs",
    method: "EfPostWrites.CreateAsync",
    action: "Lưu bài viết",
    step: "Application gọi IPostWrites. EfPostWrites nhận lời gọi và lưu bài vào PostgreSQL. Application đọc lại bài qua IPostQueries để API trả về 201 Created.",
  },
  Application: {
    icon: "layers",
    name: "SocialMedia.Application",
    role: "Điều phối nghiệp vụ",
    title: "Điều phối từng tác vụ",
    detail:
      "Application dùng quy tắc của Domain và định nghĩa các interface để đọc, ghi dữ liệu. Chẳng hạn, PostCommands chỉ cần biết IPostWrites để lưu bài.",
    examples: "PostCommands · IPostWrites · IPostQueries",
    file: "Posts/PostCommands.cs",
    method: "PostCommands.CreateAsync",
    action: "Điều phối đăng bài",
    step: "PostCommands gọi ContentRules trong Domain để kiểm tra nội dung trước khi tạo ID, lấy thời gian và yêu cầu lưu bài.",
  },
  Domain: {
    icon: "shield",
    name: "SocialMedia.Domain",
    role: "Quy tắc nghiệp vụ",
    title: "Định nghĩa quy tắc cốt lõi",
    detail:
      "Domain chứa các quy tắc thuần C# như giới hạn độ dài bài viết và quyết định kiểm duyệt. Có thể kiểm thử các quy tắc này độc lập với HTTP và cơ sở dữ liệu.",
    examples: "ContentRules · ReportDecisionPolicy · NotificationPolicy",
    file: "Content/ContentRules.cs",
    method: "ContentRules.TryNormalize",
    action: "Kiểm tra nội dung",
    step: "ContentRules từ chối bài trống, quá 3.000 ký tự hoặc chứa ký tự null. Nếu hợp lệ, Domain bỏ khoảng trắng hai đầu rồi trả nội dung về Application.",
  },
} as const;

type Project = keyof typeof projects;
const names = Object.keys(projects) as Project[];
const steps: Project[] = ["API", "Application", "Domain", "Infrastructure"];

type Edge = {
  from: Project;
  to: Project;
  path: string;
  verticalTip?: boolean;
  via?: string;
};

// Coordinates match the project boxes in the diagram's 1000 × 500 viewBox.
const invoke: Edge = {
  from: "API",
  to: "Application",
  path: "M160 130 V225 Q160 250 185 250 H300",
};
const validate: Edge = {
  from: "Application",
  to: "Domain",
  path: "M500 305 V370",
  verticalTip: true,
};
const references: Edge[] = [
  { from: "API", to: "Infrastructure", path: "M420 75 H580" },
  invoke,
  {
    from: "Infrastructure",
    to: "Application",
    path: "M800 130 V225 Q800 250 775 250 H700",
  },
  {
    from: "Infrastructure",
    to: "Domain",
    path: "M920 130 V400 Q920 425 895 425 H700",
  },
  validate,
];
const calls: Edge[] = [
  invoke,
  validate,
  {
    from: "Application",
    to: "Infrastructure",
    via: "IPostWrites",
    path: "M700 250 H775 Q800 250 800 225 V130",
    verticalTip: true,
  },
];

function Connections({
  posting,
  selected,
}: {
  posting: boolean;
  selected: Project;
}) {
  const id = useId();
  return (
    <svg viewBox="0 0 1000 500" preserveAspectRatio="none">
      {(posting ? calls : references).map(
        ({ from, to, path, verticalTip, via }) => {
          const active = selected === to || (!posting && selected === from);
          const color = active ? "#3978d8" : "#9da5b4";
          const marker = id + from + to;
          const label = posting
            ? from + " gọi " + to
            : from + " tham chiếu " + to;
          return (
            <g key={marker}>
              <marker
                id={marker}
                orient="auto"
                markerUnits="userSpaceOnUse"
                overflow="visible"
              >
                <path
                  className={verticalTip ? "tip-vertical" : "tip-horizontal"}
                  d="M-15 -7 L0 0 L-15 7 Z"
                  fill={color}
                />
              </marker>
              <path
                role="img"
                aria-label={via ? label + " qua " + via : label}
                d={path}
                fill="none"
                stroke={color}
                strokeWidth={active ? 2 : 1.5}
                vectorEffect="non-scaling-stroke"
                markerEnd={`url(#${marker})`}
              />
            </g>
          );
        },
      )}
    </svg>
  );
}

function ProjectDetails({ selected }: { selected: Project }) {
  const project = projects[selected];
  const outgoing = references
    .filter((edge) => edge.from === selected)
    .map((edge) => edge.to)
    .sort();
  const incoming = references
    .filter((edge) => edge.to === selected)
    .map((edge) => edge.from)
    .sort();
  return (
    <>
      <h3>{project.title}</h3>
      <p>{project.detail}</p>
      <dl className="architecture-references">
        <div>
          <dt>Tham chiếu đến</dt>
          <dd>{outgoing.join(", ") || "Không tham chiếu project nào"}</dd>
        </div>
        <div>
          <dt>Được tham chiếu bởi</dt>
          <dd>{incoming.join(", ") || "Không có"}</dd>
        </div>
      </dl>
      <strong>Thành phần tiêu biểu</strong>
      <p>{project.examples}</p>
      <code className="architecture-file">
        <FileCode2 size={16} aria-hidden="true" />
        {project.file}
      </code>
    </>
  );
}

function PostStep({
  index,
  onChange,
}: {
  index: number;
  onChange: (index: number) => void;
}) {
  const project = projects[steps[index]];
  const last = index === steps.length - 1;
  return (
    <>
      <h3>{project.action}</h3>
      <code>{project.method}</code>
      <p>{project.step}</p>
      <div className="architecture-progress">
        Bước {index + 1} / {steps.length}
        <div aria-hidden="true">
          {steps.map((name, i) => (
            <span key={name} data-complete={i <= index} />
          ))}
        </div>
      </div>
      <div className="architecture-controls">
        <button
          className="btn secondary"
          disabled={!index}
          onClick={() => onChange(index - 1)}
        >
          <ArrowLeft size={16} aria-hidden="true" /> Bước trước
        </button>
        <button
          className="btn primary"
          onClick={() => onChange(last ? 0 : index + 1)}
        >
          {last ? (
            <>
              Xem lại <RotateCcw size={16} aria-hidden="true" />
            </>
          ) : (
            <>
              Bước tiếp <ArrowRight size={16} aria-hidden="true" />
            </>
          )}
        </button>
      </div>
    </>
  );
}

export function Architecture() {
  const [project, setProject] = useState<Project>("Application");
  const [posting, setPosting] = useState(false);
  const [step, setStep] = useState(0);
  const selected = posting ? steps[step] : project;

  return (
    <section className="system-panel architecture-panel">
      <header className="system-section-heading">
        <div>
          <h2>
            {posting
              ? "Bài viết được lưu như thế nào?"
              : "Các lớp và hướng phụ thuộc"}
          </h2>
          <p>
            {posting
              ? "Chọn từng bước để xem cách Application gọi Infrastructure qua IPostWrites."
              : "Application và Domain tạo thành lõi nghiệp vụ, độc lập với HTTP và PostgreSQL."}
          </p>
        </div>
        <div
          className="architecture-modes"
          role="group"
          aria-label="Góc nhìn kiến trúc"
        >
          <button aria-pressed={!posting} onClick={() => setPosting(false)}>
            <CodeXml size={17} /> Mã nguồn
          </button>
          <button aria-pressed={posting} onClick={() => setPosting(true)}>
            <Route size={17} /> Khi đăng bài
          </button>
        </div>
      </header>
      <div className="architecture-workspace">
        <div className="architecture-map">
          <div className="architecture-legend">
            <code>{posting ? "POST /api/v1/posts" : "SocialMedia.slnx"}</code>
            <span>
              <ArrowRight size={20} />
              {posting ? "Chiều gọi" : "Tham chiếu trực tiếp"}
            </span>
          </div>
          <div className="architecture-diagram">
            <div className="architecture-core">
              <span>Lõi nghiệp vụ</span>
            </div>
            <Connections posting={posting} selected={selected} />
            {(posting ? steps : names).map((name, index) => {
              const { icon, role, action } = projects[name];
              return (
                <button
                  key={name}
                  className={
                    "architecture-node architecture-node-" + name.toLowerCase()
                  }
                  aria-pressed={name === selected}
                  onClick={() => (posting ? setStep(index) : setProject(name))}
                >
                  <span className="architecture-node-icon">
                    <MachIcon name={icon} size={38} />
                    {posting && <i aria-hidden="true">{index + 1}</i>}
                  </span>
                  <strong>{name}</strong>
                  <small>{posting ? action : role}</small>
                </button>
              );
            })}
          </div>
        </div>
        <aside className="architecture-detail" aria-live="polite">
          <code className="architecture-project-name">
            <MachIcon name={projects[selected].icon} size={30} />
            {projects[selected].name}
          </code>
          {posting ? (
            <PostStep index={step} onChange={setStep} />
          ) : (
            <ProjectDetails selected={project} />
          )}
        </aside>
      </div>
      <div className="architecture-insight">
        <ArrowRightLeft size={20} aria-hidden="true" />
        <div>
          <strong>
            Vì sao Application lưu được bài mà không tham chiếu Infrastructure?
          </strong>
          <p>
            Application định nghĩa <code>IPostWrites</code>. Infrastructure
            triển khai interface này bằng <code>EfPostWrites</code>. Khi chạy,
            .NET cung cấp <code>EfPostWrites</code> cho{" "}
            <code>PostCommands</code> qua cơ chế dependency injection.
          </p>
        </div>
      </div>
    </section>
  );
}

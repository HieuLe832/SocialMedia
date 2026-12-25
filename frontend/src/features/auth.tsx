import { useState, type FormEvent } from "react";
import { Link, useLocation, useNavigate } from "react-router-dom";
import { ArrowRight } from "lucide-react";
import { api } from "../api/client";
import { AnimatedFace } from "../components/AnimatedFace";
import { MachIcon } from "../components/MachIcon";
import { ErrorState } from "../components/ui";

const illustrationLinks = [
  { path: "M55 43 Q125 46 180 100", color: "#3978e9" },
  { path: "M180 100 Q239 39 304 43", color: "#8d75f4" },
  { path: "M55 157 Q125 151 180 100", color: "#ee6373" },
  { path: "M180 100 Q239 157 304 157", color: "#e4a137" },
];

function ConnectionIllustration() {
  const [gaze, setGaze] = useState({ x: 0, y: 0 });
  return (
    <div
      className="auth-illustration"
      aria-hidden="true"
      onPointerMove={(event) => {
        if (event.pointerType !== "mouse") return;
        const bounds = event.currentTarget.getBoundingClientRect();
        const x = event.clientX - bounds.left - bounds.width / 2;
        const y = event.clientY - bounds.top - bounds.height / 2;
        const distance = Math.max(Math.hypot(x, y), 30);
        setGaze({ x: x / distance, y: y / distance });
      }}
      onPointerLeave={() => setGaze({ x: 0, y: 0 })}
    >
      <svg className="auth-connections" viewBox="0 0 360 200" fill="none">
        {illustrationLinks.map(({ path, color }, index) => (
          <g key={path}>
            <path
              d={path}
              stroke="#babec5"
              strokeWidth="1.2"
              strokeDasharray="2.5 4.5"
              strokeLinecap="round"
            />
            <circle className="auth-packet" r="3.4" fill={color} opacity="0">
              <animateMotion
                path={path}
                dur="3s"
                begin={`${index * 0.65 - 1.95}s`}
                repeatCount="indefinite"
              />
              <animate
                attributeName="opacity"
                values="0;1;1;0"
                keyTimes="0;0.08;0.92;1"
                dur="3s"
                begin={`${index * 0.65 - 1.95}s`}
                repeatCount="indefinite"
              />
            </circle>
          </g>
        ))}
      </svg>
      <span className="auth-illustration-node top-left">
        <MachIcon name="people" size={46} />
      </span>
      <span className="auth-illustration-node top-right">
        <MachIcon name="chat" size={46} />
      </span>
      <span className="auth-illustration-node bottom-left">
        <MachIcon name="heart" size={44} />
      </span>
      <span className="auth-illustration-node bottom-right">
        <MachIcon name="sparkle" size={44} />
      </span>
      <span className="auth-face">
        <AnimatedFace size={76} gaze={gaze} />
      </span>
    </div>
  );
}

export function AuthPage({ register = false }: { register?: boolean }) {
  const navigate = useNavigate();
  const location = useLocation();
  const [fields, setFields] = useState({
    login: "",
    username: "",
    displayName: "",
    email: "",
    password: "",
  });
  const [pending, setPending] = useState(false);
  const [error, setError] = useState<unknown>(null);
  const [show, setShow] = useState(false);
  function field(key: keyof typeof fields) {
    return {
      value: fields[key],
      onChange: (event: React.ChangeEvent<HTMLInputElement>) =>
        setFields((previous) => ({ ...previous, [key]: event.target.value })),
    };
  }
  async function submit(event: FormEvent) {
    event.preventDefault();
    setPending(true);
    setError(null);
    try {
      if (register) {
        await api.register({
          username: fields.username,
          displayName: fields.displayName,
          email: fields.email,
          password: fields.password,
        });
      }
      await api.login({
        login: register ? fields.username : fields.login,
        password: fields.password,
      });
      navigate(location.state?.from || "/", { replace: true });
    } catch (err) {
      setError(err);
    } finally {
      setPending(false);
    }
  }
  return (
    <main className="auth-layout">
      <section className="auth-art">
        <div className="auth-copy">
          <ConnectionIllustration />
          <div className="auth-copy-inner">
            <h2>
              Gần nhau
              <br />
              hơn mỗi ngày<span>.</span>
            </h2>
            <p>
              Nơi để chia sẻ những điều bạn quan tâm và gặp gỡ những người có
              cùng nhịp sống.
            </p>
          </div>
        </div>
      </section>
      <section className="auth-form-side">
        <div className="auth-form">
          <h1>{register ? "Tạo tài khoản" : "Đăng nhập"}</h1>
          <p>
            {register
              ? "Bắt đầu kết nối với mọi người."
              : "Chào bạn, rất vui được gặp lại."}
          </p>
          <form onSubmit={submit}>
            {register ? (
              <>
                <label>
                  Tên hiển thị
                  <input
                    autoComplete="name"
                    required
                    maxLength={80}
                    {...field("displayName")}
                  />
                </label>
                <label>
                  Tên người dùng
                  <input
                    autoComplete="username"
                    required
                    minLength={3}
                    maxLength={30}
                    pattern="[A-Za-z0-9_.\-]+"
                    {...field("username")}
                  />
                </label>
                <label>
                  Email
                  <input
                    type="email"
                    autoComplete="email"
                    required
                    maxLength={254}
                    {...field("email")}
                  />
                </label>
              </>
            ) : (
              <label>
                Tên người dùng hoặc email
                <input
                  autoComplete="username"
                  required
                  maxLength={254}
                  placeholder="Nhập tên người dùng hoặc email"
                  {...field("login")}
                />
              </label>
            )}
            <label>
              Mật khẩu
              <div className="password-field">
                <input
                  type={show ? "text" : "password"}
                  autoComplete={register ? "new-password" : "current-password"}
                  required
                  minLength={register ? 8 : undefined}
                  maxLength={128}
                  {...field("password")}
                />
                <button
                  type="button"
                  className="text-button"
                  onClick={() => setShow(!show)}
                >
                  {show ? "Ẩn" : "Hiện"}
                </button>
              </div>
              {register && (
                <small>Ít nhất 8 ký tự, gồm chữ hoa, chữ thường và số.</small>
              )}
            </label>
            <ErrorState error={error} />
            <button className="btn primary auth-submit" disabled={pending}>
              {pending ? "Đang xử lý…" : register ? "Đăng ký" : "Đăng nhập"}
              <ArrowRight size={19} />
            </button>
          </form>
          <p className="auth-switch">
            {register ? "Đã có tài khoản?" : "Chưa có tài khoản?"}{" "}
            <Link to={register ? "/login" : "/register"} state={location.state}>
              {register ? "Đăng nhập" : "Đăng ký"}
            </Link>
          </p>
          <Link className="system-entry" to="/system">
            Kiến trúc hệ thống
          </Link>
        </div>
      </section>
    </main>
  );
}

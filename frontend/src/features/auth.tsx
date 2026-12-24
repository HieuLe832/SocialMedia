import { useState, type FormEvent } from "react";
import { Link, useLocation, useNavigate } from "react-router-dom";
import { ArrowRight } from "lucide-react";
import { api } from "../api/client";
import { MachIcon } from "../components/MachIcon";
import { Brand, ErrorState } from "../components/ui";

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
        <Brand />
        <div className="auth-copy">
          <div className="auth-illustration" aria-hidden="true">
            <MachIcon name="people" size={120} />
            <MachIcon name="chat" size={104} />
            <MachIcon name="heart" size={72} />
            <MachIcon name="sparkle" size={48} />
          </div>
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
        <div className="auth-caption">
          Mạch <span>·</span> Chia sẻ, kết nối, lắng nghe.
        </div>
      </section>
      <section className="auth-form-side">
        <div className="auth-mobile-brand">
          <Brand />
        </div>
        <div className="auth-form">
          <h1>{register ? "Tạo tài khoản" : "Đăng nhập"}</h1>
          <p>
            {register
              ? "Bắt đầu kết nối trên Mạch."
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

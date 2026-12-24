import { useState, type ReactNode } from "react";
import { Link, NavLink, useLocation, useNavigate } from "react-router-dom";
import {
  Bell,
  Bookmark,
  Home,
  LogOut,
  MessageCircle,
  Search,
  Settings,
  ShieldCheck,
  UserRound,
  Plus,
  ArrowUpRight,
} from "lucide-react";
import { useQuery } from "@tanstack/react-query";
import { api } from "../api/client";
import { useAction } from "../api/queries";
import type { NotificationPage, Suggestion, NumberPage } from "../api/types";
import { Avatar, Brand, ErrorState, UserLink } from "../components/ui";
import { useAuth } from "./auth";

export function Shell({ children }: { children: ReactNode }) {
  const { session, isModerator } = useAuth();
  const user = session!.user;
  const navigate = useNavigate();
  const location = useLocation();
  const [search, setSearch] = useState("");
  const notifications = useQuery({
    queryKey: ["notification-count"],
    queryFn: ({ signal }) =>
      api.get<NotificationPage>("/notifications?limit=1", signal),
    refetchInterval: 30_000,
  });
  const logout = useAction(
    () => api.logout(),
    () => navigate("/login", { replace: true }),
  );
  const nav = [
    { to: "/", label: "Bảng tin", Icon: Home },
    { to: "/search", label: "Khám phá", Icon: Search },
    {
      to: "/notifications",
      label: "Thông báo",
      Icon: Bell,
      count: notifications.data?.unreadCount,
    },
    { to: "/messages", label: "Tin nhắn", Icon: MessageCircle },
    { to: "/bookmarks", label: "Đã lưu", Icon: Bookmark },
    { to: "/u/" + user.id, label: "Trang cá nhân", Icon: UserRound },
    { to: "/settings", label: "Cài đặt", Icon: Settings },
    ...(isModerator
      ? [{ to: "/moderation", label: "Kiểm duyệt", Icon: ShieldCheck }]
      : []),
  ];
  return (
    <div
      className={
        "app-layout" +
        (location.pathname.startsWith("/messages") ? " wide-content" : "")
      }
    >
      <aside className="sidebar">
        <Brand />
        <nav aria-label="Điều hướng chính">
          {nav.map(({ to, label, Icon, count }) => (
            <NavLink
              to={to}
              key={to}
              aria-label={label}
              end={to === "/"}
              className={({ isActive }) =>
                "nav-link" + (isActive ? " active" : "")
              }
            >
              <Icon size={22} strokeWidth={1.9} />
              <span>{label}</span>
              {!!count && <b className="nav-count">{count}</b>}
            </NavLink>
          ))}
        </nav>
        <Link
          className="btn primary new-post"
          to="/#composer"
          aria-label="Bài viết mới"
        >
          <Plus size={22} />
          <span>Bài viết mới</span>
        </Link>
        <div className="sidebar-account">
          <UserLink user={user} size={40} />
          <button
            className="icon-btn"
            title="Đăng xuất"
            aria-label="Đăng xuất"
            disabled={logout.isPending}
            onClick={() => logout.mutate()}
          >
            <LogOut size={18} />
          </button>
        </div>
        <ErrorState error={logout.error} />
      </aside>
      <header className="mobile-header">
        <Brand />
        <Link to={"/u/" + user.id}>
          <Avatar user={user} size={36} />
        </Link>
      </header>
      <main className="main-content">{children}</main>
      {!location.pathname.startsWith("/messages") && (
        <aside className="rightbar">
          <form
            className="search-field"
            onSubmit={(event) => {
              event.preventDefault();
              navigate("/search?q=" + encodeURIComponent(search.trim()));
            }}
          >
            <Search size={20} />
            <input
              aria-label="Tìm kiếm"
              placeholder="Tìm kiếm trên Mạch"
              value={search}
              maxLength={80}
              onChange={(event) => setSearch(event.target.value)}
            />
          </form>
          <Suggestions />
          <div className="right-footer">
            Mạch · Mạng xã hội của bạn
            <br />
            <span>© {new Date().getFullYear()} Mạch</span>
          </div>
        </aside>
      )}
      <nav className="mobile-nav" aria-label="Điều hướng mobile">
        {nav.slice(0, 5).map(({ to, label, Icon, count }) => (
          <NavLink
            className={({ isActive }) => (isActive ? "active" : "")}
            end={to === "/"}
            key={to}
            to={to}
            aria-label={label}
          >
            <Icon size={22} />
            {!!count && <i className="mobile-dot" />}
            <small>{label}</small>
          </NavLink>
        ))}
        <Link to="/settings" aria-label="Cài đặt">
          <Settings size={22} />
          <small>Cài đặt</small>
        </Link>
      </nav>
    </div>
  );
}

function SuggestedPerson({ suggestion }: { suggestion: Suggestion }) {
  const follow = useAction(() =>
    api.write("/users/" + suggestion.user.id + "/follow", "PUT"),
  );
  return (
    <div>
      <div className="suggestion-row">
        <UserLink user={suggestion.user} size={39} />
        <button
          className="btn small secondary"
          disabled={follow.isPending || follow.isSuccess}
          onClick={() => follow.mutate()}
        >
          {follow.isSuccess ? "Đang theo dõi" : "Theo dõi"}
        </button>
      </div>
      <ErrorState error={follow.error} />
    </div>
  );
}

function Suggestions() {
  const users = useQuery({
    queryKey: ["suggestions"],
    queryFn: ({ signal }) =>
      api.get<NumberPage<Suggestion>>("/users/suggestions?pageSize=4", signal),
  });
  return (
    <section className="panel suggestions">
      <div className="row between">
        <h2>Gợi ý kết nối</h2>
        <ArrowUpRight size={17} className="muted" />
      </div>
      <p className="section-hint">Gặp gỡ những người mới</p>
      {users.isPending ? (
        <p className="muted">Đang tải…</p>
      ) : (
        <ErrorState error={users.error} retry={() => void users.refetch()} />
      )}
      {users.data?.items.map((item) => (
        <SuggestedPerson key={item.user.id} suggestion={item} />
      ))}
      {users.data?.items.length === 0 && (
        <p className="muted">Chưa có gợi ý mới.</p>
      )}
      <Link to="/search" className="discover-link">
        Khám phá thêm <ArrowUpRight size={15} />
      </Link>
    </section>
  );
}

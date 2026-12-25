import { useState, type FormEvent, type ReactNode } from "react";
import { Link } from "react-router-dom";
import { AlertCircle, ArrowLeft, LoaderCircle, Send, X } from "lucide-react";
import { MachIcon } from "./MachIcon";
import { api } from "../api/client";
import { useAction } from "../api/queries";
import type { UserSummary } from "../api/types";
import defaultAvatars from "../assets/default-avatars.webp";

export function Avatar({
  user,
  size = 36,
}: {
  user: UserSummary;
  size?: number;
}) {
  const [failed, setFailed] = useState<string | null>(null);
  const name = user.displayName.trim() || user.username;
  const letters = name
    .split(/\s+/)
    .map((word) => word[0])
    .slice(0, 2)
    .join("")
    .toUpperCase();
  const hue =
    Array.from(user.username).reduce((total, c) => total + c.charCodeAt(0), 0) %
    360;
  const avatarIndex =
    (Array.from(user.id || user.username).reduce(
      (hash, character) => Math.imul(31, hash) + character.charCodeAt(0),
      0,
    ) >>>
      0) %
    16;
  return (
    <span
      className="avatar"
      style={{
        width: size,
        height: size,
        backgroundColor: "hsl(" + hue + " 38% 88%)",
        color: "hsl(" + hue + " 45% 27%)",
        fontSize: size * 0.34,
      }}
    >
      {user.avatarUrl && failed !== user.avatarUrl ? (
        <img
          src={user.avatarUrl}
          alt=""
          onLoad={(event) => {
            const { naturalWidth, naturalHeight } = event.currentTarget;
            if (naturalWidth === 1 || naturalHeight === 1)
              setFailed(user.avatarUrl);
          }}
          onError={() => setFailed(user.avatarUrl)}
        />
      ) : (
        <>
          {letters}
          <span
            className="avatar-illustration"
            aria-hidden="true"
            style={{
              backgroundImage: `url(${defaultAvatars})`,
              backgroundPosition: `${(avatarIndex % 4) * (100 / 3)}% ${Math.floor(avatarIndex / 4) * (100 / 3)}%`,
            }}
          />
        </>
      )}
    </span>
  );
}

export function UserLink({
  user,
  subtitle = true,
  size = 34,
}: {
  user: UserSummary;
  subtitle?: boolean;
  size?: number;
}) {
  return (
    <Link to={"/u/" + user.id} className="user-link">
      <Avatar user={user} size={size} />
      <span className="user-text">
        <strong>{user.displayName}</strong>
        {subtitle && <small>@{user.username}</small>}
      </span>
    </Link>
  );
}

export function Loading() {
  return (
    <div className="state" role="status">
      <LoaderCircle className="spin" size={20} /> Đang tải…
    </div>
  );
}
export function ErrorState({
  error,
  retry,
}: {
  error: unknown;
  retry?: () => void;
}) {
  if (!error) return null;
  return (
    <div className="error" role="alert">
      <AlertCircle size={17} />
      <span>
        {error instanceof Error ? error.message : "Đã có lỗi xảy ra."}
      </span>
      {retry && (
        <button className="text-button" onClick={retry}>
          Thử lại
        </button>
      )}
    </div>
  );
}
export function Empty({
  title,
  children,
  icon = <MachIcon name="inbox" size={32} />,
}: {
  title: string;
  children?: ReactNode;
  icon?: ReactNode;
}) {
  return (
    <div className="empty">
      <span className="empty-icon">{icon}</span>
      <strong>{title}</strong>
      {children && <div>{children}</div>}
    </div>
  );
}
export function LoadMore({
  query,
}: {
  query: {
    hasNextPage?: boolean;
    isFetchingNextPage: boolean;
    fetchNextPage: () => unknown;
  };
}) {
  return query.hasNextPage ? (
    <button
      className="btn secondary load-more"
      disabled={query.isFetchingNextPage}
      onClick={() => void query.fetchNextPage()}
    >
      {query.isFetchingNextPage ? "Đang tải…" : "Xem thêm"}
    </button>
  ) : null;
}
export function PageTitle({
  title,
  subtitle,
  action,
  back,
}: {
  title: string;
  subtitle?: string;
  action?: ReactNode;
  back?: string;
}) {
  return (
    <div className="page-title">
      <div>
        {back && (
          <Link to={back} className="back-link">
            <ArrowLeft size={16} /> Quay lại
          </Link>
        )}
        <h1>{title}</h1>
        {subtitle && <p>{subtitle}</p>}
      </div>
      {action}
    </div>
  );
}
export function timeAgo(date: string) {
  const value = new Date(date);
  const mins = (Date.now() - value.getTime()) / 60000;
  if (!Number.isFinite(mins)) return "";
  if (mins < 1) return "Vừa xong";
  if (mins < 60) return Math.floor(mins) + " phút";
  if (mins < 1440) return Math.floor(mins / 60) + " giờ";
  if (mins < 10080) return Math.floor(mins / 1440) + " ngày";
  return value.toLocaleDateString("vi-VN");
}

export function TextForm({
  label,
  placeholder,
  initial = "",
  max,
  submit,
  pending,
  error,
  action = "Gửi",
  compact = false,
  cancel,
}: {
  label: string;
  placeholder?: string;
  initial?: string;
  max: number;
  submit: (value: string) => Promise<unknown>;
  pending: boolean;
  error?: unknown;
  action?: string;
  compact?: boolean;
  cancel?: () => void;
}) {
  const [text, setText] = useState(initial);
  async function onSubmit(event: FormEvent) {
    event.preventDefault();
    if (!text.trim() || pending) return;
    try {
      await submit(text.trim());
      setText("");
    } catch {
      /* mutation renders error */
    }
  }
  return (
    <form
      className={"text-form" + (compact ? " compact" : "")}
      onSubmit={onSubmit}
    >
      <textarea
        aria-label={label}
        placeholder={placeholder}
        value={text}
        onChange={(event) => setText(event.target.value)}
        maxLength={max}
        rows={compact ? 2 : 3}
        required
      />
      <ErrorState error={error} />
      <div className="form-footer">
        <small>
          {text.length.toLocaleString("vi-VN")}/{max.toLocaleString("vi-VN")}
        </small>
        <div className="row">
          {cancel && (
            <button type="button" className="btn secondary" onClick={cancel}>
              Hủy
            </button>
          )}
          <button className="btn primary" disabled={!text.trim() || pending}>
            {action}
            {action === "Gửi" && <Send size={15} />}
          </button>
        </div>
      </div>
    </form>
  );
}

export function ReportForm({
  targetType,
  targetId,
  close,
}: {
  targetType: "Post" | "User" | "Comment";
  targetId: string;
  close: () => void;
}) {
  const report = useAction((reason: string) =>
    api.write("/reports", "POST", { targetType, targetId, reason }),
  );
  return (
    <div className="inline-panel">
      <div className="row between">
        <strong>Báo cáo nội dung</strong>
        <button className="icon-btn" aria-label="Đóng báo cáo" onClick={close}>
          <X size={18} />
        </button>
      </div>
      {report.isSuccess ? (
        <p role="status" className="success">
          Đã gửi báo cáo. Cảm ơn bạn.
        </p>
      ) : (
        <TextForm
          label="Lý do báo cáo"
          placeholder="Vì sao bạn báo cáo?"
          max={500}
          action="Gửi báo cáo"
          pending={report.isPending}
          error={report.error}
          submit={report.mutateAsync}
        />
      )}
    </div>
  );
}

export function Confirm({
  text,
  label,
  action,
  cancel,
  busy,
}: {
  text: string;
  label: string;
  action: () => void;
  cancel: () => void;
  busy: boolean;
}) {
  return (
    <div className="inline-panel" role="group" aria-label={text}>
      <p>{text}</p>
      <div className="row">
        <button className="btn secondary" onClick={cancel}>
          Hủy
        </button>
        <button className="btn danger" disabled={busy} onClick={action}>
          {label}
        </button>
      </div>
    </div>
  );
}

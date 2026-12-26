import { notificationQueries } from "../api/notifications";
import { useState, type FormEvent } from "react";
import { Link } from "react-router-dom";
import { useQuery } from "@tanstack/react-query";
import {
  Check,
  CheckCheck,
  Trash2,
  ImagePlus,
  Shield,
  Monitor,
  LogOut,
  Network,
  Shuffle,
  RotateCcw,
  RotateCw,
} from "lucide-react";
import { MachIcon, type MachIconName } from "../components/MachIcon";
import { api } from "../api/client";
import { useAction, useCursor, usePages } from "../api/queries";
import type {
  Account,
  Notification,
  NotificationPage,
  Report,
  Session,
  UserSummary,
} from "../api/types";
import { useAuth } from "../app/auth";
import {
  accessoryGroups,
  avatarAccessories,
  type AccessoryGroup,
} from "../components/avatar-accessories";
import {
  catalog,
  appearanceFromUrl,
  avatarOutfits,
  catalogCodeFromUrl,
  encodeAppearance,
  coversFace,
  firstCostumeBottom,
  firstCostumeHead,
  randomAppearance,
  type AvatarAppearance,
  type AvatarCategory,
} from "../components/avatar-catalog";
import { renderAvatarFile } from "../components/avatar-renderer";
import { AvatarModel } from "../components/AvatarModel";
import {
  Avatar,
  Empty,
  ErrorState,
  LoadMore,
  Loading,
  PageTitle,
  timeAgo,
  UserLink,
  Confirm,
} from "../components/ui";

const notificationText = {
  Follow: "đã theo dõi bạn.",
  PostLike: "đã thích bài viết của bạn.",
  Comment: "đã bình luận về bài viết của bạn.",
  Reply: "đã trả lời bình luận của bạn.",
};
const notificationIcon: Record<Notification["type"], MachIconName> = {
  Follow: "people",
  PostLike: "heart",
  Comment: "chat",
  Reply: "chat",
};

export function Notifications() {
  const [unread, setUnread] = useState(false);
  const query = useCursor<Notification, NotificationPage>(
    notificationQueries.inbox(unread),
    "/notifications",
    { unreadOnly: unread },
    true,
    notificationQueries.pollInterval,
  );
  const readAll = useAction(() => api.write("/notifications/read-all", "POST"));
  return (
    <>
      <PageTitle
        title="Thông báo"
        subtitle="Cập nhật những tương tác mới nhất."
        action={
          <button
            className="btn secondary"
            disabled={readAll.isPending || !query.data?.pages[0].unreadCount}
            onClick={() => readAll.mutate()}
          >
            <CheckCheck size={18} /> Đọc tất cả
          </button>
        }
      />
      <ErrorState error={readAll.error} />
      <section className="panel">
        <div className="tabs">
          <button
            className={!unread ? "active" : ""}
            onClick={() => setUnread(false)}
          >
            Tất cả
          </button>
          <button
            className={unread ? "active" : ""}
            onClick={() => setUnread(true)}
          >
            Chưa đọc
            {query.data?.pages[0].unreadCount
              ? " (" + query.data.pages[0].unreadCount + ")"
              : ""}
          </button>
        </div>
        {query.isPending && <Loading />}
        <ErrorState error={query.error} retry={() => void query.refetch()} />
        {query.data?.pages
          .flatMap((page) => page.items)
          .map((item) => (
            <NotificationRow key={item.id} item={item} />
          ))}
        {query.data?.pages[0].items.length === 0 && (
          <Empty
            title={unread ? "Bạn đã đọc hết thông báo." : "Chưa có thông báo"}
            icon={<MachIcon name="bell" size={40} />}
          />
        )}
        <LoadMore query={query} />
      </section>
    </>
  );
}
function NotificationRow({ item }: { item: Notification }) {
  const read = useAction(() =>
    api.write("/notifications/" + item.id + "/read", "PATCH"),
  );
  const remove = useAction(() =>
    api.write("/notifications/" + item.id, "DELETE"),
  );
  const icon = notificationIcon[item.type] ?? "bell";
  return (
    <div className={"notification-row" + (!item.readAt ? " unread" : "")}>
      <div className="notification-avatar">
        <Avatar user={item.actor} />
        <span>
          <MachIcon name={icon} size={18} />
        </span>
      </div>
      <Link
        className="notification-body"
        to={item.postId ? "/posts/" + item.postId : "/u/" + item.actor.id}
        onClick={() => {
          if (!item.readAt) read.mutate();
        }}
      >
        <span>
          <strong>{item.actor.displayName}</strong>{" "}
          {notificationText[item.type] ?? "đã tương tác với bạn."}
        </span>
        <small>{timeAgo(item.createdAt)}</small>
      </Link>
      {!item.readAt && (
        <button
          className="icon-btn"
          aria-label="Đánh dấu đã đọc"
          disabled={read.isPending}
          onClick={() => read.mutate()}
        >
          <Check size={19} />
        </button>
      )}
      <button
        className="icon-btn"
        aria-label="Xóa thông báo"
        disabled={remove.isPending}
        onClick={() => remove.mutate()}
      >
        <Trash2 size={17} />
      </button>
      <ErrorState error={read.error || remove.error} />
    </div>
  );
}

export function Settings() {
  const [tab, setTab] = useState<"profile" | "security" | "blocks">("profile");
  const logout = useAction(() => api.logout());
  const { isModerator } = useAuth();
  return (
    <>
      <PageTitle
        title="Cài đặt"
        subtitle="Quản lý hồ sơ, bảo mật và quyền riêng tư."
      />
      <section className="panel">
        <div className="tabs">
          {(
            [
              ["profile", "Hồ sơ"],
              ["security", "Bảo mật"],
              ["blocks", "Đã chặn"],
            ] as const
          ).map(([key, label]) => (
            <button
              key={key}
              className={tab === key ? "active" : ""}
              onClick={() => setTab(key)}
            >
              {label}
            </button>
          ))}
        </div>
      </section>
      {tab === "profile" ? (
        <ProfileSettings />
      ) : tab === "security" ? (
        <SecuritySettings />
      ) : (
        <Blocks />
      )}
      <section className="panel settings-section">
        {isModerator && (
          <Link to="/moderation" className="btn secondary">
            <Shield size={18} /> Hàng đợi kiểm duyệt
          </Link>
        )}
        <Link to="/system" className="btn secondary">
          <Network size={18} /> Kiến trúc hệ thống
        </Link>
        <button
          className="btn secondary danger-text"
          disabled={logout.isPending}
          onClick={() => logout.mutate()}
        >
          <LogOut size={18} /> Đăng xuất
        </button>
        <ErrorState error={logout.error} />
      </section>
    </>
  );
}
function ProfileSettings() {
  const { session } = useAuth();
  const initial = session!.user;
  const me = useQuery({
    queryKey: ["me"],
    queryFn: ({ signal }) => api.get<Account>("/users/me", signal),
  });
  return (
    <section className="panel settings-section">
      <h2>Thông tin cá nhân</h2>
      {me.isPending ? (
        <Loading />
      ) : me.error ? (
        <ErrorState error={me.error} retry={() => void me.refetch()} />
      ) : (
        <ProfileForm account={me.data ?? initial} />
      )}
    </section>
  );
}
function ProfileForm({ account }: { account: Account }) {
  const [name, setName] = useState(account.displayName);
  const [bio, setBio] = useState(account.bio);
  const update = useAction(
    () =>
      api.write<Account>("/users/me", "PATCH", {
        displayName: name.trim(),
        bio,
      }),
    api.updateAccount.bind(api),
  );
  return (
    <>
      <AvatarSettings />
      <form
        className="settings-form"
        onSubmit={(event) => {
          event.preventDefault();
          update.mutate();
        }}
      >
        <label>
          Tên hiển thị
          <input
            required
            maxLength={80}
            value={name}
            onChange={(event) => setName(event.target.value)}
          />
        </label>
        <label>
          Tên người dùng
          <input value={account.username} disabled />
        </label>
        <label>
          Email
          <input value={account.email} disabled />
        </label>
        <label>
          Giới thiệu
          <textarea
            rows={4}
            maxLength={500}
            value={bio}
            onChange={(event) => setBio(event.target.value)}
          />
        </label>
        <ErrorState error={update.error} />
        {update.isSuccess && (
          <p className="success" role="status">
            Đã lưu thay đổi.
          </p>
        )}
        <button
          className="btn primary"
          disabled={update.isPending || !name.trim()}
        >
          Lưu thay đổi
        </button>
      </form>
    </>
  );
}

function AvatarSettings() {
  const { session } = useAuth();
  const user = session!.user;
  const saved = appearanceFromUrl(user.avatarUrl, user.id);
  const [draft, setDraft] = useState<AvatarAppearance | null>(null);
  const [category, setCategory] = useState<AvatarCategory | "outfits">("face");
  const [group, setGroup] = useState<AccessoryGroup | null>(null);
  const [angle, setAngle] = useState(20);
  const appearance = draft ?? saved;
  const code = encodeAppearance(appearance);
  const savedCode = catalogCodeFromUrl(user.avatarUrl);
  const active = catalog.find((part) => part.key === category);
  const activeGroup = group ?? avatarAccessories[appearance.accessory].group;
  const save = useAction(
    async (value: AvatarAppearance | File) => {
      const data = new FormData();
      if (value instanceof File) {
        data.append("image", value);
      } else {
        data.append("image", await renderAvatarFile(value));
        data.append("catalog", encodeAppearance(value));
      }
      return api.request<Account>("/users/me/avatar", {
        method: "PUT",
        body: data,
      });
    },
    (account) => {
      api.updateAccount(account);
      setDraft(null);
    },
  );
  const select = (look: AvatarAppearance) => {
    save.reset();
    setDraft(look);
    setGroup(null);
  };
  return (
    <section className="avatar-studio" aria-label="Ảnh đại diện">
      <div className="avatar-studio-header">
        <Avatar user={user} size={48} />
        <div>
          <h3>Avatar</h3>
          <small>Ảnh đại diện hiện tại</small>
        </div>
        <label
          className="btn secondary file-button avatar-upload"
          title="JPG, PNG hoặc WebP • tối đa 2 MB"
        >
          <ImagePlus size={16} /> Tải ảnh riêng
          <input
            type="file"
            accept="image/png,image/jpeg,image/webp"
            disabled={save.isPending}
            onChange={(event) => {
              const file = event.target.files?.[0];
              if (file) {
                setDraft(null);
                save.mutate(file);
              }
              event.target.value = "";
            }}
          />
        </label>
      </div>
      <div className="avatar-editor">
        <div className="avatar-preview">
          <div className="avatar-stage">
            <AvatarModel appearance={appearance} angle={angle} />
            <div className="avatar-portrait-preview">
              <AvatarModel appearance={appearance} portrait size={160} />
            </div>
          </div>
          <div className="avatar-preview-controls">
            <button
              className="btn secondary"
              aria-label="Xoay trái"
              onClick={() => setAngle((value) => (value + 315) % 360)}
            >
              <RotateCcw size={17} />
            </button>
            <button
              className="btn secondary"
              aria-label="Xoay phải"
              onClick={() => setAngle((value) => (value + 45) % 360)}
            >
              <RotateCw size={17} />
            </button>
            <button
              className="btn secondary avatar-random"
              disabled={save.isPending}
              onClick={() => select(randomAppearance())}
            >
              <Shuffle size={16} /> Ngẫu nhiên
            </button>
          </div>
        </div>
        <div className="avatar-catalog">
          <div className="avatar-catalog-title">
            <h3>Catalog</h3>
            <span>
              {catalog.reduce(
                (count, part) => count + part.items.length,
                avatarOutfits.length,
              )}{" "}
              món
            </span>
          </div>
          <div className="avatar-categories" aria-label="Danh mục avatar">
            <button
              className={category === "outfits" ? "active" : ""}
              aria-pressed={category === "outfits"}
              onClick={() => setCategory("outfits")}
            >
              Phối sẵn
            </button>
            {catalog.map((part) => (
              <button
                key={part.key}
                className={category === part.key ? "active" : ""}
                aria-pressed={category === part.key}
                onClick={() => {
                  setCategory(part.key);
                  setGroup(null);
                }}
              >
                {part.label}
              </button>
            ))}
          </div>
          {category === "accessory" && (
            <div
              className="avatar-categories"
              role="group"
              aria-label="Nhóm phụ kiện"
            >
              {Object.values(accessoryGroups).map((name) => (
                <button
                  type="button"
                  key={name}
                  className={activeGroup === name ? "active" : ""}
                  aria-pressed={activeGroup === name}
                  onClick={() => setGroup(name)}
                >
                  {name}
                </button>
              ))}
            </div>
          )}
          {category === "face" && coversFace(appearance.hair) && (
            <small className="avatar-catalog-note">
              Đầu hóa trang đang che khuôn mặt.
            </small>
          )}
          <div
            className="avatar-skin-grid"
            key={category === "accessory" ? activeGroup : category}
            role="group"
            aria-label="Tùy chọn avatar"
          >
            {category === "outfits"
              ? avatarOutfits.map(({ name, appearance: look }) => {
                  const chosen = encodeAppearance(look) === code;
                  return (
                    <button
                      type="button"
                      key={name}
                      className="avatar-skin-card"
                      aria-pressed={chosen}
                      disabled={save.isPending}
                      onClick={() => {
                        select(look);
                        setAngle(20);
                      }}
                    >
                      <AvatarModel appearance={look} size={160} lazy />
                      <span>{name}</span>
                      {chosen && (
                        <span className="avatar-skin-check" aria-hidden="true">
                          <Check size={13} />
                        </span>
                      )}
                    </button>
                  );
                })
              : active?.items.map((name, index) => {
                  const accessory =
                    active.key === "accessory"
                      ? avatarAccessories[index]
                      : undefined;
                  if (accessory && accessory.group !== activeGroup) return null;
                  const look = { ...appearance, [active.key]: index };
                  const chosen = appearance[active.key] === index;
                  const focus =
                    active.key === "shirt" || active.key === "pants"
                      ? active.key
                      : undefined;
                  const thumbnail = accessory
                    ? look
                    : {
                        ...look,
                        accessory: 0,
                        hair:
                          (active.key === "skin" &&
                            look.hair >= firstCostumeHead) ||
                          (active.key === "face" && coversFace(look.hair))
                            ? 0
                            : look.hair,
                        pants:
                          look.pants >= firstCostumeBottom &&
                          (active.key === "skin" ||
                            active.key === "face" ||
                            active.key === "hair")
                            ? 0
                            : look.pants,
                      };
                  return (
                    <button
                      type="button"
                      key={name}
                      className="avatar-skin-card"
                      aria-pressed={chosen}
                      disabled={save.isPending}
                      onClick={() => {
                        select(look);
                        setAngle(accessory?.view === "back" ? 155 : 20);
                      }}
                    >
                      <AvatarModel
                        lazy
                        appearance={thumbnail}
                        focus={focus}
                        portrait={
                          accessory ? accessory.view === "portrait" : !focus
                        }
                        angle={accessory?.view === "back" ? 155 : undefined}
                        size={160}
                      />
                      <span>{name}</span>
                      {chosen && (
                        <span className="avatar-skin-check" aria-hidden="true">
                          <Check size={13} />
                        </span>
                      )}
                    </button>
                  );
                })}
          </div>
        </div>
      </div>
      <div className="avatar-studio-actions">
        <button
          className="btn primary"
          disabled={(!draft && code === savedCode) || save.isPending}
          onClick={() => save.mutate(appearance)}
        >
          {save.isPending ? "Đang lưu…" : "Lưu avatar"}
        </button>
        {draft && (
          <button
            className="btn secondary"
            disabled={save.isPending}
            onClick={() => {
              setDraft(null);
              setGroup(null);
              save.reset();
            }}
          >
            Hủy
          </button>
        )}
      </div>
      <ErrorState error={save.error} />
      {save.isSuccess && (
        <p className="success" role="status">
          Đã cập nhật ảnh đại diện.
        </p>
      )}
    </section>
  );
}

function SecuritySettings() {
  const [current, setCurrent] = useState("");
  const [next, setNext] = useState("");
  const password = useAction(
    () =>
      api.write("/auth/password", "PUT", {
        currentPassword: current,
        newPassword: next,
      }),
    () => api.clear(),
  );
  const sessions = useQuery({
    queryKey: ["sessions"],
    queryFn: ({ signal }) => api.get<Session[]>("/auth/sessions", signal),
  });
  return (
    <>
      <section className="panel settings-section">
        <h2>Đổi mật khẩu</h2>
        <p className="muted">
          Đổi mật khẩu sẽ kết thúc tất cả phiên đăng nhập.
        </p>
        <form
          className="settings-form"
          onSubmit={(event: FormEvent) => {
            event.preventDefault();
            password.mutate();
          }}
        >
          <label>
            Mật khẩu hiện tại
            <input
              type="password"
              required
              maxLength={128}
              value={current}
              autoComplete="current-password"
              onChange={(event) => setCurrent(event.target.value)}
            />
          </label>
          <label>
            Mật khẩu mới
            <input
              type="password"
              minLength={8}
              maxLength={128}
              required
              value={next}
              autoComplete="new-password"
              onChange={(event) => setNext(event.target.value)}
            />
            <small>Ít nhất 8 ký tự, gồm chữ hoa, chữ thường và số.</small>
          </label>
          <ErrorState error={password.error} />
          <button className="btn primary" disabled={password.isPending}>
            Đổi mật khẩu
          </button>
        </form>
      </section>
      <section className="panel settings-section">
        <h2>Phiên đăng nhập</h2>
        {sessions.isPending && <Loading />}
        <ErrorState
          error={sessions.error}
          retry={() => void sessions.refetch()}
        />
        {sessions.data?.map((session) => (
          <SessionRow key={session.id} session={session} />
        ))}
      </section>
    </>
  );
}
function SessionRow({ session }: { session: Session }) {
  const [confirm, setConfirm] = useState(false);
  const revoke = useAction(
    () => api.write("/auth/sessions/" + session.id, "DELETE"),
    () => {
      setConfirm(false);
      if (session.isCurrent) api.clear();
    },
  );
  return (
    <div className="session-row">
      <div className="row between">
        <div className="row">
          <Monitor size={23} />
          <div>
            <strong>
              {session.isCurrent ? "Phiên hiện tại" : "Phiên đăng nhập"}
            </strong>
            <small>{new Date(session.createdAt).toLocaleString("vi-VN")}</small>
          </div>
        </div>
        <button
          className="btn secondary small"
          onClick={() => setConfirm(true)}
        >
          Thu hồi
        </button>
      </div>
      {confirm && (
        <Confirm
          text="Kết thúc phiên đăng nhập này?"
          label="Thu hồi"
          busy={revoke.isPending}
          cancel={() => setConfirm(false)}
          action={() => revoke.mutate()}
        />
      )}
      <ErrorState error={revoke.error} />
    </div>
  );
}
function Blocks() {
  const query = usePages<UserSummary>(["blocks"], "/users/me/blocks");
  return (
    <section className="panel list-panel">
      <h2 className="list-title">Tài khoản bị chặn</h2>
      {query.isPending && <Loading />}
      <ErrorState error={query.error} retry={() => void query.refetch()} />
      {query.data?.pages
        .flatMap((page) => page.items)
        .map((user) => (
          <BlockedUser key={user.id} user={user} />
        ))}
      {query.data?.pages[0].items.length === 0 && (
        <Empty
          title="Bạn chưa chặn tài khoản nào."
          icon={<MachIcon name="shield" size={40} />}
        />
      )}
      <LoadMore query={query} />
    </section>
  );
}
function BlockedUser({ user }: { user: UserSummary }) {
  const unblock = useAction(() =>
    api.write("/users/" + user.id + "/block", "DELETE"),
  );
  return (
    <div className="list-row">
      <span className="user-link">
        <Avatar user={user} />
        <span className="user-text">
          <strong>{user.displayName}</strong>
          <small>@{user.username}</small>
        </span>
      </span>
      <button
        className="btn secondary small"
        disabled={unblock.isPending}
        onClick={() => unblock.mutate()}
      >
        Bỏ chặn
      </button>
      <ErrorState error={unblock.error} />
    </div>
  );
}

const reportStatus = {
  Pending: "Chờ xử lý",
  Resolved: "Đã xử lý",
  Dismissed: "Đã từ chối",
};
export function Moderation() {
  const [status, setStatus] = useState("pending");
  const reports = usePages<Report>(["reports", status], "/moderation/reports", {
    status,
  });
  return (
    <>
      <PageTitle
        title="Kiểm duyệt"
        subtitle="Xem và xử lý các báo cáo từ cộng đồng."
      />
      <section className="panel">
        <div className="tabs">
          {[
            ["pending", "Chờ xử lý"],
            ["resolved", "Đã xử lý"],
            ["dismissed", "Đã từ chối"],
            ["all", "Tất cả"],
          ].map(([key, label]) => (
            <button
              key={key}
              className={status === key ? "active" : ""}
              onClick={() => setStatus(key)}
            >
              {label}
            </button>
          ))}
        </div>
      </section>
      {reports.isPending && <Loading />}
      <ErrorState error={reports.error} retry={() => void reports.refetch()} />
      {reports.data?.pages
        .flatMap((page) => page.items)
        .map((report) => (
          <ReportCard report={report} key={report.id} />
        ))}
      {reports.data?.pages[0].items.length === 0 && (
        <section className="panel">
          <Empty title="Không có báo cáo trong danh sách này." />
        </section>
      )}
      <LoadMore query={reports} />
    </>
  );
}
function ReportCard({ report }: { report: Report }) {
  const [decision, setDecision] = useState("dismiss");
  const [notes, setNotes] = useState("");
  const resolve = useAction(() =>
    api.write("/moderation/reports/" + report.id, "PATCH", {
      decision,
      notes: notes.trim(),
    }),
  );
  return (
    <article className="panel settings-section">
      <div className="row between">
        <h2>
          {report.targetType === "Post"
            ? "Bài viết"
            : report.targetType === "User"
              ? "Tài khoản"
              : "Bình luận"}
        </h2>
        <span className="status-pill">{reportStatus[report.status]}</span>
      </div>
      <small className="muted">{timeAgo(report.createdAt)}</small>
      <blockquote>{report.targetPreview}</blockquote>
      <p>
        <strong>Lý do:</strong> {report.reason}
      </p>
      {report.status === "Pending" ? (
        <form
          className="settings-form"
          onSubmit={(event) => {
            event.preventDefault();
            resolve.mutate();
          }}
        >
          <label>
            Quyết định
            <select
              value={decision}
              onChange={(event) => setDecision(event.target.value)}
            >
              <option value="dismiss">Từ chối báo cáo</option>
              <option
                value={report.targetType === "User" ? "deactivate" : "hide"}
              >
                {report.targetType === "User"
                  ? "Vô hiệu hóa tài khoản"
                  : "Ẩn nội dung"}
              </option>
            </select>
          </label>
          <label>
            Ghi chú
            <textarea
              required
              maxLength={500}
              value={notes}
              onChange={(event) => setNotes(event.target.value)}
              rows={2}
            />
          </label>
          <ErrorState error={resolve.error} />
          <button
            className="btn primary"
            disabled={!notes.trim() || resolve.isPending}
          >
            Xác nhận xử lý
          </button>
        </form>
      ) : (
        <p className="muted">{report.resolutionNotes}</p>
      )}
    </article>
  );
}

import { useEffect, useState } from "react";
import {
  Link,
  useNavigate,
  useParams,
  useSearchParams,
} from "react-router-dom";
import { useQuery } from "@tanstack/react-query";
import { CalendarDays, Mail, Search, Shield, UserPlus } from "lucide-react";
import { MachIcon } from "../components/MachIcon";
import { api } from "../api/client";
import { useAction, useCursor, usePages } from "../api/queries";
import type {
  Conversation,
  Post,
  Profile,
  Suggestion,
  UserSummary,
} from "../api/types";
import { useAuth } from "../app/auth";
import {
  Avatar,
  Confirm,
  Empty,
  ErrorState,
  LoadMore,
  Loading,
  PageTitle,
  ReportForm,
  UserLink,
} from "../components/ui";
import { PostCard, PostList } from "./posts";
import { AvatarModel } from "../components/AvatarModel";
import {
  appearanceFromUrl,
  catalogCodeFromUrl,
} from "../components/avatar-catalog";
import { avatarSkinFromUrl } from "../components/avatar-skins";

export function FollowButton({ profile }: { profile: Profile }) {
  const { session } = useAuth();
  const follow = useAction((value: boolean) =>
    api.write("/users/" + profile.id + "/follow", value ? "PUT" : "DELETE"),
  );
  if (profile.id === session!.user.id) return null;
  const active = follow.isPending ? follow.variables : profile.isFollowedByMe;
  return (
    <div>
      <button
        className={"btn " + (active ? "secondary" : "primary")}
        disabled={follow.isPending}
        onClick={() => follow.mutate(!active)}
      >
        {active ? (
          "Đang theo dõi"
        ) : (
          <>
            <UserPlus size={16} /> Theo dõi
          </>
        )}
      </button>
      <ErrorState error={follow.error} />
    </div>
  );
}

export function ProfilePage() {
  const id = useParams().id!;
  return <ProfileContent key={id} id={id} />;
}
function ProfileContent({ id }: { id: string }) {
  const navigate = useNavigate();
  const { session } = useAuth();
  const mine = session!.user.id === id;
  const profile = useQuery({
    queryKey: ["profile", id],
    queryFn: ({ signal }) => api.get<Profile>("/users/" + id, signal),
  });
  const posts = useCursor<Post>(
    ["profile-posts", id],
    "/users/" + id + "/posts",
    {},
    !!profile.data,
  );
  const [tab, setTab] = useState<"posts" | "followers" | "following">("posts");
  const [mode, setMode] = useState<"block" | "report" | null>(null);
  const block = useAction(
    () => api.write("/users/" + id + "/block", "PUT"),
    () => navigate("/"),
  );
  const conversation = useAction(
    () => api.write<Conversation>("/conversations", "POST", { userId: id }),
    (value) => navigate("/messages/" + value.id),
  );
  const pinned = useQuery({
    queryKey: ["post", profile.data?.pinnedPostId],
    queryFn: ({ signal }) =>
      api.get<Post>("/posts/" + profile.data!.pinnedPostId, signal),
    enabled: !!profile.data?.pinnedPostId,
  });
  if (profile.isPending) return <Loading />;
  if (profile.error || !profile.data)
    return (
      <>
        <PageTitle title="Trang cá nhân" back="/" />
        <ErrorState
          error={profile.error}
          retry={() => void profile.refetch()}
        />
      </>
    );
  const user = profile.data;
  return (
    <>
      <PageTitle title="Trang cá nhân" back="/" />
      <section className="panel profile-card">
        <div className="profile-cover">
          {(!user.avatarUrl ||
            avatarSkinFromUrl(user.avatarUrl) ||
            catalogCodeFromUrl(user.avatarUrl)) && (
            <div
              className="profile-avatar-model"
              role="img"
              aria-label="Nhân vật avatar"
            >
              <AvatarModel
                appearance={appearanceFromUrl(user.avatarUrl, user.id)}
                size={240}
              />
            </div>
          )}
        </div>
        <div className="profile-main">
          <div className="profile-top">
            <Avatar user={user} size={80} />
            <div className="row profile-action">
              {mine ? (
                <Link className="btn secondary" to="/settings">
                  Chỉnh sửa hồ sơ
                </Link>
              ) : (
                <>
                  <FollowButton profile={user} />
                  <button
                    className="btn secondary"
                    disabled={conversation.isPending}
                    onClick={() => conversation.mutate()}
                  >
                    <Mail size={17} /> Nhắn tin
                  </button>
                </>
              )}
            </div>
          </div>
          <h2>{user.displayName}</h2>
          <p className="muted">@{user.username}</p>
          <p className="profile-bio">{user.bio || "Chưa có giới thiệu."}</p>
          <div className="profile-meta">
            <CalendarDays size={16} /> Tham gia{" "}
            {new Date(user.createdAt).toLocaleDateString("vi-VN", {
              month: "long",
              year: "numeric",
            })}
          </div>
          <div className="profile-counts">
            <button onClick={() => setTab("following")}>
              <strong>{user.followingCount}</strong> Đang theo dõi
            </button>
            <button onClick={() => setTab("followers")}>
              <strong>{user.followerCount}</strong> Người theo dõi
            </button>
          </div>
          {!mine && (
            <div className="row safety-actions">
              <button className="text-button" onClick={() => setMode("block")}>
                <Shield size={15} /> Chặn
              </button>
              <button className="text-button" onClick={() => setMode("report")}>
                Báo cáo trang cá nhân
              </button>
            </div>
          )}
          <ErrorState error={block.error || conversation.error} />
          {mode === "block" && (
            <Confirm
              text={"Chặn @" + user.username + "?"}
              label="Chặn tài khoản"
              action={() => block.mutate()}
              cancel={() => setMode(null)}
              busy={block.isPending}
            />
          )}
          {mode === "report" && (
            <ReportForm
              targetType="User"
              targetId={id}
              close={() => setMode(null)}
            />
          )}
        </div>
        <div className="tabs">
          {(
            [
              ["posts", "Bài viết"],
              ["followers", "Người theo dõi"],
              ["following", "Đang theo dõi"],
            ] as const
          ).map(([value, label]) => (
            <button
              key={value}
              className={tab === value ? "active" : ""}
              onClick={() => setTab(value)}
            >
              {label}
            </button>
          ))}
        </div>
      </section>
      {tab === "posts" ? (
        <>
          {pinned.data && <PostCard post={pinned.data} />}
          <ErrorState error={pinned.error} />
          <PostList
            query={posts}
            posts={
              posts.data?.pages
                .flatMap((page) => page.items)
                .filter((post) => post.id !== pinned.data?.id) ?? []
            }
            empty={pinned.data ? "Chưa có bài viết khác" : "Chưa có bài viết"}
          />
        </>
      ) : (
        <PeopleList key={tab} id={id} type={tab} />
      )}
    </>
  );
}
function PeopleList({
  id,
  type,
}: {
  id: string;
  type: "followers" | "following";
}) {
  const query = usePages<UserSummary>([type, id], "/users/" + id + "/" + type);
  return (
    <section className="panel list-panel">
      {query.isPending && <Loading />}
      <ErrorState error={query.error} retry={() => void query.refetch()} />
      {query.data?.pages
        .flatMap((page) => page.items)
        .map((item) => (
          <div className="list-row" key={item.id}>
            <UserLink user={item} />
            <Link className="btn small secondary" to={"/u/" + item.id}>
              Xem hồ sơ
            </Link>
          </div>
        ))}
      {query.data?.pages[0].items.length === 0 && (
        <Empty title="Danh sách còn trống" />
      )}
      <LoadMore query={query} />
    </section>
  );
}

export function SearchPage() {
  const [params, setParams] = useSearchParams();
  const query = params.get("q")?.slice(0, 80) ?? "";
  const tab = params.get("type") === "posts" ? "posts" : "people";
  const [input, setInput] = useState(query);
  useEffect(() => setInput(query), [query]);
  const users = usePages<Profile>(
    ["search-users", query],
    "/users",
    { query },
    !!query && tab === "people",
  );
  const posts = useCursor<Post>(
    ["search-posts", query],
    "/posts/search",
    { query },
    !!query && tab === "posts",
  );
  const suggestions = usePages<Suggestion>(
    ["all-suggestions"],
    "/users/suggestions",
    {},
    !query,
  );
  return (
    <>
      <PageTitle
        title="Khám phá"
        subtitle="Tìm người dùng và những bài viết bạn quan tâm."
      />
      <section className="panel search-panel">
        <form
          className="search-field large"
          onSubmit={(event) => {
            event.preventDefault();
            setParams({ q: input.trim(), type: tab });
          }}
        >
          <Search size={21} />
          <input
            aria-label="Từ khóa tìm kiếm"
            placeholder="Tên, tài khoản hoặc nội dung…"
            value={input}
            maxLength={80}
            onChange={(event) => setInput(event.target.value)}
          />
          <button className="btn primary">Tìm kiếm</button>
        </form>
        <div className="tabs">
          <button
            className={tab === "people" ? "active" : ""}
            onClick={() => setParams({ q: query, type: "people" })}
          >
            Mọi người
          </button>
          <button
            className={tab === "posts" ? "active" : ""}
            onClick={() => setParams({ q: query, type: "posts" })}
          >
            Bài viết
          </button>
        </div>
      </section>
      {!query ? (
        <section className="panel list-panel">
          <h2 className="list-title">Gợi ý cho bạn</h2>
          {suggestions.isPending && <Loading />}
          <ErrorState
            error={suggestions.error}
            retry={() => void suggestions.refetch()}
          />
          {suggestions.data?.pages
            .flatMap((page) => page.items)
            .map((item) => (
              <div className="list-row" key={item.user.id}>
                <UserLink user={item.user} />
                <Link className="btn small secondary" to={"/u/" + item.user.id}>
                  Xem hồ sơ
                </Link>
              </div>
            ))}
          {suggestions.data?.pages[0].items.length === 0 && (
            <Empty
              title="Chưa có gợi ý"
              icon={<MachIcon name="people" size={40} />}
            />
          )}
          <LoadMore query={suggestions} />
        </section>
      ) : tab === "posts" ? (
        <PostList
          query={posts}
          posts={posts.data?.pages.flatMap((page) => page.items) ?? []}
          empty="Không tìm thấy bài viết"
        />
      ) : (
        <section className="panel list-panel">
          {users.isPending && <Loading />}
          <ErrorState error={users.error} retry={() => void users.refetch()} />
          {users.data?.pages
            .flatMap((page) => page.items)
            .map((user) => (
              <div className="list-row" key={user.id}>
                <UserLink user={user} />
                <FollowButton profile={user} />
              </div>
            ))}
          {users.data?.pages[0].items.length === 0 && (
            <Empty title="Không tìm thấy người dùng" />
          )}
          <LoadMore query={users} />
        </section>
      )}
    </>
  );
}

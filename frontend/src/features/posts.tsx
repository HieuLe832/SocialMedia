import { useEffect, useState } from "react";
import { Link, useLocation, useNavigate, useParams } from "react-router-dom";
import { useQuery } from "@tanstack/react-query";
import {
  Bookmark as BookmarkIcon,
  Heart,
  MessageCircle,
  MoreHorizontal,
  Pin,
  Sparkles,
  MessageSquarePlus,
  Users,
} from "lucide-react";
import { api } from "../api/client";
import { useAction, useCursor, usePages } from "../api/queries";
import type { Bookmark, Comment, Post, UserSummary } from "../api/types";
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
  TextForm,
  timeAgo,
  UserLink,
} from "../components/ui";

export function Composer() {
  const { session } = useAuth();
  const create = useAction((content: string) =>
    api.write<Post>("/posts", "POST", { content }),
  );
  return (
    <section className="panel composer" id="composer">
      <div className="composer-header">
        <Avatar user={session!.user} size={45} />
        <div>
          <strong>Chia sẻ điều gì đó</strong>
          <small>Hôm nay bạn đang nghĩ gì?</small>
        </div>
      </div>
      <TextForm
        label="Nội dung bài viết"
        placeholder="Viết suy nghĩ của bạn…"
        max={3000}
        pending={create.isPending}
        error={create.error}
        action="Đăng bài"
        submit={create.mutateAsync}
      />
    </section>
  );
}

export function Feed() {
  const location = useLocation();
  useEffect(() => {
    if (location.hash === "#composer") {
      document.getElementById("composer")?.scrollIntoView({ block: "start" });
      document
        .querySelector<HTMLTextAreaElement>("#composer textarea")
        ?.focus({ preventScroll: true });
    }
  }, [location.key, location.hash]);
  const feed = useCursor<Post>(["feed"], "/feed");
  const posts = feed.data?.pages.flatMap((page) => page.items) ?? [];
  return (
    <>
      <PageTitle
        title="Bảng tin"
        subtitle="Những điều mới từ vòng kết nối của bạn."
      />
      <Composer />
      <div className="feed-heading">
        <h2>
          <Sparkles size={17} /> Dành cho bạn
        </h2>
        <span>Gần đây nhất</span>
      </div>
      <PostList posts={posts} query={feed} empty="Bảng tin còn trống">
        <Link to="/search" className="btn secondary">
          Tìm người để theo dõi
        </Link>
      </PostList>
    </>
  );
}

type ListQuery = {
  isPending: boolean;
  error: unknown;
  refetch: () => unknown;
  hasNextPage?: boolean;
  isFetchingNextPage: boolean;
  fetchNextPage: () => unknown;
};
export function PostList({
  posts,
  query,
  empty = "Chưa có bài viết",
  children,
}: {
  posts: Post[];
  query: ListQuery;
  empty?: string;
  children?: React.ReactNode;
}) {
  return (
    <div className="stack">
      {query.isPending ? (
        <Loading />
      ) : (
        <ErrorState error={query.error} retry={() => void query.refetch()} />
      )}
      {!query.isPending && !query.error && !posts.length && (
        <div className="panel">
          <Empty title={empty} icon={<MessageSquarePlus size={26} />}>
            {children}
          </Empty>
        </div>
      )}
      {posts.map((post) => (
        <PostCard key={post.id} post={post} />
      ))}
      <LoadMore query={query} />
    </div>
  );
}

export function PostCard({
  post,
  detail = false,
}: {
  post: Post;
  detail?: boolean;
}) {
  const { session } = useAuth();
  const mine = session!.user.id === post.author.id;
  const navigate = useNavigate();
  const [panel, setPanel] = useState<
    "edit" | "delete" | "report" | "likes" | null
  >(null);
  const path = "/posts/" + post.id;
  const like = useAction((value: boolean) =>
    api.write(path + "/like", value ? "PUT" : "DELETE"),
  );
  const bookmark = useAction((value: boolean) =>
    api.write(path + "/bookmark", value ? "PUT" : "DELETE"),
  );
  const edit = useAction(
    (content: string) => api.write<Post>(path, "PATCH", { content }),
    () => setPanel(null),
  );
  const remove = useAction(
    () => api.write(path, "DELETE"),
    () => {
      setPanel(null);
      if (detail) navigate("/");
    },
  );
  const pin = useAction(() =>
    api.write("/users/me/pinned-post", "PUT", {
      postId: post.isPinned ? null : post.id,
    }),
  );
  const liked = like.isPending ? like.variables! : post.isLikedByMe;
  const saved = bookmark.isPending
    ? bookmark.variables!
    : post.isBookmarkedByMe;
  const likes =
    post.likeCount + (liked === post.isLikedByMe ? 0 : liked ? 1 : -1);
  return (
    <article className="panel post-card">
      {post.isPinned && (
        <div className="pinned">
          <Pin size={14} /> Bài viết đã ghim
        </div>
      )}
      <header className="post-header">
        <UserLink user={post.author} />
        <span className="post-time">
          <Link to={path}>{timeAgo(post.createdAt)}</Link>
          {post.updatedAt && " · Đã sửa"}
        </span>
        <details className="post-menu">
          <summary aria-label="Tùy chọn bài viết">
            <MoreHorizontal size={22} />
          </summary>
          <div
            className="menu-popover"
            onClick={(event) =>
              event.currentTarget.closest("details")?.removeAttribute("open")
            }
          >
            {mine ? (
              <>
                <button onClick={() => setPanel("edit")}>Chỉnh sửa</button>
                <button disabled={pin.isPending} onClick={() => pin.mutate()}>
                  {post.isPinned ? "Bỏ ghim" : "Ghim vào hồ sơ"}
                </button>
                <button
                  className="danger-text"
                  onClick={() => setPanel("delete")}
                >
                  Xóa bài viết
                </button>
              </>
            ) : (
              <button
                className="danger-text"
                onClick={() => setPanel("report")}
              >
                Báo cáo bài viết
              </button>
            )}
          </div>
        </details>
      </header>
      {panel === "edit" ? (
        <TextForm
          initial={post.content}
          label="Chỉnh sửa bài viết"
          max={3000}
          action="Lưu thay đổi"
          pending={edit.isPending}
          error={edit.error}
          submit={edit.mutateAsync}
          cancel={() => setPanel(null)}
        />
      ) : (
        <p className="post-content">{post.content}</p>
      )}
      <div className="post-stats">
        <button
          className="text-button muted"
          onClick={() => setPanel(panel === "likes" ? null : "likes")}
        >
          {likes} lượt thích
        </button>
        <Link className="muted" to={path}>
          {post.commentCount} bình luận
        </Link>
      </div>
      <div className="post-actions">
        <button
          className={liked ? "selected like" : ""}
          aria-label={liked ? "Bỏ thích" : "Thích"}
          aria-pressed={liked}
          disabled={like.isPending}
          onClick={() => like.mutate(!liked)}
        >
          <Heart size={21} fill={liked ? "currentColor" : "none"} />
          <span>{liked ? "Đã thích" : "Thích"}</span>
        </button>
        <Link to={path}>
          <MessageCircle size={21} />
          <span>Bình luận</span>
        </Link>
        <button
          className={saved ? "selected" : ""}
          aria-label={saved ? "Bỏ lưu" : "Lưu bài"}
          aria-pressed={saved}
          disabled={bookmark.isPending}
          onClick={() => bookmark.mutate(!saved)}
        >
          <BookmarkIcon size={21} fill={saved ? "currentColor" : "none"} />
          <span>{saved ? "Đã lưu" : "Lưu"}</span>
        </button>
      </div>
      <ErrorState
        error={like.error || bookmark.error || pin.error || remove.error}
      />
      {panel === "delete" && (
        <Confirm
          text="Xóa bài viết này?"
          label="Xóa bài"
          busy={remove.isPending}
          action={() => remove.mutate()}
          cancel={() => setPanel(null)}
        />
      )}
      {panel === "report" && (
        <ReportForm
          targetType="Post"
          targetId={post.id}
          close={() => setPanel(null)}
        />
      )}
      {panel === "likes" && <Likers id={post.id} />}
    </article>
  );
}

function Likers({ id }: { id: string }) {
  const query = usePages<UserSummary>(
    ["likers", id],
    "/posts/" + id + "/likes",
  );
  return (
    <div className="inline-panel">
      <strong className="row">
        <Users size={16} /> Người đã thích
      </strong>
      {query.isPending && <Loading />}
      <ErrorState error={query.error} retry={() => void query.refetch()} />
      {query.data?.pages
        .flatMap((page) => page.items)
        .map((user) => (
          <UserLink user={user} key={user.id} />
        ))}
      {query.data?.pages[0].items.length === 0 && (
        <p className="muted">Chưa có lượt thích.</p>
      )}
      <LoadMore query={query} />
    </div>
  );
}

export function Bookmarks() {
  const query = useCursor<Bookmark>(["bookmarks"], "/users/me/bookmarks");
  return (
    <>
      <PageTitle
        title="Bài viết đã lưu"
        subtitle="Tất cả những điều bạn muốn xem lại."
      />
      {
        <PostList
          posts={
            query.data?.pages.flatMap((page) =>
              page.items.map((item) => item.post),
            ) ?? []
          }
          query={query}
          empty="Bạn chưa lưu bài viết nào"
        />
      }
    </>
  );
}

export function PostDetail() {
  const id = useParams().id!;
  const post = useQuery({
    queryKey: ["post", id],
    queryFn: ({ signal }) => api.get<Post>("/posts/" + id, signal),
  });
  return (
    <>
      <PageTitle title="Bài viết" back="/" />
      {post.isPending ? (
        <Loading />
      ) : post.error ? (
        <ErrorState error={post.error} retry={() => void post.refetch()} />
      ) : (
        <>
          <PostCard post={post.data!} detail />
          <Discussion key={id} postId={id} />
        </>
      )}
    </>
  );
}

function Discussion({ postId }: { postId: string }) {
  const path = "/posts/" + postId + "/comments";
  const query = useCursor<Comment>(["comments", postId], path);
  const create = useAction((content: string) =>
    api.write<Comment>(path, "POST", { content }),
  );
  return (
    <section className="panel discussion">
      <h2>Cuộc trò chuyện</h2>
      <TextForm
        label="Bình luận"
        placeholder="Viết bình luận của bạn…"
        max={1000}
        pending={create.isPending}
        error={create.error}
        submit={create.mutateAsync}
        compact
      />
      {query.isPending && <Loading />}
      <ErrorState error={query.error} retry={() => void query.refetch()} />
      {query.data?.pages
        .flatMap((page) => page.items)
        .map((comment) => (
          <CommentRow key={comment.id} comment={comment} />
        ))}
      {query.data?.pages[0].items.length === 0 && (
        <Empty
          title="Hãy là người đầu tiên bình luận."
          icon={<MessageCircle size={24} />}
        />
      )}
      <LoadMore query={query} />
    </section>
  );
}
function CommentRow({
  comment,
  reply = false,
}: {
  comment: Comment;
  reply?: boolean;
}) {
  const { session } = useAuth();
  const mine = session!.user.id === comment.author.id;
  const [mode, setMode] = useState<"edit" | "delete" | "report" | null>(null);
  const [expanded, setExpanded] = useState(false);
  const edit = useAction(
    (content: string) =>
      api.write("/comments/" + comment.id, "PATCH", { content }),
    () => setMode(null),
  );
  const remove = useAction(
    () => api.write("/comments/" + comment.id, "DELETE"),
    () => setMode(null),
  );
  return (
    <div className="comment-row">
      <UserLink user={comment.author} size={34} />
      <small className="muted">
        {timeAgo(comment.createdAt)}
        {comment.updatedAt && " · Đã sửa"}
      </small>
      {mode === "edit" ? (
        <TextForm
          label="Sửa bình luận"
          initial={comment.content ?? ""}
          max={1000}
          pending={edit.isPending}
          error={edit.error}
          submit={edit.mutateAsync}
          action="Lưu"
          cancel={() => setMode(null)}
          compact
        />
      ) : (
        <p className={comment.isDeleted ? "muted" : ""}>
          {comment.content ?? "Bình luận đã bị xóa."}
        </p>
      )}
      <div className="comment-actions">
        {!reply && (
          <button onClick={() => setExpanded(!expanded)}>
            {expanded
              ? "Ẩn phản hồi"
              : "Trả lời" +
                (comment.replyCount ? " (" + comment.replyCount + ")" : "")}
          </button>
        )}
        {!comment.isDeleted &&
          (mine ? (
            <>
              <button onClick={() => setMode("edit")}>Sửa</button>
              <button onClick={() => setMode("delete")}>Xóa</button>
            </>
          ) : (
            <button onClick={() => setMode("report")}>Báo cáo</button>
          ))}
      </div>
      <ErrorState error={remove.error} />
      {mode === "delete" && (
        <Confirm
          text="Xóa bình luận này?"
          label="Xóa"
          action={() => remove.mutate()}
          busy={remove.isPending}
          cancel={() => setMode(null)}
        />
      )}
      {mode === "report" && (
        <ReportForm
          targetType="Comment"
          targetId={comment.id}
          close={() => setMode(null)}
        />
      )}
      {expanded && <Replies root={comment} />}
    </div>
  );
}
function Replies({ root }: { root: Comment }) {
  const path = "/posts/" + root.postId + "/comments";
  const query = useCursor<Comment>(["replies", root.id], path, {
    parentCommentId: root.id,
  });
  const send = useAction((content: string) =>
    api.write<Comment>(path, "POST", { content, parentCommentId: root.id }),
  );
  return (
    <div className="replies">
      {query.isPending && <Loading />}
      <ErrorState error={query.error} retry={() => void query.refetch()} />
      {query.data?.pages
        .flatMap((page) => page.items)
        .map((item) => (
          <CommentRow key={item.id} comment={item} reply />
        ))}
      <LoadMore query={query} />
      {!root.isDeleted && (
        <TextForm
          label="Nội dung trả lời"
          placeholder="Viết phản hồi…"
          max={1000}
          pending={send.isPending}
          error={send.error}
          submit={send.mutateAsync}
          compact
        />
      )}
    </div>
  );
}

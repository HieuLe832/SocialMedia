import { useCallback, useEffect, useRef, useState } from "react";
import { Link, useNavigate, useParams } from "react-router-dom";
import { useInfiniteQuery, useQueryClient } from "@tanstack/react-query";
import { ArrowLeft, Plus, Search } from "lucide-react";
import { MachIcon } from "../components/MachIcon";
import { api, url } from "../api/client";
import { presenceLabel, usePresence } from "../api/presence";
import { useAction, useCursor, usePages } from "../api/queries";
import type {
  Conversation,
  Message,
  MessagePage,
  Profile,
  UserSummary,
} from "../api/types";
import { useAuth } from "../app/auth";
import {
  Avatar,
  Empty,
  ErrorState,
  LoadMore,
  Loading,
  PageTitle,
  TextForm,
  timeAgo,
  UserLink,
} from "../components/ui";
import "./presence.css";

export function Messages() {
  const id = useParams().id;
  const query = useCursor<Conversation>(
    ["conversations"],
    "/conversations",
    {},
    true,
    8000,
  );
  const conversations = query.data?.pages.flatMap((page) => page.items) ?? [];
  const current = conversations.find((item) => item.id === id);
  const [newMessage, setNewMessage] = useState(false);
  return (
    <>
      <PageTitle
        title="Tin nhắn"
        subtitle="Những cuộc trò chuyện riêng của bạn."
        action={
          <button
            className="btn primary"
            onClick={() => setNewMessage(!newMessage)}
          >
            <Plus size={18} /> Tin nhắn mới
          </button>
        }
      />
      {newMessage && <NewConversation close={() => setNewMessage(false)} />}
      <div className={"panel messages-layout" + (id ? " selected-chat" : "")}>
        <section className="conversation-list">
          <h2>Cuộc trò chuyện</h2>
          {query.isPending && <Loading />}
          <ErrorState error={query.error} retry={() => void query.refetch()} />
          {conversations.map((item) => (
            <ConversationRow
              key={item.id}
              item={item}
              active={item.id === id}
            />
          ))}
          {!query.isPending && !query.error && !conversations.length && (
            <Empty title="Chưa có cuộc trò chuyện" />
          )}
          <LoadMore query={query} />
        </section>
        <section className="chat-pane">
          {id ? (
            <Chat key={id} id={id} conversation={current} />
          ) : (
            <Empty
              title="Chọn một cuộc trò chuyện"
              icon={<MachIcon name="chat" size={42} />}
            >
              Hoặc bắt đầu tin nhắn mới.
            </Empty>
          )}
        </section>
      </div>
    </>
  );
}
function PresenceAvatar({
  user,
  size,
  online,
}: {
  user: UserSummary;
  size: number;
  online?: boolean;
}) {
  return (
    <span className="presence-avatar">
      <Avatar user={user} size={size} />
      {online && (
        <span
          className="presence-dot"
          role="img"
          aria-label="Đang hoạt động"
        />
      )}
    </span>
  );
}
function ConversationRow({
  item,
  active,
}: {
  item: Conversation;
  active: boolean;
}) {
  const status = usePresence(item.otherUser.id);
  const label = status?.online ? "" : presenceLabel(status);
  return (
    <Link
      to={"/messages/" + item.id}
      className={"conversation-row" + (active ? " active" : "")}
    >
      <PresenceAvatar
        user={item.otherUser}
        size={36}
        online={status?.online}
      />
      <div>
        <strong>{item.otherUser.displayName}</strong>
        <small>{item.lastMessage?.content || "Bắt đầu trò chuyện"}</small>
        {label && <small>{label}</small>}
      </div>
      <div className="chat-meta">
        <small>{timeAgo(item.lastActivityAt)}</small>
        {!!item.unreadCount && <span>{item.unreadCount}</span>}
      </div>
    </Link>
  );
}
function ChatPartner({ user }: { user: UserSummary }) {
  const status = usePresence(user.id);
  return (
    <Link to={"/u/" + user.id} className="user-link">
      <PresenceAvatar user={user} size={34} online={status?.online} />
      <span className="user-text">
        <strong>{user.displayName}</strong>
        <small>{presenceLabel(status) || "@" + user.username}</small>
      </span>
    </Link>
  );
}
function NewConversation({ close }: { close: () => void }) {
  const { session } = useAuth();
  const [input, setInput] = useState("");
  const [search, setSearch] = useState("");
  const navigate = useNavigate();
  const query = usePages<Profile>(
    ["message-search", search],
    "/users",
    { query: search },
    !!search,
  );
  const open = useAction(
    (userId: string) =>
      api.write<Conversation>("/conversations", "POST", { userId }),
    (conversation) => {
      close();
      navigate("/messages/" + conversation.id);
    },
  );
  return (
    <section className="panel settings-section">
      <h2>Tin nhắn mới</h2>
      <form
        className="search-field"
        onSubmit={(event) => {
          event.preventDefault();
          setSearch(input.trim());
        }}
      >
        <Search size={19} />
        <input
          aria-label="Tìm người nhận"
          maxLength={80}
          placeholder="Tên người dùng…"
          value={input}
          onChange={(event) => setInput(event.target.value)}
        />
        <button className="btn primary small">Tìm</button>
      </form>
      {search && query.isPending && <Loading />}
      <ErrorState error={query.error || open.error} />
      {query.data?.pages
        .flatMap((page) => page.items)
        .filter((user) => user.id !== session!.user.id)
        .map((user) => (
          <div className="list-row" key={user.id}>
            <UserLink user={user} />
            <button
              className="btn secondary small"
              disabled={open.isPending}
              onClick={() => open.mutate(user.id)}
            >
              Nhắn tin
            </button>
          </div>
        ))}
      <LoadMore query={query} />
    </section>
  );
}
function Chat({
  id,
  conversation,
}: {
  id: string;
  conversation?: Conversation;
}) {
  const { session } = useAuth();
  const queryClient = useQueryClient();
  const [readError, setReadError] = useState<unknown>(null);
  const lastRead = useRef<string>();
  const scroll = useRef<HTMLDivElement>(null);
  const path = "/conversations/" + id;
  const query = useInfiniteQuery({
    queryKey: ["messages", id],
    initialPageParam: null as number | null,
    queryFn: ({ pageParam, signal }) =>
      api.get<MessagePage>(
        url(path + "/messages", { before: pageParam }),
        signal,
      ),
    getNextPageParam: (page) => page.nextBefore ?? undefined,
    refetchInterval: 4000,
  });
  const send = useAction(
    (content: string) =>
      api.write<Message>(path + "/messages", "POST", { content }),
    undefined,
    [["messages", id], ["conversations"]],
  );
  const messages =
    query.data?.pages
      .flatMap((page) => page.items)
      .slice()
      .reverse() ?? [];
  const latest = messages.at(-1);
  const latestId = latest?.id;
  useEffect(() => {
    if (latestId && scroll.current)
      scroll.current.scrollTop = scroll.current.scrollHeight;
  }, [latestId]);
  const markRead = useCallback(() => {
    if (!latestId || lastRead.current === latestId) return;
    lastRead.current = latestId;
    setReadError(null);
    api
      .write(path + "/read", "PATCH", { messageId: latestId })
      .then(() => {
        void queryClient.invalidateQueries({ queryKey: ["conversations"] });
      })
      .catch((error) => {
        if (lastRead.current === latestId) {
          lastRead.current = undefined;
          setReadError(error);
        }
      });
  }, [latestId, path, queryClient]);
  useEffect(markRead, [markRead]);
  return (
    <>
      <header className="chat-header">
        <Link
          to="/messages"
          className="icon-btn mobile-back"
          aria-label="Danh sách tin nhắn"
        >
          <ArrowLeft size={20} />
        </Link>
        {conversation ? (
          <ChatPartner user={conversation.otherUser} />
        ) : (
          <strong>Cuộc trò chuyện</strong>
        )}
      </header>
      <div className="chat-scroll" ref={scroll}>
        <LoadMore query={query} />
        {query.isPending && <Loading />}
        <ErrorState error={query.error} retry={() => void query.refetch()} />
        <ErrorState error={readError} retry={markRead} />
        {!query.isPending && !query.error && !messages.length && (
          <Empty title="Hãy gửi lời chào đầu tiên." />
        )}
        {messages.map((message) => (
          <div
            key={message.id}
            className={
              "chat-message" +
              (message.senderId === session!.user.id ? " mine" : "")
            }
          >
            <span>{message.content}</span>
            <small>{timeAgo(message.createdAt)}</small>
          </div>
        ))}
      </div>
      {!query.error && (
        <div className="chat-composer">
          <TextForm
            label="Nội dung tin nhắn"
            placeholder="Nhập tin nhắn…"
            max={2000}
            pending={send.isPending}
            error={send.error}
            submit={send.mutateAsync}
            compact
          />
        </div>
      )}
    </>
  );
}

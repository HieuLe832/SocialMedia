import { useQueryClient } from "@tanstack/react-query";
import { notificationRefresh } from "./notifications";
import {
  HubConnectionBuilder,
  HubConnectionState,
  LogLevel,
} from "@microsoft/signalr";
import {
  createContext,
  useContext,
  useEffect,
  useState,
  type ReactNode,
} from "react";
import { useAuth } from "../app/auth";
import { api } from "./client";

export interface PresenceStatus {
  userId: string;
  online: boolean;
  lastSeenAt: string | null;
}

type PresenceMap = ReadonlyMap<string, PresenceStatus>;

const PresenceContext = createContext<PresenceMap>(new Map());

export function PresenceProvider({ children }: { children: ReactNode }) {
  const client = useQueryClient();
  const userId = useAuth().session?.user.id;
  const [statuses, setStatuses] = useState<PresenceMap>(() => new Map());

  useEffect(() => {
    setStatuses(new Map());
    if (!userId) return;
    const refresh = notificationRefresh(client);
    let disposed = false;
    let retryTimer: number | undefined;
    let staleTimer: number | undefined;
    const connection = new HubConnectionBuilder()
      .withUrl(new URL("/api/presence", window.location.href).href, {
        accessTokenFactory: async () => {
          if (!api.session) return "";
          if (
            Date.parse(api.session.accessTokenExpiresAt) <=
            Date.now() + 30_000
          )
            return (await api.refresh())?.accessToken ?? "";
          return api.session.accessToken;
        },
      })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.None)
      .build();

    function expireSoon() {
      if (disposed || staleTimer !== undefined) return;
      staleTimer = window.setTimeout(() => setStatuses(new Map()), 10_000);
    }
    async function sync() {
      if (connection.state !== HubConnectionState.Connected) return;
      try {
        const snapshot = await connection.invoke<PresenceStatus[]>("Snapshot");
        if (disposed) return;
        window.clearTimeout(staleTimer);
        staleTimer = undefined;
        setStatuses(new Map(snapshot.map((item) => [item.userId, item])));
      } catch {
        // The next poll or reconnect retries.
      }
    }
    function scheduleRetry() {
      if (disposed) return;
      expireSoon();
      window.clearTimeout(retryTimer);
      retryTimer = window.setTimeout(start, 3000);
    }
    async function start() {
      try {
        await connection.start();
        await sync();
      } catch {
        scheduleRetry();
      }
    }

    connection.on("NotificationsChanged", () => {
      if (!disposed) refresh.schedule();
    });
    connection.on("PresenceChanged", (status: PresenceStatus) => {
      if (!disposed)
        setStatuses((previous) => new Map(previous).set(status.userId, status));
    });
    connection.onreconnecting(expireSoon);
    connection.onreconnected(() => {
      if (disposed) return;
      refresh.schedule();
      void sync();
    });
    connection.onclose(scheduleRetry);
    const poll = window.setInterval(() => void sync(), 60_000);
    void start();
    return () => {
      disposed = true;
      refresh.dispose();
      window.clearInterval(poll);
      window.clearTimeout(retryTimer);
      window.clearTimeout(staleTimer);
      void connection.stop().catch(() => undefined);
    };
  }, [client, userId]);

  return (
    <PresenceContext.Provider value={statuses}>
      {children}
    </PresenceContext.Provider>
  );
}

export function usePresence(userId?: string) {
  return useContext(PresenceContext).get(userId ?? "");
}

export function presenceLabel(status?: PresenceStatus) {
  if (!status) return "";
  if (status.online) return "Đang hoạt động";
  if (!status.lastSeenAt) return "";
  const elapsed = Date.now() - Date.parse(status.lastSeenAt);
  const minutes = Math.max(1, Math.floor(elapsed / 60_000));
  if (minutes < 60) return `Hoạt động ${minutes} phút trước`;
  const hours = Math.floor(minutes / 60);
  if (hours < 24) return `Hoạt động ${hours} giờ trước`;
  return `Hoạt động ${Math.floor(hours / 24)} ngày trước`;
}
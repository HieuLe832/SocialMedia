import { HubConnectionBuilder, LogLevel } from "@microsoft/signalr";
import { useEffect, useState } from "react";
import { api } from "./client";

export type LiveLayer =
  "api" | "application" | "domain" | "infrastructure" | "postgres";
export type LiveStatus =
  "connecting" | "connected" | "reconnecting" | "unavailable" | "restricted";

export interface LiveActivityEvent {
  requestId: string;
  sequence: number;
  method: string;
  route: string;
  layer: LiveLayer;
  from: LiveLayer | null;
  operation: string;
  phase: "entered" | "completed";
  timestamp: number;
  status?: number | null;
  durationMs?: number | null;
  receivedAt: number;
}

const layers = new Set<LiveLayer>([
  "api",
  "application",
  "domain",
  "infrastructure",
  "postgres",
]);

function isActivity(
  event: LiveActivityEvent | null,
): event is LiveActivityEvent {
  return (
    !!event &&
    typeof event.requestId === "string" &&
    Number.isInteger(event.sequence) &&
    typeof event.method === "string" &&
    typeof event.route === "string" &&
    typeof event.operation === "string" &&
    layers.has(event.layer) &&
    (event.from == null || layers.has(event.from)) &&
    Number.isFinite(event.timestamp) &&
    (event.phase === "entered" || event.phase === "completed")
  );
}

export function useLiveActivity(enabled: boolean, token?: string) {
  const [events, setEvents] = useState<LiveActivityEvent[]>([]);
  const [status, setStatus] = useState<LiveStatus>("connecting");
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    setEvents([]);
    if (!enabled) return;
    let disposed = false;
    let timer: number | undefined;
    const connection = new HubConnectionBuilder()
      .withUrl(new URL("/api/system/activity", window.location.href).href, {
        accessTokenFactory: async () => {
          if (!token || !api.session) return "";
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

    function updateStatus(value: LiveStatus) {
      if (!disposed) setStatus(value);
    }
    function scheduleRetry(error?: unknown) {
      if (disposed) return;
      if (error instanceof Error && /\b(401|403)\b/.test(error.message)) {
        updateStatus("restricted");
        return;
      }
      updateStatus("unavailable");
      window.clearTimeout(timer);
      timer = window.setTimeout(start, 5000);
    }
    async function start() {
      updateStatus("connecting");
      try {
        await connection.start();
        updateStatus("connected");
      } catch (error) {
        scheduleRetry(error);
      }
    }
    connection.on("Activity", (event: LiveActivityEvent) => {
      if (disposed || !isActivity(event)) return;
      const received = { ...event, receivedAt: Date.now() };
      setEvents((previous) => [received, ...previous].slice(0, 400));
    });
    connection.onreconnecting(() => updateStatus("reconnecting"));
    connection.onreconnected(() => updateStatus("connected"));
    connection.onclose(scheduleRetry);
    void start();
    return () => {
      disposed = true;
      window.clearTimeout(timer);
      void connection.stop().catch(() => undefined);
    };
  }, [enabled, token, attempt]);

  return { events, status, retry: () => setAttempt((value) => value + 1) };
}

export function groupRequests(events: LiveActivityEvent[]) {
  const groups = new Map<string, LiveActivityEvent[]>();
  for (const event of events) {
    const group = groups.get(event.requestId);
    if (group) group.push(event);
    else if (groups.size < 50) groups.set(event.requestId, [event]);
  }
  return Array.from(groups.values(), (group) =>
    group.sort((a, b) => a.sequence - b.sequence),
  );
}

export interface RequestActivity {
  method: string;
  route: string;
  status: number;
  durationMs: number;
  timestamp: number;
}

const routes = [
  "/system/concurrency",
  "/auth/register",
  "/auth/login",
  "/auth/refresh",
  "/auth/logout",
  "/auth/sessions",
  "/auth/sessions/{id}",
  "/auth/password",
  "/users",
  "/users/me",
  "/users/me/avatar",
  "/users/me/avatar/skin",
  "/users/me/bookmarks",
  "/users/me/pinned-post",
  "/users/me/blocks",
  "/users/suggestions",
  "/users/{id}",
  "/users/{id}/posts",
  "/users/{id}/follow",
  "/users/{id}/followers",
  "/users/{id}/following",
  "/users/{id}/block",
  "/feed",
  "/posts",
  "/posts/search",
  "/posts/{id}",
  "/posts/{id}/image",
  "/posts/{id}/like",
  "/posts/{id}/likes",
  "/posts/{id}/comments",
  "/posts/{id}/bookmark",
  "/comments/{id}",
  "/notifications",
  "/notifications/read-all",
  "/notifications/{id}",
  "/notifications/{id}/read",
  "/reports",
  "/moderation/reports",
  "/moderation/reports/{id}",
  "/conversations",
  "/conversations/{id}/messages",
  "/conversations/{id}/read",
];
const routeNames = new Set(routes);
const dynamicRoutes = routes
  .filter((route) => route.includes("{id}"))
  .map((route) => ({
    route,
    pattern: new RegExp("^" + route.replace("{id}", "[^/]+") + "$"),
  }));
const allowedRoutes = new Set(
  [...routes, "/*"].map((route) => "/api/v1" + route),
);

export function activityRoute(path: string) {
  const pathname = path.split("?")[0];
  const template = routeNames.has(pathname)
    ? pathname
    : dynamicRoutes.find(({ pattern }) => pattern.test(pathname))?.route;
  return "/api/v1" + (template ?? "/*");
}

export function activityMethod(method?: string) {
  const value = method?.toUpperCase() ?? "GET";
  return ["GET", "POST", "PUT", "PATCH", "DELETE", "HEAD", "OPTIONS"].includes(
    value,
  )
    ? value
    : "OTHER";
}

interface RecordedActivity extends RequestActivity {
  id: number;
}

let nextId = 0;
let activity: RecordedActivity[] = [];
const listeners = new Set<() => void>();
function openChannel() {
  try {
    return typeof window !== "undefined" &&
      typeof window.BroadcastChannel === "function"
      ? new window.BroadcastChannel("mach-request-activity-v1")
      : null;
  } catch {
    return null;
  }
}

const channel = openChannel();

function receive(event: RequestActivity) {
  activity = [{ ...event, id: ++nextId }, ...activity].slice(0, 50);
  listeners.forEach((listener) => listener());
}

if (channel) {
  channel.onmessage = ({ data }: MessageEvent<RequestActivity>) => {
    if (
      !data ||
      typeof data.method !== "string" ||
      !allowedRoutes.has(data.route) ||
      activityMethod(data.method) !== data.method ||
      !Number.isFinite(data.durationMs) ||
      !Number.isFinite(data.timestamp) ||
      !Number.isInteger(data.status)
    )
      return;
    receive({
      method: data.method,
      route: data.route,
      status: data.status,
      durationMs: data.durationMs,
      timestamp: data.timestamp,
    });
  };
}

export function publishRequestActivity(event: RequestActivity) {
  receive(event);
  channel?.postMessage(event);
}

export const requestActivity = {
  snapshot: () => activity,
  subscribe(listener: () => void) {
    listeners.add(listener);
    return () => {
      listeners.delete(listener);
    };
  },
};

if (import.meta.hot) import.meta.hot.dispose(() => channel?.close());

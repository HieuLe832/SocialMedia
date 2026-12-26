import type { QueryClient } from "@tanstack/react-query";

const root = ["notifications"] as const;

export const notificationQueries = {
  count: [...root, "count"],
  inbox: (unreadOnly: boolean) => [...root, "inbox", unreadOnly],
  pollInterval: 30_000,
};

// Collapse a burst of hints into one refresh, even during sustained activity.
export function notificationRefresh(client: QueryClient) {
  let timer: number | undefined;
  return {
    schedule() {
      if (timer !== undefined) return;
      timer = window.setTimeout(() => {
        timer = undefined;
        void client.invalidateQueries({ queryKey: root });
      }, 250);
    },
    dispose() {
      window.clearTimeout(timer);
    },
  };
}

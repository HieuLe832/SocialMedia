import {
  useInfiniteQuery,
  useMutation,
  useQueryClient,
  type QueryKey,
} from "@tanstack/react-query";
import { api, url } from "./client";
import type { CursorPage, NumberPage } from "./types";

export function useCursor<T, P extends CursorPage<T> = CursorPage<T>>(
  key: QueryKey,
  path: string,
  params: Record<string, string | boolean> = {},
  enabled = true,
  interval?: number,
) {
  return useInfiniteQuery({
    queryKey: key,
    enabled,
    initialPageParam: null as string | null,
    queryFn: ({ pageParam, signal }) =>
      api.get<P>(url(path, { ...params, cursor: pageParam }), signal),
    getNextPageParam: (page) => page.nextCursor ?? undefined,
    refetchInterval: interval,
  });
}

export function usePages<T>(
  key: QueryKey,
  path: string,
  params: Record<string, string> = {},
  enabled = true,
) {
  return useInfiniteQuery({
    queryKey: key,
    enabled,
    initialPageParam: 1,
    queryFn: ({ pageParam, signal }) =>
      api.get<NumberPage<T>>(url(path, { ...params, page: pageParam }), signal),
    getNextPageParam: (page) => (page.hasMore ? page.page + 1 : undefined),
  });
}

export function useAction<T, V = void>(
  action: (value: V) => Promise<T>,
  onSuccess?: (value: T) => void,
  keys?: QueryKey[],
) {
  const query = useQueryClient();
  return useMutation({
    mutationFn: action,
    onSuccess: (value) => {
      onSuccess?.(value);
      return keys
        ? Promise.all(
            keys.map((queryKey) => query.invalidateQueries({ queryKey })),
          )
        : query.invalidateQueries();
    },
  });
}

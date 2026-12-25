import type { Account, AuthResponse } from "./types";
import {
  activityMethod,
  activityRoute,
  publishRequestActivity,
  type RequestActivity,
} from "./activity";

type Fetcher = (url: string, init?: RequestInit) => Promise<Response>;

export class ApiError extends Error {
  constructor(
    public readonly status: number,
    message: string,
    public readonly retryAfterSeconds?: number,
  ) {
    super(message);
  }
}

export class ApiClient {
  session: AuthResponse | null = null;
  private refreshing: Promise<AuthResponse | null> | null = null;
  private listeners = new Set<() => void>();
  private generation = 0;
  private readCooldowns = new Map<string, number>();

  constructor(
    private readonly fetcher: Fetcher = (url, init) => fetch(url, init),
    private readonly observe?: (event: RequestActivity) => void,
  ) {}

  subscribe = (listener: () => void) => {
    this.listeners.add(listener);
    return () => {
      this.listeners.delete(listener);
    };
  };

  snapshot = () => this.session;

  setSession(session: AuthResponse) {
    this.session = session;
    this.listeners.forEach((listener) => listener());
  }

  clear() {
    this.generation++;
    this.readCooldowns.clear();
    this.session = null;
    this.listeners.forEach((listener) => listener());
  }

  updateAccount(user: Account) {
    if (this.session?.user.id === user.id) {
      this.setSession({ ...this.session, user });
    }
  }

  private async send<T>(
    path: string,
    init: RequestInit = {},
    token?: string,
    readResponse: (response: Response) => Promise<T> = (response) =>
      response.json() as Promise<T>,
  ): Promise<T> {
    const read = !init.method || init.method === "GET";
    const key = path.split("?")[0];
    const remaining = Math.ceil(
      ((this.readCooldowns.get(key) ?? 0) - Date.now()) / 1000,
    );
    if (read && remaining > 0)
      throw new ApiError(
        429,
        `Vui lòng thử lại sau ${remaining} giây.`,
        remaining,
      );
    if (read) this.readCooldowns.delete(key);
    const headers = new Headers(init.headers);
    if (token) headers.set("Authorization", "Bearer " + token);
    if (init.body && typeof init.body === "string")
      headers.set("Content-Type", "application/json");
    let response: Response;
    const started = performance.now();
    const record = (status: number) => {
      try {
        this.observe?.({
          method: activityMethod(init.method),
          route: activityRoute(path),
          status,
          durationMs: Math.round(performance.now() - started),
          timestamp: Date.now(),
        });
      } catch {
        // Observability must not interfere with a product request.
      }
    };
    try {
      response = await this.fetcher("/api/v1" + path, {
        ...init,
        headers,
        credentials: "include",
      });
    } catch (error) {
      if (error instanceof Error && error.name === "AbortError") throw error;
      record(0);
      throw new ApiError(0, "Không thể kết nối máy chủ. Vui lòng thử lại.");
    }
    record(response.status);
    if (!response.ok) {
      const problem = await response.json().catch(() => ({}));
      const errors = Object.values(problem.errors ?? {})
        .flat()
        .filter((value) => typeof value === "string");
      const rawRetry = response.headers.get("Retry-After");
      const seconds =
        rawRetry !== null && /^\d+$/.test(rawRetry)
          ? Number(rawRetry)
          : undefined;
      if (response.status === 429 && seconds !== undefined && seconds > 0) {
        if (read) this.readCooldowns.set(key, Date.now() + seconds * 1000);
        throw new ApiError(
          429,
          `Vui lòng thử lại sau ${seconds} giây.`,
          seconds,
        );
      }
      throw new ApiError(
        response.status,
        errors.join(" ") ||
          problem.detail ||
          problem.title ||
          (response.status === 401
            ? "Phiên đăng nhập đã hết hạn."
            : "Yêu cầu thất bại (" + response.status + ")."),
      );
    }
    if (response.status === 204) return undefined as T;
    return readResponse(response);
  }

  async login(input: { login: string; password: string }) {
    const result = await this.send<AuthResponse>("/auth/login", {
      method: "POST",
      body: JSON.stringify(input),
    });
    this.generation++;
    this.readCooldowns.clear();
    this.setSession(result);
    return result;
  }

  register(input: {
    username: string;
    displayName: string;
    email: string;
    password: string;
  }) {
    return this.send<Account>("/auth/register", {
      method: "POST",
      body: JSON.stringify(input),
    });
  }

  refresh(): Promise<AuthResponse | null> {
    if (this.refreshing) return this.refreshing;
    const generation = this.generation;
    this.refreshing = this.send<AuthResponse>("/auth/refresh", {
      method: "POST",
      headers: { "X-CSRF-Protection": "1" },
    })
      .then((result) => {
        if (generation !== this.generation) return null;
        this.setSession(result);
        return result;
      })
      .catch((error) => {
        if (error instanceof ApiError && error.status === 401) {
          if (generation === this.generation) this.clear();
          return null;
        }
        throw error;
      })
      .finally(() => {
        this.refreshing = null;
      });
    return this.refreshing;
  }

  async logout() {
    await this.send(
      "/auth/logout",
      { method: "POST", headers: { "X-CSRF-Protection": "1" } },
      this.session?.accessToken,
    );
    this.clear();
  }

  async request<T>(
    path: string,
    init: RequestInit = {},
    readResponse?: (response: Response) => Promise<T>,
  ): Promise<T> {
    const session = this.session;
    try {
      return await this.send<T>(path, init, session?.accessToken, readResponse);
    } catch (error) {
      if (!(error instanceof ApiError) || error.status !== 401 || !session)
        throw error;
      if (this.session?.user.id !== session.user.id) throw error;
      const renewed =
        this.session?.accessToken !== session.accessToken
          ? this.session
          : await this.refresh();
      if (!renewed || renewed.user.id !== session.user.id) throw error;
      return this.send<T>(path, init, renewed.accessToken, readResponse);
    }
  }

  get<T>(path: string, signal?: AbortSignal) {
    return this.request<T>(path, { signal });
  }

  getImage(path: string, signal?: AbortSignal) {
    return this.request<Blob>(path, { signal }, (response) => response.blob());
  }

  write<T = void>(path: string, method: string, body?: unknown) {
    return this.request<T>(path, {
      method,
      body: body === undefined ? undefined : JSON.stringify(body),
    });
  }
}

export const api = new ApiClient(undefined, publishRequestActivity);

export function url(
  path: string,
  params: Record<string, string | number | boolean | null | undefined>,
) {
  const query = new URLSearchParams();
  Object.entries(params).forEach(([key, value]) => {
    if (value !== null && value !== undefined) query.set(key, String(value));
  });
  return query.size ? path + "?" + query : path;
}

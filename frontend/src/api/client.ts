import type { Account, AuthResponse } from "./types";

type Fetcher = (url: string, init?: RequestInit) => Promise<Response>;

export class ApiError extends Error {
  constructor(
    public readonly status: number,
    message: string,
  ) {
    super(message);
  }
}

export class ApiClient {
  session: AuthResponse | null = null;
  private refreshing: Promise<AuthResponse | null> | null = null;
  private listeners = new Set<() => void>();
  private generation = 0;

  constructor(
    private readonly fetcher: Fetcher = (url, init) => fetch(url, init),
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
  ): Promise<T> {
    const headers = new Headers(init.headers);
    if (token) headers.set("Authorization", "Bearer " + token);
    if (init.body && typeof init.body === "string")
      headers.set("Content-Type", "application/json");
    let response: Response;
    try {
      response = await this.fetcher("/api/v1" + path, {
        ...init,
        headers,
        credentials: "include",
      });
    } catch (error) {
      if (error instanceof Error && error.name === "AbortError") throw error;
      throw new ApiError(0, "Không thể kết nối máy chủ. Vui lòng thử lại.");
    }
    if (!response.ok) {
      const problem = await response.json().catch(() => ({}));
      const errors = Object.values(problem.errors ?? {})
        .flat()
        .filter((value) => typeof value === "string");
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
    return response.json() as Promise<T>;
  }

  async login(input: { login: string; password: string }) {
    const result = await this.send<AuthResponse>("/auth/login", {
      method: "POST",
      body: JSON.stringify(input),
    });
    this.generation++;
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

  async request<T>(path: string, init: RequestInit = {}): Promise<T> {
    const session = this.session;
    try {
      return await this.send<T>(path, init, session?.accessToken);
    } catch (error) {
      if (!(error instanceof ApiError) || error.status !== 401 || !session)
        throw error;
      if (this.session?.user.id !== session.user.id) throw error;
      const renewed =
        this.session?.accessToken !== session.accessToken
          ? this.session
          : await this.refresh();
      if (!renewed || renewed.user.id !== session.user.id) throw error;
      return this.send<T>(path, init, renewed.accessToken);
    }
  }

  get<T>(path: string, signal?: AbortSignal) {
    return this.request<T>(path, { signal });
  }

  write<T = void>(path: string, method: string, body?: unknown) {
    return this.request<T>(path, {
      method,
      body: body === undefined ? undefined : JSON.stringify(body),
    });
  }
}

export const api = new ApiClient();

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

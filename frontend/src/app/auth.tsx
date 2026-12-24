import {
  createContext,
  useContext,
  useEffect,
  useState,
  useSyncExternalStore,
  type ReactNode,
} from "react";
import { useQueryClient } from "@tanstack/react-query";
import { api } from "../api/client";
import type { AuthResponse } from "../api/types";

interface AuthState {
  session: AuthResponse | null;
  loading: boolean;
  error: string;
  retry: () => void;
  isModerator: boolean;
}
const AuthContext = createContext<AuthState | null>(null);

function moderator(token?: string) {
  try {
    const payload = JSON.parse(
      atob(token!.split(".")[1].replace(/-/g, "+").replace(/_/g, "/")),
    );
    return (
      payload.role === "Moderator" ||
      (Array.isArray(payload.role) && payload.role.includes("Moderator"))
    );
  } catch {
    return false;
  }
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const query = useQueryClient();
  const session = useSyncExternalStore(api.subscribe, api.snapshot);
  const [loading, setLoading] = useState(!api.session);
  const [error, setError] = useState("");
  const retry = () => {
    setLoading(true);
    setError("");
    api
      .refresh()
      .catch((error) => setError(error.message))
      .finally(() => setLoading(false));
  };

  useEffect(() => {
    if (!api.session) retry();
    else setLoading(false);
    let previous = api.session?.user.id;
    return api.subscribe(() => {
      const current = api.session?.user.id;
      if (current !== previous) query.clear();
      previous = current;
    });
  }, [query]);

  return (
    <AuthContext.Provider
      value={{
        session,
        loading,
        error,
        retry,
        isModerator: moderator(session?.accessToken),
      }}
    >
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth() {
  return useContext(AuthContext)!;
}

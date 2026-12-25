import { Navigate, Outlet, Route, Routes, useLocation } from "react-router-dom";
import { useAuth } from "./auth";
import { AuthPage } from "../features/auth";
import { Feed, PostDetail, Bookmarks } from "../features/posts";
import { ProfilePage, SearchPage } from "../features/people";
import { Notifications, Settings, Moderation } from "../features/settings";
import { Messages } from "../features/messages";
import { SystemPage } from "../features/system";
import { Shell } from "./Shell";
import { PresenceProvider } from "../api/presence";
import { ErrorState, Loading, Empty } from "../components/ui";

function Protected() {
  const { session } = useAuth();
  const location = useLocation();
  if (!session)
    return (
      <Navigate
        to="/login"
        state={{ from: location.pathname + location.search }}
        replace
      />
    );
  return (
    <Shell>
      <Outlet />
    </Shell>
  );
}

function Guest({ register }: { register?: boolean }) {
  const { session } = useAuth();
  if (session) return <Navigate to="/" replace />;
  return <AuthPage key={String(register)} register={register} />;
}
function ModRoute() {
  return useAuth().isModerator ? (
    <Moderation />
  ) : (
    <Empty title="Bạn không có quyền truy cập trang này." />
  );
}

function AuthReady() {
  const auth = useAuth();
  if (auth.loading) return <Loading />;
  if (auth.error && !auth.session)
    return (
      <div className="startup">
        <ErrorState error={new Error(auth.error)} retry={auth.retry} />
      </div>
    );
  return <Outlet />;
}

export function AppRoutes() {
  return (
    <PresenceProvider>
      <Routes>
        <Route path="/system" element={<SystemPage />} />
        <Route element={<AuthReady />}>
          <Route path="/login" element={<Guest />} />
          <Route path="/register" element={<Guest register />} />
          <Route element={<Protected />}>
            <Route index element={<Feed />} />
            <Route path="/posts/:id" element={<PostDetail />} />
            <Route path="/u/:id" element={<ProfilePage />} />
            <Route path="/search" element={<SearchPage />} />
            <Route path="/bookmarks" element={<Bookmarks />} />
            <Route path="/notifications" element={<Notifications />} />
            <Route path="/settings" element={<Settings />} />
            <Route path="/messages" element={<Messages />} />
            <Route path="/messages/:id" element={<Messages />} />
            <Route path="/moderation" element={<ModRoute />} />
            <Route path="*" element={<Empty title="Không tìm thấy trang." />} />
          </Route>
        </Route>
      </Routes>
    </PresenceProvider>
  );
}

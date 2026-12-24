import { createRoot } from "react-dom/client";
import { BrowserRouter } from "react-router-dom";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { AuthProvider } from "./app/auth";
import { AppRoutes } from "./app/App";
import "./styles.css";

const query = new QueryClient({
  defaultOptions: { queries: { retry: false, staleTime: 15_000 } },
});
createRoot(document.getElementById("root")!).render(
  <QueryClientProvider client={query}>
    <AuthProvider>
      <BrowserRouter
        future={{ v7_startTransition: true, v7_relativeSplatPath: true }}
      >
        <AppRoutes />
      </BrowserRouter>
    </AuthProvider>
  </QueryClientProvider>,
);

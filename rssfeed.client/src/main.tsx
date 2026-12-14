import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { BrowserRouter, Routes, Route } from "react-router";
import AuthProvider from "./AuthProvider.tsx";
import RequireAuth from "./RequireAuth.tsx";
import LoginPage from "./Components/AuthPages/LoginPage.tsx";
import RegisterPage from "./Components/AuthPages/RegisterPage.tsx";
import ConfirmEmailPage from "./Components/AuthPages/ConfirmEmailPage.tsx";
import ResetPasswordPage from "./Components/AuthPages/ResetPasswordPage.tsx";
import ForgotPasswordPage from "./Components/AuthPages/ForgotPasswordPage.tsx";
import "./index.css";
import App from "./App.tsx";

createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <BrowserRouter>
      <AuthProvider>
        <Routes>
          <Route path="/login" element={<LoginPage />} />
          <Route path="/register" element={<RegisterPage />} />
          <Route path="/confirm-email" element={<ConfirmEmailPage />} />
          <Route path="/forgot-password" element={<ForgotPasswordPage />} />
          <Route path="/reset-password" element={<ResetPasswordPage />} />
          <Route element={<RequireAuth />}>
            <Route path="/*" element={<App />} />
          </Route>
        </Routes>
      </AuthProvider>
    </BrowserRouter>
  </StrictMode>,
);

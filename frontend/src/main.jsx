import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import "./index.css";

import App from "./App.jsx";
import AdminPanel from "./AdminPanel.jsx";
import LandingPage from "./LandingPage.jsx";
import AdminLogin from "./AdminLogin.jsx";

const path = window.location.pathname.replace(/\/+$/, "") || "/";
const legacyAdmin = new URLSearchParams(window.location.search).get("admin") === "1";

let page = <LandingPage />;

if (path === "/student") page = <App />;
if (path === "/admin/login") page = <AdminLogin />;
if (path === "/admin" || legacyAdmin) {
  page = sessionStorage.getItem("sp_admin_token") ? <AdminPanel /> : <AdminLogin />;
}

createRoot(document.getElementById("root")).render(
  <StrictMode>{page}</StrictMode>
);

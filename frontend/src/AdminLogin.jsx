import { useState } from "react";
import "./AdminLogin.css";

const API = import.meta.env.VITE_API_URL || "http://localhost:5013";

export default function AdminLogin() {
  const [username, setUsername] = useState("");
  const [password, setPassword] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");

  const submit = async (event) => {
    event.preventDefault();
    if (busy) return;

    setBusy(true);
    setError("");

    try {
      const response = await fetch(API + "/api/auth/login", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ username: username.trim(), password }),
      });
      const data = await response.json().catch(() => ({}));

      if (!response.ok) {
        throw new Error(data?.message || data?.Message || "ورود انجام نشد. اطلاعات را بررسی کنید.");
      }

      if (!data?.accessToken) {
        throw new Error("پاسخ سرور معتبر نیست.");
      }

      sessionStorage.setItem("sp_admin_token", data.accessToken);
      window.location.replace("/admin");
    } catch (err) {
      setError(err?.message || "ارتباط با سرور برقرار نشد.");
    } finally {
      setBusy(false);
    }
  };

  return (
    <main className="admin-login-page" dir="rtl">
      <section className="admin-login-card">
        <div className="admin-login-brand"><span>SP</span><strong>SMART PLANNER</strong></div>
        <div className="admin-login-heading">
          <h1>ورود مدیر</h1>
          <p>برای دسترسی به پنل مدیریت آموزشی وارد حساب خود شوید.</p>
        </div>

        {error && <div className="admin-login-error" role="alert">{error}</div>}

        <form onSubmit={submit}>
          <label className="admin-login-field">
            <span>نام کاربری</span>
            <input
              autoComplete="username"
              value={username}
              onChange={(event) => setUsername(event.target.value)}
              placeholder="نام کاربری مدیر"
              required
              autoFocus
            />
          </label>
          <label className="admin-login-field">
            <span>رمز عبور</span>
            <input
              type="password"
              autoComplete="current-password"
              value={password}
              onChange={(event) => setPassword(event.target.value)}
              placeholder="رمز عبور"
              required
            />
          </label>
          <button type="submit" disabled={busy || !username.trim() || !password}>
            {busy ? "در حال ورود..." : "ورود به پنل مدیریت"}
          </button>
        </form>

        <a className="admin-login-back" href="/">بازگشت به صفحه اصلی</a>
      </section>
      <footer className="admin-login-footer">Smart Planner · سامانه مدیریت آموزشی</footer>
    </main>
  );
}

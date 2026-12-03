import { useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { useAuth } from "../AuthContext";
import { Alert } from "../components/ui";

export default function AuthPage({ mode }) {
  const isRegister = mode === "register";
  const { login, register } = useAuth();
  const nav = useNavigate();
  const [form, setForm] = useState({ fullName: "", email: "", password: "" });
  const [error, setError] = useState("");
  const set = (k) => (e) => setForm({ ...form, [k]: e.target.value });

  const submit = async (e) => {
    e.preventDefault();
    setError("");
    try {
      if (isRegister) await register(form.fullName, form.email, form.password);
      else await login(form.email, form.password);
      nav("/");
    } catch (err) { setError(err.message); }
  };

  return (
    <form className="card narrow" onSubmit={submit}>
      <h2>{isRegister ? "Create account" : "Log in"}</h2>
      <Alert error={error} />
      {isRegister && <label>Full name<input required value={form.fullName} onChange={set("fullName")} /></label>}
      <label>Email<input required type="email" value={form.email} onChange={set("email")} /></label>
      <label>Password<input required type="password" minLength={8} value={form.password} onChange={set("password")} /></label>
      <button className="btn">{isRegister ? "Register" : "Log in"}</button>
      <p className="muted">
        {isRegister ? <>Already registered? <Link to="/login">Log in</Link></> : (
          <>New here? <Link to="/register">Create an account</Link> · <Link to="/reset-password">Forgot password?</Link></>
        )}
      </p>
    </form>
  );
}

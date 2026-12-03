import { useState } from "react";
import { Link } from "react-router-dom";
import { api } from "../api";
import { Alert } from "../components/ui";

export default function ResetPasswordPage() {
  const [email, setEmail] = useState("");
  const [token, setTokenValue] = useState("");
  const [password, setPassword] = useState("");
  const [step, setStep] = useState(1);
  const [error, setError] = useState("");
  const [ok, setOk] = useState("");

  const request = async (e) => {
    e.preventDefault(); setError(""); setOk("");
    try {
      const res = await api("/auth/forgot-password", { method: "POST", body: { email } });
      setOk(res.message);
      if (res.devToken) setTokenValue(res.devToken); // only returned in Development
      setStep(2);
    } catch (err) { setError(err.message); }
  };
  const reset = async (e) => {
    e.preventDefault(); setError(""); setOk("");
    try {
      const res = await api("/auth/reset-password", { method: "POST", body: { email, token, newPassword: password } });
      setOk(res.message);
    } catch (err) { setError(err.message); }
  };

  return (
    <form className="card narrow" onSubmit={step === 1 ? request : reset}>
      <h2>Reset password</h2>
      <Alert error={error} ok={ok} />
      <label>Email<input required type="email" value={email} onChange={(e) => setEmail(e.target.value)} /></label>
      {step === 2 && (
        <>
          <label>Reset token<input required value={token} onChange={(e) => setTokenValue(e.target.value)} /></label>
          <label>New password<input required type="password" minLength={8} value={password} onChange={(e) => setPassword(e.target.value)} /></label>
        </>
      )}
      <button className="btn">{step === 1 ? "Send reset token" : "Set new password"}</button>
      <p className="muted"><Link to="/login">Back to login</Link></p>
    </form>
  );
}

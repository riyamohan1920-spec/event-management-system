import { useState } from "react";
import { api } from "../api";
import { useAuth } from "../AuthContext";
import { Alert } from "../components/ui";

export default function ProfilePage() {
  const { user } = useAuth();
  const [fullName, setFullName] = useState(user.fullName);
  const [msg, setMsg] = useState({});

  const save = async (e) => {
    e.preventDefault();
    try { await api("/auth/me", { method: "PUT", body: { fullName } }); setMsg({ ok: "Profile updated. Re-login to refresh the header." }); }
    catch (err) { setMsg({ error: err.message }); }
  };

  return (
    <form className="card narrow" onSubmit={save}>
      <h2>My profile</h2>
      <Alert {...msg} />
      <label>Email<input disabled value={user.email} /></label>
      <label>Full name<input required value={fullName} onChange={(e) => setFullName(e.target.value)} /></label>
      <button className="btn">Save</button>
    </form>
  );
}

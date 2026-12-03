import { useEffect, useState } from "react";
import { api } from "../api";
import { useAuth } from "../AuthContext";
import { Alert, fmt } from "../components/ui";

const ROLES = ["Participant", "Organiser", "SuperAdmin"];

export default function AdminPage() {
  const { user: me } = useAuth();
  const [dash, setDash] = useState(null);
  const [users, setUsers] = useState([]);
  const [msg, setMsg] = useState({});

  const load = () => {
    api("/reports/dashboard").then(setDash).catch((e) => setMsg({ error: e.message }));
    api("/users").then(setUsers).catch((e) => setMsg({ error: e.message }));
  };
  useEffect(load, []);

  const changeRole = async (u, role) => {
    try { await api(`/users/${u.id}/role`, { method: "PUT", body: { role } }); setMsg({ ok: `${u.email} is now ${role}.` }); load(); }
    catch (e) { setMsg({ error: e.message }); }
  };

  return (
    <>
      <h1>Administration</h1>
      <Alert {...msg} />
      {dash && (
        <>
          <div className="stats">
            <div className="card stat"><b>{dash.totalEvents}</b>Events</div>
            <div className="card stat"><b>{dash.publishedEvents}</b>Published</div>
            <div className="card stat"><b>{dash.cancelledEvents}</b>Cancelled</div>
            <div className="card stat"><b>{dash.confirmedBookings}</b>Confirmed bookings</div>
            <div className="card stat"><b>{dash.waitlistedBookings}</b>Waitlisted</div>
            <div className="card stat"><b>{dash.averageFillRatePercent}%</b>Avg fill rate</div>
          </div>
          <h2>Upcoming events</h2>
          <table>
            <thead><tr><th>Event</th><th>Starts</th><th>Confirmed / Capacity</th><th>Waitlist</th></tr></thead>
            <tbody>
              {dash.upcomingEvents.map((e) => <tr key={e.eventId}><td>{e.title}</td><td>{fmt(e.startUtc)}</td><td>{e.confirmed}/{e.capacity}</td><td>{e.waitlisted}</td></tr>)}
              {dash.upcomingEvents.length === 0 && <tr><td colSpan="4" className="muted">No upcoming published events.</td></tr>}
            </tbody>
          </table>
        </>
      )}
      <h2>Users &amp; roles</h2>
      <table>
        <thead><tr><th>Name</th><th>Email</th><th>Role</th></tr></thead>
        <tbody>
          {users.map((u) => (
            <tr key={u.id}>
              <td>{u.fullName}</td><td>{u.email}</td>
              <td>
                <select value={u.roles[0] || "Participant"} disabled={u.id === me.id} onChange={(e) => changeRole(u, e.target.value)}>
                  {ROLES.map((r) => <option key={r}>{r}</option>)}
                </select>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </>
  );
}

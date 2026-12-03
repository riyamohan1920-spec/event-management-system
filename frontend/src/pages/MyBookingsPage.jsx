import { useEffect, useState } from "react";
import { api } from "../api";
import { Alert, Badge, fmt } from "../components/ui";

export default function MyBookingsPage() {
  const [bookings, setBookings] = useState([]);
  const [notes, setNotes] = useState([]);
  const [msg, setMsg] = useState({});

  const load = () => {
    api("/bookings/mine").then(setBookings).catch((e) => setMsg({ error: e.message }));
    api("/notifications").then(setNotes).catch(() => {});
  };
  useEffect(load, []);

  const cancel = async (id) => {
    if (!confirm("Cancel this booking?")) return;
    try { await api(`/bookings/${id}`, { method: "DELETE" }); setMsg({ ok: "Booking cancelled." }); load(); }
    catch (e) { setMsg({ error: e.message }); }
  };
  const readAll = async () => { await api("/notifications/read-all", { method: "POST" }); load(); };

  return (
    <>
      <h1>My bookings</h1>
      <Alert {...msg} />
      <table>
        <thead><tr><th>Event</th><th>Starts</th><th>Status</th><th /></tr></thead>
        <tbody>
          {bookings.map((b) => (
            <tr key={b.id}>
              <td>{b.eventTitle}</td>
              <td>{fmt(b.eventStartUtc)}</td>
              <td><Badge value={b.status} />{b.waitlistPosition && ` #${b.waitlistPosition}`}{b.attended && " ✓ attended"}</td>
              <td>{b.status !== "Cancelled" && new Date(b.eventStartUtc + "Z") > new Date() && <button className="btn secondary" onClick={() => cancel(b.id)}>Cancel</button>}</td>
            </tr>
          ))}
          {bookings.length === 0 && <tr><td colSpan="4" className="muted">No bookings yet - browse events to book one.</td></tr>}
        </tbody>
      </table>

      <div className="row between"><h2>Notifications</h2><button className="btn secondary" onClick={readAll}>Mark all read</button></div>
      <ul className="notes">
        {notes.map((n) => <li key={n.id} className={n.isRead ? "" : "unread"}>{n.message} <span className="muted">· {fmt(n.createdUtc)}</span></li>)}
        {notes.length === 0 && <li className="muted">Nothing yet.</li>}
      </ul>
    </>
  );
}

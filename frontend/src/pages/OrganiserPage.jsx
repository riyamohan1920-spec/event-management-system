import { useEffect, useState } from "react";
import { api } from "../api";
import { Alert, Badge, fmt, toLocalInput, toUtcIso } from "../components/ui";

const CATEGORIES = ["Conference", "Training", "Workshop", "Webinar", "Hackathon", "Cultural"];
const blank = { title: "", description: "", category: "Workshop", venue: "", start: "", end: "", capacity: 20 };

export default function OrganiserPage() {
  const [events, setEvents] = useState([]);
  const [form, setForm] = useState(blank);
  const [editingId, setEditingId] = useState(null);
  const [attendees, setAttendees] = useState(null); // { event, list, report }
  const [msg, setMsg] = useState({});
  const set = (k) => (e) => setForm({ ...form, [k]: e.target.value });

  const load = () => api("/events/mine").then(setEvents).catch((e) => setMsg({ error: e.message }));
  useEffect(() => { load(); }, []);

  const run = async (fn, okText) => {
    try { await fn(); setMsg({ ok: okText }); await load(); } catch (e) { setMsg({ error: e.message }); }
  };

  const save = (e) => {
    e.preventDefault();
    const body = {
      title: form.title, description: form.description, category: form.category, venue: form.venue,
      startUtc: toUtcIso(form.start), endUtc: toUtcIso(form.end), capacity: Number(form.capacity),
    };
    run(async () => {
      if (editingId) await api(`/events/${editingId}`, { method: "PUT", body });
      else await api("/events", { method: "POST", body });
      setForm(blank); setEditingId(null);
    }, editingId ? "Event updated." : "Draft created - publish it when ready.");
  };

  const edit = (ev) => {
    setEditingId(ev.id);
    setForm({ title: ev.title, description: ev.description, category: ev.category, venue: ev.venue,
      start: toLocalInput(ev.startUtc), end: toLocalInput(ev.endUtc), capacity: ev.capacity });
    window.scrollTo({ top: 0, behavior: "smooth" });
  };

  const showAttendees = async (ev) => {
    try {
      const [list, report] = await Promise.all([api(`/events/${ev.id}/attendees`), api(`/reports/events/${ev.id}/attendance`)]);
      setAttendees({ event: ev, list, report });
    } catch (e) { setMsg({ error: e.message }); }
  };
  const mark = async (a, attended) => {
    try { await api(`/bookings/${a.bookingId}/attendance`, { method: "PUT", body: { attended } }); await showAttendees(attendees.event); }
    catch (e) { setMsg({ error: e.message }); }
  };

  return (
    <>
      <h1>Manage events</h1>
      <Alert {...msg} />
      <form className="card form-grid" onSubmit={save}>
        <h3>{editingId ? `Edit event #${editingId}` : "New event"}</h3>
        <label>Title<input required value={form.title} onChange={set("title")} /></label>
        <label>Category<select value={form.category} onChange={set("category")}>{CATEGORIES.map((c) => <option key={c}>{c}</option>)}</select></label>
        <label>Venue<input value={form.venue} onChange={set("venue")} /></label>
        <label>Capacity<input required type="number" min="1" value={form.capacity} onChange={set("capacity")} /></label>
        <label>Starts<input required type="datetime-local" value={form.start} onChange={set("start")} /></label>
        <label>Ends<input required type="datetime-local" value={form.end} onChange={set("end")} /></label>
        <label className="wide">Description<textarea rows="2" value={form.description} onChange={set("description")} /></label>
        <div className="row">
          <button className="btn">{editingId ? "Save changes" : "Create draft"}</button>
          {editingId && <button type="button" className="btn secondary" onClick={() => { setEditingId(null); setForm(blank); }}>Cancel edit</button>}
        </div>
      </form>

      <table>
        <thead><tr><th>Event</th><th>When</th><th>Seats</th><th>Status</th><th>Actions</th></tr></thead>
        <tbody>
          {events.map((ev) => (
            <tr key={ev.id}>
              <td>{ev.title}<br /><span className="muted">{ev.category}</span></td>
              <td>{fmt(ev.startUtc)}</td>
              <td>{ev.confirmedCount}/{ev.capacity}{ev.waitlistCount > 0 && ` (+${ev.waitlistCount} waiting)`}</td>
              <td><Badge value={ev.status} /></td>
              <td className="actions">
                {["Draft", "Published"].includes(ev.status) && <button className="link" onClick={() => edit(ev)}>Edit</button>}
                {ev.status === "Draft" && <button className="link" onClick={() => run(() => api(`/events/${ev.id}/publish`, { method: "POST" }), "Event published.")}>Publish</button>}
                {ev.status === "Published" && <button className="link" onClick={() => run(() => api(`/events/${ev.id}/complete`, { method: "POST" }), "Event completed.")}>Complete</button>}
                {["Draft", "Published"].includes(ev.status) && <button className="link danger" onClick={() => confirm("Cancel this event and all bookings?") && run(() => api(`/events/${ev.id}/cancel`, { method: "POST" }), "Event cancelled; participants notified.")}>Cancel</button>}
                {ev.status === "Draft" && <button className="link danger" onClick={() => confirm("Delete draft?") && run(() => api(`/events/${ev.id}`, { method: "DELETE" }), "Draft deleted.")}>Delete</button>}
                <button className="link" onClick={() => showAttendees(ev)}>Attendees</button>
              </td>
            </tr>
          ))}
          {events.length === 0 && <tr><td colSpan="5" className="muted">No events yet.</td></tr>}
        </tbody>
      </table>

      {attendees && (
        <div className="card">
          <div className="row between">
            <h3>{attendees.event.title} - attendees</h3>
            <button className="btn secondary" onClick={() => setAttendees(null)}>Close</button>
          </div>
          <p className="muted">Confirmed {attendees.report.confirmed} · Attended {attendees.report.attended} · No-shows {attendees.report.noShows} · Attendance {attendees.report.attendanceRatePercent}%</p>
          <table>
            <thead><tr><th>Name</th><th>Email</th><th>Status</th><th>Attended</th></tr></thead>
            <tbody>
              {attendees.list.map((a) => (
                <tr key={a.bookingId}>
                  <td>{a.fullName}</td><td>{a.email}</td><td><Badge value={a.status} /></td>
                  <td>{a.status === "Confirmed" && <input type="checkbox" checked={a.attended} onChange={(e) => mark(a, e.target.checked)} />}</td>
                </tr>
              ))}
              {attendees.list.length === 0 && <tr><td colSpan="4" className="muted">No bookings yet.</td></tr>}
            </tbody>
          </table>
        </div>
      )}
    </>
  );
}

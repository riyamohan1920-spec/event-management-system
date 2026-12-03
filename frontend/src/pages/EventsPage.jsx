import { useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import { api } from "../api";
import { useAuth } from "../AuthContext";
import { Alert, fmt } from "../components/ui";

const CATEGORIES = ["Conference", "Training", "Workshop", "Webinar", "Hackathon", "Cultural"];

export default function EventsPage() {
  const { user } = useAuth();
  const nav = useNavigate();
  const [events, setEvents] = useState([]);
  const [search, setSearch] = useState("");
  const [category, setCategory] = useState("");
  const [msg, setMsg] = useState({});

  const load = () => {
    const q = new URLSearchParams();
    if (search) q.set("search", search);
    if (category) q.set("category", category);
    api(`/events?${q}`).then(setEvents).catch((e) => setMsg({ error: e.message }));
  };
  useEffect(load, [category]); // eslint-disable-line

  const book = async (id) => {
    if (!user) return nav("/login");
    try {
      const b = await api("/bookings", { method: "POST", body: { eventId: id } });
      setMsg({ ok: b.status === "Confirmed" ? "Booking confirmed!" : `Event is full - you are #${b.waitlistPosition} on the waitlist.` });
      load();
    } catch (e) { setMsg({ error: e.message }); }
  };

  return (
    <>
      <h1>Upcoming events</h1>
      <form className="row" onSubmit={(e) => { e.preventDefault(); load(); }}>
        <input placeholder="Search title, venue..." value={search} onChange={(e) => setSearch(e.target.value)} />
        <select value={category} onChange={(e) => setCategory(e.target.value)}>
          <option value="">All categories</option>
          {CATEGORIES.map((c) => <option key={c}>{c}</option>)}
        </select>
        <button className="btn">Search</button>
      </form>
      <Alert {...msg} />
      {events.length === 0 && <p className="muted">No upcoming events found.</p>}
      <div className="grid">
        {events.map((e) => (
          <article key={e.id} className="card">
            <span className="tag">{e.category}</span>
            <h3>{e.title}</h3>
            <p className="muted">{fmt(e.startUtc)} · {e.venue}</p>
            <p>{e.description}</p>
            <p><strong>{e.seatsLeft}</strong> of {e.capacity} seats left{e.waitlistCount > 0 && ` · ${e.waitlistCount} waitlisted`}</p>
            <button className="btn" onClick={() => book(e.id)}>{e.seatsLeft > 0 ? "Book seat" : "Join waitlist"}</button>
          </article>
        ))}
      </div>
    </>
  );
}

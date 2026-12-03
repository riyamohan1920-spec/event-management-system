export const fmt = (iso) =>
  new Date(iso.endsWith("Z") ? iso : iso + "Z").toLocaleString([], { dateStyle: "medium", timeStyle: "short" });

export const Alert = ({ error, ok }) =>
  error ? <div className="alert error">{error}</div> : ok ? <div className="alert ok">{ok}</div> : null;

export const Badge = ({ value }) => <span className={`badge ${String(value).toLowerCase()}`}>{value}</span>;

// <input type="datetime-local"> works in local time; the API stores UTC.
export const toUtcIso = (local) => new Date(local).toISOString();
export const toLocalInput = (iso) => {
  const d = new Date(iso.endsWith("Z") ? iso : iso + "Z");
  const pad = (n) => String(n).padStart(2, "0");
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`;
};

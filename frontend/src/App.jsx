import { Link, NavLink, Navigate, Route, Routes } from "react-router-dom";
import { useAuth } from "./AuthContext";
import EventsPage from "./pages/EventsPage";
import AuthPage from "./pages/AuthPage";
import ResetPasswordPage from "./pages/ResetPasswordPage";
import MyBookingsPage from "./pages/MyBookingsPage";
import OrganiserPage from "./pages/OrganiserPage";
import AdminPage from "./pages/AdminPage";
import ProfilePage from "./pages/ProfilePage";

// Role-based route guard: not logged in -> /login, wrong role -> home.
function Protected({ roles, children }) {
  const { user, loading, hasRole } = useAuth();
  if (loading) return <p className="muted">Loading...</p>;
  if (!user) return <Navigate to="/login" replace />;
  if (roles && !hasRole(...roles)) return <Navigate to="/" replace />;
  return children;
}

export default function App() {
  const { user, logout, hasRole } = useAuth();
  return (
    <>
      <header className="nav">
        <Link to="/" className="brand">XYZ Events</Link>
        <nav>
          <NavLink to="/">Browse</NavLink>
          {user && <NavLink to="/my-bookings">My bookings</NavLink>}
          {hasRole("Organiser", "SuperAdmin") && <NavLink to="/organiser">Manage events</NavLink>}
          {hasRole("SuperAdmin") && <NavLink to="/admin">Admin</NavLink>}
        </nav>
        <div className="spacer" />
        {user ? (
          <>
            <Link to="/profile" className="muted">{user.fullName} · {user.roles.join(", ")}</Link>
            <button className="btn secondary" onClick={logout}>Log out</button>
          </>
        ) : (
          <Link className="btn" to="/login">Log in</Link>
        )}
      </header>
      <main className="container">
        <Routes>
          <Route path="/" element={<EventsPage />} />
          <Route path="/login" element={<AuthPage mode="login" />} />
          <Route path="/register" element={<AuthPage mode="register" />} />
          <Route path="/reset-password" element={<ResetPasswordPage />} />
          <Route path="/my-bookings" element={<Protected><MyBookingsPage /></Protected>} />
          <Route path="/profile" element={<Protected><ProfilePage /></Protected>} />
          <Route path="/organiser" element={<Protected roles={["Organiser", "SuperAdmin"]}><OrganiserPage /></Protected>} />
          <Route path="/admin" element={<Protected roles={["SuperAdmin"]}><AdminPage /></Protected>} />
          <Route path="*" element={<Navigate to="/" replace />} />
        </Routes>
      </main>
    </>
  );
}

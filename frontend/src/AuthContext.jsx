import { createContext, useContext, useEffect, useState } from "react";
import { api, getToken, setToken } from "./api";

const AuthContext = createContext(null);
export const useAuth = () => useContext(AuthContext);

export function AuthProvider({ children }) {
  const [user, setUser] = useState(null);
  const [loading, setLoading] = useState(!!getToken());

  useEffect(() => {
    if (getToken()) api("/auth/me").then(setUser).catch(() => setToken(null)).finally(() => setLoading(false));
    const onLogout = () => setUser(null);
    window.addEventListener("ems-logout", onLogout);
    return () => window.removeEventListener("ems-logout", onLogout);
  }, []);

  const authenticate = async (path, body) => {
    const res = await api(path, { method: "POST", body });
    setToken(res.token);
    setUser(res.user);
    return res.user;
  };

  const value = {
    user,
    loading,
    login: (email, password) => authenticate("/auth/login", { email, password }),
    register: (fullName, email, password) => authenticate("/auth/register", { fullName, email, password }),
    logout: () => { setToken(null); setUser(null); },
    hasRole: (...roles) => !!user && roles.some((r) => user.roles.includes(r)),
  };
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

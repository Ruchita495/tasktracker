// ============================================================
//  src/context/AuthContext.jsx
//  React Context = global state that any component can read.
//  This stores: who is logged in, their token, their role.
//
//  Beginner explanation:
//  Instead of passing "user" as a prop through 10 components,
//  Context is like a shared whiteboard all components can see.
// ============================================================

import { createContext, useContext, useState } from 'react';

// Create the context (like creating the whiteboard)
const AuthContext = createContext(null);

// AuthProvider wraps the whole app so every component has access
export function AuthProvider({ children }) {
  // Read saved login from localStorage (survives page refresh)
  const [user, setUser] = useState(() => {
    try {
      const saved = localStorage.getItem('user');
      return saved ? JSON.parse(saved) : null;
    } catch {
      return null;
    }
  });

  // Called after successful login API response
  function login(userData) {
    localStorage.setItem('token', userData.token);
    localStorage.setItem('user', JSON.stringify(userData));
    setUser(userData);
  }

  // Called when user clicks "Log Out"
  function logout() {
    localStorage.removeItem('token');
    localStorage.removeItem('user');
    setUser(null);
  }

  return (
    <AuthContext.Provider value={{ user, login, logout, isAdmin: user?.role === 'Admin' }}>
      {children}
    </AuthContext.Provider>
  );
}

// Custom hook — components call: const { user, login, logout } = useAuth()
export function useAuth() {
  return useContext(AuthContext);
}

// ============================================================
//  src/pages/DashboardPage.jsx
//  Shows all tasks in a filterable table with status badges
// ============================================================

import { useState, useEffect } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { tasksApi, projectsApi } from '../services/api';
import { useAuth } from '../context/AuthContext';

// --- Small helper: colour a status badge ---
function StatusBadge({ status }) {
  const colours = {
    'Open':        'bg-slate-700 text-slate-300',
    'In Progress': 'bg-blue-900 text-blue-300',
    'In Review':   'bg-yellow-900 text-yellow-300',
    'Done':        'bg-green-900 text-green-300',
    'Closed':      'bg-slate-800 text-slate-500',
  };
  return (
    <span className={`text-xs font-medium px-2 py-1 rounded-full ${colours[status] || 'bg-slate-700 text-slate-300'}`}>
      {status}
    </span>
  );
}

function PriorityBadge({ priority }) {
  const colours = {
    'Low':      'text-slate-400',
    'Medium':   'text-blue-400',
    'High':     'text-orange-400',
    'Critical': 'text-red-400 font-bold',
  };
  return <span className={`text-sm ${colours[priority] || ''}`}>● {priority}</span>;
}

export default function DashboardPage() {
  const [tasks, setTasks]       = useState([]);
  const [projects, setProjects] = useState([]);
  const [loading, setLoading]   = useState(true);
  const [error, setError]       = useState('');

  // Filter state
  const [filterProject,  setFilterProject]  = useState('');
  const [filterStatus,   setFilterStatus]   = useState('');
  const [filterPriority, setFilterPriority] = useState('');
  const [myTasksOnly,    setMyTasksOnly]    = useState(false);

  const { user, logout } = useAuth();
  const navigate = useNavigate();

  // Load tasks whenever filters change
  useEffect(() => {
    loadTasks();
  }, [filterProject, filterStatus, filterPriority, myTasksOnly]);

  // Load projects once on mount
  useEffect(() => {
    projectsApi.getAll()
      .then(setProjects)
      .catch(console.error);
  }, []);

  async function loadTasks() {
    setLoading(true);
    try {
      const data = await tasksApi.getAll({
        projectId:    filterProject  || undefined,
        status:       filterStatus   || undefined,
        priority:     filterPriority || undefined,
        assignedToMe: myTasksOnly ? 1 : undefined,
      });
      setTasks(data);
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  }

  function handleLogout() {
    logout();
    navigate('/login');
  }

  return (
    <div className="min-h-screen bg-slate-900 text-white">

      {/* Top navigation bar */}
      <nav className="bg-slate-800 border-b border-slate-700 px-6 py-4 flex justify-between items-center">
        <h1 className="font-bold text-lg text-blue-400">📋 Task Tracker</h1>
        <div className="flex items-center gap-4">
          <span className="text-slate-400 text-sm">
            {user?.fullName} · <span className="text-blue-400">{user?.role}</span>
          </span>
          <button
            onClick={handleLogout}
            className="text-slate-400 hover:text-white text-sm transition-colors"
          >
            Log out
          </button>
        </div>
      </nav>

      <div className="max-w-7xl mx-auto px-6 py-8">

        {/* Header row */}
        <div className="flex justify-between items-center mb-6">
          <h2 className="text-xl font-semibold">All Tasks</h2>
          <Link
            to="/tasks/new"
            className="bg-blue-600 hover:bg-blue-500 text-white text-sm font-medium px-4 py-2 rounded-lg transition-colors"
          >
            + New Task
          </Link>
        </div>

        {/* Filter bar */}
        <div className="bg-slate-800 border border-slate-700 rounded-xl p-4 mb-6 flex flex-wrap gap-3 items-center">
          <select
            value={filterProject}
            onChange={e => setFilterProject(e.target.value)}
            className="bg-slate-700 text-white text-sm rounded-lg px-3 py-2 border border-slate-600"
          >
            <option value="">All Projects</option>
            {projects.map(p => (
              <option key={p.projectId} value={p.projectId}>{p.name}</option>
            ))}
          </select>

          <select
            value={filterStatus}
            onChange={e => setFilterStatus(e.target.value)}
            className="bg-slate-700 text-white text-sm rounded-lg px-3 py-2 border border-slate-600"
          >
            <option value="">All Statuses</option>
            {['Open','In Progress','In Review','Done','Closed'].map(s => (
              <option key={s}>{s}</option>
            ))}
          </select>

          <select
            value={filterPriority}
            onChange={e => setFilterPriority(e.target.value)}
            className="bg-slate-700 text-white text-sm rounded-lg px-3 py-2 border border-slate-600"
          >
            <option value="">All Priorities</option>
            {['Low','Medium','High','Critical'].map(p => (
              <option key={p}>{p}</option>
            ))}
          </select>

          <label className="flex items-center gap-2 text-sm text-slate-300 cursor-pointer">
            <input
              type="checkbox"
              checked={myTasksOnly}
              onChange={e => setMyTasksOnly(e.target.checked)}
              className="accent-blue-500"
            />
            My tasks only
          </label>
        </div>

        {/* Task table */}
        {loading ? (
          <p className="text-slate-400">Loading tasks…</p>
        ) : error ? (
          <p className="text-red-400">{error}</p>
        ) : tasks.length === 0 ? (
          <p className="text-slate-400">No tasks found. Create one!</p>
        ) : (
          <div className="bg-slate-800 border border-slate-700 rounded-xl overflow-hidden">
            <table className="w-full text-sm">
              <thead className="bg-slate-700/50 text-slate-400 text-xs uppercase tracking-wider">
                <tr>
                  <th className="px-6 py-3 text-left">Title</th>
                  <th className="px-4 py-3 text-left">Project</th>
                  <th className="px-4 py-3 text-left">Status</th>
                  <th className="px-4 py-3 text-left">Priority</th>
                  <th className="px-4 py-3 text-left">Assigned To</th>
                  <th className="px-4 py-3 text-left">Due</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-700">
                {tasks.map(task => (
                  <tr
                    key={task.taskId}
                    onClick={() => navigate(`/tasks/${task.taskId}`)}
                    className="hover:bg-slate-700/40 cursor-pointer transition-colors"
                  >
                    <td className="px-6 py-4 font-medium text-white">{task.title}</td>
                    <td className="px-4 py-4 text-slate-400">{task.projectName}</td>
                    <td className="px-4 py-4"><StatusBadge status={task.status} /></td>
                    <td className="px-4 py-4"><PriorityBadge priority={task.priority} /></td>
                    <td className="px-4 py-4 text-slate-400">{task.assignedToName}</td>
                    <td className="px-4 py-4 text-slate-400">
                      {task.dueDate
                        ? new Date(task.dueDate).toLocaleDateString()
                        : '—'}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </div>
  );
}

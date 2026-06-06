// ============================================================
//  src/pages/CreateTaskPage.jsx
// ============================================================

import { useState, useEffect } from 'react';
import { useNavigate } from 'react-router-dom';
import { tasksApi, projectsApi } from '../services/api';

export default function CreateTaskPage() {
  const navigate = useNavigate();
  const [projects, setProjects] = useState([]);
  const [form, setForm] = useState({
    projectId:   '',
    title:       '',
    description: '',
    priority:    'Medium',
    dueDate:     '',
  });
  const [saving, setSaving] = useState(false);
  const [error, setError]   = useState('');

  useEffect(() => {
    projectsApi.getAll().then(setProjects).catch(console.error);
  }, []);

  function handleChange(e) {
    setForm(f => ({ ...f, [e.target.name]: e.target.value }));
  }

  async function handleSubmit(e) {
    e.preventDefault();
    if (!form.projectId) { setError('Please select a project'); return; }
    setSaving(true);
    setError('');
    try {
      const result = await tasksApi.create({
        projectId:   parseInt(form.projectId),
        title:       form.title,
        description: form.description || null,
        priority:    form.priority,
        dueDate:     form.dueDate || null,
      });
      navigate(`/tasks/${result.taskId}`);
    } catch (err) {
      setError(err.message);
    } finally {
      setSaving(false);
    }
  }

  return (
    <div className="min-h-screen bg-slate-900 text-white">
      <nav className="bg-slate-800 border-b border-slate-700 px-6 py-4 flex items-center gap-4">
        <button onClick={() => navigate('/dashboard')} className="text-slate-400 hover:text-white">
          ← Back
        </button>
        <h1 className="font-bold text-blue-400">New Task</h1>
      </nav>

      <div className="max-w-2xl mx-auto px-6 py-8">
        <div className="bg-slate-800 border border-slate-700 rounded-xl p-6">
          <form onSubmit={handleSubmit} className="space-y-5">

            <div>
              <label className="block text-sm text-slate-300 mb-1">Project *</label>
              <select
                name="projectId"
                value={form.projectId}
                onChange={handleChange}
                required
                className="w-full bg-slate-700 text-white border border-slate-600 rounded-lg px-4 py-2.5 focus:outline-none focus:border-blue-500"
              >
                <option value="">Select a project…</option>
                {projects.map(p => (
                  <option key={p.projectId} value={p.projectId}>{p.name}</option>
                ))}
              </select>
            </div>

            <div>
              <label className="block text-sm text-slate-300 mb-1">Title *</label>
              <input
                name="title"
                value={form.title}
                onChange={handleChange}
                required
                placeholder="What needs to be done?"
                className="w-full bg-slate-700 text-white border border-slate-600 rounded-lg px-4 py-2.5 focus:outline-none focus:border-blue-500"
              />
            </div>

            <div>
              <label className="block text-sm text-slate-300 mb-1">Description</label>
              <textarea
                name="description"
                value={form.description}
                onChange={handleChange}
                rows={4}
                placeholder="Optional details, steps to reproduce, acceptance criteria…"
                className="w-full bg-slate-700 text-white border border-slate-600 rounded-lg px-4 py-2.5 focus:outline-none focus:border-blue-500 resize-none"
              />
            </div>

            <div className="grid grid-cols-2 gap-4">
              <div>
                <label className="block text-sm text-slate-300 mb-1">Priority</label>
                <select
                  name="priority"
                  value={form.priority}
                  onChange={handleChange}
                  className="w-full bg-slate-700 text-white border border-slate-600 rounded-lg px-4 py-2.5 focus:outline-none focus:border-blue-500"
                >
                  {['Low','Medium','High','Critical'].map(p => (
                    <option key={p}>{p}</option>
                  ))}
                </select>
              </div>

              <div>
                <label className="block text-sm text-slate-300 mb-1">Due Date</label>
                <input
                  type="date"
                  name="dueDate"
                  value={form.dueDate}
                  onChange={handleChange}
                  className="w-full bg-slate-700 text-white border border-slate-600 rounded-lg px-4 py-2.5 focus:outline-none focus:border-blue-500"
                />
              </div>
            </div>

            {error && (
              <div className="bg-red-900/40 border border-red-700 text-red-300 text-sm rounded-lg px-4 py-2">
                {error}
              </div>
            )}

            <div className="flex gap-3 pt-2">
              <button
                type="submit"
                disabled={saving}
                className="flex-1 bg-blue-600 hover:bg-blue-500 disabled:opacity-50 text-white font-medium rounded-lg py-2.5 transition-colors"
              >
                {saving ? 'Creating…' : 'Create Task'}
              </button>
              <button
                type="button"
                onClick={() => navigate('/dashboard')}
                className="px-6 bg-slate-700 hover:bg-slate-600 text-slate-300 font-medium rounded-lg py-2.5 transition-colors"
              >
                Cancel
              </button>
            </div>
          </form>
        </div>
      </div>
    </div>
  );
}

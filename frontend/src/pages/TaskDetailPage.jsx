// ============================================================
//  src/pages/TaskDetailPage.jsx
//  Shows full task info + edit status + comment thread
// ============================================================

import { useState, useEffect } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import { tasksApi } from '../services/api';
import { useAuth } from '../context/AuthContext';

const STATUSES   = ['Open','In Progress','In Review','Done','Closed'];
const PRIORITIES = ['Low','Medium','High','Critical'];

export default function TaskDetailPage() {
  const { id }    = useParams();         // gets :id from the URL
  const navigate  = useNavigate();
  const { isAdmin } = useAuth();

  const [task, setTask]         = useState(null);
  const [loading, setLoading]   = useState(true);
  const [comment, setComment]   = useState('');
  const [saving, setSaving]     = useState(false);
  const [error, setError]       = useState('');

  useEffect(() => { loadTask(); }, [id]);

  async function loadTask() {
    try {
      const data = await tasksApi.getById(id);
      setTask(data);
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  }

  async function updateField(field, value) {
    try {
      await tasksApi.update(id, { [field]: value });
      setTask(prev => ({ ...prev, [field]: value }));
    } catch (err) {
      alert('Update failed: ' + err.message);
    }
  }

  async function submitComment(e) {
    e.preventDefault();
    if (!comment.trim()) return;
    setSaving(true);
    try {
      await tasksApi.addComment(id, comment);
      setComment('');
      await loadTask();    // refresh to show new comment
    } catch (err) {
      alert('Failed to post comment: ' + err.message);
    } finally {
      setSaving(false);
    }
  }

  async function handleDelete() {
    if (!window.confirm('Delete this task?')) return;
    await tasksApi.delete(id);
    navigate('/dashboard');
  }

  if (loading) return <div className="p-8 text-slate-400 bg-slate-900 min-h-screen">Loading…</div>;
  if (error)   return <div className="p-8 text-red-400  bg-slate-900 min-h-screen">{error}</div>;
  if (!task)   return null;

  return (
    <div className="min-h-screen bg-slate-900 text-white">
      <nav className="bg-slate-800 border-b border-slate-700 px-6 py-4 flex items-center gap-4">
        <button onClick={() => navigate('/dashboard')} className="text-slate-400 hover:text-white">
          ← Back
        </button>
        <h1 className="font-bold text-blue-400">Task Detail</h1>
      </nav>

      <div className="max-w-4xl mx-auto px-6 py-8 space-y-6">

        {/* Title + delete */}
        <div className="flex justify-between items-start">
          <div>
            <p className="text-slate-400 text-sm mb-1">{task.project?.name}</p>
            <h2 className="text-2xl font-bold">{task.title}</h2>
            <p className="text-slate-400 text-sm mt-1">
              Created by {task.createdBy?.fullName} · {new Date(task.createdAt).toLocaleDateString()}
            </p>
          </div>
          {isAdmin && (
            <button onClick={handleDelete} className="text-red-400 hover:text-red-300 text-sm">
              Delete Task
            </button>
          )}
        </div>

        {/* Description */}
        {task.description && (
          <div className="bg-slate-800 border border-slate-700 rounded-xl p-5">
            <h3 className="text-slate-400 text-xs uppercase tracking-wider mb-2">Description</h3>
            <p className="text-slate-200">{task.description}</p>
          </div>
        )}

        {/* Status + Priority (inline editable dropdowns) */}
        <div className="bg-slate-800 border border-slate-700 rounded-xl p-5 grid grid-cols-2 gap-6">
          <div>
            <label className="block text-xs text-slate-400 uppercase tracking-wider mb-2">Status</label>
            <select
              value={task.status}
              onChange={e => updateField('status', e.target.value)}
              className="bg-slate-700 text-white text-sm rounded-lg px-3 py-2 border border-slate-600 w-full"
            >
              {STATUSES.map(s => <option key={s}>{s}</option>)}
            </select>
          </div>

          <div>
            <label className="block text-xs text-slate-400 uppercase tracking-wider mb-2">Priority</label>
            <select
              value={task.priority}
              onChange={e => updateField('priority', e.target.value)}
              className="bg-slate-700 text-white text-sm rounded-lg px-3 py-2 border border-slate-600 w-full"
            >
              {PRIORITIES.map(p => <option key={p}>{p}</option>)}
            </select>
          </div>

          <div>
            <label className="block text-xs text-slate-400 uppercase tracking-wider mb-2">Assigned To</label>
            <p className="text-slate-200">{task.assignedTo?.fullName || 'Unassigned'}</p>
          </div>

          <div>
            <label className="block text-xs text-slate-400 uppercase tracking-wider mb-2">Due Date</label>
            <p className="text-slate-200">
              {task.dueDate ? new Date(task.dueDate).toLocaleDateString() : '—'}
            </p>
          </div>
        </div>

        {/* Comment thread */}
        <div className="bg-slate-800 border border-slate-700 rounded-xl p-5">
          <h3 className="text-slate-400 text-xs uppercase tracking-wider mb-4">
            Comments ({task.comments?.length || 0})
          </h3>

          <div className="space-y-4 mb-6">
            {task.comments?.length === 0 && (
              <p className="text-slate-500 text-sm">No comments yet. Be the first!</p>
            )}
            {task.comments?.map(c => (
              <div key={c.commentId} className="flex gap-3">
                <div className="w-8 h-8 rounded-full bg-blue-700 flex items-center justify-center text-xs font-bold shrink-0">
                  {c.authorName[0]}
                </div>
                <div>
                  <p className="text-sm font-medium text-blue-300">{c.authorName}
                    <span className="text-slate-500 font-normal ml-2">
                      {new Date(c.createdAt).toLocaleString()}
                    </span>
                  </p>
                  <p className="text-slate-200 text-sm mt-1">{c.body}</p>
                </div>
              </div>
            ))}
          </div>

          {/* Add comment form */}
          <form onSubmit={submitComment} className="flex gap-3">
            <input
              value={comment}
              onChange={e => setComment(e.target.value)}
              placeholder="Write a comment…"
              className="flex-1 bg-slate-700 text-white text-sm border border-slate-600 rounded-lg px-4 py-2 focus:outline-none focus:border-blue-500"
            />
            <button
              type="submit"
              disabled={saving}
              className="bg-blue-600 hover:bg-blue-500 text-white text-sm px-4 py-2 rounded-lg transition-colors disabled:opacity-50"
            >
              {saving ? '…' : 'Post'}
            </button>
          </form>
        </div>

        {/* Audit history */}
        {task.history?.length > 0 && (
          <div className="bg-slate-800 border border-slate-700 rounded-xl p-5">
            <h3 className="text-slate-400 text-xs uppercase tracking-wider mb-4">Change History</h3>
            <div className="space-y-2">
              {task.history.map((h, i) => (
                <p key={i} className="text-slate-400 text-sm">
                  <span className="text-slate-300">{h.changedBy}</span> changed{' '}
                  <span className="text-blue-400">{h.fieldName}</span> from{' '}
                  <span className="line-through">{h.oldValue || '—'}</span> to{' '}
                  <span className="text-green-400">{h.newValue}</span>
                  <span className="ml-2 text-slate-600">
                    {new Date(h.changedAt).toLocaleString()}
                  </span>
                </p>
              ))}
            </div>
          </div>
        )}
      </div>
    </div>
  );
}

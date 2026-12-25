import React, { useCallback, useEffect, useState } from 'react';
import { Activity, BarChart3, CalendarClock, Cpu, FileText, Layers, LogOut, Play, Plus, RefreshCw, ShieldCheck } from 'lucide-react';
import { api } from './api/client';

const TABS = [
  { id: 'overview', label: 'Overview', icon: Activity },
  { id: 'jobs', label: 'Jobs', icon: Layers },
  { id: 'resources', label: 'Resources', icon: Cpu },
  { id: 'scheduling', label: 'Scheduling', icon: CalendarClock },
  { id: 'executions', label: 'Executions', icon: Play },
  { id: 'analytics', label: 'Analytics', icon: BarChart3 },
  { id: 'audit', label: 'Audit Log', icon: FileText }
];

const ALGORITHMS = [
  { value: 0, label: 'FCFS (First Come First Served)' },
  { value: 1, label: 'SJF (Shortest Job First)' },
  { value: 2, label: 'Priority Scheduling' },
  { value: 3, label: 'Round Robin' },
  { value: 4, label: 'EDF (Earliest Deadline First)' }
];

const JOB_STATUS_LABELS = ['Pending', 'Scheduled', 'Running', 'Completed', 'Failed', 'Cancelled'];
const EXEC_STATUS_LABELS = ['Queued', 'Running', 'Succeeded', 'Failed', 'Cancelled'];

export default function App() {
  const [token, setToken] = useState(() => localStorage.getItem('intellisched_token'));
  const [username, setUsername] = useState(() => localStorage.getItem('intellisched_user') || '');
  const [activeTab, setActiveTab] = useState('overview');
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');

  const [analytics, setAnalytics] = useState(null);
  const [jobs, setJobs] = useState([]);
  const [jobSearch, setJobSearch] = useState('');
  const [resources, setResources] = useState([]);
  const [schedules, setSchedules] = useState([]);
  const [executions, setExecutions] = useState([]);
  const [auditEvents, setAuditEvents] = useState([]);

  // Auth form state
  const [authMode, setAuthMode] = useState('login');
  const [authForm, setAuthForm] = useState({ username: '', email: '', password: '' });

  // Job form state
  const [jobForm, setJobForm] = useState({
    name: '', arrivalTime: 0, burstDuration: 5, priority: 1, deadline: 20, maxRetries: 2, requiredCapabilities: ''
  });

  // Resource form state
  const [resForm, setResForm] = useState({ name: '', availableFrom: 0, availableUntil: 0, capabilities: '' });

  // Schedule form state
  const [schedForm, setSchedForm] = useState({ name: 'Run-1', algorithm: 1, timeQuantum: 4 });

  const loadData = useCallback(async () => {
    if (!token) return;
    setLoading(true);
    setError('');
    try {
      if (activeTab === 'overview' || activeTab === 'analytics') {
        setAnalytics(await api.getAnalytics());
      }
      if (activeTab === 'jobs') {
        const res = await api.getJobs(jobSearch ? `search=${encodeURIComponent(jobSearch)}` : '');
        setJobs(res?.items || []);
      }
      if (activeTab === 'resources') {
        setResources((await api.getResources()) || []);
      }
      if (activeTab === 'scheduling') {
        setSchedules((await api.getSchedules()) || []);
      }
      if (activeTab === 'executions') {
        setExecutions((await api.getExecutions()) || []);
      }
      if (activeTab === 'audit') {
        setAuditEvents((await api.getAudit()) || []);
      }
    } catch (err) {
      setError(err.message || 'Failed to load data from backend.');
    } finally {
      setLoading(false);
    }
  }, [token, activeTab, jobSearch]);

  useEffect(() => {
    const onUnauthorized = () => {
      setToken(null);
      setUsername('');
      setError('Session expired or unauthorized. Please sign in again.');
    };
    window.addEventListener('intellisched:unauthorized', onUnauthorized);
    return () => window.removeEventListener('intellisched:unauthorized', onUnauthorized);
  }, []);

  useEffect(() => {
    loadData();
  }, [loadData]);

  async function handleAuthSubmit(e) {
    e.preventDefault();
    setError('');
    if (!authForm.username.trim() || !authForm.password) {
      setError('Username and password are required.');
      return;
    }
    try {
      const res = authMode === 'login'
        ? await api.login({ username: authForm.username, password: authForm.password })
        : await api.register(authForm);
      localStorage.setItem('intellisched_token', res.token);
      localStorage.setItem('intellisched_user', res.username);
      setToken(res.token);
      setUsername(res.username);
    } catch (err) {
      setError(err.message || 'Authentication failed.');
    }
  }

  function handleLogout() {
    localStorage.removeItem('intellisched_token');
    localStorage.removeItem('intellisched_user');
    setToken(null);
    setUsername('');
  }

  async function handleCreateJob(e) {
    e.preventDefault();
    if (!jobForm.name.trim() || Number(jobForm.burstDuration) <= 0) {
      setError('Job name is required and burst duration must be > 0.');
      return;
    }
    setError('');
    try {
      await api.createJob({
        name: jobForm.name.trim(),
        description: null,
        arrivalTime: Number(jobForm.arrivalTime),
        burstDuration: Number(jobForm.burstDuration),
        priority: Number(jobForm.priority),
        deadline: Number(jobForm.deadline),
        preemptible: false,
        maxRetries: Number(jobForm.maxRetries),
        requiredCapabilities: jobForm.requiredCapabilities
          ? jobForm.requiredCapabilities.split(',').map((s) => s.trim()).filter(Boolean)
          : [],
        dependencyIds: []
      });
      setJobForm({ name: '', arrivalTime: 0, burstDuration: 5, priority: 1, deadline: 20, maxRetries: 2, requiredCapabilities: '' });
      await loadData();
    } catch (err) {
      setError(err.message);
    }
  }

  async function handleCreateResource(e) {
    e.preventDefault();
    if (!resForm.name.trim()) {
      setError('Resource name is required.');
      return;
    }
    setError('');
    try {
      await api.createResource({
        name: resForm.name.trim(),
        description: null,
        availableFrom: Number(resForm.availableFrom),
        availableUntil: Number(resForm.availableUntil),
        capabilities: resForm.capabilities ? resForm.capabilities.split(',').map((s) => s.trim()).filter(Boolean) : []
      });
      setResForm({ name: '', availableFrom: 0, availableUntil: 0, capabilities: '' });
      await loadData();
    } catch (err) {
      setError(err.message);
    }
  }

  async function handleGenerateSchedule(e) {
    e.preventDefault();
    setError('');
    try {
      await api.generateSchedule({
        name: schedForm.name.trim() || 'Schedule Run',
        algorithm: Number(schedForm.algorithm),
        timeQuantum: Number(schedForm.timeQuantum),
        jobIds: null
      });
      await loadData();
    } catch (err) {
      setError(err.message);
    }
  }

  if (!token) {
    return (
      <main className="min-h-screen flex items-center justify-center p-6 bg-slate-950">
        <div className="w-full max-w-md rounded-xl border border-slate-800 bg-slate-900 p-8 shadow-xl">
          <div className="flex items-center gap-3 mb-6">
            <ShieldCheck className="w-8 h-8 text-indigo-400" />
            <div>
              <h1 className="text-2xl font-bold tracking-tight">IntelliSched</h1>
              <p className="text-xs text-slate-400">Intelligent Job Scheduling & Resource Allocation</p>
            </div>
          </div>

          {error && (
            <div role="alert" className="mb-4 rounded-lg border border-rose-500/40 bg-rose-500/10 p-3 text-sm text-rose-300">
              {error}
            </div>
          )}

          <form onSubmit={handleAuthSubmit} className="space-y-4">
            <div>
              <label className="block text-sm font-medium text-slate-300 mb-1" htmlFor="auth-username">Username</label>
              <input
                id="auth-username"
                type="text"
                value={authForm.username}
                onChange={(e) => setAuthForm({ ...authForm, username: e.target.value })}
                className="w-full rounded-lg border border-slate-700 bg-slate-800 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none"
                placeholder="operator"
              />
            </div>

            {authMode === 'register' && (
              <div>
                <label className="block text-sm font-medium text-slate-300 mb-1" htmlFor="auth-email">Email</label>
                <input
                  id="auth-email"
                  type="email"
                  value={authForm.email}
                  onChange={(e) => setAuthForm({ ...authForm, email: e.target.value })}
                  className="w-full rounded-lg border border-slate-700 bg-slate-800 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none"
                  placeholder="operator@intellisched.local"
                />
              </div>
            )}

            <div>
              <label className="block text-sm font-medium text-slate-300 mb-1" htmlFor="auth-password">Password</label>
              <input
                id="auth-password"
                type="password"
                value={authForm.password}
                onChange={(e) => setAuthForm({ ...authForm, password: e.target.value })}
                className="w-full rounded-lg border border-slate-700 bg-slate-800 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none"
              />
            </div>

            <button
              type="submit"
              className="w-full rounded-lg bg-indigo-600 hover:bg-indigo-500 py-2.5 text-sm font-semibold transition"
            >
              {authMode === 'login' ? 'Sign In' : 'Create Account'}
            </button>
          </form>

          <button
            type="button"
            onClick={() => setAuthMode(authMode === 'login' ? 'register' : 'login')}
            className="mt-4 w-full text-center text-xs text-slate-400 hover:text-indigo-400"
          >
            {authMode === 'login' ? 'Need an account? Register' : 'Already registered? Sign In'}
          </button>
        </div>
      </main>
    );
  }

  return (
    <div className="min-h-screen flex flex-col bg-slate-950">
      <header className="border-b border-slate-800 bg-slate-900/80 px-6 py-4 flex items-center justify-between">
        <div className="flex items-center gap-3">
          <CalendarClock className="w-6 h-6 text-indigo-400" />
          <span className="font-bold text-lg">IntelliSched</span>
        </div>
        <div className="flex items-center gap-4">
          <span className="text-sm text-slate-300">Signed in as <strong>{username}</strong></span>
          <button
            type="button"
            onClick={loadData}
            aria-label="Refresh data"
            className="rounded-lg border border-slate-700 p-2 text-slate-300 hover:bg-slate-800"
          >
            <RefreshCw className="w-4 h-4" />
          </button>
          <button
            type="button"
            onClick={handleLogout}
            className="flex items-center gap-1.5 rounded-lg border border-slate-700 px-3 py-1.5 text-sm text-slate-300 hover:bg-slate-800"
          >
            <LogOut className="w-4 h-4" /> Sign Out
          </button>
        </div>
      </header>

      <nav className="border-b border-slate-800 bg-slate-900/40 px-6 flex gap-2 overflow-x-auto" aria-label="Primary">
        {TABS.map(({ id, label, icon: Icon }) => (
          <button
            key={id}
            type="button"
            onClick={() => setActiveTab(id)}
            className={`flex items-center gap-2 px-4 py-3 text-sm font-medium border-b-2 transition ${
              activeTab === id
                ? 'border-indigo-500 text-indigo-400'
                : 'border-transparent text-slate-400 hover:text-slate-200'
            }`}
          >
            <Icon className="w-4 h-4" /> {label}
          </button>
        ))}
      </nav>

      <main className="flex-1 p-6 max-w-7xl w-full mx-auto space-y-6">
        {error && (
          <div role="alert" className="rounded-lg border border-rose-500/40 bg-rose-500/10 p-4 text-sm text-rose-300">
            {error}
          </div>
        )}

        {loading && (
          <div role="status" className="text-sm text-slate-400">Loading data from backend...</div>
        )}

        {activeTab === 'overview' && (
          <section className="space-y-6">
            <h2 className="text-xl font-semibold">System Overview</h2>
            {!analytics ? (
              <p className="text-sm text-slate-400">No analytics snapshot available yet.</p>
            ) : (
              <div className="grid grid-cols-2 md:grid-cols-4 gap-4">
                <StatCard label="Total Jobs" value={analytics.totalJobs} />
                <StatCard label="Pending Jobs" value={analytics.pendingJobs} />
                <StatCard label="Completed Jobs" value={analytics.completedJobs} />
                <StatCard label="Failed Jobs" value={analytics.failedJobs} />
                <StatCard label="Avg CPU Utilization" value={`${analytics.averageResourceUtilization.toFixed(1)}%`} />
                <StatCard label="Deadline Misses" value={analytics.totalDeadlineMisses} />
              </div>
            )}
          </section>
        )}

        {activeTab === 'jobs' && (
          <section className="space-y-6">
            <div className="flex flex-wrap items-center justify-between gap-4">
              <h2 className="text-xl font-semibold">Jobs</h2>
              <input
                type="search"
                value={jobSearch}
                onChange={(e) => setJobSearch(e.target.value)}
                placeholder="Search jobs..."
                className="rounded-lg border border-slate-700 bg-slate-900 px-3 py-2 text-sm"
              />
            </div>

            <form onSubmit={handleCreateJob} className="grid grid-cols-2 md:grid-cols-4 gap-3 rounded-xl border border-slate-800 bg-slate-900 p-4">
              <input
                type="text"
                placeholder="Job Name"
                value={jobForm.name}
                onChange={(e) => setJobForm({ ...jobForm, name: e.target.value })}
                className="rounded-lg border border-slate-700 bg-slate-800 px-3 py-2 text-sm"
              />
              <input
                type="number"
                placeholder="Arrival Time"
                value={jobForm.arrivalTime}
                onChange={(e) => setJobForm({ ...jobForm, arrivalTime: e.target.value })}
                className="rounded-lg border border-slate-700 bg-slate-800 px-3 py-2 text-sm"
              />
              <input
                type="number"
                placeholder="Burst Duration"
                value={jobForm.burstDuration}
                onChange={(e) => setJobForm({ ...jobForm, burstDuration: e.target.value })}
                className="rounded-lg border border-slate-700 bg-slate-800 px-3 py-2 text-sm"
              />
              <input
                type="number"
                placeholder="Priority"
                value={jobForm.priority}
                onChange={(e) => setJobForm({ ...jobForm, priority: e.target.value })}
                className="rounded-lg border border-slate-700 bg-slate-800 px-3 py-2 text-sm"
              />
              <input
                type="number"
                placeholder="Deadline"
                value={jobForm.deadline}
                onChange={(e) => setJobForm({ ...jobForm, deadline: e.target.value })}
                className="rounded-lg border border-slate-700 bg-slate-800 px-3 py-2 text-sm"
              />
              <input
                type="text"
                placeholder="Capabilities (comma-sep)"
                value={jobForm.requiredCapabilities}
                onChange={(e) => setJobForm({ ...jobForm, requiredCapabilities: e.target.value })}
                className="rounded-lg border border-slate-700 bg-slate-800 px-3 py-2 text-sm col-span-2"
              />
              <button type="submit" className="flex items-center justify-center gap-1.5 rounded-lg bg-indigo-600 hover:bg-indigo-500 px-4 py-2 text-sm font-medium">
                <Plus className="w-4 h-4" /> Create Job
              </button>
            </form>

            {jobs.length === 0 ? (
              <p className="text-sm text-slate-400">No jobs found.</p>
            ) : (
              <div className="overflow-x-auto rounded-xl border border-slate-800">
                <table className="w-full text-left text-sm">
                  <thead className="bg-slate-900 text-slate-400">
                    <tr>
                      <th className="p-3">Name</th>
                      <th className="p-3">Status</th>
                      <th className="p-3">Arrival</th>
                      <th className="p-3">Burst</th>
                      <th className="p-3">Priority</th>
                      <th className="p-3">Deadline</th>
                      <th className="p-3">Actions</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-800">
                    {jobs.map((job) => (
                      <tr key={job.id} className="hover:bg-slate-900/50">
                        <td className="p-3 font-medium">{job.name}</td>
                        <td className="p-3">{JOB_STATUS_LABELS[job.status] || job.status}</td>
                        <td className="p-3">{job.arrivalTime}</td>
                        <td className="p-3">{job.burstDuration}</td>
                        <td className="p-3">{job.priority}</td>
                        <td className="p-3">{job.deadline}</td>
                        <td className="p-3">
                          <button
                            type="button"
                            onClick={() => api.archiveJob(job.id).then(loadData).catch((e) => setError(e.message))}
                            className="text-xs text-rose-400 hover:underline"
                          >
                            Archive
                          </button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </section>
        )}

        {activeTab === 'resources' && (
          <section className="space-y-6">
            <h2 className="text-xl font-semibold">Resources</h2>
            <form onSubmit={handleCreateResource} className="grid grid-cols-2 md:grid-cols-5 gap-3 rounded-xl border border-slate-800 bg-slate-900 p-4">
              <input
                type="text"
                placeholder="Resource Name"
                value={resForm.name}
                onChange={(e) => setResForm({ ...resForm, name: e.target.value })}
                className="rounded-lg border border-slate-700 bg-slate-800 px-3 py-2 text-sm"
              />
              <input
                type="number"
                placeholder="Available From"
                value={resForm.availableFrom}
                onChange={(e) => setResForm({ ...resForm, availableFrom: e.target.value })}
                className="rounded-lg border border-slate-700 bg-slate-800 px-3 py-2 text-sm"
              />
              <input
                type="number"
                placeholder="Available Until (0=unbounded)"
                value={resForm.availableUntil}
                onChange={(e) => setResForm({ ...resForm, availableUntil: e.target.value })}
                className="rounded-lg border border-slate-700 bg-slate-800 px-3 py-2 text-sm"
              />
              <input
                type="text"
                placeholder="Capabilities (gpu,ssd)"
                value={resForm.capabilities}
                onChange={(e) => setResForm({ ...resForm, capabilities: e.target.value })}
                className="rounded-lg border border-slate-700 bg-slate-800 px-3 py-2 text-sm"
              />
              <button type="submit" className="rounded-lg bg-indigo-600 hover:bg-indigo-500 px-4 py-2 text-sm font-medium">
                Register Resource
              </button>
            </form>

            {resources.length === 0 ? (
              <p className="text-sm text-slate-400">No resources registered.</p>
            ) : (
              <div className="grid md:grid-cols-3 gap-4">
                {resources.map((r) => (
                  <div key={r.id} className="rounded-xl border border-slate-800 bg-slate-900 p-4 space-y-2">
                    <div className="flex items-center justify-between">
                      <h3 className="font-semibold">{r.name}</h3>
                      <span className="text-xs px-2 py-0.5 rounded bg-slate-800 text-slate-300">
                        {r.status === 0 ? 'Available' : 'Maintenance'}
                      </span>
                    </div>
                    <p className="text-xs text-slate-400">Window: {r.availableFrom} – {r.availableUntil || '∞'}</p>
                    <p className="text-xs text-slate-300">Capabilities: {r.capabilities.join(', ') || 'None'}</p>
                    <button
                      type="button"
                      onClick={() => api.toggleMaintenance(r.id, r.status === 0).then(loadData).catch((e) => setError(e.message))}
                      className="text-xs text-indigo-400 hover:underline"
                    >
                      {r.status === 0 ? 'Enter Maintenance' : 'Set Available'}
                    </button>
                  </div>
                ))}
              </div>
            )}
          </section>
        )}

        {activeTab === 'scheduling' && (
          <section className="space-y-6">
            <h2 className="text-xl font-semibold">Scheduling Engine</h2>
            <form onSubmit={handleGenerateSchedule} className="grid md:grid-cols-4 gap-3 rounded-xl border border-slate-800 bg-slate-900 p-4">
              <input
                type="text"
                placeholder="Schedule Name"
                value={schedForm.name}
                onChange={(e) => setSchedForm({ ...schedForm, name: e.target.value })}
                className="rounded-lg border border-slate-700 bg-slate-800 px-3 py-2 text-sm"
              />
              <select
                value={schedForm.algorithm}
                onChange={(e) => setSchedForm({ ...schedForm, algorithm: Number(e.target.value) })}
                className="rounded-lg border border-slate-700 bg-slate-800 px-3 py-2 text-sm"
              >
                {ALGORITHMS.map((a) => (
                  <option key={a.value} value={a.value}>{a.label}</option>
                ))}
              </select>
              <input
                type="number"
                placeholder="Quantum (Round Robin)"
                value={schedForm.timeQuantum}
                onChange={(e) => setSchedForm({ ...schedForm, timeQuantum: e.target.value })}
                className="rounded-lg border border-slate-700 bg-slate-800 px-3 py-2 text-sm"
              />
              <button type="submit" className="rounded-lg bg-indigo-600 hover:bg-indigo-500 px-4 py-2 text-sm font-medium">
                Generate Schedule
              </button>
            </form>

            {schedules.length === 0 ? (
              <p className="text-sm text-slate-400">No schedules generated yet.</p>
            ) : (
              <div className="space-y-4">
                {schedules.map((s) => (
                  <div key={s.id} className="rounded-xl border border-slate-800 bg-slate-900 p-4 space-y-3">
                    <div className="flex flex-wrap items-center justify-between gap-4">
                      <div>
                        <h3 className="font-semibold">{s.name}</h3>
                        <p className="text-xs text-slate-400">
                          Makespan: {s.makespan} | Avg Wait: {s.averageWaitingTime.toFixed(2)} | Avg Turnaround: {s.averageTurnaroundTime.toFixed(2)} | Misses: {s.deadlineMisses}
                        </p>
                      </div>
                      {s.status === 1 && (
                        <button
                          type="button"
                          onClick={() => api.publishSchedule(s.id).then(loadData).catch((e) => setError(e.message))}
                          className="rounded-lg bg-emerald-600 hover:bg-emerald-500 px-3 py-1.5 text-xs font-semibold"
                        >
                          Publish Schedule
                        </button>
                      )}
                      {s.status === 2 && <span className="text-xs text-emerald-400 font-semibold">Published</span>}
                    </div>
                    {s.items?.length > 0 && (
                      <div className="overflow-x-auto rounded border border-slate-800">
                        <table className="w-full text-left text-xs">
                          <thead className="bg-slate-950 text-slate-400">
                            <tr>
                              <th className="p-2">Job</th>
                              <th className="p-2">Resource</th>
                              <th className="p-2">Start</th>
                              <th className="p-2">End</th>
                              <th className="p-2">Wait</th>
                              <th className="p-2">Deadline</th>
                            </tr>
                          </thead>
                          <tbody className="divide-y divide-slate-800">
                            {s.items.map((item) => (
                              <tr key={item.id}>
                                <td className="p-2 font-mono">{item.jobId.slice(0, 8)}</td>
                                <td className="p-2 font-mono">{item.resourceId ? item.resourceId.slice(0, 8) : 'default'}</td>
                                <td className="p-2">{item.startTime}</td>
                                <td className="p-2">{item.endTime}</td>
                                <td className="p-2">{item.waitingTime}</td>
                                <td className="p-2">{item.deadlineMissed ? 'Missed' : 'OK'}</td>
                              </tr>
                            ))}
                          </tbody>
                        </table>
                      </div>
                    )}
                  </div>
                ))}
              </div>
            )}
          </section>
        )}

        {activeTab === 'executions' && (
          <section className="space-y-4">
            <h2 className="text-xl font-semibold">Job Executions</h2>
            {executions.length === 0 ? (
              <p className="text-sm text-slate-400">No executions queued yet. Publish a schedule to queue executions.</p>
            ) : (
              <div className="space-y-3">
                {executions.map((ex) => (
                  <div key={ex.id} className="rounded-xl border border-slate-800 bg-slate-900 p-4 flex items-center justify-between">
                    <div>
                      <p className="text-sm font-medium">Job {ex.jobId}</p>
                      <p className="text-xs text-slate-400">
                        Status: {EXEC_STATUS_LABELS[ex.status] || ex.status} | Attempts: {ex.attemptCount}
                      </p>
                    </div>
                    <div className="flex gap-2">
                      {ex.status === 0 && (
                        <button type="button" onClick={() => api.startExecution(ex.id).then(loadData).catch((e) => setError(e.message))} className="px-3 py-1 text-xs rounded bg-indigo-600">Start</button>
                      )}
                      {ex.status === 1 && (
                        <>
                          <button type="button" onClick={() => api.completeExecution(ex.id).then(loadData).catch((e) => setError(e.message))} className="px-3 py-1 text-xs rounded bg-emerald-600">Complete</button>
                          <button type="button" onClick={() => api.failExecution(ex.id, { classification: 1, errorMessage: 'Operator reported transient failure' }).then(loadData).catch((e) => setError(e.message))} className="px-3 py-1 text-xs rounded bg-rose-600">Fail</button>
                        </>
                      )}
                      {ex.status === 3 && (
                        <button type="button" onClick={() => api.retryExecution(ex.id).then(loadData).catch((e) => setError(e.message))} className="px-3 py-1 text-xs rounded bg-amber-600">Retry</button>
                      )}
                      {(ex.status === 0 || ex.status === 1) && (
                        <button type="button" onClick={() => api.cancelExecution(ex.id).then(loadData).catch((e) => setError(e.message))} className="px-3 py-1 text-xs rounded bg-slate-700">Cancel</button>
                      )}
                    </div>
                  </div>
                ))}
              </div>
            )}
          </section>
        )}

        {activeTab === 'analytics' && (
          <section className="space-y-4">
            <h2 className="text-xl font-semibold">Algorithm Performance Comparison</h2>
            {!analytics?.algorithmComparisons?.length ? (
              <p className="text-sm text-slate-400">Run schedules across algorithms to compare performance.</p>
            ) : (
              <div className="overflow-x-auto rounded-xl border border-slate-800">
                <table className="w-full text-left text-sm">
                  <thead className="bg-slate-900 text-slate-400">
                    <tr>
                      <th className="p-3">Algorithm</th>
                      <th className="p-3">Runs</th>
                      <th className="p-3">Avg Wait</th>
                      <th className="p-3">Avg Turnaround</th>
                      <th className="p-3">CPU Util %</th>
                      <th className="p-3">Deadline Misses</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-800">
                    {analytics.algorithmComparisons.map((row) => (
                      <tr key={row.algorithm}>
                        <td className="p-3 font-medium">{row.algorithm}</td>
                        <td className="p-3">{row.runCount}</td>
                        <td className="p-3">{row.averageWaitingTime.toFixed(2)}</td>
                        <td className="p-3">{row.averageTurnaroundTime.toFixed(2)}</td>
                        <td className="p-3">{row.averageCpuUtilization.toFixed(1)}%</td>
                        <td className="p-3">{row.totalDeadlineMisses}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </section>
        )}

        {activeTab === 'audit' && (
          <section className="space-y-4">
            <h2 className="text-xl font-semibold">Audit Trail</h2>
            {auditEvents.length === 0 ? (
              <p className="text-sm text-slate-400">No audit events recorded.</p>
            ) : (
              <ul className="space-y-2">
                {auditEvents.map((ev) => (
                  <li key={ev.id} className="rounded-lg border border-slate-800 bg-slate-900 p-3 text-xs flex justify-between">
                    <span><strong>{ev.action}</strong> on {ev.entityType} ({ev.entityId})</span>
                    <span className="text-slate-400">{new Date(ev.occurredAtUtc).toLocaleString()}</span>
                  </li>
                ))}
              </ul>
            )}
          </section>
        )}
      </main>
    </div>
  );
}

function StatCard({ label, value }) {
  return (
    <div className="rounded-xl border border-slate-800 bg-slate-900 p-4">
      <p className="text-xs text-slate-400">{label}</p>
      <p className="text-2xl font-bold mt-1">{value}</p>
    </div>
  );
}

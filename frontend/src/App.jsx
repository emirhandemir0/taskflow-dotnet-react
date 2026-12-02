import { useEffect, useMemo, useState } from 'react'
import { api } from './api'

const COLUMNS = [
  { key: 'Todo', label: 'Yapılacak' },
  { key: 'InProgress', label: 'Devam Ediyor' },
  { key: 'Done', label: 'Tamamlandı' },
]

const PRIORITY_LABELS = {
  Low: 'Düşük',
  Medium: 'Orta',
  High: 'Yüksek',
}

export default function App() {
  const [auth, setAuth] = useState(() => {
    const saved = localStorage.getItem('taskflow_auth')
    return saved ? JSON.parse(saved) : null
  })
  const [mode, setMode] = useState('login')
  const [fullName, setFullName] = useState('')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [authError, setAuthError] = useState('')

  const [projects, setProjects] = useState([])
  const [selectedProjectId, setSelectedProjectId] = useState(null)
  const [newProjectName, setNewProjectName] = useState('')
  const [tasks, setTasks] = useState([])
  const [taskTitle, setTaskTitle] = useState('')
  const [taskDesc, setTaskDesc] = useState('')
  const [taskPriority, setTaskPriority] = useState('Medium')
  const [search, setSearch] = useState('')
  const [priorityFilter, setPriorityFilter] = useState('All')
  const [statusError, setStatusError] = useState('')

  useEffect(() => {
    if (!auth?.token) return
    api
      .getProjects(auth.token)
      .then((list) => {
        setProjects(list)
        if (list.length > 0 && !list.some((p) => p.id === selectedProjectId)) {
          setSelectedProjectId(list[0].id)
        }
      })
      .catch((err) => setStatusError(err.message))
  }, [auth?.token])

  useEffect(() => {
    if (!auth?.token || !selectedProjectId) {
      setTasks([])
      return
    }
    api
      .getTasks(auth.token, selectedProjectId)
      .then(setTasks)
      .catch((err) => setStatusError(err.message))
  }, [auth?.token, selectedProjectId])

  const filteredTasks = useMemo(() => {
    const q = search.trim().toLowerCase()
    return tasks.filter((t) => {
      const matchesPriority = priorityFilter === 'All' || t.priority === priorityFilter
      const matchesSearch =
        !q ||
        t.title.toLowerCase().includes(q) ||
        (t.description || '').toLowerCase().includes(q)
      return matchesPriority && matchesSearch
    })
  }, [tasks, search, priorityFilter])

  async function handleAuthSubmit(e) {
    e.preventDefault()
    setAuthError('')
    try {
      const data =
        mode === 'login'
          ? await api.login(email, password)
          : await api.register(fullName, email, password)
      localStorage.setItem('taskflow_auth', JSON.stringify(data))
      setAuth(data)
    } catch (err) {
      setAuthError(err.message)
    }
  }

  function handleLogout() {
    localStorage.removeItem('taskflow_auth')
    setAuth(null)
    setProjects([])
    setTasks([])
    setSelectedProjectId(null)
  }

  async function handleCreateProject(e) {
    e.preventDefault()
    if (!newProjectName.trim()) return
    setStatusError('')
    try {
      const created = await api.createProject(auth.token, newProjectName.trim(), '')
      const next = [created, ...projects]
      setProjects(next)
      setSelectedProjectId(created.id)
      setNewProjectName('')
    } catch (err) {
      setStatusError(err.message)
    }
  }

  async function handleDeleteProject(id) {
    setStatusError('')
    try {
      await api.deleteProject(auth.token, id)
      const next = projects.filter((p) => p.id !== id)
      setProjects(next)
      if (selectedProjectId === id) {
        setSelectedProjectId(next[0]?.id ?? null)
      }
    } catch (err) {
      setStatusError(err.message)
    }
  }

  async function handleCreateTask(e) {
    e.preventDefault()
    if (!taskTitle.trim() || !selectedProjectId) return
    setStatusError('')
    try {
      const created = await api.createTask(auth.token, selectedProjectId, {
        title: taskTitle.trim(),
        description: taskDesc.trim(),
        priority: taskPriority,
      })
      setTasks((prev) => [created, ...prev])
      setTaskTitle('')
      setTaskDesc('')
    } catch (err) {
      setStatusError(err.message)
    }
  }

  async function handleMoveTask(taskId, nextStatus) {
    setStatusError('')
    try {
      const updated = await api.updateTask(auth.token, taskId, { status: nextStatus })
      setTasks((prev) => prev.map((t) => (t.id === taskId ? updated : t)))
    } catch (err) {
      setStatusError(err.message)
    }
  }

  async function handleDeleteTask(taskId) {
    setStatusError('')
    try {
      await api.deleteTask(auth.token, taskId)
      setTasks((prev) => prev.filter((t) => t.id !== taskId))
    } catch (err) {
      setStatusError(err.message)
    }
  }

  if (!auth) {
    return (
      <div className="auth-shell">
        <div className="auth-card">
          <h1>TaskFlow</h1>
          <p className="subtitle">ASP.NET Core Web API + React Kanban Yönetimi</p>
          <div className="tabs">
            <button
              type="button"
              className={mode === 'login' ? 'active' : ''}
              onClick={() => setMode('login')}
            >
              Giriş Yap
            </button>
            <button
              type="button"
              className={mode === 'register' ? 'active' : ''}
              onClick={() => setMode('register')}
            >
              Kayıt Ol
            </button>
          </div>
          <form onSubmit={handleAuthSubmit}>
            {mode === 'register' && (
              <input
                type="text"
                placeholder="Ad Soyad"
                value={fullName}
                onChange={(e) => setFullName(e.target.value)}
                required
              />
            )}
            <input
              type="email"
              placeholder="E-posta"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              required
            />
            <input
              type="password"
              placeholder="Şifre"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              required
            />
            {authError && <p className="error">{authError}</p>}
            <button type="submit" className="primary-btn">
              {mode === 'login' ? 'Giriş Yap' : 'Hesap Oluştur'}
            </button>
          </form>
          {mode === 'login' && (
            <button
              type="button"
              className="secondary-btn"
              onClick={() => {
                setEmail('demo@taskflow.local')
                setPassword('Demo1234!')
              }}
            >
              Demo Hesabı Doldur
            </button>
          )}
        </div>
      </div>
    )
  }

  const activeProject = projects.find((p) => p.id === selectedProjectId)

  return (
    <div className="app-shell">
      <header className="topbar">
        <div>
          <strong>TaskFlow</strong>
          <span className="badge">ASP.NET Core + React</span>
        </div>
        <div className="topbar-right">
          <span>{auth.fullName}</span>
          <button type="button" className="ghost-btn" onClick={handleLogout}>
            Çıkış
          </button>
        </div>
      </header>

      <div className="layout">
        <aside className="sidebar">
          <h2>Projeler</h2>
          <form onSubmit={handleCreateProject} className="inline-form">
            <input
              type="text"
              placeholder="Yeni proje..."
              value={newProjectName}
              onChange={(e) => setNewProjectName(e.target.value)}
            />
            <button type="submit" className="primary-btn">+</button>
          </form>
          <ul className="project-list">
            {projects.map((p) => (
              <li key={p.id} className={p.id === selectedProjectId ? 'selected' : ''}>
                <button type="button" className="project-btn" onClick={() => setSelectedProjectId(p.id)}>
                  {p.name}
                </button>
                <button
                  type="button"
                  className="icon-del"
                  title="Projeyi Sil"
                  onClick={() => handleDeleteProject(p.id)}
                >
                  ×
                </button>
              </li>
            ))}
          </ul>
        </aside>

        <main className="board-area">
          {statusError && <div className="error-banner">{statusError}</div>}

          {activeProject ? (
            <>
              <div className="board-header">
                <h2>{activeProject.name}</h2>
                <div className="filters">
                  <input
                    type="search"
                    placeholder="Görev ara..."
                    value={search}
                    onChange={(e) => setSearch(e.target.value)}
                  />
                  <select value={priorityFilter} onChange={(e) => setPriorityFilter(e.target.value)}>
                    <option value="All">Tüm Öncelikler</option>
                    <option value="High">Yüksek</option>
                    <option value="Medium">Orta</option>
                    <option value="Low">Düşük</option>
                  </select>
                </div>
              </div>

              <form onSubmit={handleCreateTask} className="task-form">
                <input
                  type="text"
                  placeholder="Görev başlığı"
                  value={taskTitle}
                  onChange={(e) => setTaskTitle(e.target.value)}
                  required
                />
                <input
                  type="text"
                  placeholder="Kısa açıklama (isteğe bağlı)"
                  value={taskDesc}
                  onChange={(e) => setTaskDesc(e.target.value)}
                />
                <select value={taskPriority} onChange={(e) => setTaskPriority(e.target.value)}>
                  <option value="Low">Düşük</option>
                  <option value="Medium">Orta</option>
                  <option value="High">Yüksek</option>
                </select>
                <button type="submit" className="primary-btn">Görev Ekle</button>
              </form>

              <div className="kanban-grid">
                {COLUMNS.map((col) => {
                  const colTasks = filteredTasks.filter((t) => t.status === col.key)
                  return (
                    <section key={col.key} className="kanban-col">
                      <h3>
                        {col.label} <span>({colTasks.length})</span>
                      </h3>
                      <div className="task-stack">
                        {colTasks.map((t) => (
                          <article key={t.id} className="task-card">
                            <div className="task-card-top">
                              <span className={`pill pill-${t.priority.toLowerCase()}`}>
                                {PRIORITY_LABELS[t.priority] || t.priority}
                              </span>
                              <button
                                type="button"
                                className="icon-del"
                                onClick={() => handleDeleteTask(t.id)}
                              >
                                ×
                              </button>
                            </div>
                            <h4>{t.title}</h4>
                            {t.description && <p>{t.description}</p>}
                            <div className="move-actions">
                              {COLUMNS.filter((c) => c.key !== col.key).map((target) => (
                                <button
                                  key={target.key}
                                  type="button"
                                  onClick={() => handleMoveTask(t.id, target.key)}
                                >
                                  → {target.label}
                                </button>
                              ))}
                            </div>
                          </article>
                        ))}
                      </div>
                    </section>
                  )
                })}
              </div>
            </>
          ) : (
            <p className="empty-state">Başlamak için soldan bir proje seçin veya yeni proje oluşturun.</p>
          )}
        </main>
      </div>
    </div>
  )
}

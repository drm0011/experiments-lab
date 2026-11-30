import { useState } from 'react'
import Composer from './components/Composer'
import HealthOverview from './components/HealthOverview'
import LoginForm from './components/LoginForm'
import PostList from './components/PostList'
import Profile from './components/Profile'
import RegisterForm from './components/RegisterForm'
import { Session } from './types'

type AuthMode = 'register' | 'login'
type Page = 'app' | 'status'

function App() {
  const [session, setSession] = useState<Session | null>(() => {
    const stored = localStorage.getItem('session')
    return stored ? JSON.parse(stored) : null
  })
  const [mode, setMode] = useState<AuthMode>('register')
  const [page, setPage] = useState<Page>('app')
  const [refreshKey, setRefreshKey] = useState(0)

  const handleAuthenticated = (nextSession: Session, token: string) => {
    localStorage.setItem('session', JSON.stringify(nextSession))
    localStorage.setItem('token', token)
    setSession(nextSession)
  }

  const logout = () => {
    localStorage.removeItem('session')
    localStorage.removeItem('token')
    setSession(null)
    setMode('register')
  }

  if (page === 'status') {
    return (
      <main className="container">
        <header className="header">
          <h1>X-Clone</h1>
          <p>System status</p>
          <button className="secondary" onClick={() => setPage('app')}>Back to app</button>
        </header>
        <HealthOverview />
      </main>
    )
  }

  if (session) {
    return (
      <main className="container">
        <header className="header">
          <h1>X-Clone</h1>
          <p>Logged in as <strong>{session.username}</strong> ({session.email})</p>
          <button className="secondary" onClick={logout}>Log out</button>
          <button className="secondary" onClick={() => setPage('status')}>System status</button>
        </header>
        <section className="card">
          <h2 className="card-title">Your profile (from GET /me)</h2>
          <Profile session={session} onSessionExpired={logout} />
        </section>
        <section>
          <h2 className="section-title">Post a tweet</h2>
          <Composer onPosted={() => setRefreshKey(key => key + 1)} />
        </section>
        <section>
          <h2 className="section-title">Your posts</h2>
          <PostList refreshKey={refreshKey} />
        </section>
      </main>
    )
  }

  return (
    <main className="container">
      <header className="header">
        <h1>X-Clone</h1>
        <p>{mode === 'register' ? 'Create an account to get started.' : 'Welcome back.'}</p>
        <button className="secondary" onClick={() => setPage('status')}>System status</button>
      </header>
      {mode === 'register'
        ? <RegisterForm onRegistered={handleAuthenticated} />
        : <LoginForm onLoggedIn={handleAuthenticated} />}
      <p className="switch">
        {mode === 'register' ? 'Already have an account?' : 'New here?'}{' '}
        <button
          className="link"
          onClick={() => setMode(mode === 'register' ? 'login' : 'register')}
        >
          {mode === 'register' ? 'Log in' : 'Create an account'}
        </button>
      </p>
    </main>
  )
}

export default App

import { FormEvent, useState } from 'react'
import { LoginResponse, Session } from '../types'

const IDENTITY_URL = import.meta.env.VITE_IDENTITY_URL ?? 'http://localhost:8091'

function LoginForm({ onLoggedIn }: { onLoggedIn: (session: Session, token: string) => void }) {
  const [username, setUsername] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault()
    setError('')
    setBusy(true)
    try {
      const response = await fetch(`${IDENTITY_URL}/login`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ username, password }),
      })
      if (response.ok) {
        const data: LoginResponse = await response.json()
        onLoggedIn({ username: data.username, email: data.email }, data.token)
      } else if (response.status === 401) {
        setError('Invalid username or password.')
      } else {
        setError(`Request failed (${response.status})`)
      }
    } catch {
      setError('Cannot reach the identity service.')
    } finally {
      setBusy(false)
    }
  }

  return (
    <form className="card" onSubmit={handleSubmit}>
      <label>
        Username
        <input value={username} onChange={e => setUsername(e.target.value)} required />
      </label>
      <label>
        Password
        <input
          type="password"
          value={password}
          onChange={e => setPassword(e.target.value)}
          required
        />
      </label>
      {error && <p className="error">{error}</p>}
      <button type="submit" disabled={busy}>{busy ? 'Logging in…' : 'Log in'}</button>
    </form>
  )
}

export default LoginForm
